using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

namespace JewelPuzzleGame
{
    public class GridItemFlower : GridItem
    {
        public override void PlayRightPlacedEffect()
        {
            starEffect.Play();
            PlaySineEffect();
            spriteRenderer.transform.DORotate(new Vector3(0, 0, -360f), 0.3f, RotateMode.FastBeyond360).SetEase(Ease.InOutSine);
        }
    }
}

