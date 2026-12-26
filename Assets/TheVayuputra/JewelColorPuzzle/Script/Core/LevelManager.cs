using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JewelPuzzleGame
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance;
        [Header("Level Setting")]
        public int totalLevel = 5;
        public int repeatLevelFrom = 2;

        public const int GridCellSortingOrder = 0;
        public const int GridItemSortingOrder = 10;

        public GridManager gridManager;
        public PlayerInputManager playerInputManager;
        public GameplayManager gameplayManager;
        public SlotManager slotManager;
        public BoosterManager boosterManager;
        public TutorialManager tutorialManager;
        public GameObject levelCompleteEffect;
        public ThemeSetting themeSetting;
        public LevelData levelData = null;

        public event Action OnLevelInit;
        public event Action OnLevelStart;
        public event Action OnLevelFailed;
        public event Action OnLevelCompleted;
        public event Action OnLevelTimerExpired;
        private float levelStartTime;
        private int levelStartLevel;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

             DG.Tweening.DOTween.SetTweensCapacity(10000,10000);
        }



        public void LoadCurrentLevel()
        {
            StartCoroutine(StartingCurrentLevel());
        }
        public void SetupLevel()
        {
            StartCoroutine(SetupCurrentLevel());
        }
        [ContextMenu("LoadNextLevel")]
        public void LoadNextLevel()
        {
            GameData.CurrentLevel++;
            SetupLevel();
            LoadCurrentLevel();
        }
        [ContextMenu("LoadPreLevel")]
        public void LoadPreLevel()
        {
            GameData.CurrentLevel = (GameData.CurrentLevel - 1) <= 1 ? 1 : (GameData.CurrentLevel - 1);
            SetupLevel();
            LoadCurrentLevel();
        }
        private LevelData GetLevel(int levelNo)
        {
            if (totalLevel <= 0)
            {
                Debug.LogError("TotalLevel must be greater than 0");
                return null;
            }

            int loadLevelNo = levelNo;

            if (levelNo > totalLevel)
            {
                int repeatStartIndex = Mathf.Clamp(repeatLevelFrom, 1, totalLevel);
                int repeatCount = totalLevel - repeatStartIndex + 1;

                int offset = (levelNo - totalLevel - 1) % repeatCount;
                loadLevelNo = repeatStartIndex + offset;
            }

            string path = $"Levels/Level_{loadLevelNo}";
            TextAsset levelText = Resources.Load<TextAsset>(path);

            if (levelText == null)
            {
                Debug.LogError($"Level file not found at Resources/{path}");
                return null;
            }
            Debug.Log($"Level{levelNo} Load From {path}");
            return JsonUtility.FromJson<LevelData>(levelText.text);
        }

        private IEnumerator SetupCurrentLevel()
        {
            gridManager.ClearGrid();
            slotManager.ClearSlots();
            levelData = GetLevel(GameData.CurrentLevel);
            if (levelData == null)
            {
                OnLevelFailed?.Invoke();
                yield break;
            }
            slotManager.GenerateSlotRow(levelData.emptyRow);
            gridManager.GenerateGrid(levelData);
            yield return new WaitForEndOfFrame();
            playerInputManager.UpdateLevelPreviewRenderTexture();
            gridManager.ShuffleGridItems();
            levelCompleteEffect.SetActive(false);
            gridManager.ResetCelebratedCompletedColors();

        }
        private IEnumerator StartingCurrentLevel()
        {
            GameManager.Instance?.ReportEvent(
                "LEVEL_START",
                new Dictionary<string, object>
                {
                    { "CurrentLevel", GameData.CurrentLevel }
                });
            playerInputManager.SetInputBlocked(true);
            OnLevelInit?.Invoke();
            yield return new WaitForSeconds(0.5f);
            playerInputManager.ResetToCenterAnimation(1f);
            yield return new WaitForSeconds(1f);
            OnLevelStart?.Invoke();
            tutorialManager.TryStartTutorial();
            UiManager.Instance.loadingManager.Hide();
            gridManager.LevelStartAnimation();
            yield return new WaitForSeconds(1f);
            playerInputManager.SetInputBlocked(false);
            levelStartTime = Time.realtimeSinceStartup;
            levelStartLevel = GameData.CurrentLevel;
        }
        public void CheckGameOver()
        {
            if (gridManager.IsLevelComplete())
            {
                StartCoroutine(LevelCompleted());
            }
        }
        IEnumerator LevelCompleted()
        {

            int completedLevel = GameData.CurrentLevel;
            playerInputManager.SetInputBlocked(true);
            playerInputManager.ResetCameraOnLevelComplete(1f);
            yield return new WaitForSeconds(.2f);
            levelCompleteEffect.SetActive(true);
            SoundManager.Instance.PlayConfettiBurst();
            gridManager.PlayGameCompleteAnimation();
            yield return new WaitForSeconds(1.5f);
            GameManager.Instance?.ReportEvent(
                "LEVEL_COMPLETE",
                new Dictionary<string, object>
                {
                    { "CompletedLevel", completedLevel },
                    { "NextLevel", completedLevel + 1 }
                });
            GameData.CurrentLevel++;
            SoundManager.Instance.PlayLevelCompleteSound();
            OnLevelCompleted?.Invoke();

            float totalTimeSec = Time.realtimeSinceStartup - levelStartTime;

            GameManager.Instance?.ReportEvent(
                                "LEVEL_TIME_TAKEN",
                                new Dictionary<string, object>
                                {
                                { "Level", levelStartLevel },
                                { "TimeTakenSec", Mathf.Round(totalTimeSec * 100f) / 100f } // 2 decimals
                                });
        }

    }
}

