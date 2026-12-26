using System;
using System.Collections.Generic;
using UnityEngine;

namespace JewelPuzzleGame
{
    [Serializable]
    public class LevelData
    {
        public Vector2Int gridSize;

        public List<int> gridData;

        public List<int> shuffledGridData;

        public int emptyRow;
    }
}
