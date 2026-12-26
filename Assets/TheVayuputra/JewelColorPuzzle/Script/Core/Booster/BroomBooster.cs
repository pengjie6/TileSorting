using UnityEngine;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

namespace JewelPuzzleGame
{
    public class BroomBooster : BoosterBase
    {
        [Header("References")]
        public GameObject broomObject;
        public Animator broomAnimator;

        [Header("Offsets")]
        public Vector2 startPosOffset;
        public Vector2 endPosOffset;

        [Header("Timing")]
        public float broomMoveDuration = 1f;
        public float broomAppearDuration = 0.2f;
        public float broomStartDelay = 0.5f;
        public float broomEndDelay = 0.5f;
        public override void Setup(BoosterManager boosterManager)
        {
            base.Setup(boosterManager);

            broomObject.SetActive(false);
            broomObject.transform.localScale = Vector3.zero;
        }

        public override void StartBooster()
        {
            StartCoroutine(BroomRoutine());
        }

        private IEnumerator BroomRoutine()
        {

            Vector3 startPos = slotManager.GetFirstRawFirstCellPosition() + (Vector3)startPosOffset;
            Vector3 endPos = slotManager.GetFirstRawLastCellPosition() + (Vector3)endPosOffset;

            broomObject.SetActive(true);
            broomObject.transform.position = startPos;
            broomObject.transform.localScale = Vector3.zero;

            broomAnimator.SetBool("Moving", false);

            Tween scaleIn = broomObject.transform.DOScale(1f, broomAppearDuration).SetEase(Ease.OutBack);
            yield return scaleIn.WaitForCompletion();

            yield return new WaitForSeconds(broomStartDelay);

            broomAnimator.SetBool("Moving", true);
            SoundManager.Instance.PlayBroomBoosterSound();
            int columnCount = slotManager.columnCount;
            float stepDelay = broomMoveDuration / columnCount;

            Tween moveTween = broomObject.transform.DOMove(endPos, broomMoveDuration).SetEase(Ease.Linear);

            for (int x = 0; x < columnCount; x++)
            {
                List<GridCell> columnCells = slotManager.GetColumnCells(x);

                for (int i = 0; i < columnCells.Count; i++)
                {
                    gameplayManager.SetSlotCellItem(columnCells[i]);
                }

                yield return new WaitForSeconds(stepDelay);
            }

            broomAnimator.SetBool("Moving", false);

            yield return new WaitForSeconds(broomEndDelay);

            Tween scaleOut = broomObject.transform.DOScale(0f, broomAppearDuration).SetEase(Ease.InBack);
            yield return scaleOut.WaitForCompletion();

            broomObject.SetActive(false);
            Complete();
        }
    }
}
