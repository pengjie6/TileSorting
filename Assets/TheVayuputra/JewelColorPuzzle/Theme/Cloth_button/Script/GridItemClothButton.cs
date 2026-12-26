using UnityEngine;
using DG.Tweening;
namespace JewelPuzzleGame
{
    public class GridItemClothButton : GridItem
    {
        public override void PlayRightPlacedEffect()
        {
            starEffect.Play();
            PlaySineEffect();
            spriteRenderer.transform
                            .DOScale(1.2f, 0.15f)   // scale up
                            .SetEase(Ease.OutSine)
                            .OnComplete(() =>
                            {
                                spriteRenderer.transform
                                    .DOScale(1f, 0.15f)   // scale back to normal
                                    .SetEase(Ease.InSine);
                            });
        }
    }
}