using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace JewelPuzzleGame
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;
        [SerializeField] private bool enableAnalyticsLog = true;
        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        public void ReportEvent(string eventName)
        {
#if UNITY_EDITOR
            if (enableAnalyticsLog)
                Debug.Log($"[Analytics] Event: {eventName}");
#endif

        }
        public void ReportEvent(string eventName, Dictionary<string, object> data)
        {
#if UNITY_EDITOR
            if (enableAnalyticsLog)
            {
                string dataLog = "";
                foreach (var pair in data)
                    dataLog += $"{pair.Key}:{pair.Value}, ";
                Debug.Log($"[Analytics] Event: {eventName} | Data: {dataLog}");
            }
#endif

        }
    }
}

