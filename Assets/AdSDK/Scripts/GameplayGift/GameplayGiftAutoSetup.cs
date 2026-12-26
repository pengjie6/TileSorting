using System.Collections;
using JewelPuzzleGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 运行时改造残留模板按钮 jiliBtn（原文字「看广告领复活」）：
///   1. 文案改成「看广告领道具 / 本关已领道具」，已领时按钮置灰；
///   2. 移除模板自带的旧 Button（它绑了持久化 SetActive 到 AdConfirm 弹窗，
///      点完广告也没有任何奖励），换成真正发奖的新 Button；
///   3. 点击 → 弹出 AdConfirm 确认框 → 点「确认」播激励视频 → 看完发放三种道具各 +1（每关限 1 次）。
///
/// 零场景编辑：AfterSceneLoad 自动启动，只对名为 jiliBtn 的物体生效，不碰其他任何代码。
/// 想改文案/奖励数量，可在场景任意常驻物体上手动挂本组件（检测到手动挂的会跳过自动创建）。
/// </summary>
public class GameplayGiftAutoSetup : MonoBehaviour
{
    [Header("要改造的场景物体名（Hierarchy 里 Canvas 下的残留模板按钮）")]
    public string buttonObjectName = "jiliBtn";

    [Header("文案")]
    public string readyText = "看广告领道具";
    public string claimedText = "本关已领道具";

    [Header("奖励数量")]
    public int magicWandAmount = 1;
    public int broomAmount = 1;
    public int magnetAmount = 1;

    private const float POLL_INTERVAL = 0.5f;

    private GameObject target;
    private TextMeshProUGUI label;
    private CanvasGroup group;
    private bool lastCanClaim;
    private bool rewriting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectsByType<GameplayGiftAutoSetup>(FindObjectsInactive.Include).Length > 0)
        {
            return;
        }

        var go = new GameObject("GameplayGiftAutoSetup");
        DontDestroyOnLoad(go);
        go.AddComponent<GameplayGiftAutoSetup>();
    }

    private IEnumerator Start()
    {
        GameplayGiftReward.OnStateChanged += Refresh;

        while (true)
        {
            yield return new WaitForSeconds(POLL_INTERVAL);

            if (target == null)
            {
                if (rewriting)
                {
                    continue;
                }

                GameObject legacy = GameObject.Find(buttonObjectName);
                if (legacy != null)
                {
                    yield return RewriteLegacyButton(legacy);
                }
            }
            else
            {
                // 关卡变化（下一关 / 返回主界面）或广告回调后状态会变，轻量轮询保证文案正确
                bool canClaim = GameplayGiftReward.CanClaimThisLevel;
                if (canClaim != lastCanClaim)
                {
                    Refresh();
                }
            }
        }
    }

    private void OnDestroy()
    {
        GameplayGiftReward.OnStateChanged -= Refresh;
    }

    /// <summary>
    /// 找到残留模板按钮后就地改造。
    /// 注意：同一 GameObject 只能有一个 Selectable（Button），而 Destroy 要到帧末才真正生效，
    /// 所以必须协程等旧 Button 销毁完再 AddComponent，否则新 Button 为 null 会直接空引用。
    /// </summary>
    private IEnumerator RewriteLegacyButton(GameObject go)
    {
        rewriting = true;

        // 1) 停用并销毁旧的模板 Button（它的持久化 SetActive(AdConfirm) 清不掉，直接销毁组件）
        var oldButton = go.GetComponent<Button>();
        if (oldButton != null)
        {
            oldButton.enabled = false;
            oldButton.onClick.RemoveAllListeners();
            Destroy(oldButton);

            // 等旧 Button 真正销毁（Destroy 延迟到帧末），最多等 10 帧兜底
            int guard = 0;
            while (go != null && go.GetComponent<Button>() != null && guard++ < 10)
            {
                yield return null;
            }
        }

        if (go == null)
        {
            rewriting = false;
            yield break;
        }

        // 2) 换成我们自己的 Button
        var newButton = go.AddComponent<Button>();
        if (newButton == null)
        {
            Debug.LogWarning("[局内礼包] 新 Button 挂载失败（旧组件未销毁干净），下一轮重试");
            rewriting = false;
            yield break;
        }

        Image graphic = go.GetComponent<Image>();
        if (graphic == null)
        {
            graphic = go.GetComponentInChildren<Image>(true);
        }
        newButton.targetGraphic = graphic;
        newButton.navigation = new Navigation { mode = Navigation.Mode.None };
        newButton.onClick.AddListener(OnClick);

        // 3) 文案 / 置灰
        label = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            label.text = readyText;
        }

        group = go.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = go.AddComponent<CanvasGroup>();
        }

        target = go;
        rewriting = false;
        Refresh();
        Debug.Log($"[局内礼包] 已将残留模板按钮 {buttonObjectName} 改造为「{readyText}」");
    }

    private void OnClick()
    {
        GameplayGiftReward.Claim(magicWandAmount, broomAmount, magnetAmount);
    }

    private void Refresh()
    {
        if (target == null)
        {
            return;
        }

        bool canClaim = GameplayGiftReward.CanClaimThisLevel;
        lastCanClaim = canClaim;

        if (label != null)
        {
            label.text = canClaim ? readyText : claimedText;
        }

        if (group != null)
        {
            group.alpha = canClaim ? 1f : 0.55f;
        }
    }
}
