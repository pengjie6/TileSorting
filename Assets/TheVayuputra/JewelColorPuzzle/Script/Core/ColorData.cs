using System;
using System.Collections.Generic;
using UnityEngine;

namespace JewelPuzzleGame
{
    [CreateAssetMenu(fileName = "ColorData", menuName = "Jewel Puzzle/Color Data")]
    public class ColorData : ScriptableObject
    {
        public Color baseColor;
        public Sprite cellSprite;
        public Sprite itemSpriteCompleted;
        public Sprite itemSpritePicked;
    }
}

