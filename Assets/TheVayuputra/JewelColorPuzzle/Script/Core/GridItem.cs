using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

namespace JewelPuzzleGame
{
    public class GridItem : MonoBehaviour
    {
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected SortingGroup sortingGroup;
        [SerializeField] protected ParticleSystem starEffect;
        protected Material mat;
        protected Tween sineTween;
        public int colorId;

        protected GridCell gridCell;

        public virtual void Setup(int colorId)
        {
            this.colorId = colorId;
            sortingGroup.sortingOrder = LevelManager.GridItemSortingOrder;
            mat = spriteRenderer.material;
            UpdateVisual();
        }
        private Tween moveTween;
        public virtual void SetInGridCell(GridCell targetCell, bool withAnim)
        {
            if (targetCell == null) return;

            this.gridCell = targetCell;

            if (targetCell.isGrid)
                LevelManager.Instance.playerInputManager.UpdateItemToGridCamera(this);
            else
                LevelManager.Instance.playerInputManager.UpdateItemToSlotCamera(this);

            if (moveTween != null && moveTween.IsActive())
                moveTween.Kill();

            transform.SetParent(targetCell.itemParent);

            if (withAnim)
            {
                Sequence seq = DOTween.Sequence();
                seq.Append(transform.DOLocalMove(Vector3.zero, 0.15f).SetEase(Ease.OutQuad));
                seq.Join(transform.DOScale(Vector3.one, 0.15f));
                seq.OnComplete(() =>
                {
                    transform.localPosition = Vector3.zero;
                    transform.localScale = Vector3.one;
                    UpdateVisual();
                });
                moveTween = seq;
            }
            else
            {
                transform.localPosition = Vector3.zero;
                transform.localScale = Vector3.one;
                UpdateVisual();
                moveTween = null;
            }
        }

        public virtual GridCell GetGridCell()
        {
            return gridCell;
        }

        protected virtual void UpdateVisual()
        {
            if (gridCell == null) return;

            var colorData = LevelManager.Instance.themeSetting.GetColorData(colorId);
            if (colorData == null) return;

            bool isCorrect = gridCell.colorId == colorId;

            spriteRenderer.sprite = isCorrect
                ? colorData.itemSpriteCompleted
                : colorData.itemSpritePicked;

            if (isCorrect)
            {
                PlayRightPlacedEffect();
            }
        }
        [ContextMenu("Test Right Effect")]
        public virtual void PlayRightPlacedEffect()
        {
            starEffect.Play();
            PlaySineEffect();

        }
        public virtual void PlaySineEffect(float delay = 0f, bool loop = false)
        {
            TweenSineEffect(delay, loop);
        }
        protected virtual void TweenSineEffect(float delay = 0.4f, bool loop = false, float duration = 0.5f)
        {
            StopSineEffect(); // prevent stacking
            float currentValue = 0f;
            sineTween = DOTween.To(() => currentValue, x => currentValue = x, 1, duration)
                .SetEase(Ease.InOutSine)
                .SetDelay(delay)
                .OnUpdate(() =>
                {
                    mat.SetFloat("_shineValue", currentValue);
                });
            if (loop)
            {
                sineTween.SetLoops(-1, LoopType.Yoyo); // infinite loop
            }
            else
            {
                sineTween.OnComplete(() =>
                        {
                            mat.SetFloat("_shineValue", 1f);
                        });
            }
        }
        public virtual void StopSineEffect()
        {
            if (sineTween != null && sineTween.IsActive())
            {
                sineTween.Kill();
                sineTween = null;
            }
            mat.SetFloat("_shineValue", 0f);
        }
    }
}

