using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JewelPuzzleGame
{
    public class MagnetBooster : BoosterBase
    {
        [Header("Config")]
        public const int powerSize = 12; // number of cells to fix

        private GridManager gridManager;

        public override void Setup(BoosterManager boosterManager)
        {
            base.Setup(boosterManager);
            gridManager = levelManager.gridManager;
        }

        public override void StartBooster()
        {
            StartCoroutine(MagnetRoutine());
        }

        private IEnumerator MagnetRoutine()
        {
            yield return new WaitForSeconds(0.3f);
            SoundManager.Instance.PlayMagnetBoosterSound();
            gameplayManager.FixIncorrectCells(powerSize, Complete);
        }
    }
}
