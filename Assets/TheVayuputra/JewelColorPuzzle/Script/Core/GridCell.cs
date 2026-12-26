using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

namespace JewelPuzzleGame
{
    public enum CellType
    {
        Grid,
        Slot
    }
    public class GridCell : MonoBehaviour
    {
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected SortingGroup sortingGroup;
        [SerializeField] protected CellType _cellType;

        [Header("Item Parent")]
        [SerializeField] public Transform itemParent;

        [Header("Selection")]
        [SerializeField] protected float selectedYPos = 0.5f;
        [SerializeField] protected float selectedAnimTime = 0.2f;

        public Vector2Int gridPos;
        public int colorId;
        public bool isSlot => _cellType == CellType.Slot;
        public bool isGrid => _cellType == CellType.Grid;
        public bool canSelectCell
        {
            get
            {
                if (currentItem == null) return false;

                if (isSlot) return true; // slot always selectable

                return currentItem.colorId != colorId;
            }
        }

        public bool isSelected { get; protected set; }
        public bool isEmpty => currentItem == null;
        public bool isCorrect => !isEmpty && currentItem.colorId == colorId;

        protected GridItem currentItem;
        protected List<GridCell> neighbors = new List<GridCell>();

        private Tween selectionTween;
        public virtual void Setup(int x, int y, int colorId)
        {
            gridPos = new Vector2Int(x, y);
            this.colorId = colorId;

            sortingGroup.sortingOrder = LevelManager.GridCellSortingOrder;

            if (isGrid)
            {
                var colorData = LevelManager.Instance.themeSetting.GetColorData(colorId);
                if (colorData != null)
                {
                    spriteRenderer.sprite = colorData.cellSprite;
                }
                SetSelected(false, false);
            }
        }

        public virtual void SetItem(GridItem item, bool withAnim)
        {
            currentItem = item;
            if (item != null)
            {
                item.SetInGridCell(this, withAnim);
            }
        }

        public virtual GridItem GetItem()
        {
            return currentItem;
        }
        public virtual bool CanPlaceItem(int colorId)
        {
            if (isSlot)
                return isEmpty;

            return this.colorId == colorId && isEmpty;
        }
        public virtual void SetNeighbors(List<GridCell> neighbors)
        {
            this.neighbors = neighbors;
        }
        public virtual List<GridCell> GetNeighbors()
        {
            return neighbors;
        }

        public virtual void SetSelected(bool b, bool useAnimation)
        {
            if (isSelected == b) return;

            isSelected = b;

            if (selectionTween != null && selectionTween.IsActive())
                selectionTween.Kill();

            float targetY = isSelected ? selectedYPos : 0f;

            if (itemParent == null) return;

            if (useAnimation)
            {
                selectionTween = itemParent.DOLocalMoveY(targetY, selectedAnimTime)
                    .SetEase(Ease.OutQuad);
            }
            else
            {
                Vector3 pos = itemParent.localPosition;
                pos.y = targetY;
                itemParent.localPosition = pos;
            }
        }
    }
}
