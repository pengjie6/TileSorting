using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace JewelPuzzleGame
{
    [CreateAssetMenu(fileName = "ColorData", menuName = "Jewel Puzzle/Theme Setting")]
    public class ThemeSetting : ScriptableObject
    {
        public GridCell gridCellPrefab;
        public GridItem gridItemPrefab;
        public List<ColorData> colorDataList;
        public ColorData GetColorData(int colorId)
        {
            if (colorId < 0) return null;
            return colorDataList[colorId % colorDataList.Count];
        }
#if UNITY_EDITOR
        [ContextMenu("Rename Color Data List")]
        public void RenameColorDataList()
        {
            for (int i = 0; i < colorDataList.Count; i++)
            {
                if (colorDataList[i] == null) continue;

                string newName = $"ColorData_{i}";

                string path = AssetDatabase.GetAssetPath(colorDataList[i]);

                AssetDatabase.RenameAsset(path, newName);

                colorDataList[i].name = newName;

                EditorUtility.SetDirty(colorDataList[i]);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("✅ ColorData assets renamed properly!");
        }

        [ContextMenu("Fix Sprite Naming By Index")]
        public void FixSpriteNamingByIndex()
        {

            for (int i = 0; i < colorDataList.Count; i++)
            {
                var colorData = colorDataList[i];
                if (colorData == null) continue;

                RenameSprite(colorData.cellSprite, $"{i}_cell");
                RenameSprite(colorData.itemSpriteCompleted, $"{i}_completed");
                RenameSprite(colorData.itemSpritePicked, $"{i}_picked");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("✅ Sprite names updated based on index!");
        }
        private void RenameSprite(Sprite sprite, string newName)
        {
            if (sprite == null) return;

            string path = AssetDatabase.GetAssetPath(sprite);
            string currentName = System.IO.Path.GetFileNameWithoutExtension(path);

            if (currentName == newName) return;
            Debug.Log(newName);
            AssetDatabase.RenameAsset(path, newName);
        }

        [ContextMenu("Print Color List")]
        public void PrintColorList()
        {

            string color = "";
            for (int i = 0; i < colorDataList.Count; i++)
            {
                color += colorDataList[i].baseColor.ToString() + "\n";
            }


            Debug.Log(color);
        }


        [ContextMenu("Auto Assign Sprites From Items Folder")]
        public void AutoAssignSprites()
        {
            string folderPath = "Assets/TheVayuputra/JewelColorPuzzle/Theme/Cloth_button/Items"; // 🔴 change if needed

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });

            Dictionary<string, Sprite> spriteMap = new Dictionary<string, Sprite>();

            // Load all sprites into dictionary
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

                if (sprite != null)
                {
                    spriteMap[sprite.name] = sprite;
                }
            }

            // Assign based on index
            for (int i = 0; i < colorDataList.Count; i++)
            {
                var data = colorDataList[i];
                if (data == null) continue;

                string cellName = $"{i}_cell";
                string completedName = $"{i}_completed";
                string pickedName = $"{i}_picked";

                if (spriteMap.TryGetValue(cellName, out var cell))
                    data.cellSprite = cell;

                if (spriteMap.TryGetValue(completedName, out var completed))
                    data.itemSpriteCompleted = completed;

                if (spriteMap.TryGetValue(pickedName, out var picked))
                    data.itemSpritePicked = picked;

                EditorUtility.SetDirty(data);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("✅ All sprites assigned automatically!");
        }
#endif
    }
}

