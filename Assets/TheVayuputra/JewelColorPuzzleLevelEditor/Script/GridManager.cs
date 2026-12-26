using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.Pool;
using JewelPuzzleGame;
using System.Collections;
using TMPro;
using System.Linq;

namespace JewelColorPuzzleLevelEditor
{
    public class GridManager : MonoBehaviour
    {
        public ThemeSetting themeSetting;

        [Header("Grid")]
        public GridLayoutGroup gridLayout;
        public GridCell cellPrefab;

        private ObjectPool<GridCell> cellPool;
        private List<GridCell> activeCells = new List<GridCell>();

        private int width;
        private int height;

        public EditorToolType currentTool;
        public int selectedColorId;

        private RectTransform gridRect;
        public static bool showShuffled = false;

        [Header("Grid Size UI")]
        public SliderUI gridSizeXSlider;
        public SliderUI gridSizeYSlider;
        public SliderUI emptySlotRowCount;
        [Header("Tool UI")]
        public ToggleGroupController toolGroupController;
        public List<Toggle> toolToggles;
        [Header("Color Tool UI")]
        public ToggleGroupController colorGroupController;
        public Toggle colorTogglePrefab;
        [SerializeField] private List<GameObject> shuffleLevelObjects;
        [SerializeField] private List<GameObject> completeLevelObjects;

        [SerializeField] private TextMeshProUGUI validationText;
        public bool isValidLevel { get; private set; }

        private void Awake()
        {
            gridRect = gridLayout.GetComponent<RectTransform>();

            cellPool = new ObjectPool<GridCell>(
                CreateCell,
                OnTakeCell,
                OnReleaseCell,
                OnDestroyCell,
                true,
                100,
                1000
            );

            Setup();
        }

        private void Setup()
        {
            gridSizeXSlider.Initialize(0, "X",5, 5, 30);
            gridSizeYSlider.Initialize(1, "Y", 5,5, 30);
            emptySlotRowCount.Initialize(2, "Row",1, 1, 3);

            toolGroupController.Setup(toolToggles,0, OnToolChanged);

            List<Toggle> toggles = new List<Toggle>();

            for (int i = 0; i < themeSetting.colorDataList.Count; i++)
            {
                var colorData = themeSetting.colorDataList[i];
                Toggle toggle = Instantiate<Toggle>(colorTogglePrefab, colorGroupController.transform);
                Image img = toggle.targetGraphic as Image;
                img.sprite = colorData.itemSpriteCompleted;
                toggles.Add(toggle);
            }
            

            colorGroupController.Setup(toggles,0, OnColorSelected);

        }
        private void OnColorSelected(int index)
        {
            selectedColorId = index;
        }
        private void OnToolChanged(int index)
        {
            currentTool = (EditorToolType)index;
        }

        public void GenerateGrid(int x, int y)
        {
            width = x;
            height = y;

            int total = width * height;

            for (int i = 0; i < activeCells.Count; i++)
            {
                cellPool.Release(activeCells[i]);
            }
            activeCells.Clear();
            SetupGridLayout();

            for (int i = 0; i < total; i++)
            {
                GridCell cell = cellPool.Get();
                cell.transform.SetParent(gridLayout.transform, false);
                cell.Init(this, i);
                cell.SetTrueColor(-1);            
                cell.name = $"{i}";
                activeCells.Add(cell);
            }
            for (int i = 0; i < total; i++)
            {
                activeCells[i].transform.SetSiblingIndex(i);
            }

            SetupAllNeighbors();

            gridSizeXSlider.SetSliderValue(width);
            gridSizeYSlider.SetSliderValue(height);
            emptySlotRowCount.SetSliderValue(1);         
            toolGroupController.SetSelectedToggle(0);
            OnToolChanged(0);
            colorGroupController.SetSelectedToggle(0);
            OnColorSelected(0);
            OnClick_UpdateLevelView(false);
            GridCell.selectedCell=null;
            CheckLevelValidation();
        }

        private void SetupGridLayout()
        {
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = width;

            gridLayout.spacing = Vector2.zero;

            float totalWidth = gridRect.rect.width;
            float totalHeight = gridRect.rect.height;

            float cellWidth = totalWidth / width;
            float cellHeight = totalHeight / height;

            float size = Mathf.Min(cellWidth, cellHeight);

            gridLayout.cellSize = new Vector2(size, size);
        }

        private void SetupAllNeighbors()
        {
            for (int i = 0; i < activeCells.Count; i++)
            {
                activeCells[i].SetNeighbors(GetNeighbors(i));
            }
        }

        private List<int> GetNeighbors(int index)
        {
            List<int> result = new List<int>();

            int x = index % width;
            int y = index / width;

            if (x > 0) result.Add(index - 1);
            if (x < width - 1) result.Add(index + 1);
            if (y > 0) result.Add(index - width);
            if (y < height - 1) result.Add(index + width);

            return result;
        }

        public void OnClick_CreateGrid()
        {
            GenerateGrid(gridSizeXSlider.sliderValue, gridSizeYSlider.sliderValue);
        }

        public void ApplyTool(int index,bool isLeft)
        {
            if (showShuffled || index < 0 || index >= activeCells.Count) return;

            if (currentTool == EditorToolType.Pen && isLeft)
            {
                activeCells[index].SetTrueColor(selectedColorId);
            }
            else if (currentTool == EditorToolType.Eraser || !isLeft)
            {
                activeCells[index].SetTrueColor(-1);
            }
            else if (currentTool == EditorToolType.Fill && isLeft)
            {
                FloodFill(index, activeCells[index].trueColorId);
            }
            CheckLevelValidation();
        }

        void FloodFill(int startIndex, int targetColor)
        {
            if (targetColor == selectedColorId) return;

            Queue<int> queue = new Queue<int>();
            queue.Enqueue(startIndex);

            while (queue.Count > 0)
            {
                int i = queue.Dequeue();

                if (activeCells[i].trueColorId != targetColor)
                    continue;

                activeCells[i].SetTrueColor(selectedColorId);

                List<int> neighbors = activeCells[i].neighbors;

                for (int n = 0; n < neighbors.Count; n++)
                {
                    queue.Enqueue(neighbors[n]);
                }
            }
        }

        public LevelData GetLevelData()
        {
            LevelData data = new LevelData();
            data.gridSize = new Vector2Int(width, height);

            data.gridData = new List<int>();
            data.shuffledGridData = new List<int>();

            for (int i = 0; i < activeCells.Count; i++)
            {
                data.gridData.Add(activeCells[i].trueColorId);
                data.shuffledGridData.Add(activeCells[i].shuffleColorId);
            }

            data.emptyRow = emptySlotRowCount.sliderValue;

            return data;
        }

        public void LoadLevel(LevelData data)
        {
            GenerateGrid(data.gridSize.x, data.gridSize.y);

            for (int i = 0; i < data.gridData.Count; i++)
            {
                activeCells[i].SetTrueColor(data.gridData[i]);
            }
            for (int i = 0; i < data.shuffledGridData.Count; i++)
            {
                activeCells[i].SetShuffleColor(data.shuffledGridData[i]);
            }

            emptySlotRowCount.SetSliderValue(data.emptyRow);
            CheckLevelValidation();
        }
        public void UpdateAllCellsUI()
        {
            for (int i = 0; i < activeCells.Count; i++)
            {
                if(activeCells[i].trueColorId == -1 && activeCells[i].shuffleColorId!=-1)
                {
                    activeCells[i].SetShuffleColor(-1);
                }
                activeCells[i].UpdateUI();
            }
        }
        public void OnClick_UpdateLevelView(bool isShuffle)
        {
            showShuffled = isShuffle;

            SetObjectsActive(shuffleLevelObjects, showShuffled);
            SetObjectsActive(completeLevelObjects, !showShuffled);

            UpdateAllCellsUI();
        }
        private void SetObjectsActive(List<GameObject> objects, bool isActive)
        {
            for (int i = 0; i < objects.Count; i++)
            {
                    objects[i].SetActive(isActive);
            }
        }
        public void CheckLevelValidation()
        {
            isValidLevel = true;

            bool isAllEmpty = activeCells.All(c => c.trueColorId == -1);

            if (isAllEmpty)
            {
                SetValidation("Invalid : Empty Level", false);
                return;
            }

            var distinctColors = activeCells
                .Where(c => c.trueColorId != -1)
                .Select(c => c.trueColorId)
                .Distinct()
                .ToList();

            if (distinctColors.Count < 2)
            {
                SetValidation("Invalid : At least 2 colors required", false);
                return;
            }

            var trueColorCount = activeCells
                .Where(c => c.trueColorId != -1)
                .GroupBy(c => c.trueColorId)
                .ToDictionary(g => g.Key, g => g.Count());

            var shuffleColorCount = activeCells
                .Where(c => c.shuffleColorId != -1)
                .GroupBy(c => c.shuffleColorId)
                .ToDictionary(g => g.Key, g => g.Count());

            bool isMatch = true;

            foreach (var kvp in trueColorCount)
            {
                if (!shuffleColorCount.ContainsKey(kvp.Key) ||
                    shuffleColorCount[kvp.Key] != kvp.Value)
                {
                    isMatch = false;
                    break;
                }
            }

            if (!isMatch)
            {
                SetValidation("Invalid : Regenerate Shuffle Data", false);
                return;
            }

            SetValidation("Valid Level", true);
        }
        private void SetValidation(string message, bool isValid)
        {
            isValidLevel = isValid;

            string color = isValid ? "green" : "red";
            validationText.text = $"<color={color}>{message}</color>";
        }
        public void OnClick_GenerateShuffleData()
        {
            if (activeCells == null || activeCells.Count == 0)
                return;

            System.Random rng = new System.Random();
            Dictionary<int, int> colorCount = new Dictionary<int, int>();

            for (int i = 0; i < activeCells.Count; i++)
            {
                int color = activeCells[i].trueColorId;
                if (color == -1) continue;

                if (!colorCount.ContainsKey(color))
                    colorCount[color] = 0;

                colorCount[color]++;
            }

            List<int> sortedColors = new List<int>(colorCount.Keys);
            sortedColors.Sort((a, b) => colorCount[a].CompareTo(colorCount[b]));

            List<List<int>> groups = new List<List<int>>();
            HashSet<int> visited = new HashSet<int>();

            for (int i = 0; i < activeCells.Count; i++)
            {
                if (visited.Contains(i)) continue;
                if (activeCells[i].trueColorId == -1) continue;

                List<int> group = new List<int>();
                Queue<int> queue = new Queue<int>();

                int baseColor = activeCells[i].trueColorId;

                queue.Enqueue(i);
                visited.Add(i);

                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    group.Add(current);

                    var cell = activeCells[current];

                    for (int n = 0; n < cell.neighbors.Count; n++)
                    {
                        int ni = cell.neighbors[n];

                        if (ni < 0 || ni >= activeCells.Count) continue;
                        if (visited.Contains(ni)) continue;

                        if (activeCells[ni].trueColorId == baseColor)
                        {
                            visited.Add(ni);
                            queue.Enqueue(ni);
                        }
                    }
                }

                groups.Add(group);
            }

            for (int i = 0; i < groups.Count; i++)
            {
                int rand = rng.Next(i, groups.Count);
                var temp = groups[i];
                groups[i] = groups[rand];
                groups[rand] = temp;
            }

            for (int g = 0; g < groups.Count; g++)
            {
                List<int> group = groups[g];
                int originalColor = activeCells[group[0]].trueColorId;

                List<int> unfilled = new List<int>(group);
                int remaining = unfilled.Count;

                while (remaining > 0)
                {
                    int chosenColor = -1;

                    // 🔥 pick smallest available color (priority)
                    for (int i = 0; i < sortedColors.Count; i++)
                    {
                        int c = sortedColors[i];

                        if (colorCount[c] <= 0)
                            continue;

                        if (c != originalColor)
                        {
                            chosenColor = c;
                            break;
                        }
                    }

                    // fallback
                    if (chosenColor == -1)
                    {
                        for (int i = 0; i < sortedColors.Count; i++)
                        {
                            int c = sortedColors[i];
                            if (colorCount[c] > 0)
                            {
                                chosenColor = c;
                                break;
                            }
                        }
                    }

                    int available = colorCount[chosenColor];
                    int useCount = Mathf.Min(remaining, available);

                  
                    if (useCount == 1 && remaining > 1 && available > 1)
                        useCount = 2;

                    if (remaining - useCount == 1 && useCount > 1)
                        useCount -= 1;

                    List<int> cluster = new List<int>();
                    Queue<int> queue = new Queue<int>();

                    int startIndex = unfilled[rng.Next(unfilled.Count)];
                    queue.Enqueue(startIndex);
                    cluster.Add(startIndex);
                    unfilled.Remove(startIndex);

                    while (queue.Count > 0 && cluster.Count < useCount)
                    {
                        int current = queue.Dequeue();
                        var cell = activeCells[current];

                        for (int n = 0; n < cell.neighbors.Count; n++)
                        {
                            int ni = cell.neighbors[n];

                            if (unfilled.Contains(ni))
                            {
                                cluster.Add(ni);
                                queue.Enqueue(ni);
                                unfilled.Remove(ni);

                                if (cluster.Count >= useCount)
                                    break;
                            }
                        }
                    }

                    while (cluster.Count < useCount && unfilled.Count > 0)
                    {
                        int extra = unfilled[0];
                        cluster.Add(extra);
                        unfilled.RemoveAt(0);
                    }


                    for (int i = 0; i < cluster.Count; i++)
                    {
                        activeCells[cluster[i]].SetShuffleColor(chosenColor);
                    }

                    colorCount[chosenColor] -= cluster.Count;
                    remaining -= cluster.Count;
                }
            }

            CheckLevelValidation();
        }
      
        public GridCell GetCell(int x, int y)
        {
            int index = y * width + x;

            if (index < 0 || index >= activeCells.Count)
                return null;

            return activeCells[index];
        }

        private GridCell CreateCell()
        {
            GridCell cell = Instantiate(cellPrefab, gridLayout.transform);
            return cell;
        }

        private void OnTakeCell(GridCell cell)
        {
            cell.gameObject.SetActive(true);
        }

        private void OnReleaseCell(GridCell cell)
        {
            cell.gameObject.SetActive(false);
        }

        private void OnDestroyCell(GridCell cell)
        {
            Destroy(cell.gameObject);
        }
    }
}
