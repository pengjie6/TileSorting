using System;
using UnityEngine;

/// <summary>
/// 每日礼包的存档数据：按「自然日」记录领取状态，PlayerPrefs 持久化。
/// 独立文件方案：不修改 GameData.cs，键名沿用 JewelPuzzleGame_ 前缀保持存档风格统一。
/// </summary>
public static class DailyGiftData
{
    // 上次领取日期，格式 yyyyMMdd（如 20261219）
    private const string LAST_CLAIM_DATE_KEY = "JewelPuzzleGame_DailyGiftLastClaimDate";

    /// <summary>今天是否还能领取每日礼包</summary>
    public static bool CanClaimToday
    {
        get
        {
            string today = DateTime.Now.ToString("yyyyMMdd");
            return PlayerPrefs.GetString(LAST_CLAIM_DATE_KEY, "") != today;
        }
    }

    /// <summary>标记今天已领取</summary>
    public static void MarkClaimed()
    {
        PlayerPrefs.SetString(LAST_CLAIM_DATE_KEY, DateTime.Now.ToString("yyyyMMdd"));
        PlayerPrefs.Save();
    }

    /// <summary>下一次可领时间（明天）的提示文案，如「12月20日」</summary>
    public static string GetNextClaimHint()
    {
        DateTime next = DateTime.Today.AddDays(1);
        return next.ToString("M月d日");
    }
}
