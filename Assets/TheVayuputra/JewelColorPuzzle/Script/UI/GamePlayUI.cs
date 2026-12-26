using DG.Tweening;
using System.Collections.Generic;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JewelPuzzleGame
{
    public class GamePlayUI : MonoBehaviour
    {
        [Header("Common UI")]
        [SerializeField] private VayuPopup popup;
        [SerializeField] private Slider zoomSlider;
        [SerializeField] private Button btnRecenter;
        [SerializeField] private Button btnAddExtraRaw;
        [SerializeField] private GameObject btnAddExtraFree;
        [SerializeField] private GameObject btnAddExtraWithAds;

        [Header("Boosters")]
        [SerializeField] private BoosterUIData magicWandUI;
        [SerializeField] private BoosterUIData broomUI;
        [SerializeField] private BoosterUIData magnetUI;

        private LevelManager levelManager => LevelManager.Instance;

        void Start()
        {
            SetupUI();
        }
        public void SetupUI()
        {
            levelManager.playerInputManager.SetupZoomSlider(zoomSlider);

            levelManager.playerInputManager.enableResetCameraUI.AddListener(HandleResetCameraButton);
            btnRecenter.onClick.RemoveAllListeners();
            btnRecenter.onClick.AddListener(ResetCameraToCenter);

            levelManager.slotManager.canAddExtraRaw.AddListener(HandleAddExtraRawButton);
            btnAddExtraRaw.onClick.RemoveAllListeners();
            btnAddExtraRaw.onClick.AddListener(AddExtraRaw);

            levelManager.boosterManager.onBoosterStart.AddListener(OnBoosterStart);
            levelManager.boosterManager.onBoosterCompleted.AddListener(OnBoosterCompleted);

            popup.SetToClose();

            magicWandUI.Setup(levelManager, GameData.MagicWandCount, GameData.MagicWandUnlockLevel);
            broomUI.Setup(levelManager, GameData.BroomCount, GameData.BroomUnlockLevel);
            magnetUI.Setup(levelManager, GameData.MagnetCount, GameData.MagnetUnlockLevel);
        }
        public void OpenPopup()
        {
            UpdateUI();
            popup.Open();
        }
        public void ClosePopup()
        {
            popup.Close();
        }
        public void UpdateUI()
        {
            magicWandUI.UpdateUI();
            broomUI.UpdateUI();
            magnetUI.UpdateUI();
        }

        private void ResetCameraToCenter()
        {
            HandleResetCameraButton(false);
            levelManager.playerInputManager.ResetToCenterAnimation(.5f);
        }
        private void AddExtraRaw()
        {
            if (GameData.IsFreeExtraRawCurrentLevel)
            {
                levelManager.slotManager.AddExtraRow();
            }
            else
            {
                // 抖音激励视频广告：成功回调发放奖励，失败回调提示
                AdManager.Instance?.ShowRewardedVideoAd(() =>
                {
                    levelManager.slotManager.AddExtraRow();
                    UiManager.Instance.ShowToast("广告已观看，奖励领取成功！");
                }, (failReason) =>
                {
                    UiManager.Instance.ShowToast("暂无可用广告");
                });
            }
        }
        private void HandleAddExtraRawButton(bool value)
        {
            DOTween.Kill(btnAddExtraRaw.gameObject);

            btnAddExtraFree.SetActive(GameData.IsFreeExtraRawCurrentLevel);
            btnAddExtraWithAds.SetActive(!GameData.IsFreeExtraRawCurrentLevel);
            if (value)
            {
                btnAddExtraRaw.transform.localScale = Vector3.zero;
                btnAddExtraRaw.transform.DOScale(Vector3.one, 0.25f);
            }
            else
            {
                btnAddExtraRaw.transform.DOScale(Vector3.zero, 0.25f);
            }
        }
        private void HandleResetCameraButton(bool value)
        {
            DOTween.Kill(btnRecenter.gameObject);

            if (value)
            {
                btnRecenter.transform.localScale = Vector3.zero;
                btnRecenter.transform.DOScale(Vector3.one, 0.25f);
            }
            else
            {
                btnRecenter.transform.DOScale(Vector3.zero, 0.25f);
            }
        }

        private void OnBoosterStart(BoosterBase booster)
        {
            popup.SetToClose();
            GetBoosterUI(booster.boosterType)?.OnBoosterStart();
        }

        private void OnBoosterCompleted(BoosterBase booster)
        {
            GetBoosterUI(booster.boosterType)?.OnBoosterComplete();
            OpenPopup();
        }
        private BoosterUIData GetBoosterUI(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.MagicWand: return magicWandUI;
                case BoosterType.Broom: return broomUI;
                case BoosterType.Magnet: return magnetUI;
            }
            return null;
        }
        [System.Serializable]
        public class BoosterUIData
        {
            public BoosterType boosterType;

            [Header("UI")]
            public Button button;
            public GameObject lockObject;
            public TextMeshProUGUI lockText;

            public GameObject countObject;
            public GameObject adsObject;
            public TextMeshProUGUI countText;

            public VayuPopup popup;

            private LevelManager levelManager;
            private ObservableValue<int> countProperty;
            private int unlockLevel;

            public void Setup(LevelManager levelManager, ObservableValue<int> countProperty, int unlockLevel)
            {
                this.levelManager = levelManager;
                this.countProperty = countProperty;
                this.unlockLevel = unlockLevel;

                popup.SetToClose();

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(OnClick);

                countProperty.AddListener((i) => UpdateUI());

            }

            public void UpdateUI()
            {
                int count = countProperty.Value;

                if (GameData.CurrentLevel >= unlockLevel)
                {
                    button.interactable = true;
                    lockObject.SetActive(false);

                    if (count > 0)
                    {
                        countObject.SetActive(true);
                        adsObject.SetActive(false);
                        countText.text = $"{count}";
                    }
                    else
                    {
                        adsObject.SetActive(true);
                        countObject.SetActive(false);
                    }
                }
                else
                {
                    lockObject.SetActive(true);
                    lockText.text = $"幻境 {unlockLevel}";

                    button.interactable = false;
                    countObject.SetActive(false);
                    adsObject.SetActive(false);
                }
            }

            private void OnClick()
            {
                if (levelManager.playerInputManager.isInputBlocked)
                {
                    return;
                }
                if (boosterType == BoosterType.Broom)
                {
                    if (levelManager.slotManager.IsAllSlotsEmpty())
                    {
                        UiManager.Instance.ShowToast("棱晶槽里没有方块可清除！");
                        return;
                    }
                }
                if (countProperty.Value > 0)
                {
                    countProperty.Value--;
                    levelManager.boosterManager.StartBooster(boosterType);
                }
                else
                {
                    // 抖音激励视频广告：成功回调发放奖励，失败回调提示
                    AdManager.Instance?.ShowRewardedVideoAd(() =>
                    {
                        countProperty.Value++;
                        UiManager.Instance.ShowToast("广告已观看，奖励领取成功！");
                    }, (failReason) =>
                    {
                        UiManager.Instance.ShowToast("暂无可用广告");
                    });
                }
            }

            public void OnBoosterStart()
            {
                popup.Open();
            }

            public void OnBoosterComplete()
            {
                popup.Close();
            }
        }
    }
}

