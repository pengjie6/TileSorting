using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using JewelPuzzleGame;


#if UNITY_EDITOR
using UnityEditor;
#endif
namespace JewelColorPuzzleLevelEditor
{
        
    public class ImageLevelGenerator : MonoBehaviour
    {
        [Header("UI")]
        public RawImage loadedImage;
        public SliderUI maxGridSize;
        public GameObject popup;

        private Texture2D sourceTexture;

        private void Start()
        {
            ClosePopup();
            maxGridSize.Initialize(0, "Max", 20, 10, 40);
        }

        #region Popup
        public void OpenPopup()
        {
            LevelManager.Instance.gridManager.OnClick_UpdateLevelView(false);
            popup.SetActive(true);
        }

        public void ClosePopup()
        {
            popup.SetActive(false);
        }
        #endregion

        #region Load Image
        public void OnClick_LoadImage()
        {
    #if UNITY_EDITOR
            string path = EditorUtility.OpenFilePanel("Select Image", "", "png,jpg,jpeg");

            if (string.IsNullOrEmpty(path))
                return;

            byte[] fileData = System.IO.File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2);

            if (tex.LoadImage(fileData))
            {
                if (tex.width > 2048 || tex.height > 2048)
                {
                    LevelManager.Instance.ShowToastMessage("图片尺寸必须小于等于 2048x2048");
                    return;
                }

                sourceTexture = tex;
                loadedImage.texture = tex;
            }
    #endif
        }
        #endregion

        #region Generate Level
        public void OnClick_GenerateLevel()
        {
            if (sourceTexture == null)
            {
                LevelManager.Instance.ShowToastMessage("请先加载图片");
                return;
            }

            StartCoroutine(GenerateLevelRoutine());
        }

        private IEnumerator GenerateLevelRoutine()
        {
            LevelManager.Instance.SetLoading(true);

            yield return null;

            int maxSize = maxGridSize.sliderValue;

            int gridWidth;
            int gridHeight;

            // Maintain aspect ratio
            float aspect = (float)sourceTexture.width / sourceTexture.height;

            if (aspect >= 1)
            {
                gridWidth = maxSize;
                gridHeight = Mathf.RoundToInt(maxSize / aspect);
            }
            else
            {
                gridHeight = maxSize;
                gridWidth = Mathf.RoundToInt(maxSize * aspect);
            }

            gridWidth = Mathf.Max(1, gridWidth);
            gridHeight = Mathf.Max(1, gridHeight);

            // Generate grid
            LevelManager.Instance.gridManager.GenerateGrid(gridWidth, gridHeight);

            yield return null;

            // Get theme colors
            List<ColorData> themeColors = LevelManager.Instance.gridManager.themeSetting.colorDataList;

            // Fill grid
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    // Sample pixel
                    float u = (float)x / gridWidth;
                    float v = (float)y / gridHeight;

                    int px = Mathf.FloorToInt(u * sourceTexture.width);
                    int py = Mathf.FloorToInt(v * sourceTexture.height);

                    Color pixelColor = GetDominantColor(px, py, gridWidth, gridHeight);

                    GridCell cell = LevelManager.Instance.gridManager.GetCell(x, y);

                    if (cell == null) continue;

                    // ✅ FIX: Handle transparent pixels
                    if (pixelColor.a < 0.2f)
                    {
                        cell.SetTrueColor(-1); // empty cell
                    }
                    else
                    {
                        int closestColorId = GetClosestThemeColor(pixelColor, themeColors);
                        cell.SetTrueColor(closestColorId);
                    }
                }

                // Yield per row (important for performance)
                yield return null;
            }
            LevelManager.Instance.gridManager.CheckLevelValidation();
            LevelManager.Instance.SetLoading(false);
        }
        private Color GetDominantColor(int px, int py, int gridWidth, int gridHeight)
        {
            int blockWidth = Mathf.Max(1, sourceTexture.width / gridWidth);
            int blockHeight = Mathf.Max(1, sourceTexture.height / gridHeight);

            int startX = px;
            int startY = py;

            int endX = Mathf.Min(px + blockWidth, sourceTexture.width);
            int endY = Mathf.Min(py + blockHeight, sourceTexture.height);

            Dictionary<Color, int> colorCount = new Dictionary<Color, int>();

            for (int y = startY; y < endY; y++)
            {
                for (int x = startX; x < endX; x++)
                {
                    Color c = sourceTexture.GetPixel(x, y);

                    // Skip transparent
                    if (c.a < 0.2f) continue;

                    // Reduce precision (IMPORTANT for grouping similar colors)
                    Color quantized = new Color(
                        Mathf.Round(c.r * 10f) / 10f,
                        Mathf.Round(c.g * 10f) / 10f,
                        Mathf.Round(c.b * 10f) / 10f
                    );

                    if (!colorCount.ContainsKey(quantized))
                        colorCount[quantized] = 0;

                    colorCount[quantized]++;
                }
            }

            // If all transparent
            if (colorCount.Count == 0)
                return new Color(0, 0, 0, 0);

            // Find most frequent color
            int maxCount = 0;
            Color dominant = Color.clear;

            foreach (var kvp in colorCount)
            {
                if (kvp.Value > maxCount)
                {
                    maxCount = kvp.Value;
                    dominant = kvp.Key;
                }
            }

            return dominant;
        }
        #endregion

        #region Color Matching
        private int GetClosestThemeColor(Color target, List<ColorData> colorList)
        {
            float minDistance = float.MaxValue;
            int closestId = -1;

            for (int i = 0; i < colorList.Count; i++)
            {
                Color themeColor = colorList[i].baseColor;

                float distance = ColorDistance(target, themeColor);

                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestId = i;
                }
            }

            return closestId;
        }

        private float ColorDistance(Color a, Color b)
        {
            float r = a.r - b.r;
            float g = a.g - b.g;
            float bl = a.b - b.b;

            return r * r + g * g + bl * bl;
        }
        #endregion
    }
}