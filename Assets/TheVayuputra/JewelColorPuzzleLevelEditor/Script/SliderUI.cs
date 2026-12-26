using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JewelColorPuzzleLevelEditor
{
    public class SliderUI : MonoBehaviour
    {
       [Header("UI References")]
        public TextMeshProUGUI lbl_Name;
        public TextMeshProUGUI lbl_Value;
        public Slider slider;

        private int _sliderValue;
        private UnityAction OnValueChange=null;
        #region Properties

        public int id
        {
            get;
            private set;
        }

        public int sliderValue
        {
            get => _sliderValue;
            private set
            {
                _sliderValue = value;
                slider.SetValueWithoutNotify(_sliderValue);
                UpdateValueUI();
            }
        }

        #endregion

        private void Awake()
        {
            if (slider != null)
            {
                slider.onValueChanged.AddListener(OnSliderValueChanged);
            }
        }

        private void OnDestroy()
        {
            if (slider != null)
            {
                slider.onValueChanged.RemoveListener(OnSliderValueChanged);
            }
        }

        private void OnSliderValueChanged(float value)
        {
            _sliderValue = (int)value;
            UpdateValueLabel();
            OnValueChange?.Invoke();
        }

        private void UpdateValueLabel()
        {
            lbl_Value.text = $"{_sliderValue}";
        }

        private void UpdateValueUI()
        {
            slider.value = _sliderValue;
            UpdateValueLabel();
        }

        #region Public Setup Method

        public void Initialize(int id,string sName, int initialValue,int minValue,int maxValue,UnityAction onChange=null)
        {
            this.id = id;
            slider.minValue=minValue;
            slider.maxValue=maxValue;
            sliderValue = initialValue;
            OnValueChange=onChange;
            UpdateValueLabel();
            lbl_Name.text = sName;

        }
        public void OnPlusClick()
        {
            sliderValue= Mathf.Min((int)slider.maxValue,sliderValue+1);
            UpdateValueLabel();
            OnValueChange?.Invoke();
        }
        public void OnMinusClick()
        {
            sliderValue= Mathf.Max((int)slider.minValue,sliderValue-1);
            UpdateValueLabel();
            OnValueChange?.Invoke();
        }
        public void SetSliderValue(int l)
        {
            sliderValue = Mathf.Max(2,l);
            UpdateValueLabel();
            OnValueChange?.Invoke();
        }

        #endregion
    }
}
