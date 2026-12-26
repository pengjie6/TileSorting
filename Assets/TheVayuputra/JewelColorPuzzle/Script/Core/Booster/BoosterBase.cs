using UnityEngine;

namespace JewelPuzzleGame
{
    public enum BoosterType
    {
        MagicWand,
        Broom,
        Magnet 
    }

    public abstract class BoosterBase : MonoBehaviour
    {
        public BoosterType boosterType;

        protected BoosterManager manager;        
        protected LevelManager levelManager => LevelManager.Instance;
        protected SlotManager slotManager => levelManager.slotManager;
        protected GameplayManager gameplayManager => levelManager.gameplayManager;

        public virtual void Setup(BoosterManager boosterManager)
        {
            manager = boosterManager;
        }

        public abstract void StartBooster();

        protected void Complete()
        {
            manager.CompleteBooster(this);
        }

        public virtual void OnCompleted() { }
    }

}
