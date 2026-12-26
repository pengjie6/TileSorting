using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JewelPuzzleGame
{
    public class GameplayManager : MonoBehaviour
    {

        public List<GridCell> currentSelectedCells = new List<GridCell>();
        public int currentSelectedColorId = -1;
        private LevelManager levelManager => LevelManager.Instance;

        public void ClearSelection(bool withAnim = true)
        {
            DeselectGridCells(currentSelectedCells, withAnim);
            currentSelectedCells.Clear();
            currentSelectedColorId = -1;
        }

        public void SelectGridCell(GridCell cell, bool withAnim = true)
        {
            if (cell == null) return;
            if (!cell.canSelectCell) return;

            if (!currentSelectedCells.Contains(cell))
            {
                currentSelectedCells.Add(cell);
                cell.SetSelected(true, withAnim);
                currentSelectedColorId = cell.GetItem().colorId;

            }
        }

        public void SelectGridCells(List<GridCell> cells, bool withAnim = true)
        {
            if (cells == null) return;
            for (int i = 0; i < cells.Count; i++)
            {
                SelectGridCell(cells[i], withAnim);
            }
        }
        public void DeselectGridCell(GridCell cell, bool withAnim = true)
        {
            if (cell == null) return;

            if (currentSelectedCells.Contains(cell))
            {
                currentSelectedCells.Remove(cell);
                cell.SetSelected(false, withAnim);
            }
        }

        public void DeselectGridCells(List<GridCell> cells, bool withAnim = true)
        {
            if (cells == null) return;
            for (int i = cells.Count - 1; i >= 0; i--)
            {
                DeselectGridCell(cells[i], withAnim);
            }
        }

        public List<GridCell> GetSameColorNeighbors(GridCell startCell)
        {
            List<GridCell> result = new List<GridCell>();

            if (startCell == null) return result;
            if (!startCell.canSelectCell) return result;

            int targetColor = startCell.GetItem().colorId;

            Queue<GridCell> queue = new Queue<GridCell>();
            HashSet<GridCell> visited = new HashSet<GridCell>();

            queue.Enqueue(startCell);
            visited.Add(startCell);

            while (queue.Count > 0)
            {
                GridCell current = queue.Dequeue();

                if (current == null) continue;
                if (!current.canSelectCell) continue;

                if (current.GetItem().colorId != targetColor)
                    continue;

                result.Add(current);

                var neighbors = current.GetNeighbors();

                for (int i = 0; i < neighbors.Count; i++)
                {
                    var n = neighbors[i];
                    if (visited.Contains(n)) continue;

                    visited.Add(n);
                    queue.Enqueue(n);
                }
            }

            return result;
        }
        public List<GridCell> GetSameColorNeighborsCanPlaceItem(GridCell startCell)
        {
            List<GridCell> result = new List<GridCell>();

            Queue<GridCell> queue = new Queue<GridCell>();
            HashSet<GridCell> visited = new HashSet<GridCell>();

            queue.Enqueue(startCell);
            visited.Add(startCell);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                if (!current.CanPlaceItem(currentSelectedColorId))
                    continue;

                result.Add(current);

                var neighbors = current.GetNeighbors();
                for (int i = 0; i < neighbors.Count; i++)
                {
                    var n = neighbors[i];
                    if (n == null || visited.Contains(n)) continue;

                    visited.Add(n);
                    queue.Enqueue(n);
                }
            }

            return result;
        }

        public void OnCellClicked(GridCell startCell)
        {
            if (startCell == null) return;
            if (!levelManager.tutorialManager.CanTapCell(startCell))
                return;
            if (startCell.canSelectCell)
            {
                if (startCell.isSelected)
                {
                    ClearSelection();
                    return;
                }

                ClearSelection();
                List<GridCell> cells;
                if (startCell.isGrid)
                {
                    cells = GetSameColorNeighbors(startCell);
                }
                else
                {
                    cells = levelManager.slotManager.GetSameColor(startCell);
                }
                SelectGridCells(cells);
                levelManager.tutorialManager.NotifySelection(startCell);
                SoundManager.Instance.PlayGemPickUp();
            }
            else if (currentSelectedCells.Count > 0 && startCell.CanPlaceItem(currentSelectedColorId))
            {
                List<GridCell> cells;
                if (startCell.isGrid)
                {
                    cells = GetSameColorNeighborsCanPlaceItem(startCell);
                    StartCoroutine(PlaceItems(cells));
                }
                else if (startCell.isSlot && !currentSelectedCells[0].isSlot)
                {
                    cells = levelManager.slotManager.GetEmptyCell(startCell);
                    StartCoroutine(PlaceItems(cells));
                }
            }

        }
        IEnumerator PlaceItems(List<GridCell> targetCells)
        {
            int count = Mathf.Min(currentSelectedCells.Count, targetCells.Count);
            List<GridCell> fromCells = currentSelectedCells.GetRange(0, count);
            int movedColorId = currentSelectedColorId;
            DeselectGridCells(fromCells);

            for (int i = 0; i < count; i++)
            {
                GridCell fromCell = fromCells[i];
                GridCell toCell = targetCells[i];

                GridItem item = fromCell.GetItem();

                fromCell.SetItem(null, false);
                SoundManager.Instance.PlayGemFillGrid();
                toCell.SetItem(item, true);
                yield return new WaitForSeconds(.05f);
            }
            if (count > 0 && movedColorId >= 0)
            {
                levelManager.gridManager.CheckAndPlayColorComplete(movedColorId);
            }
            levelManager.tutorialManager.NotifyPlaced(count);
            levelManager.slotManager.ResortSlotItemsColorWiseFromStart();
            levelManager.CheckGameOver();
        }
        public void FixCells(List<GridCell> targetCells, System.Action OnComplete)
        {
            StartCoroutine(FixCellsRoutine(targetCells, OnComplete));
        }
        public void FixIncorrectCells(int numberOfCells, System.Action onComplete = null)
        {
            List<GridCell> targetCells = new List<GridCell>();

            for (int i = 0; i < numberOfCells; i++)
            {
                GridCell cell = FindCell(c => !c.isCorrect && !targetCells.Contains(c), false);
                if (cell == null)
                    break;

                targetCells.Add(cell);
            }
            StartCoroutine(FixCellsRoutine(targetCells, onComplete));
        }
        private IEnumerator FixCellsRoutine(List<GridCell> targetCells, System.Action OnComplete)
        {
            if (targetCells == null || targetCells.Count == 0)
            {
                OnComplete?.Invoke();
                yield break;
            }
            for (int i = 0; i < targetCells.Count; i++)
            {
                GridCell cell = targetCells[i];
                if (cell == null) continue;
                if (cell.isCorrect)
                    continue;

                int requiredColor = cell.colorId;
                GridCell sourceCell = FindCell(cell => !cell.isCorrect && !cell.isEmpty && cell.GetItem().colorId == requiredColor, true);

                if (sourceCell == null) continue;

                GridItem item = sourceCell.GetItem();
                if (item == null) continue;

                if (cell.isEmpty)
                    sourceCell.SetItem(null, false);
                else
                    sourceCell.SetItem(cell.GetItem(), true);

                cell.SetItem(item, true);
                SoundManager.Instance.PlayGemFillGrid();
                yield return new WaitForSeconds(0.05f);
            }
            for (int i = 0; i < targetCells.Count; i++)
            {
                GridCell cell = targetCells[i];
                if (cell != null && !cell.isEmpty && cell.isCorrect)
                {
                    cell.GetItem().PlaySineEffect();
                }
            }
            OnComplete?.Invoke();
        }
        public void SetSlotCellItem(GridCell targetCell)
        {
            if (targetCell == null) return;

            if (!targetCell.isSlot || targetCell.isEmpty)
                return;

            GridItem targetItem = targetCell.GetItem();
            int colorId = targetItem.colorId;

            GridCell correctEmptyCell = FindCell(cell => cell.isEmpty && cell.colorId == colorId);

            if (correctEmptyCell != null)
            {
                targetCell.SetItem(null, false);
                correctEmptyCell.SetItem(targetItem, true);
                return;
            }

            GridCell cell1 = FindCell(cell => !cell.isEmpty && !cell.isCorrect && cell.colorId == colorId);
            GridCell cell2 = FindCell(cell => cell.isEmpty);

            SoundManager.Instance.PlayGemFillSlot();
            if (cell1 == null || cell2 == null) return;

            GridItem item1 = cell1.GetItem();

            cell2.SetItem(item1, false);
            cell1.SetItem(null, false);

            targetCell.SetItem(null, false);
            cell1.SetItem(targetItem, true);
        }
        private GridCell FindCell(System.Func<GridCell, bool> condition, bool includeSlotCell = false)
        {
            var gridManager = LevelManager.Instance.gridManager;

            for (int x = 0; x < gridManager.gridWidth; x++)
            {
                for (int y = 0; y < gridManager.gridHeight; y++)
                {
                    GridCell cell = gridManager.GetCell(x, y);

                    if (cell == null) continue;

                    if (condition(cell))
                        return cell;
                }
            }
            if (includeSlotCell)
            {
                var slotCells = LevelManager.Instance.slotManager.GetCells();
                for (int i = 0; i < slotCells.Count; i++)
                {
                    GridCell cell = slotCells[i];
                    if (cell == null) continue;
                    if (condition(cell))
                        return cell;
                }
            }
            return null;
        }
    }
}

