using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
namespace JewelPuzzleGame
{
    public class UiManager : MonoBehaviour
    {
        public static UiManager Instance { get; private set; }
        public Canvas canvas;
        public LoadingManager loadingManager;
        public HomeScreenManager homeScreenManager;
        public GamePlayUI gamePlayUI;
        public GameCompleteScreen gameCompleteScreen;
        public SettingScreen settingScreenManager;
        private LevelManager levelManager => LevelManager.Instance;
        [Header("Toast Panel")]
        public CanvasGroup toastView;
        public TextMeshProUGUI toastLbl;
        private Coroutine toastCoroutine;
        private const float toastAnimTime = .5f;
        private float lastInterstitialTime = -999f;

        public void Start()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
            loadingManager.Show();
            SetupUI();
        }
        private void SetupUI()
        {
            homeScreenManager.ClosePopup();
            settingScreenManager.ClosePopup();
            gamePlayUI.ClosePopup();
            gameCompleteScreen.ClosePopup();
            settingScreenManager.SetHomeButtonVisible(false);
            levelManager.OnLevelInit += OnLevelInit;
            levelManager.OnLevelCompleted += OnLevelComplete;
            homeScreenManager.UpdateLevelImage();
            UpdateUI();

        }
        private void UpdateUI()
        {
            homeScreenManager.UpdateUI();
        }
        private void OnLevelInit()
        {
            settingScreenManager.SetHomeButtonVisible(true);
        }
        public void OnLevelComplete()
        {
            gameCompleteScreen.OpenPopup();
            UpdateUI();
            TryShowInterstitial(GameData.CurrentLevel - 1);

        }
        public void PlayLevel()
        {
            GameManager.Instance?.ReportEvent(
                "CLICK_PLAY_LEVEL",
                new Dictionary<string, object> { { "CurrentLevel", GameData.CurrentLevel } });
            LevelManager.Instance.LoadCurrentLevel();
            loadingManager.Show();
            homeScreenManager.ClosePopup();
            gamePlayUI.OpenPopup();
        }
        public void OnBackHomeScreen()
        {
            GameManager.Instance?.ReportEvent(
                "EXIT_LEVEL_TO_HOME",
                new Dictionary<string, object> { { "CurrentLevel", GameData.CurrentLevel } });

            homeScreenManager.OpenPopup();
            gamePlayUI.ClosePopup();
            settingScreenManager.SetHomeButtonVisible(false);
        }
        public void OnClickNext()
        {
            loadingManager.Show();
            gameCompleteScreen.ClosePopup();
            gamePlayUI.ClosePopup();
            settingScreenManager.SetHomeButtonVisible(false);
            homeScreenManager.UpdateLevelImage();

        }
        public void ShowToast(string msg, float time = 2.5f, bool playSound = true)
        {
            if (toastCoroutine != null)
                StopCoroutine(toastCoroutine);
            toastCoroutine = StartCoroutine(ShowingToastAnimation(msg, time, playSound));
        }
        private IEnumerator ShowingToastAnimation(string msg, float showTime = 1.5f, bool playSound = true)
        {
            Debug.Log("Toast : " + msg);
            toastLbl.text = msg.WrapText(35);
            DOTween.Kill(toastView);
            toastView.alpha = 0;
            yield return new WaitForSecondsRealtime(.1f);
            var size = toastView.GetComponent<RectTransform>().sizeDelta;

            toastView.DOFade(1f, toastAnimTime * 0.5f).SetEase(Ease.InOutBack).SetUpdate(true); // ignore time scale
            yield return new WaitForSecondsRealtime(showTime + toastAnimTime);
            toastView.DOFade(0f, toastAnimTime * 0.5f).SetEase(Ease.InOutBack).SetUpdate(true); toastCoroutine = null;
        }
        public void HideToast(bool instant = false)
        {

            if (toastCoroutine != null)
            {
                StopCoroutine(toastCoroutine);
                toastCoroutine = null;
            }

            DOTween.Kill(toastView);

            if (instant)
            {

                toastView.alpha = 0f;
            }
            else
            {

                toastView.DOFade(0f, toastAnimTime * 0.5f)
                    .SetEase(Ease.InOutBack)
                    .SetUpdate(true);
            }
        }
        private void TryShowInterstitial(int completedLevelNo)
        {

            if (completedLevelNo <= GameData.NoInterstitialAdsFirstLevelCount)
                return;

            if (completedLevelNo % GameData.ShowInterstitialAdsPerLevelCount != 0)
                return;

            if (lastInterstitialTime > 0 &&
                Time.time - lastInterstitialTime < GameData.InterstitialCoolDownTime)
                return;

            if (AdManager.Instance == null)
                return;

            // 抖音小游戏插屏广告
            AdManager.Instance.ShowInterstitialAd();
            lastInterstitialTime = Time.time;
        }
    }
}
