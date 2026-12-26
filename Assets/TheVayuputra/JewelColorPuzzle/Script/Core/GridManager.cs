using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
namespace JewelPuzzleGame
{
    public class GridManager : MonoBehaviour
    {
        public Grid grid;
        private ObjectPool<GridCell> cellPool;
        private ObjectPool<GridItem> itemPool;
        private List<GridCell> activeCells = new List<GridCell>();
        private List<GridItem> activeItems = new List<GridItem>();
        private GridCell[,] cellGrid;
        LevelManager levelManager => LevelManager.Instance;
        public int gridWidth { get; private set; }
        public int gridHeight { get; private set; }
        private readonly HashSet<int> celebratedCompletedColors = new HashSet<int>();
        private void Awake()
        {
            cellPool = new ObjectPool<GridCell>(CreateCell, OnGetCell, OnReleaseCell,OnDestroyCell);
            itemPool = new ObjectPool<GridItem>(CreateItem, OnGetItem, OnReleaseItem,OnDestroyItem);
        }
        public void ResetGridAndPool()
        {
            ClearGrid();
            cellPool.Clear();
            itemPool.Clear();
            cellPool = new ObjectPool<GridCell>(CreateCell, OnGetCell, OnReleaseCell,OnDestroyCell);
            itemPool = new ObjectPool<GridItem>(CreateItem, OnGetItem, OnReleaseItem,OnDestroyItem);
        }
        public void ResetCelebratedCompletedColors()
        {
            celebratedCompletedColors.Clear();
        }
        public void GenerateGrid(LevelData data)
        {
            ClearGrid();
            gridWidth = data.gridSize.x;
            gridHeight = data.gridSize.y;

            Vector3 cellSize = grid.cellSize;
            float slotOccupySpace = levelManager.slotManager.TotalOccupySpaceFromBottom();
            float offsetY = levelManager.playerInputManager.SetCameraLimits(gridWidth, gridHeight, slotOccupySpace);

            Vector3 centerOffset = new Vector3(
                gridWidth * cellSize.x * 0.5f,
                gridHeight * cellSize.y * 0.5f + (offsetY),
                0f
            );
            transform.position = -centerOffset;

            cellGrid = new GridCell[gridWidth, gridHeight];

            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int index = x + y * gridWidth;

                    int cellColor = data.gridData[index];
                    int itemColor = data.gridData[index];// data.shuffledGridData[index];

                    if (cellColor == -1) continue;

                    Vector3Int cellPos = new Vector3Int(x, y, 0);
                    Vector3 worldPos = grid.GetCellCenterWorld(cellPos);

                    GridCell cell = cellPool.Get();
                    cell.transform.SetParent(transform);
                    cell.transform.position = worldPos;
                    cell.name = $"Cell_{x}_{y}";
                    cell.Setup(x, y, cellColor);

                    activeCells.Add(cell);
                    cellGrid[x, y] = cell;

                    GridItem item = itemPool.Get();
                    item.transform.SetParent(cell.transform);
                    item.transform.localPosition = Vector3.zero;
                    item.name = $"Item_{x}_{y}";
                    item.Setup(itemColor);

                    activeItems.Add(item);

                    cell.SetItem(item, false);
                }
            }
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    GridCell cell = cellGrid[x, y];
                    if (cell == null) continue;

                    List<GridCell> neighbors = new List<GridCell>();

                    AddNeighbor(x - 1, y);
                    AddNeighbor(x + 1, y);
                    AddNeighbor(x, y + 1);
                    AddNeighbor(x, y - 1);

                    AddNeighbor(x - 1, y + 1);
                    AddNeighbor(x - 1, y - 1);
                    AddNeighbor(x + 1, y + 1);
                    AddNeighbor(x + 1, y - 1);

                    cell.SetNeighbors(neighbors);

                    void AddNeighbor(int nx, int ny)
                    {
                        if (nx >= 0 && nx < gridWidth && ny >= 0 && ny < gridHeight)
                        {
                            GridCell nCell = cellGrid[nx, ny];
                            if (nCell != null)
                                neighbors.Add(nCell);
                        }
                    }
                }
            }

        }
        public void ShuffleGridItems()
        {
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int index = x + y * gridWidth;
                    int itemColor = levelManager.levelData.shuffledGridData[index];

                    var cell = GetCell(x, y);
                    if (cell != null)
                    {
                        cell.GetItem().Setup(itemColor);
                    }
                }
            }
        }
        public GridCell GetCellFromWorldPosition(Vector3 worldPos)
        {
            Vector3Int cellPos = grid.WorldToCell(worldPos);

            int x = cellPos.x;
            int y = cellPos.y;

            if (cellGrid == null) return null;

            if (x < 0 || x >= cellGrid.GetLength(0) ||
                y < 0 || y >= cellGrid.GetLength(1))
                return null;

            return cellGrid[x, y];
        }
        public bool IsLevelComplete()
        {
            for (int i = 0; i < activeCells.Count; i++)
            {
                if (activeCells[i] == null) continue;
                if (!activeCells[i].isCorrect) return false;
            }
            return true;
        }
        public GridCell GetCell(int x, int y)
        {
            if (cellGrid == null) return null;

            if (x < 0 || x >= gridWidth ||
                y < 0 || y >= gridHeight)
                return null;

            return cellGrid[x, y];
        }

        public void ClearGrid()
        {
            for (int i = 0; i < activeCells.Count; i++)
            {
                cellPool.Release(activeCells[i]);
            }
            for (int i = 0; i < activeItems.Count; i++)
            {
                itemPool.Release(activeItems[i]);
            }
            activeCells.Clear();
            activeItems.Clear();
        }

        private GridCell CreateCell() => Instantiate(levelManager.themeSetting.gridCellPrefab);
        private void OnGetCell(GridCell cell) => cell.gameObject.SetActive(true);
        private void OnReleaseCell(GridCell cell) => cell.gameObject.SetActive(false);
        private void OnDestroyCell(GridCell cell) => Destroy(cell.gameObject) ;


        private GridItem CreateItem() => Instantiate(levelManager.themeSetting.gridItemPrefab);
        private void OnGetItem(GridItem item) => item.gameObject.SetActive(true);
        private void OnReleaseItem(GridItem item) => item.gameObject.SetActive(false);
        private void OnDestroyItem(GridItem item) => Destroy(item.gameObject) ;


        [ContextMenu("TestGameCompleteAnimation")]
        public void PlayGameCompleteAnimation()
        {
            StartCoroutine(GameCompleteRoutine());
        }

        private IEnumerator GameCompleteRoutine(float totalDuration = 1f)
        {
            float minDelay = 0.05f;
            float maxDelay = 0.08f;
            float rowDelay = Mathf.Clamp(totalDuration / gridHeight, minDelay, maxDelay);
            for (int y = gridHeight - 1; y >= 0; y--)
            {
                yield return new WaitForSeconds(rowDelay);
                for (int x = 0; x < gridWidth; x++)
                {
                    GridCell cell = cellGrid[x, y];
                    if (cell != null && !cell.isEmpty)
                    {
                        GridItem item = cell.GetItem();
                        Transform t = item.transform;
                        item.PlaySineEffect();

                        t.DOScale(1.15f, 0.15f)
                         .SetLoops(2, LoopType.Yoyo)
                         .SetEase(Ease.OutQuad);

                        t.DOLocalMoveY(t.localPosition.y + 0.15f, 0.15f)
                         .SetLoops(2, LoopType.Yoyo)
                         .SetEase(Ease.OutQuad);
                    }
                }
            }
            yield return new WaitForSeconds(0.2f);
        }
        [ContextMenu("TestLevelStartAnimation")]
        public void LevelStartAnimation()
        {
            StopCoroutine(LevelStartAnimationRoutine());
            StartCoroutine(LevelStartAnimationRoutine());
        }

        private IEnumerator LevelStartAnimationRoutine(float totalDuration = 1f)
        {
            float minDelay = 0.05f;
            float maxDelay = 0.08f;
            float rowDelay = Mathf.Clamp(totalDuration / gridHeight, minDelay, maxDelay);

            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    GridCell cell = cellGrid[x, y];
                    if (cell != null && !cell.isEmpty)
                    {
                        GridItem item = cell.GetItem();
                        item.transform.localScale = Vector3.zero;
                    }
                }
            }

            for (int y = gridHeight - 1; y >= 0; y--)
            {
                yield return new WaitForSeconds(rowDelay);
                SoundManager.Instance.PlayGemFillGrid();

                for (int x = 0; x < gridWidth; x++)
                {
                    GridCell cell = cellGrid[x, y];
                    if (cell != null && !cell.isEmpty)
                    {
                        GridItem item = cell.GetItem();
                        Transform t = item.transform;
                        item.PlaySineEffect();

                        t.DOScale(1.2f, 0.15f)
                         .SetEase(Ease.OutBack)
                         .OnComplete(() =>
                         {
                             t.DOScale(1f, 0.1f).SetEase(Ease.OutQuad);
                         });
                    }
                }
            }

            yield return new WaitForSeconds(0.2f);
        }
        public bool CheckAndPlayColorComplete(int color)
        {
            List<GridCell> colorCells = new List<GridCell>();

            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    GridCell cell = cellGrid[x, y];
                    if (cell == null) continue;

                    if (cell.colorId == color)
                    {
                        colorCells.Add(cell);

                        if (!cell.isCorrect)
                        {
                            celebratedCompletedColors.Remove(color);
                            return false;
                        }
                    }
                }
            }

            if (colorCells.Count == 0)
            {
                celebratedCompletedColors.Remove(color);
                return false;
            }

            bool isNewlyCompleted = celebratedCompletedColors.Add(color);
            if (!isNewlyCompleted)
                return true;
            for (int i = 0; i < colorCells.Count; i++)
            {
                if (colorCells[i].isEmpty) continue;
                GridItem item = colorCells[i].GetItem();
                item.PlaySineEffect(.35f);
            }
            SoundManager.Instance.PlayGemCompleteColorMatch();
            return true;
        }
    }
}
