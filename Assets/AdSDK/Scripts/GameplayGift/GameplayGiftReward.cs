using System;
using JewelPuzzleGame;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 局内道具礼包（原残留模板按钮 jiliBtn 的领取逻辑）：
/// 完整流程：点击 jiliBtn → 弹出 AdConfirm 确认框 → 点击「确认」→ 播放激励视频
///           → 完整观看成功后才发放三种道具各 +1（每关限领 1 次）。
/// 点「返回」关闭弹窗：不播广告、不发奖励，下次仍可正常点击。
///
/// 复用现有 AdConfirm.Show(Action)（内部确认后调 AdManager.ShowRewardedVideoAd），
/// 不修改 AdConfirm.cs / GameplayGiftAutoSetup 以外的任何现有代码。
/// </summary>
public static class GameplayGiftReward
{
    // 上次领取局内礼包的关卡号（GameData.CurrentLevel）
    private const string LAST_CLAIM_LEVEL_KEY = "JewelPuzzleGame_GameplayGiftLastClaimLevel";

    /// <summary>确认弹窗中「添加金币」说明文字的替换内容</summary>
    private const string CONFIRM_REWARD_DESC = "三种道具各 +1";

    /// <summary>领取状态变化时通知 UI 刷新</summary>
    public static event Action OnStateChanged;

    /// <summary>本关是否还能领取局内道具礼包</summary>
    public static bool CanClaimThisLevel
    {
        get
        {
            return PlayerPrefs.GetInt(LAST_CLAIM_LEVEL_KEY, -1) != GameData.CurrentLevel;
        }
    }

    /// <summary>
    /// 弹出 AdConfirm 激励广告确认框；用户点击「确认」并完整看完激励视频后才发奖。
    /// </summary>
    public static void Claim(int magicWandAmount = 1, int broomAmount = 1, int magnetAmount = 1)
    {
        if (!CanClaimThisLevel)
        {
            UiManager.Instance?.ShowToast("本关道具礼包已领取，下一关再来！");
            return;
        }

        // 记下点击时的关卡号，避免广告播放期间刚好过关导致记错关卡
        int levelAtClick = GameData.CurrentLevel;
        Debug.Log("[局内礼包] 弹出激励广告确认框（AdConfirm）");

        // AdConfirm.Show：显示确认框并记录回调；其内部「确认」按钮负责播放激励视频，
        // 播放完成回调（非编辑器下为 OnAdWatched）触发后才会执行我们传入的奖励回调。
        AdConfirm.Show(() => GrantReward(levelAtClick, magicWandAmount, broomAmount, magnetAmount));

        // 原确认框里写死的是金币模板文案「添加金币」，就地改成真实道具说明（只改运行时的文本显示）
        RefreshConfirmPopupText();
    }

    /// <summary>激励视频观看完成后的实际发奖（由 AdConfirm 回调触发）</summary>
    private static void GrantReward(int levelAtClick, int magicWandAmount, int broomAmount, int magnetAmount)
    {
        // 二次校验：防止同一关重复发奖
        if (PlayerPrefs.GetInt(LAST_CLAIM_LEVEL_KEY, -1) == levelAtClick)
        {
            UiManager.Instance?.ShowToast("本关道具礼包已领取");
            return;
        }

        PlayerPrefs.SetInt(LAST_CLAIM_LEVEL_KEY, levelAtClick);
        PlayerPrefs.Save();

        if (magicWandAmount > 0) GameData.MagicWandCount.Value += magicWandAmount;
        if (broomAmount > 0) GameData.BroomCount.Value += broomAmount;
        if (magnetAmount > 0) GameData.MagnetCount.Value += magnetAmount;

        Debug.Log($"[局内礼包] 广告观看完成，发放奖励（第 {levelAtClick} 关）：魔法棒 x{magicWandAmount}、扫把 x{broomAmount}、磁铁 x{magnetAmount}");
        UiManager.Instance?.ShowToast($"道具礼包领取成功！魔法棒 x{magicWandAmount}、扫把 x{broomAmount}、磁铁 x{magnetAmount}");

        OnStateChanged?.Invoke();
    }

    /// <summary>把确认框里遗留的「添加金币」等金币文案改成当前道具礼包说明</summary>
    private static void RefreshConfirmPopupText()
    {
        AdConfirm[] instances = UnityEngine.Object.FindObjectsByType<AdConfirm>(FindObjectsInactive.Exclude);
        foreach (AdConfirm inst in instances)
        {
            if (inst == null || !inst.gameObject.activeInHierarchy)
            {
                continue;
            }

            Text[] labels = inst.GetComponentsInChildren<Text>(true);
            foreach (Text label in labels)
            {
                if (label == null || string.IsNullOrEmpty(label.text))
                {
                    continue;
                }

                if (label.text.Contains("金币"))
                {
                    label.text = CONFIRM_REWARD_DESC;
                }
            }
        }
    }
}
