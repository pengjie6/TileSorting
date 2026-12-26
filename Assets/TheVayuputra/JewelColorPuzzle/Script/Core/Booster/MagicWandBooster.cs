using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JewelPuzzleGame
{
    public class MagicWandBooster : BoosterBase
    {
        [Header("Config")]
        [Range(1, 10)] public int powerSize = 3;
        private int totalPower => powerSize * 2;

        [Header("References")]
        public Transform boosterObject;
        public Transform wandIconObject;
        public ParticleSystem startParticleEffect;

        public SpriteRenderer effectArea;
        public Vector2 effectAreaSizeOffset;

        private GridManager gridManager;
        private Grid grid;
        private Camera mainCamera;

        private bool isDragging;
        private bool wasPointerPressedLastFrame;

        public override void Setup(BoosterManager boosterManager)
        {
            base.Setup(boosterManager);
            boosterObject.gameObject.SetActive(false);
            gridManager = levelManager.gridManager;
            grid = gridManager.grid;
            mainCamera = levelManager.playerInputManager.mainCamera;
        }

        public override void StartBooster()
        {
            SetAreaSize();
            boosterObject.gameObject.SetActive(true);
            isDragging = true;
            wasPointerPressedLastFrame = false;
        }

        private void Update()
        {
            if (!isDragging) return;

            bool isPressed = IsPointerPressed();

            if (isPressed)
            {
                HandleDrag();
            }

            if (wasPointerPressedLastFrame && !isPressed)
            {
                ApplyBooster();
            }

            wasPointerPressedLastFrame = isPressed;
        }

        private bool IsPointerPressed()
        {
            return (Touchscreen.current?.primaryTouch.press.isPressed ?? false) ||
                   (Mouse.current?.leftButton.isPressed ?? false);
        }

        private Vector2 GetPointerScreenPosition()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                return Touchscreen.current.primaryTouch.position.ReadValue();

            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();

            return Vector2.zero;
        }

        private void HandleDrag()
        {
            Vector2 screenPos = GetPointerScreenPosition();
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
            worldPos.z = 0;

            Vector3Int cellPos = grid.WorldToCell(worldPos);
            Vector2Int gridPos = new Vector2Int(cellPos.x, cellPos.y);

            gridPos.x = Mathf.Clamp(gridPos.x, 0, gridManager.gridWidth - totalPower);
            gridPos.y = Mathf.Clamp(gridPos.y, 0, gridManager.gridHeight - totalPower);

            Vector3 worldCenter = GetAreaCenterWorld(gridPos);

            boosterObject.position = worldCenter;
        }

        private Vector3 GetAreaCenterWorld(Vector2Int gridPos)
        {
            float offset = (totalPower) * 0.5f;

            Vector3Int centerCell = new Vector3Int(
                gridPos.x + Mathf.FloorToInt(offset),
                gridPos.y + Mathf.FloorToInt(offset),
                0
            );

            return grid.CellToWorld(centerCell);

        }

        private void SetAreaSize()
        {
            if (effectArea != null)
            {
                effectArea.drawMode = SpriteDrawMode.Sliced;
                effectArea.size = new Vector2(totalPower, totalPower) + effectAreaSizeOffset;
            }
        }

        private void ApplyBooster()
        {
            PlayWandIconRoundAnimation();
            SoundManager.Instance.PlayMagicWandBoosterSound();
            isDragging = false;
            Vector3 centerPos = boosterObject.position;
            Vector3Int centerCellPos = grid.WorldToCell(centerPos);

            Vector2Int startGrid = new Vector2Int(
                centerCellPos.x - (totalPower / 2),
                centerCellPos.y - (totalPower / 2)
            );
            List<GridCell> gridCells = new List<GridCell>();
            for (int x = 0; x < totalPower; x++)
            {
                for (int y = 0; y < totalPower; y++)
                {
                    int gridX = startGrid.x + x;
                    int gridY = startGrid.y + y;
                    GridCell cell = gridManager.GetCell(gridX, gridY);
                    if (cell != null)
                        gridCells.Add(cell);
                }
            }

            levelManager.gameplayManager.FixCells(gridCells, Complete);
        }

        public override void OnCompleted()
        {
            boosterObject.gameObject.SetActive(false);
        }

        private void PlayWandIconRoundAnimation()
        {
            startParticleEffect.Play();
            Vector3 startLocalPos = wandIconObject.localPosition;
            float radius = Mathf.Max(0.2f, totalPower * 0.25f);
            float duration = Mathf.Clamp(1.8f - (totalPower * 0.1f), 0.8f, 1.8f);

            DOVirtual.Float(0f, -360f, duration, angle =>
              {
                  float rad = angle * Mathf.Deg2Rad;
                  Vector3 circleOffset = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * radius;
                  wandIconObject.localPosition = startLocalPos + circleOffset;
              })
              .SetEase(Ease.Linear).SetLoops(2, LoopType.Restart).OnComplete(() =>
                {
                    wandIconObject.localPosition = startLocalPos;
                    startParticleEffect.Stop();
                });
        }
    }
}

