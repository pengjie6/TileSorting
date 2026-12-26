using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 在中文菜单栏「工具」下拉中添加「删除游戏存档」（原 EditBarTool 的同名功能挂在英文 Tools 菜单下）。
/// 只新增本独立编辑器文件，不修改任何现有脚本。
/// </summary>
public static class ChineseToolsSaveCleaner
{
    [MenuItem("工具/删除游戏存档", false, 10)]
    private static void DeleteSaveData()
    {
        bool isPlaying = EditorApplication.isPlayingOrWillChangePlaymode;

        string message = "确定要清空本机游戏存档吗？\n\n" +
                         "将清除内容（PlayerPrefs）：\n" +
                         "• 当前关卡 / 已通关关卡进度\n" +
                         "• 魔法棒、扫把、磁铁道具数量\n" +
                         "• 音乐 / 音效 / 震动开关设置\n" +
                         "• 新手引导记录、每日礼包与局内礼包领取记录\n\n" +
                         "此操作不可恢复！";

        int choice;
        if (isPlaying)
        {
            message += "\n\n检测到当前正在运行游戏（内存中的静态缓存不会立即刷新）。";
            choice = EditorUtility.DisplayDialogComplex("删除游戏存档", message,
                "删除并停止运行（推荐）", "取消", "仅删除，继续运行");
        }
        else
        {
            bool ok = EditorUtility.DisplayDialog("删除游戏存档", message, "确认删除", "取消");
            choice = ok ? 0 : 1;
        }

        if (choice == 1 || choice == 2)
        {
            Debug.Log("[存档清理] 已取消删除存档");
            return;
        }

        // 1) 清空 PlayerPrefs（涵盖 GameData、引导、每日/局内礼包、设置等全部本地键值）
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // 2) 清理持久化目录下的缓存文件（如下载缓存 ImageCache 等），只删文件内容，保留根目录本身
        string path = Application.persistentDataPath;
        int deletedItems = 0;
        if (Directory.Exists(path))
        {
            try
            {
                foreach (string dir in Directory.GetDirectories(path))
                {
                    Directory.Delete(dir, true);
                    deletedItems++;
                }
                foreach (string file in Directory.GetFiles(path))
                {
                    File.Delete(file);
                    deletedItems++;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[存档清理] 部分持久化缓存文件删除失败（可能被占用）：" + e.Message);
            }
        }

        Debug.Log($"[存档清理] 游戏存档已清空！PlayerPrefs 已重置，清理持久化目录项 {deletedItems} 个（{path}）。下次进入游戏将从第 1 关、默认道具数量重新开始。");

        if (choice == 0 && isPlaying)
        {
            EditorApplication.isPlaying = false;
        }
    }
}
