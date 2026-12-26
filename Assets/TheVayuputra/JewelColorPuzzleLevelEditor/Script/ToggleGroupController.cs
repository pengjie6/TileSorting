using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace JewelColorPuzzleLevelEditor
{
    [RequireComponent(typeof(ToggleGroup))]
    public class ToggleGroupController : MonoBehaviour
    {
        [SerializeField] private ToggleGroup toggleGroup;
        private List<Toggle> toggles = new List<Toggle>();

        public Action<int> onSelectToggle;

        private void OnValidate()
        {
            toggleGroup = GetComponent<ToggleGroup>();
        }

        public void Setup(List<Toggle> allToggle, int currentSelectedIndex, Action<int> onSelect)
        {
            toggles = allToggle;
            onSelectToggle = onSelect;

            for (int i = 0; i < toggles.Count; i++)
            {
                int index = i;

                toggles[i].group = toggleGroup;

                toggles[i].onValueChanged.RemoveAllListeners();

                toggles[i].onValueChanged.AddListener((isOn) =>
                {
                    if (isOn)
                    {
                        onSelectToggle?.Invoke(index);
                    }
                });
            }

            SetSelectedToggle(currentSelectedIndex);

            ForceRefreshAllToggles();
        }

        public void SetSelectedToggle(int index)
        {
            if (index < 0 || index >= toggles.Count)
            {
                Debug.LogWarning("Index out of range");
                return;
            }

            toggles[index].isOn = true;
        }

        private void ForceRefreshAllToggles()
        {
            for (int i = 0; i < toggles.Count; i++)
            {
                var toggle =toggles[i];

                bool current = toggle.isOn;
                toggle.isOn = !current;
                toggle.isOn = current;

                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    toggle.GetComponent<RectTransform>()
                );
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(
                toggleGroup.GetComponent<RectTransform>()
            );
        }
    }
}