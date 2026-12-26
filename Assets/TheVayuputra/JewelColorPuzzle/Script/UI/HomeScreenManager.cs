using System.Collections;
using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace JewelPuzzleGame
{
    public class HomeScreenManager : MonoBehaviour
    {
        [SerializeField] private VayuPopup popup;
        public TextMeshProUGUI levelText
        ;
        public RawImage levelImage;
        public void Start()
        {
            levelImage.texture = LevelManager.Instance.playerInputManager.GetLevelPreviewRenderTexture();
        }
        public void UpdateUI()
        {
            levelText.text = $"幻境 {GameData.CurrentLevel}";
        }
        public void UpdateLevelImage()
        {
            StartCoroutine(UpdateCurrentLevel());
        }
        IEnumerator UpdateCurrentLevel()
        {
            yield return new WaitForSeconds(0.5f);
            LevelManager.Instance.SetupLevel();
            yield return new WaitForSeconds(0.5f);
            if (GameData.IsFirstOpen)
            {
                UiManager.Instance.PlayLevel();
            }
            else
            {
                UiManager.Instance.loadingManager.Hide();
                OpenPopup();
            }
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
    }
}
