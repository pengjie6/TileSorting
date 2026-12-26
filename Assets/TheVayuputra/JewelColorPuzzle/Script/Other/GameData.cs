using UnityEngine;
using UnityEngine.Rendering;
using TheVayuputra.Core;
using System.Collections.Generic;
namespace JewelPuzzleGame
{
    public class GameData
    {

        private const string SAVE_PREFIX = "JewelPuzzleGame_";

        public const int MagicWandUnlockLevel = 2; // 2ed level 
        public const int BroomUnlockLevel = 2; // 2ed level 
        public const int MagnetUnlockLevel = 2; // 2ed level 
        public static readonly List<int> FreeExtraRawForFirstLevels = new List<int> { 2, 3 }; // 2ed level         
        public static int NoInterstitialAdsFirstLevelCount = 10; // 10 - First 10 level completed ads not show
        public static int ShowInterstitialAdsPerLevelCount = 2; // after no ads it show every 1 game
        public static int InterstitialCoolDownTime = 90; // 90 seconds cool down between interstitial
        public static bool IsFreeExtraRawCurrentLevel => FreeExtraRawForFirstLevels.Contains(CurrentLevel);
        public static int CurrentLevel
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}CurrentLevel", 1);
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}CurrentLevel", value);
                if (CurrentLevel - 1 > CompletedLevel)
                    CompletedLevel = value - 1;
            }
        }
        public static int CompletedLevel
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}CompletedLevel", 1);
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}CompletedLevel", value);
            }
        }
        public static ObservableValue<bool> MusicOn = new ObservableValue<bool>(SavedMusicOn, v => SavedMusicOn = v);
        public static ObservableValue<bool> SfxOn = new ObservableValue<bool>(SavedSfxOn, v => SavedSfxOn = v);
        public static ObservableValue<bool> VibrationOn = new ObservableValue<bool>(SavedVibrationOn, v => SavedVibrationOn = v);
        public static ObservableValue<int> MagicWandCount = new ObservableValue<int>(SavedMagicWandCount, (v) => SavedMagicWandCount = v);
        public static ObservableValue<int> BroomCount = new ObservableValue<int>(SavedBroomCount, (v) => SavedBroomCount = v);
        public static ObservableValue<int> MagnetCount = new ObservableValue<int>(SavedMagnetCount, (v) => SavedMagnetCount = v);
        private static bool SavedMusicOn
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}MusicOn", 1) == 1;
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}MusicOn", value ? 1 : 0);
            }
        }
        private static bool SavedSfxOn
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}SfxOn", 1) == 1;
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}SfxOn", value ? 1 : 0);
            }
        }

        private static bool SavedVibrationOn
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}VibrationOn", 1) == 1;
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}VibrationOn", value ? 1 : 0);
            }
        }

        private static int SavedMagicWandCount
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}SavedMagicWandCount", 3);
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}SavedMagicWandCount", value);
            }
        }
        private static int SavedBroomCount
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}SavedBroomCount", 3);
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}SavedBroomCount", value);
            }
        }
        private static int SavedMagnetCount
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}SavedMagnetCount", 3);
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}SavedMagnetCount", value);
            }
        }
        public static bool IsFirstOpen
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}IsFirstOpen", 1) == 1;
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}IsFirstOpen", value ? 1 : 0);
            }
        }
    }
}
