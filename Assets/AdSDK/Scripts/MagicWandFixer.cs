using System;
using System.Collections;
using System.Collections.Generic;
using JewelPuzzleGame;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

/// <summary>
/// 魔法棒道具修复与接管（纯新增独立脚本，不修改任何原有代码/场景）。
///
/// 修复的问题：
/// 1. 魔法棒提示「拖动框选幻彩区域！」跨关卡残留：关卡切换时该提示弹窗不会被关闭，
///    导致下一关还挂着旧提示。
/// 2. 道具进行中输入被误解锁：关卡开始协程会无条件 SetInputBlocked(false)，
///    造成魔法棒还开着，但点击方块却走了普通玩法。
/// 3. 原版 MagicWandBooster.Update 在部分 WebGL/触摸设备上松手检测不稳定，容易一直卡在拖拽状态。
///
/// 接管方式：
/// - 监听公开的 BoosterManager.onBoosterStart / onBoosterCompleted 事件。
/// - 魔法棒启动时禁用原版 MagicWandBooster 组件的 Update（保留其字段/表现资源），
///   由本脚本驱动「按下定位 → 拖动跟随 → 松手生效」，并在松手/完成时调用原版 CompleteBooster 正常收尾。
/// - 提供「取消道具」按钮（返还 1 次次数），框选区域内没有可修正方块时也自动返还次数。
/// </summary>
public class MagicWandFixer : MonoBehaviour
{
    [Header("取消按钮外观与位置")]
    public Vector2 cancelButtonAnchoredPosition = new Vector2(0f, -230f);
    public Vector2 cancelButtonSize = new Vector2(380f, 84f);
    public Color cancelButtonColor = new Color(0.86f, 0.28f, 0.28f, 0.96f);

    [Header("框选预览透明度设置")]
    [Tooltip("框选底板的填充透明度（越小越通透，0.12~0.2 比较清楚）")]
    [Range(0.05f, 0.5f)] public float areaOverlayAlpha = 0.2f;
    [Tooltip("拖拽框选时隐藏框中央的大魔法棒图标，避免遮挡方块")]
    public bool hideCenterWandIconWhileDragging = true;

    [Header("自绘细边框预览（替代原版紫底方块框）")]
    public Color customBorderColor = new Color(0.25f, 0.92f, 1f, 1f);
    [Tooltip("边框线条粗细（单位：格宽，0.08~0.14 较合适）")]
    public float customBorderThickness = 0.1f;

    private bool effectAreaEnabledBefore = true;
    private bool wandIconActiveBeforeSession = true;
    private bool previewModified;
    private Transform borderRoot;
    private readonly SpriteRenderer[] borderLines = new SpriteRenderer[4];
    private Sprite unitSquareSprite;

    private MagicWandBooster wand;
    private BoosterManager boosterManager;
    private LevelManager subscribedLevelManager;
    private VayuPopup wandTipPopup;
    private GameObject cancelButtonGo;

    private bool sessionActive;
    private bool applying;
    private bool levelTransitioning;
    private Coroutine sessionCoroutine;
    private float nextWatchdogTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectsByType<MagicWandFixer>(FindObjectsInactive.Include).Length > 0)
            return;

        var go = new GameObject("[MagicWandFixer]");
        go.AddComponent<MagicWandFixer>();
    }

    private void OnDestroy()
    {
        RestorePreviewVisuals();
        if (borderRoot != null)
            Destroy(borderRoot.gameObject);
        UnsubscribeLevelEvents();
        if (boosterManager != null)
        {
            boosterManager.onBoosterStart.RemoveListener(OnBoosterStart);
            boosterManager.onBoosterCompleted.RemoveListener(OnBoosterCompleted);
        }
    }

    private IEnumerator Start()
    {
        // 等场景里 LevelManager / BoosterManager 完成初始化
        yield return null;

        TryBindReferences();

        // 清理可能已残留的选中框与提示
        if (wand != null && wand.boosterObject != null)
            wand.boosterObject.gameObject.SetActive(false);
        if (!sessionActive)
            CloseTipPopup();

        // 再延迟兜底清理一次，覆盖更晚初始化的 UI
        yield return new WaitForSeconds(0.5f);
        TryBindReferences();
        if (!sessionActive)
        {
            if (wand != null && wand.boosterObject != null)
                wand.boosterObject.gameObject.SetActive(false);
            CloseTipPopup();
        }
    }

    private void TryBindReferences()
    {
        var lm = LevelManager.Instance;
        if (lm == null) return;

        if (lm != subscribedLevelManager)
        {
            UnsubscribeLevelEvents();
            subscribedLevelManager = lm;
            subscribedLevelManager.OnLevelInit += OnLevelInit;
            subscribedLevelManager.OnLevelStart += OnLevelStart;
        }

        if (boosterManager != lm.boosterManager)
        {
            if (boosterManager != null)
            {
                boosterManager.onBoosterStart.RemoveListener(OnBoosterStart);
                boosterManager.onBoosterCompleted.RemoveListener(OnBoosterCompleted);
            }

            boosterManager = lm.boosterManager;
            if (boosterManager != null)
            {
                boosterManager.onBoosterStart.AddListener(OnBoosterStart);
                boosterManager.onBoosterCompleted.AddListener(OnBoosterCompleted);
            }
        }

        if (wand == null || wand.gameObject == null || (boosterManager != null && !boosterManager.boosters.Contains(wand)))
        {
            wand = null;
            if (boosterManager != null && boosterManager.boosters != null)
            {
                for (int i = 0; i < boosterManager.boosters.Count; i++)
                {
                    var b = boosterManager.boosters[i];
                    if (b != null && b.boosterType == BoosterType.MagicWand)
                    {
                        wand = b as MagicWandBooster;
                        break;
                    }
                }
            }

            // 停用原版 MagicWandBooster 的 Update，拖拽逻辑由本脚本接管
            if (wand != null)
                wand.enabled = false;
        }
        else if (wand != null && wand.enabled)
        {
            // 防止外部重新启用原版 Update 导致双套逻辑冲突
            wand.enabled = false;
        }

        if (wandTipPopup == null)
            wandTipPopup = FindWandTipPopup();
    }

    private void UnsubscribeLevelEvents()
    {
        if (subscribedLevelManager != null)
        {
            subscribedLevelManager.OnLevelInit -= OnLevelInit;
            subscribedLevelManager.OnLevelStart -= OnLevelStart;
            subscribedLevelManager = null;
        }
    }

    private VayuPopup FindWandTipPopup()
    {
        var popups = FindObjectsByType<VayuPopup>(FindObjectsInactive.Include);
        for (int i = 0; i < popups.Length; i++)
        {
            var p = popups[i];
            if (p == null) continue;
            var texts = p.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int j = 0; j < texts.Length; j++)
            {
                string t = texts[j].text;
                if (!string.IsNullOrEmpty(t) && (t.Contains("拖动框选") || t.Contains("幻彩区域")))
                    return p;
            }
        }
        return null;
    }

    private void OnLevelInit()
    {
        levelTransitioning = true;
        AbortSessionInternal();
        if (wand != null && wand.boosterObject != null)
            wand.boosterObject.gameObject.SetActive(false);
        CloseTipPopup();
    }

    private void OnLevelStart()
    {
        levelTransitioning = false;
    }

    private void OnBoosterStart(BoosterBase booster)
    {
        if (booster == null || booster.boosterType != BoosterType.MagicWand)
            return;

        TryBindReferences();
        var w = booster as MagicWandBooster;
        if (w == null || LevelManager.Instance == null)
            return;

        wand = w;
        // 原版 StartBooster 已由 BoosterManager 调用（已激活 boosterObject），这里禁用其 Update 防止双逻辑
        wand.enabled = false;
        ApplyLightweightPreview();

        // 保险：先停掉任何未结束旧会话（不重复扣费、不返还）
        if (sessionCoroutine != null)
        {
            StopCoroutine(sessionCoroutine);
            sessionCoroutine = null;
        }

        SetLevelInputBlocked(true);
        sessionActive = true;
        applying = false;
        ShowCancelButton();

        sessionCoroutine = StartCoroutine(MagicWandSessionRoutine(w, GameData.CurrentLevel));
        Debug.Log("[魔法棒修复] 已接管魔法棒框选交互");
    }

    private void OnBoosterCompleted(BoosterBase booster)
    {
        if (booster == null || booster.boosterType != BoosterType.MagicWand)
            return;

        sessionActive = false;
        applying = false;
        sessionCoroutine = null;
        HideCancelButton();
        RestorePreviewVisuals();
        if (wand != null && wand.boosterObject != null)
            wand.boosterObject.gameObject.SetActive(false);
    }

    private void SetLevelInputBlocked(bool blocked)
    {
        if (LevelManager.Instance != null && LevelManager.Instance.playerInputManager != null)
            LevelManager.Instance.playerInputManager.SetInputBlocked(blocked);
    }

    private IEnumerator MagicWandSessionRoutine(MagicWandBooster w, int startLevel)
    {
        var lm = LevelManager.Instance;
        var gm = lm.gridManager;
        var grid = gm.grid;
        var cam = lm.playerInputManager.mainCamera;
        int size = Mathf.Max(2, w.powerSize * 2);

        if (w.effectArea != null)
        {
            w.effectArea.drawMode = SpriteDrawMode.Sliced;
            w.effectArea.size = new Vector2(size, size) + w.effectAreaSizeOffset;
        }
        w.boosterObject.gameObject.SetActive(true);

        // 初始框放在棋盘中心，玩家一按道具就能看到框的位置
        int ax = Mathf.Clamp(gm.gridWidth / 2 - size / 2, 0, Mathf.Max(0, gm.gridWidth - size));
        int ay = Mathf.Clamp(gm.gridHeight / 2 - size / 2, 0, Mathf.Max(0, gm.gridHeight - size));
        UpdateAreaVisual(w, size, ax, ay);

        TouchControl activeTouch = null;
        bool mouseDown = false;

        while (sessionActive && !applying)
        {
            // 持续保证输入锁定：道具没结束前，点方块绝不触发普通玩法
            if (!lm.playerInputManager.isInputBlocked)
                lm.playerInputManager.SetInputBlocked(true);

            // 关卡号已变化（异常跨关），直接中止清理
            if (GameData.CurrentLevel != startLevel || LevelManager.Instance != lm)
            {
                AbortSessionInternal();
                yield break;
            }

            Vector2 screenPos = Vector2.zero;
            bool tracking = false;
            bool released = false;

            if (activeTouch != null)
            {
                tracking = true;
                screenPos = activeTouch.position.ReadValue();
                released = activeTouch.press.wasReleasedThisFrame || !activeTouch.press.isPressed;
                if (released) activeTouch = null;
            }
            else if (mouseDown && Mouse.current != null)
            {
                tracking = true;
                screenPos = Mouse.current.position.ReadValue();
                released = Mouse.current.leftButton.wasReleasedThisFrame || !Mouse.current.leftButton.isPressed;
                if (released) mouseDown = false;
            }
            else
            {
                // 寻找新按下的触点（不在 UI 上）
                if (Touchscreen.current != null)
                {
                    var touches = Touchscreen.current.touches;
                    for (int i = 0; i < touches.Count; i++)
                    {
                        var t = touches[i];
                        if (t.press.wasPressedThisFrame && !IsPointerOverUI((int)t.touchId.ReadValue()))
                        {
                            activeTouch = t;
                            tracking = true;
                            screenPos = t.position.ReadValue();
                            released = t.press.wasReleasedThisFrame || !t.press.isPressed;
                            if (released) activeTouch = null;
                            break;
                        }
                    }
                }

                // 没有触摸按下时，检查鼠标按下
                if (activeTouch == null && !tracking && Mouse.current != null &&
                    Mouse.current.leftButton.wasPressedThisFrame && !IsPointerOverUI(-1))
                {
                    mouseDown = true;
                    tracking = true;
                    screenPos = Mouse.current.position.ReadValue();
                    released = Mouse.current.leftButton.wasReleasedThisFrame || !Mouse.current.leftButton.isPressed;
                    if (released) mouseDown = false;
                }
            }

            if (tracking && gm.gridWidth >= size && gm.gridHeight >= size)
            {
                Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
                worldPos.z = 0f;
                Vector3Int cellPos = grid.WorldToCell(worldPos);

                // 以手指所在格为中心框选 size x size 区域，框图与实际生效格子严格一致
                int newAx = Mathf.Clamp(cellPos.x - size / 2, 0, gm.gridWidth - size);
                int newAy = Mathf.Clamp(cellPos.y - size / 2, 0, gm.gridHeight - size);
                if (newAx != ax || newAy != ay)
                {
                    ax = newAx;
                    ay = newAy;
                    UpdateAreaVisual(w, size, ax, ay);
                }
            }

            if (tracking && released)
            {
                applying = true;
                ApplyWandArea(w, size, ax, ay, startLevel);
                break;
            }

            yield return null;
        }
    }

    private static bool IsPointerOverUI(int fingerId)
    {
        if (EventSystem.current == null) return false;
        return fingerId >= 0
            ? EventSystem.current.IsPointerOverGameObject(fingerId)
            : EventSystem.current.IsPointerOverGameObject();
    }

    private void UpdateAreaVisual(MagicWandBooster w, int size, int ax, int ay)
    {
        if (w.boosterObject == null || LevelManager.Instance == null) return;
        var grid = LevelManager.Instance.gridManager.grid;

        Vector3 c0 = grid.GetCellCenterWorld(new Vector3Int(ax, ay, 0));
        Vector3 c1 = grid.GetCellCenterWorld(new Vector3Int(ax + size - 1, ay + size - 1, 0));
        Vector3 center = (c0 + c1) * 0.5f;
        center.z = w.boosterObject.position.z;
        w.boosterObject.position = center;

        UpdateCustomBorder(w, size, c0, c1);
    }

    /// <summary>自绘 4 条细边线，精确包住 ax..ax+size-1 × ay..ay+size-1 格子的外边缘，框内全透明</summary>
    private void UpdateCustomBorder(MagicWandBooster w, int size, Vector3 c0, Vector3 c1)
    {
        EnsureCustomBorder();

        var grid = LevelManager.Instance.gridManager.grid;
        float pitchX = Mathf.Abs(c1.x - c0.x) / Mathf.Max(1, size - 1);
        float pitchY = Mathf.Abs(c1.y - c0.y) / Mathf.Max(1, size - 1);
        if (pitchX < 0.001f) pitchX = Mathf.Abs(grid.cellSize.x);
        if (pitchY < 0.001f) pitchY = Mathf.Abs(grid.cellSize.y);

        float left = c0.x - pitchX * 0.5f;
        float right = c1.x + pitchX * 0.5f;
        float bottom = c0.y - pitchY * 0.5f;
        float top = c1.y + pitchY * 0.5f;

        float z = w.boosterObject != null ? w.boosterObject.position.z : 0f;
        float t = customBorderThickness;
        float width = right - left + t;
        float height = top - bottom + t;

        // 0: 下横线, 1: 上横线, 2: 左竖线, 3: 右竖线
        SetLine(borderLines[0], new Vector3((left + right) * 0.5f, bottom, z), new Vector3(width, t, 1f));
        SetLine(borderLines[1], new Vector3((left + right) * 0.5f, top, z), new Vector3(width, t, 1f));
        SetLine(borderLines[2], new Vector3(left, (bottom + top) * 0.5f, z), new Vector3(t, height, 1f));
        SetLine(borderLines[3], new Vector3(right, (bottom + top) * 0.5f, z), new Vector3(t, height, 1f));
    }

    private static void SetLine(SpriteRenderer sr, Vector3 pos, Vector3 scale)
    {
        if (sr == null) return;
        sr.transform.position = pos;
        sr.transform.localScale = scale;
        sr.gameObject.SetActive(true);
    }

    private void EnsureCustomBorder()
    {
        if (borderLines[0] != null)
            return;

        if (unitSquareSprite == null)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 2; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            // PPU=2 → 贴图 2px / 2PPU = 1×1 世界单位，localScale 即世界尺寸
            unitSquareSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 2f);
        }

        var rootGo = new GameObject("[WandSelectionBorder]");
        borderRoot = rootGo.transform;
        int layer = wand != null ? wand.gameObject.layer : 0;
        int sortingLayerId = wand != null && wand.effectArea != null ? wand.effectArea.sortingLayerID : 0;

        for (int i = 0; i < 4; i++)
        {
            var lineGo = new GameObject($"BorderLine_{i}");
            lineGo.layer = layer;
            lineGo.transform.SetParent(borderRoot, false);
            var sr = lineGo.AddComponent<SpriteRenderer>();
            sr.sprite = unitSquareSprite;
            sr.color = customBorderColor;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = 600;
            lineGo.SetActive(false);
            borderLines[i] = sr;
        }
    }

    private void HideCustomBorder()
    {
        for (int i = 0; i < borderLines.Length; i++)
        {
            if (borderLines[i] != null)
                borderLines[i].gameObject.SetActive(false);
        }
    }

    private void ApplyWandArea(MagicWandBooster w, int size, int ax, int ay, int startLevel)
    {
        var lm = LevelManager.Instance;
        if (lm == null || GameData.CurrentLevel != startLevel)
        {
            AbortSessionInternal();
            return;
        }

        // 统计框内真正需要修正的格子；一个都没有则返还次数，不让玩家白扣道具
        var cells = new List<GridCell>();
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                GridCell cell = lm.gridManager.GetCell(ax + x, ay + y);
                if (cell != null)
                    cells.Add(cell);
            }
        }

        bool anyIncorrect = false;
        for (int i = 0; i < cells.Count; i++)
        {
            if (!cells[i].isCorrect)
            {
                anyIncorrect = true;
                break;
            }
        }

        if (!anyIncorrect)
        {
            GameData.MagicWandCount.Value += 1;
            UiManager.Instance?.ShowToast("框选区域已全部正确，已返还魔法棒");
        }
        else if (w.startParticleEffect != null)
        {
            w.startParticleEffect.Play();
        }

        lm.gameplayManager.FixCells(cells, () =>
        {
            // FixCells 结束回调：如果期间切关了，由切关清理负责，这里不重复 Complete
            if (!sessionActive || LevelManager.Instance != lm || GameData.CurrentLevel != startLevel)
                return;

            FinishWandNormally();
        });
    }

    private void FinishWandNormally()
    {
        var w = wand;
        var bm = boosterManager != null ? boosterManager : LevelManager.Instance?.boosterManager;
        sessionActive = false;
        applying = false;
        sessionCoroutine = null;
        HideCancelButton();
        RestorePreviewVisuals();

        if (w != null && w.boosterObject != null)
            w.boosterObject.gameObject.SetActive(false);

        // 走原版完成流程：关闭提示 popup、恢复主游戏面板、解除输入锁定、检查通关
        if (bm != null && w != null)
            bm.CompleteBooster(w);
    }

    /// <summary>取消按钮：返还 1 次魔法棒并退出道具状态</summary>
    private void OnCancelButtonClicked()
    {
        if (!sessionActive) return;

        GameData.MagicWandCount.Value += 1;
        AbortSessionInternal();
        CloseTipPopup();

        // 恢复原游戏主面板（与原版完成后 GamePlayUI.OnBoosterCompleted 一致）
        var gp = FindAnyObjectByType<GamePlayUI>();
        if (gp != null)
            gp.OpenPopup();

        if (!levelTransitioning)
            SetLevelInputBlocked(false);

        UiManager.Instance?.ShowToast("已取消魔法棒，道具已返还");
        Debug.Log("[魔法棒修复] 玩家取消魔法棒，已返还 1 次道具");
    }

    private void AbortSessionInternal()
    {
        if (sessionCoroutine != null)
        {
            StopCoroutine(sessionCoroutine);
            sessionCoroutine = null;
        }
        sessionActive = false;
        applying = false;
        HideCancelButton();
        RestorePreviewVisuals();
        if (wand != null && wand.boosterObject != null)
            wand.boosterObject.gameObject.SetActive(false);
    }

    /// <summary>隐藏原版紫底方块框与中央大图标，改用自绘空心细边框，完全不遮挡方块</summary>
    private void ApplyLightweightPreview()
    {
        if (wand == null || previewModified) return;
        previewModified = true;

        if (wand.effectArea != null)
        {
            effectAreaEnabledBefore = wand.effectArea.enabled;
            wand.effectArea.enabled = false;
        }

        if (wand.wandIconObject != null)
        {
            wandIconActiveBeforeSession = wand.wandIconObject.gameObject.activeSelf;
            if (hideCenterWandIconWhileDragging)
                wand.wandIconObject.gameObject.SetActive(false);
        }
    }

    private void RestorePreviewVisuals()
    {
        HideCustomBorder();
        if (!previewModified) return;
        previewModified = false;

        if (wand != null && wand.effectArea != null)
            wand.effectArea.enabled = effectAreaEnabledBefore;

        if (wand != null && wand.wandIconObject != null)
            wand.wandIconObject.gameObject.SetActive(wandIconActiveBeforeSession);
    }

    private void CloseTipPopup()
    {
        if (wandTipPopup == null)
            wandTipPopup = FindWandTipPopup();
        if (wandTipPopup == null) return;

        if (wandTipPopup.isOpen || (VayuPopupManager.intance != null && VayuPopupManager.intance.openPopupList.Contains(wandTipPopup)))
        {
            wandTipPopup.SetToClose();
            if (VayuPopupManager.intance != null)
                VayuPopupManager.intance.RemoveToOpenPopup(wandTipPopup);
        }
    }

    private void Update()
    {
        if (Time.unscaledTime < nextWatchdogTime) return;
        nextWatchdogTime = Time.unscaledTime + 0.5f;

        TryBindReferences();

        // 看门狗：没有任何魔法棒会话正在进行、却还有提示框开着 → 一定是残留，直接清掉
        if (!sessionActive)
        {
            if (wandTipPopup != null && wandTipPopup.isOpen)
            {
                CloseTipPopup();
                Debug.Log("[魔法棒修复] 清理了残留的魔法棒提示框");
            }
            HideCustomBorder();
            if (wand != null && wand.boosterObject != null && wand.boosterObject.gameObject.activeSelf)
                wand.boosterObject.gameObject.SetActive(false);
        }
    }

    private void ShowCancelButton()
    {
        if (cancelButtonGo != null)
        {
            cancelButtonGo.SetActive(true);
            cancelButtonGo.transform.SetAsLastSibling();
            return;
        }

        Canvas canvas = wandTipPopup != null ? wandTipPopup.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        cancelButtonGo = new GameObject("MagicWandCancelButton", typeof(RectTransform), typeof(Image), typeof(Button));
        cancelButtonGo.transform.SetParent(canvas.transform, false);
        cancelButtonGo.transform.SetAsLastSibling();

        var rt = cancelButtonGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = cancelButtonSize;
        rt.anchoredPosition = cancelButtonAnchoredPosition;

        var img = cancelButtonGo.GetComponent<Image>();
        img.sprite = BuildRoundedSprite();
        img.type = Image.Type.Sliced;
        img.color = cancelButtonColor;

        var btn = cancelButtonGo.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(OnCancelButtonClicked);

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(cancelButtonGo.transform, false);
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;

        var label = labelGo.GetComponent<TextMeshProUGUI>();
        label.text = "取消框选（返还道具）";
        label.fontSize = 30f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
    }

    private void HideCancelButton()
    {
        if (cancelButtonGo != null)
            cancelButtonGo.SetActive(false);
    }

    private Sprite BuildRoundedSprite()
    {
        const int size = 64;
        const float radius = 20f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x, Mathf.Max(0f, x - (size - 1 - radius)));
                float dy = Mathf.Max(radius - y, Mathf.Max(0f, y - (size - 1 - radius)));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }
}
