using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 一键中文化工具：
/// 1. 将所有场景 / Prefab 中的英文 UI 文本按翻译表替换为中文；
/// 2. 将所有 TextMeshPro 文本的字体统一设置为 DroidSansFallback SDF（支持中文渲染）；
/// 3. 将所有旧版 UGUI Text 的字体统一设置为 DroidSansFallback.ttf。
///
/// 使用方式：Unity 菜单栏 → 工具 → 一键中文化（替换英文文本并统一字体）
/// </summary>
public static class LocalizationTool
{
    private const string SdfFontPath = "Assets/AdSDK/Font/DroidSansFallback SDF.asset";
    private const string TtfFontPath = "Assets/AdSDK/Font/DroidSansFallback.ttf";

    // 英文 → 中文 翻译表（精确匹配整段文本）
    private static readonly Dictionary<string, string> Map = new Dictionary<string, string>
    {
        { "Loading...", "加载中..." },
        { "Level 2", "第 2 关" },
        { "Level 4", "第 4 关" },
        { "Unlock", "解锁" },
        { "Pulling gems toward their correct colors", "把宝石拉向相同颜色的宝石" },
        { "Pulling gems toward their \ncorrect colors", "把宝石拉向\n相同颜色的宝石" },
        { "Drag to select the area!", "拖动以框选区域！" },
        { "Victory", "胜利" },
        { "Vibrate", "震动" },
        { "Version 1.0.1", "版本 1.0.1" },
        { "Valid Level", "关卡有效" },
        { "Update", "更新" },
        { "This Is toast Message", "这是一条提示消息" },
        { "this is toast messege", "这是一条提示消息" },
        { "Tap to recenter", "点击重新居中" },
        { "Sweeping slot items into matching cells", "把槽内物品扫入相同颜色的格子" },
        { "Sweeping slot items into \nmatching cells", "把槽内物品扫入\n相同颜色的格子" },
        { "Sounds", "音效" },
        { "Shuffle Level", "打乱关卡" },
        { "Shuffle", "打乱" },
        { "Settings", "设置" },
        { "Save Level", "保存关卡" },
        { "Row", "行" },
        { "Reset Data", "重置数据" },
        { "Privacy Policy", "隐私政策" },
        { "Previous Level", "上一关" },
        { "Play", "开始游戏" },
        { "Pen Tool", "画笔工具" },
        { "Open Level", "打开关卡" },
        { "Next Level", "下一关" },
        { "Next", "下一关" },
        { "New Level", "新建关卡" },
        { "Music", "音乐" },
        { "Maximum Grid Size", "最大网格尺寸" },
        { "Max Size", "最大尺寸" },
        { "Level Name", "关卡名称" },
        { "Jewel Sorting", "乐捏攻克难关" },
        { "Image To Level Generator", "图片转关卡生成器" },
        { "Home", "主菜单" },
        { "Grid Size", "网格尺寸" },
        { "Generate Level", "生成关卡" },
        { "Generate From Image", "从图片生成" },
        { "FillTool", "填充工具" },
        { "Earaser Tool", "橡皮擦工具" },
        { "Dev", "开发" },
        { "Current Showing Level", "当前显示关卡" },
        { "Completed", "已完成" },
        { "Complete Level", "完成关卡" },
        { "Close", "关闭" },
        { "Change Theme", "更换主题" },
        { "Bottom Empty Slot Raw", "底部空槽行" },
        { "Add Wand Booster", "添加魔杖道具" },
        { "Add Magnet Booster", "添加磁铁道具" },
        { "Add Broom Booster", "添加扫帚道具" },
    };

    [MenuItem("工具/一键中文化（替换英文文本并统一字体）")]
    public static void Run()
    {
        var sdfFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(SdfFontPath);
        if (sdfFont == null)
        {
            Debug.LogError("[中文化] 找不到字体资产：" + SdfFontPath);
            return;
        }

        var ttfFont = AssetDatabase.LoadAssetAtPath<Font>(TtfFontPath);

        // 当前有未保存的场景时先询问保存
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.LogWarning("[中文化] 已取消（场景未保存）");
            return;
        }

        var activeScenePath = EditorSceneManager.GetActiveScene().path;
        int totalTranslated = 0;
        int totalFontApplied = 0;

        // 1) 处理所有 Prefab
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path) || path.StartsWith("Packages/")) continue;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int t, f;
                Process(root, sdfFont, ttfFont, out t, out f);
                if (t > 0 || f > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    totalTranslated += t;
                    totalFontApplied += f;
                    Debug.Log($"[中文化] Prefab {path}：翻译 {t} 条，设置字体 {f} 个");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // 2) 处理所有场景
        foreach (var guid in AssetDatabase.FindAssets("t:Scene"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path) || path.StartsWith("Packages/")) continue;

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int t = 0, f = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                int t1, f1;
                Process(root, sdfFont, ttfFont, out t1, out f1);
                t += t1;
                f += f1;
            }

            if (t > 0 || f > 0)
            {
                EditorSceneManager.SaveScene(scene);
                totalTranslated += t;
                totalFontApplied += f;
                Debug.Log($"[中文化] 场景 {path}：翻译 {t} 条，设置字体 {f} 个");
            }
        }

        // 3) 恢复原本打开的场景
        if (!string.IsNullOrEmpty(activeScenePath))
        {
            EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
        }

        EditorUtility.DisplayDialog("一键中文化",
            $"完成！\n翻译文本：{totalTranslated} 条\n设置字体：{totalFontApplied} 个", "好的");
        Debug.Log($"[中文化] 全部完成：翻译 {totalTranslated} 条文本，{totalFontApplied} 个文本组件已使用 DroidSansFallback 字体");
    }

    private static void Process(GameObject root, TMPro.TMP_FontAsset sdfFont, Font ttfFont, out int translated, out int fontApplied)
    {
        translated = 0;
        fontApplied = 0;

        // TextMeshPro 文本
        var tmpTexts = root.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
        foreach (var tmp in tmpTexts)
        {
            if (tmp == null) continue;

            string before = tmp.text;
            if (!string.IsNullOrEmpty(before) && Map.TryGetValue(before, out var after) && before != after)
            {
                tmp.text = after;
                translated++;
            }

            if (tmp.font != sdfFont)
            {
                tmp.font = sdfFont;
                EditorUtility.SetDirty(tmp);
            }

            fontApplied++;
        }

        // 旧版 UGUI Text
        var legacyTexts = root.GetComponentsInChildren<Text>(true);
        foreach (var text in legacyTexts)
        {
            if (text == null) continue;

            string before = text.text;
            if (!string.IsNullOrEmpty(before) && Map.TryGetValue(before, out var after) && before != after)
            {
                text.text = after;
                translated++;
            }

            if (ttfFont != null && text.font != ttfFont)
            {
                text.font = ttfFont;
                EditorUtility.SetDirty(text);
            }

            fontApplied++;
        }
    }
}
