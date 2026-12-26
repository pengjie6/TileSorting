using TheVayuputra.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace JewelPuzzleGame
{
    public class GameCompleteScreen : MonoBehaviour
    {
        [SerializeField] private VayuPopup popup;
        public RawImage levelImage;
        void Start()
        {
            levelImage.texture = LevelManager.Instance.playerInputManager.GetLevelPreviewRenderTexture();
        }

        public void ClickOnNext()
        {
            UiManager.Instance.OnClickNext();
        }
        public void OpenPopup()
        {
            if (!popup.isOpen)
            {
                popup.Open();
            }

        }
        public void ClosePopup()
        {
            if (popup.isOpen)
                popup.Close();
        }
    }
}
