using System.Collections.Generic;
using Coffee.UIExtensions;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace JewelPuzzleGame
{
    public class TutorialManager : MonoBehaviour
    {
        public enum TutorialStep
        {
            None = 0,
            Step1_SelectRedFromGrid = 1,
            Step2_PlaceRedToSlot = 2,
            Step3_SelectBlackFromGrid = 3,
            Step4_PlaceBlackToGrid = 4,
            Step5_SelectRedFromSlot = 5,
            Step6_PlaceRedToGrid = 6,
            Completed = 99
        }
        [Header("Tutorial")]
        public RectTransform tutorialHand;
        public Image tutorialHandImage;
        public Sprite tutorialHandSprite_Up;
        public Sprite tutorialHandSprite_Down;
        [Header("Tutorial State")]
        [SerializeField] private TutorialStep currentStep = TutorialStep.None;
        [SerializeField] private bool isTutorialRunning = false;
        [Header("Tutorial UI")]
        [SerializeField] private GameObject tutorialUiObject;
        [SerializeField] private TextMeshProUGUI tutorialStepText;
        public bool IsTutorialRunning => isTutorialRunning;
        public TutorialStep CurrentStep => currentStep;
        private Sequence handTapSequence;
        [Header("Tutorial Colors")]
        private int Color_Red = 3;
        private int Color_Black = 11;
        private Camera MainCam => LevelManager.Instance.playerInputManager.mainCamera;
        private Camera SlotCam => LevelManager.Instance.playerInputManager.slotCamera;
        private bool ShouldStartTutorial()
        {
            return GameData.CurrentLevel == 1 && GameData.IsFirstOpen;
        }
        void Start()
        {
            tutorialHand.gameObject.SetActive(false);
            tutorialUiObject.SetActive(false);
        }
        public void StartTutorial()
        {
            if (isTutorialRunning)
                return;

            isTutorialRunning = true;
            if (tutorialHand != null)
                tutorialHand.gameObject.SetActive(true);
            GoToStep(TutorialStep.Step1_SelectRedFromGrid);
            tutorialUiObject.SetActive(true);
            Debug.Log("Tutorial flow started.");
        }

        private void GoToStep(TutorialStep step)
        {
            currentStep = step;
            Debug.Log($"Tutorial step changed: {currentStep}");
            if (currentStep == TutorialStep.Completed)
            {
                CompleteTutorial();
                return;
            }
            RefreshStepVisuals();
        }

        public void TryStartTutorial()
        {
            if (!ShouldStartTutorial())
            {
                CompleteTutorial();
                return;
            }
            StartTutorial();
            Debug.Log("Tutorial started for Level 1 (first open).");
        }

        private string GetStepMessage(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Step1_SelectRedFromGrid: return "点击位置错误的幻彩方块";
                case TutorialStep.Step2_PlaceRedToSlot: return "把它们放入底部棱晶槽";
                case TutorialStep.Step3_SelectBlackFromGrid: return "选出一组暗影方块";
                case TutorialStep.Step4_PlaceBlackToGrid: return "把它们放进暗影格";
                case TutorialStep.Step5_SelectRedFromSlot: return "从棱晶槽取出绯红方块";
                case TutorialStep.Step6_PlaceRedToGrid: return "把方块移回幻境格";
                default: return string.Empty;
            }
        }
        private void RefreshStepVisuals()
        {
            if (tutorialStepText != null)
                tutorialStepText.text = GetStepMessage(currentStep);

            if (TryGetHandTargetWorld(currentStep, out Vector3 worldPos))
            {
                SetHandUIFromWorld(worldPos);
                PlayTapHandAnimation();
            }
        }
        private void SetHandUIFromWorld(Vector3 worldPos)
        {
            RectTransform handRect = tutorialHand;
            if (handRect == null) return;

            RectTransform parentRect = handRect.parent as RectTransform;
            if (parentRect == null) return;

            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(MainCam, worldPos);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                screenPos,
                null, // Screen Space Overlay
                out Vector2 localPos
            );

            handRect.anchoredPosition = localPos;
        }
        private void SetHandDown(bool isDown = false)
        {
            if (isDown)
                tutorialHandImage.sprite = tutorialHandSprite_Down;
            else
                tutorialHandImage.sprite = tutorialHandSprite_Up;
        }
        private bool TryGetHandTargetWorld(TutorialStep step, out Vector3 worldPos)
        {
            worldPos = Vector3.zero;

            GridCell cell = null;

            switch (step)
            {
                case TutorialStep.Step1_SelectRedFromGrid:
                    cell = FindGridItemByTargetColor(Color_Red); // red target row in your Level_1
                    break;

                case TutorialStep.Step2_PlaceRedToSlot:
                    cell = FindFirstEmptySlotCell();
                    break;

                case TutorialStep.Step3_SelectBlackFromGrid:
                    cell = FindGridItemByTargetColor(Color_Black); // black target row in your Level_1
                    break;

                case TutorialStep.Step4_PlaceBlackToGrid:
                    cell = FindFirstEmptyGridCellByTargetColor(Color_Black);
                    break;

                case TutorialStep.Step5_SelectRedFromSlot:
                    cell = FindSlotCellWithItemColor(Color_Red);
                    break;

                case TutorialStep.Step6_PlaceRedToGrid:
                    cell = FindFirstEmptyGridCellByTargetColor(Color_Red);
                    break;
            }

            if (cell == null) return false;
            worldPos = ConvertTargetToHandWorld(cell.transform.position, cell.isSlot);
            return true;
        }

        private GridCell FindGridItemByTargetColor(int targetColorId)
        {
            var gm = LevelManager.Instance.gridManager;
            for (int x = 0; x < gm.gridWidth; x++)
            {
                for (int y = 0; y < gm.gridHeight; y++)
                {
                    GridCell c = gm.GetCell(x, y);
                    if (c == null || !c.isGrid || c.isEmpty) continue;
                    if (c.GetItem().colorId == targetColorId) return c;
                }
            }
            return null;
        }

        private GridCell FindFirstEmptyGridCellByTargetColor(int targetColorId)
        {
            var gm = LevelManager.Instance.gridManager;
            for (int x = 0; x < gm.gridWidth; x++)
            {
                for (int y = 0; y < gm.gridHeight; y++)
                {
                    GridCell c = gm.GetCell(x, y);
                    if (c == null || !c.isGrid) continue;
                    if (c.colorId == targetColorId && c.isEmpty) return c;
                }
            }
            return null;
        }

        private GridCell FindFirstEmptySlotCell()
        {
            List<GridCell> slotCells = LevelManager.Instance.slotManager.GetCells();
            for (int i = 0; i < slotCells.Count; i++)
            {
                if (slotCells[i] != null && slotCells[i].isSlot && slotCells[i].isEmpty)
                    return slotCells[i];
            }
            return null;
        }

        private GridCell FindSlotCellWithItemColor(int itemColorId)
        {
            List<GridCell> slotCells = LevelManager.Instance.slotManager.GetCells();
            for (int i = 0; i < slotCells.Count; i++)
            {
                GridCell c = slotCells[i];
                if (c == null || !c.isSlot || c.isEmpty) continue;
                if (c.GetItem().colorId == itemColorId) return c;
            }
            return null;
        }
        public bool CanTapCell(GridCell cell)
        {
            if (!isTutorialRunning) return true;
            if (cell == null) return false;

            switch (currentStep)
            {
                case TutorialStep.Step1_SelectRedFromGrid:
                    return cell.isGrid && cell.canSelectCell && !cell.isEmpty && cell.GetItem().colorId == Color_Red;

                case TutorialStep.Step2_PlaceRedToSlot:
                    return cell.isSlot && cell.isEmpty;

                case TutorialStep.Step3_SelectBlackFromGrid:
                    return cell.isGrid && cell.canSelectCell && !cell.isEmpty && cell.GetItem().colorId == Color_Black;

                case TutorialStep.Step4_PlaceBlackToGrid:
                    return cell.isGrid && cell.isEmpty && cell.colorId == Color_Black;

                case TutorialStep.Step5_SelectRedFromSlot:
                    return cell.isSlot && !cell.isEmpty && cell.GetItem().colorId == Color_Red;

                case TutorialStep.Step6_PlaceRedToGrid:
                    return cell.isGrid && cell.isEmpty && cell.colorId == Color_Red;

                default:
                    return true;
            }
        }

        public void NotifySelection(GridCell selectedCell)
        {
            if (!isTutorialRunning || selectedCell == null) return;
            if (currentStep == TutorialStep.Step1_SelectRedFromGrid && selectedCell.isGrid && selectedCell.GetItem().colorId == Color_Red)
            {
                GoToStep(TutorialStep.Step2_PlaceRedToSlot);
                return;
            }

            if (currentStep == TutorialStep.Step3_SelectBlackFromGrid && selectedCell.isGrid && selectedCell.GetItem().colorId == Color_Black)
            {
                GoToStep(TutorialStep.Step4_PlaceBlackToGrid);
                return;
            }

            if (currentStep == TutorialStep.Step5_SelectRedFromSlot && selectedCell.isSlot && selectedCell.GetItem().colorId == Color_Red)
            {
                GoToStep(TutorialStep.Step6_PlaceRedToGrid);
                return;
            }
        }

        public void NotifyPlaced(int movedCount)
        {
            if (!isTutorialRunning || movedCount <= 0) return;

            if (TryGetHandTargetWorld(currentStep, out Vector3 p))
            {
                if (tutorialHand != null)
                    tutorialHand.position = p;
            }

            if (currentStep == TutorialStep.Step2_PlaceRedToSlot)
            {
                GoToStep(TutorialStep.Step3_SelectBlackFromGrid);
                return;
            }

            if (currentStep == TutorialStep.Step4_PlaceBlackToGrid)
            {
                GoToStep(TutorialStep.Step5_SelectRedFromSlot);
                return;
            }

            if (currentStep == TutorialStep.Step6_PlaceRedToGrid)
            {
                GoToStep(TutorialStep.Completed);
                return;
            }
        }
        private void PlayTapHandAnimation()
        {
            if (tutorialHand == null) return;
            handTapSequence?.Kill();
            Vector3 startPos = tutorialHand.position;
            Vector3 tapPos = startPos + new Vector3(0f, -0.15f, 0f);
            Vector3 startScale = tutorialHand.localScale;

            handTapSequence = DOTween.Sequence();

            handTapSequence.AppendCallback(() =>
            {
                SetHandDown(true);

            });
            handTapSequence.Append(
                tutorialHand.DOMove(tapPos, 0.2f).SetEase(Ease.InOutQuad) // ⬅ slower
            );
            handTapSequence.Join(
                tutorialHand.DOScale(startScale * 0.9f, 0.2f).SetEase(Ease.InOutQuad)
            );

            handTapSequence.AppendInterval(0.15f);

            handTapSequence.AppendCallback(() => SetHandDown(false));
            handTapSequence.Append(
                tutorialHand.DOMove(startPos, 0.25f).SetEase(Ease.OutBack) // ⬅ slower up
            );
            handTapSequence.Join(
                tutorialHand.DOScale(startScale, 0.25f).SetEase(Ease.OutBack)
            );

            handTapSequence.AppendInterval(0.4f);

            handTapSequence.SetLoops(-1, LoopType.Restart);
        }

        public void CompleteTutorial()
        {
            isTutorialRunning = false;
            currentStep = TutorialStep.Completed;
            GameData.IsFirstOpen = false;
            tutorialHand.gameObject.SetActive(false);
            handTapSequence?.Kill();
            tutorialUiObject.SetActive(false);

            if (tutorialStepText != null)
                tutorialStepText.text = string.Empty;
        }
        private Vector3 ConvertTargetToHandWorld(Vector3 targetWorld, bool isSlotTarget)
        {
            Camera fromCam = isSlotTarget ? SlotCam : MainCam;
            Camera toCam = MainCam; // hand is shown in main camera space

            Vector3 vp = fromCam.WorldToViewportPoint(targetWorld);
            Vector3 world = toCam.ViewportToWorldPoint(vp);
            world.z = tutorialHand.position.z;
            return world;
        }
    }
}

