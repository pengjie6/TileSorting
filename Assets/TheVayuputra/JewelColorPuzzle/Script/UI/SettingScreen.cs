using System.Collections.Generic;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace JewelPuzzleGame
{
    public class SettingScreen : MonoBehaviour
    {
        [SerializeField] private VayuPopup popup;
        public Toggle musicToggle;
        public Toggle sfxToggle;
        public Toggle vibrationToggle;
        public GameObject btnHomeObject;
        [SerializeField] private TextMeshProUGUI versionText;

        void Start()
        {
            SetupUI();
        }
        private void SetupUI()
        {
            musicToggle.isOn = GameData.MusicOn.Value;
            sfxToggle.isOn = GameData.SfxOn.Value;
            vibrationToggle.isOn = GameData.VibrationOn.Value;
            musicToggle.onValueChanged.AddListener(OnMusicToggle);
            sfxToggle.onValueChanged.AddListener(OnSfxToggle);
            vibrationToggle.onValueChanged.AddListener(OnVibrationToggle);
            versionText.text = $"版本 {Application.version}";
        }
        public void OpenPopup()
        {
            if (!popup.isOpen)
                popup.Open();

        }
        public void ClosePopup()
        {
            if (popup.isOpen)
                popup.Close();
        }
        private void OnMusicToggle(bool value)
        {
            GameData.MusicOn.Value = value;
            GameManager.Instance.ReportEvent(
                "CLICK_MUSIC_TOGGLE",
                new Dictionary<string, object>() { { "MusicOn", value } }
                );
        }

        private void OnSfxToggle(bool value)
        {
            GameData.SfxOn.Value = value;
            GameManager.Instance.ReportEvent(
                "CLICK_SFX_TOGGLE",
                new Dictionary<string, object>() { { "SfxOn", value } }
                );
        }

        private void OnVibrationToggle(bool value)
        {
            GameData.VibrationOn.Value = value;
            GameManager.Instance.ReportEvent(
                "CLICK_VIBRATION_TOGGLE",
                new Dictionary<string, object>() { { "VibrationOn", value } }
                );
        }
        public void SetHomeButtonVisible(bool visible)
        {
            if (btnHomeObject != null)
            {
                btnHomeObject.SetActive(visible);
            }
        }
        public void OnClickBackHomeScreen()
        {
            ClosePopup();
            UiManager.Instance.OnBackHomeScreen();
        }
    }
}
