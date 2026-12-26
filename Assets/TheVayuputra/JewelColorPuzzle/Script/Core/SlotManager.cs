using System.Collections.Generic;
using TheVayuputra.Core;
using UnityEngine;


namespace JewelPuzzleGame
{
    public class SlotManager : MonoBehaviour
    {
        public Grid grid;
        public GridCell gridCellPrefab;

        [Header("Layout")]
        public int columnCount = 5;

        [Range(0, 10)] public int cellSpaceLeftRight = 1;
        public float cellOffsetFromBottom = 200; // now pixel-based feel

        [Header("BG (9-Slice)")]
        public SpriteRenderer bgRenderer;
        public Vector2 bgSpace; // extra padding

        private List<GridCell> slotCells = new List<GridCell>();

        private float cellWidth;
        private float cellHeight;

        const int allowedExtraRawCount = 1;
        private int extraRawCount
        {
            get
            {
                return _extraRawCount;
            }
            set
            {
                _extraRawCount = value;
                canAddExtraRaw.Value = allowedExtraRawCount > _extraRawCount;
            }
        }
        private int _extraRawCount;
        public ObservableValue<bool> canAddExtraRaw = new ObservableValue<bool>(false);
        private float worldOffsetY;
        private void Start()
        {
            SetupCameraAndLayout();
        }

        void SetupCameraAndLayout()
        {
            var slotCamera = LevelManager.Instance.playerInputManager.slotCamera;
            slotCamera.orthographic = true;

            cellWidth = grid.cellSize.x + grid.cellGap.x;
            cellHeight = (grid.cellSize.y + grid.cellGap.y);

            float gridWidth = (columnCount * cellWidth) - grid.cellGap.x;

            slotCamera.orthographicSize =
                (gridWidth * 0.5f + (grid.cellSize.x * cellSpaceLeftRight)) / slotCamera.aspect;

            float canvasHeight = UiManager.Instance.canvas.pixelRect.height;
            float worldHeight = slotCamera.orthographicSize * 2f;

            float normalizedOffset = cellOffsetFromBottom / canvasHeight;
            worldOffsetY = normalizedOffset * worldHeight * UiManager.Instance.canvas.transform.localScale.y;

            transform.position = new Vector3(
                -gridWidth * 0.5f,
                -slotCamera.orthographicSize + worldOffsetY,
                0f
            );
        }

        public void GenerateSlotRow(int rows)
        {
            ClearSlots();

            if (rows <= 0) return;

            int index = 0;

            for (int y = rows - 1; y >= 0; y--)
            {
                for (int x = 0; x < columnCount; x++)
                {
                    GridCell cell = Instantiate(gridCellPrefab, transform);
                    cell.transform.position = grid.GetCellCenterWorld(new Vector3Int(x, y, 0));
                    cell.name = $"Slot_{index}";
                    cell.Setup(x, y, -1);

                    slotCells.Add(cell);
                    index++;
                }
            }
            extraRawCount = 0;
            SetupBackground(rows);
        }

        void SetupBackground(int rows)
        {
            if (bgRenderer == null) return;

            bgRenderer.drawMode = SpriteDrawMode.Sliced;

            float gridWidth = (columnCount * cellWidth) - grid.cellGap.x;
            float gridHeight = (rows * cellHeight) - grid.cellGap.y;

            float finalWidth = gridWidth + bgSpace.x;
            float finalHeight = gridHeight + bgSpace.y;

            bgRenderer.size = new Vector2(finalWidth, finalHeight);

            bgRenderer.transform.localPosition = new Vector3(
                gridWidth * 0.5f,
                gridHeight * 0.5f,
                0
            ) + grid.cellGap * .5f;
        }

        public void ClearSlots()
        {
            for (int i = 0; i < slotCells.Count; i++)
            {
                var cell = slotCells[i];

                if (cell != null)
                    Destroy(cell.gameObject);
            }

            slotCells.Clear();
        }
        int GetCurrentRowCount()
        {
            if (slotCells.Count == 0) return 0;
            return Mathf.CeilToInt((float)slotCells.Count / columnCount);
        }

        [ContextMenu("Add Extra Raw")]
        public void AddExtraRow()
        {
            if (!canAddExtraRaw.Value)
                return;
            GameManager.Instance?.ReportEvent(
                           "EXTRA_ROW_GRANTED",
                           new Dictionary<string, object>
                           {
                                { "CurrentLevel", GameData.CurrentLevel }
                           });
            extraRawCount++;
            int currentRows = GetCurrentRowCount();

            for (int i = 0; i < slotCells.Count; i++)
            {
                GridCell cell = slotCells[i];

                int newY = cell.gridPos.y + 1;
                int x = cell.gridPos.x;

                cell.gridPos = new Vector2Int(x, newY);
                cell.transform.position = grid.GetCellCenterWorld(new Vector3Int(x, newY, 0));
            }

            int indexStart = slotCells.Count;

            for (int x = 0; x < columnCount; x++)
            {
                GridCell cell = Instantiate(gridCellPrefab, transform);
                cell.transform.position = grid.GetCellCenterWorld(new Vector3Int(x, 0, 0));
                cell.name = $"Slot_{indexStart + x}";
                cell.Setup(x, 0, -1);

                slotCells.Add(cell);
            }

            SetupBackground(currentRows + 1);
        }

        public GridCell GetCellFromWorldPosition(Vector3 worldPos)
        {
            if (slotCells == null || slotCells.Count == 0)
                return null;

            Vector3Int cellPos = grid.WorldToCell(worldPos);

            return slotCells.Find(cell =>
                cell.gridPos.x == cellPos.x &&
                cell.gridPos.y == cellPos.y);
        }

        public List<GridCell> GetSameColor(GridCell startCell)
        {
            List<GridCell> result = new List<GridCell>();

            if (startCell == null) return result;

            var item = startCell.GetItem();
            if (item == null) return result;

            int colorId = item.colorId;

            for (int i = 0; i < slotCells.Count; i++)
            {
                if (!slotCells[i].isEmpty &&
                    slotCells[i].GetItem().colorId == colorId)
                {
                    result.Add(slotCells[i]);
                }
            }

            return result;
        }

        public List<GridCell> GetEmptyCell(GridCell startCell)
        {
            List<GridCell> result = new List<GridCell>();

            for (int i = 0; i < slotCells.Count; i++)
            {
                if (slotCells[i].isEmpty)
                {
                    result.Add(slotCells[i]);
                }
            }

            return result;
        }
        public Vector3 GetFirstRawFirstCellPosition()
        {
            if (slotCells == null || slotCells.Count == 0)
                return Vector3.zero;

            return slotCells.Find(c => c.gridPos.x == 0 && c.gridPos.y == 0)?.transform.position ?? Vector3.zero;
        }

        public Vector3 GetFirstRawLastCellPosition()
        {
            if (slotCells == null || slotCells.Count == 0)
                return Vector3.zero;

            int lastX = columnCount - 1;

            return slotCells.Find(c => c.gridPos.x == lastX && c.gridPos.y == 0)?.transform.position ?? Vector3.zero;
        }
        public List<GridCell> GetColumnCells(int columnIndex)
        {
            List<GridCell> result = new List<GridCell>();

            if (slotCells == null || slotCells.Count == 0)
                return result;

            for (int i = 0; i < slotCells.Count; i++)
            {
                var cell = slotCells[i];

                if (cell.gridPos.x == columnIndex)
                {
                    result.Add(cell);
                }
            }

            result.Sort((a, b) => a.gridPos.y.CompareTo(b.gridPos.y));

            return result;
        }
        public List<GridCell> GetCells()
        {
            return slotCells;
        }
        public float TotalOccupySpaceFromBottom()
        {
            int rows = GetCurrentRowCount() + (allowedExtraRawCount - extraRawCount);
            float gridHeight = (rows * (grid.cellSize.y + grid.cellGap.y)) - grid.cellGap.y;
            return (gridHeight + worldOffsetY + (bgSpace.y * .5f));
        }
        public bool IsAllSlotsEmpty()
        {
            for (int i = 0; i < slotCells.Count; i++)
            {
                if (!slotCells[i].isEmpty)
                    return false;
            }
            return true;
        }
        public void ResortSlotItemsColorWiseFromStart()
        {
            if (slotCells == null || slotCells.Count == 0) return;
            Dictionary<int, List<GridItem>> groups = new();
            List<int> order = new();
            int itemColor = -1;
            for (int i = 0; i < slotCells.Count; i++)
            {
                if (slotCells[i].isEmpty) continue;

                var item = slotCells[i].GetItem();
                int color = item.colorId;

                if (!groups.ContainsKey(color))
                {
                    groups[color] = new List<GridItem>();
                    order.Add(color);
                }

                groups[color].Add(item);
                if (slotCells[i].isSelected && itemColor == -1)
                {
                    itemColor = color;
                }
            }
            for (int i = 0; i < slotCells.Count; i++)
            {
                slotCells[i].SetItem(null, false);
                slotCells[i].SetSelected(false, false);
            }
            int index = 0;
            for (int i = 0; i < order.Count; i++)
            {
                var color = order[i];
                var group = groups[color];

                for (int j = 0; j < group.Count; j++)
                {
                    var item = group[j];

                    slotCells[index].SetItem(item, true);
                    index++;
                }
            }
            if (itemColor != -1)
            {
                LevelManager.Instance.gameplayManager.DeselectGridCells(slotCells, false);
                var selectedCells = slotCells.FindAll(c => !c.isEmpty && c.GetItem().colorId == itemColor);
                LevelManager.Instance.gameplayManager.SelectGridCells(selectedCells);
            }
        }
    }
}
