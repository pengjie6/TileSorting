using System.Collections;
using System.Collections.Generic;
using JewelPuzzleGame;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 额外插屏触发点（纯新增脚本，不修改任何现有代码/场景）：
///   1. 游戏通关（LevelManager.OnLevelCompleted 事件）时播放插屏广告；
///   2. 点击「设置」按钮（场景内所有名为 btnSetting 的 Button）时播放插屏广告。
///
/// 说明：
/// - 插屏展示统一走 AdManager.ShowInterstitialAd()，抖音侧 TikTokPlatform 自带保护：
///   模块启动 15 秒内不展示、两次插屏间隔 <30 秒自动跳过、未加载完成先预加载本次跳过。
/// - 本脚本额外提供 customCooldownSeconds（默认 30 秒）节流，防止连点设置或连续过关重复触发。
/// - 原 UiManager 的通关插屏（第 10 关后每 2 关一次）不受影响，重复触发会被底层 30 秒间隔自然挡掉。
/// </summary>
public class ExtraInterstitialAds : MonoBehaviour
{
    [Header("触发开关")]
    public bool onLevelComplete = true;
    public bool onSettingClick = true;

    [Header("设置按钮物体名")]
    public string settingButtonName = "btnSetting";

    [Header("频次控制")]
    [Tooltip("第几关开始通关时播插屏（默认第 1 关起就播）")]
    public int minCompletedLevel = 1;
    [Tooltip("本脚本两次触发插屏之间的最小间隔（秒），防连点")]
    public float customCooldownSeconds = 30f;

    private LevelManager subscribedLevelManager;
    private readonly HashSet<Button> hookedButtons = new HashSet<Button>();
    private float lastTriggerRealTime = -999f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectsByType<ExtraInterstitialAds>(FindObjectsInactive.Include).Length > 0)
        {
            return;
        }

        var go = new GameObject("ExtraInterstitialAds");
        DontDestroyOnLoad(go);
        go.AddComponent<ExtraInterstitialAds>();
    }

    private IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);

            if (onLevelComplete)
            {
                SubscribeLevelEvents();
            }
            else if (subscribedLevelManager != null)
            {
                UnsubscribeLevelEvents();
            }

            if (onSettingClick)
            {
                HookSettingButtons();
            }
        }
    }

    private void OnDestroy()
    {
        UnsubscribeLevelEvents();

        foreach (var btn in hookedButtons)
        {
            if (btn != null)
            {
                btn.onClick.RemoveListener(OnSettingButtonClicked);
            }
        }
        hookedButtons.Clear();
    }

    /// <summary>订阅 LevelManager 通关事件；对象变化（切场景）时自动重新订阅</summary>
    private void SubscribeLevelEvents()
    {
        LevelManager lm = LevelManager.Instance;
        if (lm == null || lm == subscribedLevelManager)
        {
            return;
        }

        UnsubscribeLevelEvents();
        lm.OnLevelCompleted += OnLevelCompletedHandler;
        subscribedLevelManager = lm;
        Debug.Log("[插屏] 已订阅通关事件 OnLevelCompleted");
    }

    private void UnsubscribeLevelEvents()
    {
        if (subscribedLevelManager != null)
        {
            subscribedLevelManager.OnLevelCompleted -= OnLevelCompletedHandler;
            subscribedLevelManager = null;
        }
    }

    private void HookSettingButtons()
    {
        var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
        foreach (var btn in buttons)
        {
            if (btn == null || hookedButtons.Contains(btn))
            {
                continue;
            }
            if (btn.gameObject.name != settingButtonName)
            {
                continue;
            }

            // 只追加监听：原有的 OpenPopup 照常执行，弹窗打开后再播插屏
            btn.onClick.AddListener(OnSettingButtonClicked);
            hookedButtons.Add(btn);
            Debug.Log($"[插屏] 已挂钩设置按钮：{btn.gameObject.name} (path={GetPath(btn.transform)})");
        }
    }

    private void OnLevelCompletedHandler()
    {
        int completedLevel = GameData.CurrentLevel;
        if (completedLevel < minCompletedLevel)
        {
            Debug.Log($"[插屏] 通关插屏跳过：第 {completedLevel} 关小于 minCompletedLevel={minCompletedLevel}");
            return;
        }
        TryShowInterstitial("通关");
    }

    private void OnSettingButtonClicked()
    {
        TryShowInterstitial("点击设置");
    }

    private void TryShowInterstitial(string reason)
    {
        if (AdManager.Instance == null)
        {
            Debug.LogWarning($"[插屏] {reason}：AdManager.Instance 为空，跳过插屏");
            return;
        }

        float now = Time.realtimeSinceStartup;
        float remain = customCooldownSeconds - (now - lastTriggerRealTime);
        if (remain > 0f)
        {
            Debug.Log($"[插屏] {reason}：冷却中，剩余 {remain:F1} 秒，本次跳过");
            return;
        }

        lastTriggerRealTime = now;
        Debug.Log($"[插屏] 触发插屏：{reason}");
        AdManager.Instance.ShowInterstitialAd();
    }

    private static string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}
