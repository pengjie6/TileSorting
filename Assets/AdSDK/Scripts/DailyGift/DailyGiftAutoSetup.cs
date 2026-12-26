using System.Collections;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 每日礼包自动接线（零场景编辑方案）：
/// 运行时自动找到主页弹窗（默认物体名 HomeScreen），在它下面生成一个
/// 「看广告领今日礼包」按钮，并跟随弹窗显隐。
///
/// 使用方式二选一：
/// 1. 什么都不做——首次启动后自动创建（无需摆任何 UI）；
/// 2. 想自定义位置/奖励数量时，在场景中任意常驻物体上手动挂本组件，
///    检测到场景里已有本组件时，自动创建逻辑会跳过。
///
/// 注意：所有代码均为新增独立文件，不改动任何现有脚本。
/// </summary>
public class DailyGiftAutoSetup : MonoBehaviour
{
    [Header("主页弹窗的物体名（Hierarchy 里可确认，模糊匹配包含 Home 也生效）")]
    public string homePopupName = "HomeScreen";

    [Header("奖励数量")]
    public int magicWandAmount = 1;
    public int broomAmount = 1;
    public int magnetAmount = 1;

    [Header("按钮位置（相对主页弹窗右上角锚点）与尺寸")]
    public Vector2 anchoredPosition = new Vector2(-100f, -90f);
    public Vector2 buttonSize = new Vector2(150f, 84f);

    private const float POLL_INTERVAL = 0.5f;

    private VayuPopup trackedPopup;
    private GameObject createdButton;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        // 场景里已手动放置本组件时跳过自动创建，以手动配置为准
        if (FindObjectsByType<DailyGiftAutoSetup>(FindObjectsInactive.Include).Length > 0)
        {
            return;
        }

        var go = new GameObject("DailyGiftAutoSetup");
        DontDestroyOnLoad(go);
        go.AddComponent<DailyGiftAutoSetup>();
        Debug.Log("[每日礼包] 自动接线已启动");
    }

    private IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitForSeconds(POLL_INTERVAL);

            LocateHomePopup();
            EnsureButton();

            // 跟随主页弹窗显隐
            if (createdButton != null && trackedPopup != null)
            {
                bool shouldShow = trackedPopup.isOpen;
                if (createdButton.activeSelf != shouldShow)
                {
                    createdButton.SetActive(shouldShow);
                }
            }
        }
    }

    /// <summary>找到主页弹窗；跨场景/对象销毁后自动重新定位</summary>
    private void LocateHomePopup()
    {
        if (trackedPopup != null)
        {
            return;
        }

        var popups = FindObjectsByType<VayuPopup>(FindObjectsInactive.Include);
        foreach (var p in popups)
        {
            if (p != null && (p.gameObject.name == homePopupName ||
                              p.gameObject.name.Contains("Home")))
            {
                trackedPopup = p;
                Debug.Log($"[每日礼包] 已定位主页弹窗：{p.gameObject.name}");
                return;
            }
        }
    }

    /// <summary>在主页弹窗下生成按钮；被销毁（如弹窗重建）后自动重建</summary>
    private void EnsureButton()
    {
        if (createdButton != null || trackedPopup == null)
        {
            return;
        }

        // ---------- 按钮本体 ----------
        var go = new GameObject("BtnDailyGift",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
            typeof(Button), typeof(DailyGiftButton));
        go.transform.SetParent(trackedPopup.transform, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(1f, 1f);   // 右上角锚点
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = buttonSize;

        // 圆角底图（运行时生成，避免依赖美术资源）
        var img = go.GetComponent<Image>();
        img.sprite = BuildRoundedSprite();
        img.raycastTarget = true;

        // ---------- 文案 ----------
        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(go.transform, false);

        var label = labelGo.GetComponent<TextMeshProUGUI>();
        label.text = "看广告\n领今日礼包";
        label.fontSize = 22f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.25f, 0.14f, 0f); // 深棕色，配金黄底
        label.raycastTarget = false;               // 不挡按钮点击
        // 中文字体沿用项目 TMP 默认字体链（场景内已有中文 TMP 文本，说明 fallback 已配置）

        var lrt = (RectTransform)labelGo.transform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        // ---------- 行为组件 ----------
        var giftBtn = go.GetComponent<DailyGiftButton>();
        giftBtn.label = label;
        giftBtn.magicWandAmount = magicWandAmount;
        giftBtn.broomAmount = broomAmount;
        giftBtn.magnetAmount = magnetAmount;
        giftBtn.Refresh();

        // 默认先隐藏，等检测到弹窗打开再显示
        go.SetActive(false);
        createdButton = go;
        Debug.Log("[每日礼包] 已在主页弹窗生成领奖按钮");
    }

    /// <summary>运行时生成一张带抗锯齿边缘的圆角纯色 Sprite</summary>
    private Sprite BuildRoundedSprite()
    {
        const int size = 128;
        const int radius = 30;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var center = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 到「内缩矩形」的距离，圆角外为正
                float dx = Mathf.Max(Mathf.Abs(x - center.x) - (size / 2f - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y - center.y) - (size / 2f - radius), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((radius - d) / 2f); // 约 2px 抗锯齿过渡
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = "DailyGiftRounded";
        return sprite;
    }
}
