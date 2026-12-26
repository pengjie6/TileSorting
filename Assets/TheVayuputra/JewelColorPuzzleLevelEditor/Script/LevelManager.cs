using UnityEngine;
using System.IO;
using System.Collections;
using TMPro;
using DG.Tweening;
using UnityEditor;
using JewelPuzzleGame;
using System.Collections.Generic;
using System.Linq;
using System;

namespace JewelColorPuzzleLevelEditor
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance;

        [Header("Reference")]
        public GridManager gridManager;

        [Header("UI")]
        public GameObject loadingObject;

        [Header("Toast UI")]
        public CanvasGroup toastCanvasGroup;
        public TextMeshProUGUI toastText;

        [Header("Level Name")]
        public TextMeshProUGUI levelNameText;
        [SerializeField]private bool saveCompletedScreenshot=false;
        [SerializeField]private bool saveShuffledScreenshot=false;

        private Tween toastTween;

        private string currentLevelPath = "";
        private List<string> levelFilePaths = new List<string>();
        private const string LEVEL_FOLDER_PATH = "Assets/TheVayuputra/JewelColorPuzzle/Resources/Levels";
        private void Awake()
        {
            Instance = this;

            if (toastCanvasGroup != null)
                toastCanvasGroup.alpha = 0;

            SetLoading(false);
            OnClick_NextLevel();
        }
        void LoadAllLevelFiles()
        {
            if (!Directory.Exists(LEVEL_FOLDER_PATH))
            {
                Debug.LogError("Level folder not found!");
                return;
            }

            levelFilePaths = Directory
                .GetFiles(LEVEL_FOLDER_PATH, "*.json")
                .OrderBy(f => ExtractNumber(f)) // optional but recommended
                .ToList();
        }
        int ExtractNumber(string path)
        {
            string fileName = Path.GetFileNameWithoutExtension(path);
            string number = new string(fileName.Where(char.IsDigit).ToArray());

            return int.TryParse(number, out int result) ? result : 0;
        }
       
        public void OnClick_NewLevel()
        {
            gridManager.GenerateGrid(10, 10);

            currentLevelPath = "";
            SetLevelName("Untitled");

            ShowToastMessage("新幻境已创建", 2f);
        } 
        public void OnClick_NextLevel()
        {
            LoadAllLevelFiles();
            int index=levelFilePaths.FindIndex(x=>x.Equals(currentLevelPath));
            index = (index+1)%levelFilePaths.Count;
            StartCoroutine(OpenLevelCoroutine(levelFilePaths[index]));
        }
        public void OnClick_PreLevel()
        {
            LoadAllLevelFiles();
            int index=levelFilePaths.FindIndex(x=>x.Equals(currentLevelPath));
            if(index<=0)
            {
                index=levelFilePaths.Count-1;
            }
            else
            {                
                index = index-1;
            }
            StartCoroutine(OpenLevelCoroutine(levelFilePaths[index]));
        }
        public void OnClick_OpenLevel()
        {
#if UNITY_EDITOR
            string path = EditorUtility.OpenFilePanel("Open Level", "", "json");

            if (string.IsNullOrEmpty(path))
                return;

            StartCoroutine(OpenLevelCoroutine(path));
#endif
        }

        private IEnumerator OpenLevelCoroutine(string path)
        {
            SetLoading(true);

            yield return null;

            if (!File.Exists(path))
            {
                ShowToastMessage("文件未找到！", 2f);
                SetLoading(false);
                yield break;
            }

            string json = File.ReadAllText(path);
            LevelData data = JsonUtility.FromJson<LevelData>(json);

            gridManager.LoadLevel(data);

            currentLevelPath = path;
            SetLevelName(Path.GetFileNameWithoutExtension(path));

            ShowToastMessage("幻境已加载", 2f);

            yield return null;

            SetLoading(false);
        }

        public void OnClick_SaveLevel()
        {
            gridManager.CheckLevelValidation();

            if (!gridManager.isValidLevel)
            {
                ShowToastMessage("幻境无效！保存前请先修复。");
                return;
            }

            #if UNITY_EDITOR
                        string path = currentLevelPath;

                        if (string.IsNullOrEmpty(path))
                        {
                            path = EditorUtility.SaveFilePanel("Save Level", "", "Level_", "json");

                            if (string.IsNullOrEmpty(path))
                                return;
                        }

                        StartCoroutine(SaveLevelCoroutine(path));
            #endif
        }
        private IEnumerator SaveLevelCoroutine(string path)
        {
            SetLoading(true);
            yield return null;
            LevelData data = gridManager.GetLevelData();
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(path, json);
            currentLevelPath = path;
            SetLevelName(Path.GetFileNameWithoutExtension(path));
            yield return null;
            SetLoading(false);
            yield return new WaitForEndOfFrame();


            if(saveCompletedScreenshot)
            {                
                yield return null;
                gridManager.OnClick_UpdateLevelView(false);
                yield return new WaitForEndOfFrame();
                string screenShotPath=path.Replace(".json","_complete.jpg");
                ScreenCapture.CaptureScreenshot(screenShotPath);
            }

            if(saveShuffledScreenshot)
            {                
                yield return null;
                gridManager.OnClick_UpdateLevelView(true);              
                yield return new WaitForEndOfFrame();
                string screenShotPath=path.Replace(".json","_shuffle.jpg");
                ScreenCapture.CaptureScreenshot(screenShotPath);
                gridManager.OnClick_UpdateLevelView(false);   
            }       

            
            ShowToastMessage("幻境已保存", 2f);

        }

        private void SetLevelName(string name)
        {
            if (levelNameText != null)
                levelNameText.text = name;
        }

        public void SetLoading(bool b)
        {
            if (loadingObject != null)
                loadingObject.SetActive(b);
        }

        public void ShowToastMessage(string msg, float time=3)
        {
            if (toastCanvasGroup == null || toastText == null)
                return;

            if (toastTween != null && toastTween.IsActive())
                toastTween.Kill();

            toastText.text = msg;

            toastCanvasGroup.alpha = 1;

            toastTween = DOVirtual.DelayedCall(time, () =>
            {
                toastCanvasGroup.DOFade(0, 0.3f);
            });
        }
    }
}
