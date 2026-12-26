using System;
using JewelPuzzleGame;
using UnityEngine;

/// <summary>
/// 每日礼包奖励发放：观看一段激励视频后，给三种道具各发放一份。
/// 奖励设计：排序玩法中每个道具都是一次「救急」机会，礼包价值直观；
/// 每天限领 1 次，不破坏现有道具经济（道具为 0 时看广告补 1 个的节奏不受影响）。
/// </summary>
public static class DailyGiftReward
{
    // 防连点：一次领取流程（含广告播放）进行中时不重复触发
    private static bool claiming;

    /// <summary>
    /// 领取每日礼包：先播放激励视频，成功后发放道具。
    /// </summary>
    /// <param name="magicWandAmount">魔法棒数量</param>
    /// <param name="broomAmount">扫把数量</param>
    /// <param name="magnetAmount">磁铁数量</param>
    public static void Claim(int magicWandAmount = 1, int broomAmount = 1, int magnetAmount = 1)
    {
        if (claiming)
        {
            return;
        }

        if (!DailyGiftData.CanClaimToday)
        {
            UiManager.Instance?.ShowToast($"今日礼包已领取，{DailyGiftData.GetNextClaimHint()}再来！");
            return;
        }

        if (AdManager.Instance == null)
        {
            Debug.LogWarning("[每日礼包] AdManager 不存在，无法播放激励视频");
            UiManager.Instance?.ShowToast("广告暂不可用");
            return;
        }

        claiming = true;

        AdManager.Instance.ShowRewardedVideoAd(() =>
        {
            claiming = false;
            DailyGiftData.MarkClaimed();
            GrantBoosters(magicWandAmount, broomAmount, magnetAmount);
            UiManager.Instance?.ShowToast(BuildRewardToast(magicWandAmount, broomAmount, magnetAmount));
        }, (failReason) =>
        {
            claiming = false;
            UiManager.Instance?.ShowToast("广告暂时无法播放，请稍后再试");
            Debug.LogWarning($"[每日礼包] 激励视频播放失败：{failReason}");
        });
    }

    private static void GrantBoosters(int wand, int broom, int magnet)
    {
        if (wand > 0) GameData.MagicWandCount.Value += wand;
        if (broom > 0) GameData.BroomCount.Value += broom;
        if (magnet > 0) GameData.MagnetCount.Value += magnet;
        Debug.Log($"[每日礼包] 发放完成：魔法棒 x{wand}、扫把 x{broom}、磁铁 x{magnet}");
    }

    private static string BuildRewardToast(int wand, int broom, int magnet)
    {
        return $"礼包领取成功！魔法棒 x{wand}、扫把 x{broom}、磁铁 x{magnet}";
    }
}
