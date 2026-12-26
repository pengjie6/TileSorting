using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace JewelColorPuzzleLevelEditor
{
    public class GridCell : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] private Image cellImage;
        [SerializeField] private Image itemImage;
        [SerializeField] private GameObject selectedImage;
        public int trueColorId { get; private set; } = -1;
        public int shuffleColorId { get; private set; } = -1;

        private int index;
        private GridManager gridManager;
        public static GridCell selectedCell
        {
            get
            {
                return _selectedCell;
            }
            set
            {
                var old=_selectedCell;
                _selectedCell=value;
                old?.UpdateUI();
                selectedCell?.UpdateUI();
            }
        }
        static GridCell _selectedCell;
        public List<int> neighbors = new List<int>();

        public void Init(GridManager manager, int index)
        {
            this.gridManager = manager;
            this.index = index;

            neighbors.Clear();

            SetTrueColor(-1);
            SetShuffleColor(-1);
        }

        public void SetNeighbors(List<int> n)
        {
            neighbors = n;
        }

        public void SetTrueColor(int colorId)
        {
            trueColorId = colorId;
            UpdateUI();
        }

        public void SetShuffleColor(int colorId)
        {
            shuffleColorId = colorId;
            UpdateUI();
        }

        public void UpdateUI()
        {
            var baseData = gridManager.themeSetting.GetColorData(trueColorId);

            if (baseData == null)
            {
                cellImage.enabled = false;
            }
            else
            {
                cellImage.enabled = true;
                cellImage.sprite = baseData.cellSprite;
            }

            int displayColorId = GridManager.showShuffled ? shuffleColorId : trueColorId;

            var itemData = gridManager.themeSetting.GetColorData(displayColorId);

            if (itemData == null)
            {
                itemImage.enabled = false;
            }
            else
            {
                itemImage.enabled = true;
                itemImage.sprite = itemData.itemSpriteCompleted;
            }

            selectedImage.SetActive(selectedCell==this && GridManager.showShuffled);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            gridManager.ApplyTool(index,eventData.button == PointerEventData.InputButton.Left);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Input.GetMouseButton(0))
            {
                gridManager.ApplyTool(index,true);
            }
            else if (Input.GetMouseButton(1))
            {
                gridManager.ApplyTool(index,false);                
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            if (!GridManager.showShuffled)
            {
                return;
            }
            if (shuffleColorId == -1)
                return;

            // 👉 First click → select
            if (selectedCell == null)
            {
                selectedCell = this;
                return;
            }

            if (selectedCell == this)
            {
                selectedCell = null;
                return;
            }

            int temp = selectedCell.shuffleColorId;

            selectedCell.SetShuffleColor(this.shuffleColorId);
            SetShuffleColor(temp);
            selectedCell = null;

            UpdateUI();
        }
    }
}
