using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 移除设置面板里的版本号显示（场景物体 AppVersion，内容由 SettingScreen 运行时写入「版本 x.x.x」）。
/// 纯新增脚本：不改任何现有代码或场景，启动后自动生效。
/// 想连编辑器 Hierarchy 里的物体一起删掉，可手动删除 SettingPanel 下的 AppVersion；
/// 本脚本会兜底防止版本号再次出现（含 SettingScreen 重新赋值的情况）。
/// </summary>
public class AppVersionHider : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectsByType<AppVersionHider>(FindObjectsInactive.Include).Length > 0)
        {
            return;
        }

        var go = new GameObject("AppVersionHider");
        DontDestroyOnLoad(go);
        go.AddComponent<AppVersionHider>();
    }

    private IEnumerator Start()
    {
        // 前 15 秒定时检查，覆盖场景加载与弹窗延迟实例化的情况
        float endTime = Time.unscaledTime + 15f;
        while (Time.unscaledTime < endTime)
        {
            RemoveVersionLabels();
            yield return new WaitForSecondsRealtime(0.5f);
        }

        RemoveVersionLabels();
    }

    private void RemoveVersionLabels()
    {
        // 1) 场景里的固定物体名 AppVersion
        GameObject named = GameObject.Find("AppVersion");
        if (named != null)
        {
            Debug.Log("[版本号] 已移除 AppVersion");
            Destroy(named);
        }

        // 2) 兜底：任何以「版本」开头的 UI 文本
        var tmps = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        foreach (var t in tmps)
        {
            if (t != null && t.text != null && t.text.TrimStart().StartsWith("版本"))
            {
                Debug.Log($"[版本号] 已移除文本：{t.text}");
                Destroy(t.gameObject);
            }
        }

        var texts = FindObjectsByType<Text>(FindObjectsInactive.Include);
        foreach (var t in texts)
        {
            if (t != null && t.text != null && t.text.TrimStart().StartsWith("版本"))
            {
                Debug.Log($"[版本号] 已移除文本：{t.text}");
                Destroy(t.gameObject);
            }
        }
    }
}
