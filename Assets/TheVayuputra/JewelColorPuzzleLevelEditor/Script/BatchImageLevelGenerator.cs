using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using JewelPuzzleGame;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace JewelColorPuzzleLevelEditor
{
    public class BatchImageLevelGenerator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager gridManager;

        [Header("Folders")]
        [SerializeField] private string imageFolderPath = "";
        [SerializeField] private string outputFolderPath = "";

        [Header("Level Settings")]
        [SerializeField] private string levelFilePrefix = "Level_";
        [SerializeField] private int startLevelNumber = 1;
        [SerializeField] private int minGridSize = 8;
        [SerializeField] private int maxGridSize = 45;
        [SerializeField] private int minEmptyRows = 1;
        [SerializeField] private int maxEmptyRows = 3;
        [SerializeField] private int maxAttemptsPerImage = 8;
        [SerializeField] private bool skipInvalidLevels = true;

        [Header("Image Sampling")]
        [SerializeField] private float transparentAlphaThreshold = 0.2f;
        [SerializeField] private int colorQuantizeSteps = 10;

        private readonly System.Random random = new System.Random();
        private bool isGenerating;

#if UNITY_EDITOR
        [ContextMenu("Pick Image Folder")]
        private void PickImageFolder()
        {
            string path = EditorUtility.OpenFolderPanel("Select Image Folder", imageFolderPath, "");
            if (!string.IsNullOrEmpty(path))
            {
                imageFolderPath = path;
                EditorUtility.SetDirty(this);
            }
        }

        [ContextMenu("Pick Output Folder")]
        private void PickOutputFolder()
        {
            string path = EditorUtility.OpenFolderPanel("Select Output Folder", outputFolderPath, "");
            if (!string.IsNullOrEmpty(path))
            {
                outputFolderPath = path;
                EditorUtility.SetDirty(this);
            }
        }
#endif

        [ContextMenu("Generate Levels From Folder")]
        public void GenerateLevelsFromFolder()
        {
            if (isGenerating)
            {
                Debug.LogWarning("Batch level generation is already running.");
                return;
            }

            if (gridManager == null)
                gridManager = LevelManager.Instance != null ? LevelManager.Instance.gridManager : null;

            if (gridManager == null)
            {
                Debug.LogError("BatchImageLevelGenerator requires a GridManager reference.");
                return;
            }

            if (!Directory.Exists(imageFolderPath))
            {
                Debug.LogError($"Image folder does not exist: {imageFolderPath}");
                return;
            }

            if (string.IsNullOrEmpty(outputFolderPath))
            {
                Debug.LogError("Output folder path is empty.");
                return;
            }

            Directory.CreateDirectory(outputFolderPath);
            StartCoroutine(GenerateRoutine());
        }

        private IEnumerator GenerateRoutine()
        {
            isGenerating = true;
            // LevelManager.Instance?.SetLoading(true);

            string[] imagePaths = Directory.GetFiles(imageFolderPath)
                .Where(IsSupportedImage)
                .OrderBy(path => path)
                .ToArray();

            int generatedCount = 0;

            for (int i = 0; i < imagePaths.Length; i++)
            {
                string imagePath = imagePaths[i];
                Texture2D texture = LoadTexture(imagePath);

                if (texture == null)
                {
                    Debug.LogWarning($"Skipping unreadable image: {imagePath}");
                    continue;
                }

                bool generated = false;

                for (int attempt = 0; attempt < Mathf.Max(1, maxAttemptsPerImage); attempt++)
                {
                    GenerateGridFromTexture(texture);
                    gridManager.OnClick_GenerateShuffleData();
                    gridManager.CheckLevelValidation();

                    if (!skipInvalidLevels || gridManager.isValidLevel)
                    {
                        int levelNumber = startLevelNumber + generatedCount;
                        string baseName = $"{levelFilePrefix}{levelNumber}";
                        string jsonPath = Path.Combine(outputFolderPath, baseName + ".json");

                        SaveJson(jsonPath);
                        yield return CaptureLevelScreenshots(baseName);

                        generatedCount++;
                        generated = true;
                        Debug.Log($"Generated {baseName} from {Path.GetFileName(imagePath)}");
                        break;
                    }

                    yield return null;
                }

                if (!generated)
                    Debug.LogWarning($"Skipping invalid generated level for image: {imagePath}");

                Destroy(texture);
                yield return null;
            }

            gridManager.OnClick_UpdateLevelView(false);
            //  LevelManager.Instance?.SetLoading(false);
            LevelManager.Instance?.ShowToastMessage($"已生成 {generatedCount} 个幻境", 3f);
            Debug.Log($"Batch level generation complete. Generated {generatedCount}/{imagePaths.Length} levels.");
            isGenerating = false;
        }

        private void GenerateGridFromTexture(Texture2D texture)
        {
            Vector2Int size = GetRandomGridSize(texture);

            gridManager.GenerateGrid(size.x, size.y);
            SetEmptyRows();

            List<ColorData> themeColors = gridManager.themeSetting.colorDataList;

            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    GridCell cell = gridManager.GetCell(x, y);
                    if (cell == null)
                        continue;

                    Color dominantColor = GetDominantColor(texture, x, y, size.x, size.y);
                    if (dominantColor.a < transparentAlphaThreshold)
                    {
                        cell.SetTrueColor(-1);
                        continue;
                    }

                    cell.SetTrueColor(GetClosestThemeColor(dominantColor, themeColors));
                }
            }
        }

        private Vector2Int GetRandomGridSize(Texture2D texture)
        {
            int minSize = Mathf.Clamp(minGridSize, 2, 100);
            int maxSize = Mathf.Max(minSize, maxGridSize);
            int longestSide = random.Next(minSize, maxSize + 1);

            float aspect = (float)texture.width / texture.height;
            int width;
            int height;

            if (aspect >= 1f)
            {
                width = longestSide;
                height = Mathf.RoundToInt(longestSide / aspect);
            }
            else
            {
                height = longestSide;
                width = Mathf.RoundToInt(longestSide * aspect);
            }

            width = Mathf.Clamp(width, minSize, maxSize);
            height = Mathf.Clamp(height, minSize, maxSize);

            return new Vector2Int(width, height);
        }

        private void SetEmptyRows()
        {
            int minRows = Mathf.Max(1, minEmptyRows);
            int maxRows = Mathf.Max(minRows, maxEmptyRows);
            int rowCount = random.Next(minRows, maxRows + 1);
            gridManager.emptySlotRowCount.SetSliderValue(rowCount);
        }

        private void SaveJson(string jsonPath)
        {
            LevelData data = gridManager.GetLevelData();
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(jsonPath, json);
        }

        private IEnumerator CaptureLevelScreenshots(string baseName)
        {
            gridManager.OnClick_UpdateLevelView(false);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(outputFolderPath, baseName + "_complete.jpg"));
            yield return new WaitForEndOfFrame();

            gridManager.OnClick_UpdateLevelView(true);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(outputFolderPath, baseName + "_shuffle.jpg"));
            yield return new WaitForEndOfFrame();

            gridManager.OnClick_UpdateLevelView(false);
        }

        private Color GetDominantColor(Texture2D texture, int gridX, int gridY, int gridWidth, int gridHeight)
        {
            int startX = Mathf.FloorToInt((float)gridX / gridWidth * texture.width);
            int startY = Mathf.FloorToInt((float)gridY / gridHeight * texture.height);
            int endX = Mathf.FloorToInt((float)(gridX + 1) / gridWidth * texture.width);
            int endY = Mathf.FloorToInt((float)(gridY + 1) / gridHeight * texture.height);

            endX = Mathf.Clamp(endX, startX + 1, texture.width);
            endY = Mathf.Clamp(endY, startY + 1, texture.height);

            Dictionary<Color32, int> colorCounts = new Dictionary<Color32, int>();

            for (int y = startY; y < endY; y++)
            {
                for (int x = startX; x < endX; x++)
                {
                    Color color = texture.GetPixel(x, y);
                    if (color.a < transparentAlphaThreshold)
                        continue;

                    Color32 quantized = QuantizeColor(color);
                    if (!colorCounts.ContainsKey(quantized))
                        colorCounts[quantized] = 0;

                    colorCounts[quantized]++;
                }
            }

            if (colorCounts.Count == 0)
                return new Color(0f, 0f, 0f, 0f);

            Color32 dominant = colorCounts.OrderByDescending(pair => pair.Value).First().Key;
            return dominant;
        }

        private Color32 QuantizeColor(Color color)
        {
            int steps = Mathf.Max(1, colorQuantizeSteps);
            byte r = (byte)Mathf.RoundToInt(Mathf.Round(color.r * steps) / steps * 255f);
            byte g = (byte)Mathf.RoundToInt(Mathf.Round(color.g * steps) / steps * 255f);
            byte b = (byte)Mathf.RoundToInt(Mathf.Round(color.b * steps) / steps * 255f);
            byte a = (byte)Mathf.RoundToInt(color.a * 255f);
            return new Color32(r, g, b, a);
        }

        private int GetClosestThemeColor(Color target, List<ColorData> colorList)
        {
            float minDistance = float.MaxValue;
            int closestId = -1;

            for (int i = 0; i < colorList.Count; i++)
            {
                if (colorList[i] == null)
                    continue;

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

        private Texture2D LoadTexture(string path)
        {
            byte[] fileData = File.ReadAllBytes(path);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            return texture.LoadImage(fileData) ? texture : null;
        }

        private bool IsSupportedImage(string path)
        {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            return extension == ".png" || extension == ".jpg" || extension == ".jpeg";
        }
    }
}
