using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace JewelPuzzleGame
{
    public class BoosterManager : MonoBehaviour
    {
        public List<BoosterBase> boosters;

        public UnityEvent<BoosterBase> onBoosterStart;
        public UnityEvent<BoosterBase> onBoosterCompleted;

        private BoosterBase currentBooster;
        private LevelManager levelManager => LevelManager.Instance;

        private void Start()
        {
            SetupBoosters();
        }

        private void SetupBoosters()
        {
            for (int i = 0; i < boosters.Count; i++)
            {
                boosters[i].Setup(this);
            }
        }
        [ContextMenu("TestMagicWand")]
        void TestMagicWand()
        {
            StartBooster(BoosterType.MagicWand);
        }
        [ContextMenu("TestBroom")]
        void TestBroom()
        {
            StartBooster(BoosterType.Broom);
        }
        [ContextMenu("TestMagnet")]
        void TestMagnet()
        {
            StartBooster(BoosterType.Magnet);
        }
        public void StartBooster(BoosterType type)
        {

            levelManager.playerInputManager.SetInputBlocked(true);
            Debug.Log("Booster started: " + type);
            levelManager.gameplayManager.ClearSelection();
            LevelManager.Instance.playerInputManager.ResetToCenterAnimation(.2f);
            BoosterBase booster = GetBooster(type);
            currentBooster = booster;
            booster.StartBooster();
            onBoosterStart?.Invoke(booster);
        }

        public void CompleteBooster(BoosterBase booster)
        {
            booster.OnCompleted();
            onBoosterCompleted?.Invoke(booster);
            currentBooster = null;
            Debug.Log("Booster Ended: " + booster.boosterType);
            levelManager.playerInputManager.SetInputBlocked(false);
            PlayCompletedColorEffectsAfterBooster();
            levelManager.CheckGameOver();
            GameManager.Instance?.ReportEvent(
                "BOOSTER_USED",
                new Dictionary<string, object>
                {
                    { "CurrentLevel", GameData.CurrentLevel },
                    { "BoosterType", booster.boosterType.ToString() }
                });
        }

        private BoosterBase GetBooster(BoosterType type)
        {
            return boosters.Find(b => b.boosterType == type);
        }
        private void PlayCompletedColorEffectsAfterBooster()
        {
            var gridManager = levelManager.gridManager;
            if (gridManager == null) return;

            HashSet<int> colorsToCheck = new HashSet<int>();

            for (int x = 0; x < gridManager.gridWidth; x++)
            {
                for (int y = 0; y < gridManager.gridHeight; y++)
                {
                    GridCell cell = gridManager.GetCell(x, y);
                    if (cell == null) continue;
                    colorsToCheck.Add(cell.colorId);
                }
            }

            foreach (int color in colorsToCheck)
            {
                gridManager.CheckAndPlayColorComplete(color);
            }
        }
    }
}

