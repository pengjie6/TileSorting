using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 设置面板开关增强（纯新增脚本，不改现有代码/场景）：
/// 把原来的「睁眼/闭眼」小图标（几乎看不出差别）换成醒目的滑块开关：
///   - 开：亮青绿色底 + 白色圆钮在右侧 +「开」字样
///   - 关：深灰紫色底 + 白色圆钮在左侧 +「关」字样
///
/// 只改视觉，不动 Toggle 本身：SettingScreen 的监听、GameData 存档、埋点全部照常工作。
/// </summary>
public class SettingToggleEnhancer : MonoBehaviour
{
    [Header("要增强的开关物体名（场景里固定，不受混淆影响）")]
    public string[] toggleObjectNames = { "btnMusic", "btnSound", "btnVibrate" };

    [Header("滑块外观")]
    public Vector2 pillSize = new Vector2(124f, 62f);
    public float knobSize = 52f;
    public float knobOffsetX = 32f;
    public Color onColor = new Color(0.16f, 0.86f, 0.72f, 1f);    // 亮青绿：开
    public Color offColor = new Color(0.36f, 0.34f, 0.46f, 1f);   // 深灰紫：关
    public Color knobColor = new Color(1f, 1f, 1f, 1f);

    private class ToggleVisual
    {
        public Image pill;
        public RectTransform knob;
        public TextMeshProUGUI stateText;
    }

    private readonly Dictionary<Toggle, ToggleVisual> visuals = new Dictionary<Toggle, ToggleVisual>();
    private Sprite pillSprite;
    private Sprite knobSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectsByType<SettingToggleEnhancer>(FindObjectsInactive.Include).Length > 0)
        {
            return;
        }

        var go = new GameObject("SettingToggleEnhancer");
        DontDestroyOnLoad(go);
        go.AddComponent<SettingToggleEnhancer>();
    }

    private IEnumerator Start()
    {
        pillSprite = BuildRoundedSprite(128, 48);
        knobSprite = BuildRoundedSprite(128, 128); // 半径=半宽 → 正圆

        while (true)
        {
            yield return new WaitForSeconds(0.5f);
            TryEnhanceToggles();
        }
    }

    private void TryEnhanceToggles()
    {
        foreach (string name in toggleObjectNames)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
            {
                continue;
            }

            Toggle toggle = go.GetComponent<Toggle>();
            if (toggle == null || visuals.ContainsKey(toggle))
            {
                continue;
            }

            // 隐藏原来那个几乎看不出变化的小眼睛图标
            Transform selectedIcon = go.transform.Find("SelectedIcon");
            if (selectedIcon != null)
            {
                selectedIcon.gameObject.SetActive(false);
            }

            ToggleVisual v = BuildVisual(go.transform);
            visuals.Add(toggle, v);

            // 订阅状态变化（只刷新视觉，不干扰原 Toggle 逻辑）
            bool initial = toggle.isOn;
            toggle.onValueChanged.AddListener(isOn => ApplyVisual(v, isOn));
            ApplyVisual(v, initial);

            Debug.Log($"[设置开关] 已增强 {name}，初始状态={(initial ? "开" : "关")}");
        }
    }

    private ToggleVisual BuildVisual(Transform parent)
    {
        // 1) 滑块底槽（盖在原来的深色按钮框内，raycastTarget=false 保证点击穿透到父级 Toggle）
        var pillGo = new GameObject("EnhancedPill",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pillGo.transform.SetParent(parent, false);

        var pillRt = (RectTransform)pillGo.transform;
        pillRt.anchorMin = new Vector2(0.5f, 0.5f);
        pillRt.anchorMax = new Vector2(0.5f, 0.5f);
        pillRt.pivot = new Vector2(0.5f, 0.5f);
        pillRt.anchoredPosition = Vector2.zero;
        pillRt.sizeDelta = pillSize;

        var pillImg = pillGo.GetComponent<Image>();
        pillImg.sprite = pillSprite;
        pillImg.raycastTarget = false;

        // 2) 白色圆形滑块
        var knobGo = new GameObject("EnhancedKnob",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        knobGo.transform.SetParent(pillGo.transform, false);

        var knobRt = (RectTransform)knobGo.transform;
        knobRt.anchorMin = new Vector2(0.5f, 0.5f);
        knobRt.anchorMax = new Vector2(0.5f, 0.5f);
        knobRt.pivot = new Vector2(0.5f, 0.5f);
        knobRt.sizeDelta = new Vector2(knobSize, knobSize);

        var knobImg = knobGo.GetComponent<Image>();
        knobImg.sprite = knobSprite;
        knobImg.color = knobColor;
        knobImg.raycastTarget = false;

        // 3)「开 / 关」文字，放在圆钮相反一侧，一眼就能看清
        var textGo = new GameObject("EnhancedStateText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(pillGo.transform, false);

        var textRt = (RectTransform)textGo.transform;
        textRt.anchorMin = new Vector2(0.5f, 0.5f);
        textRt.anchorMax = new Vector2(0.5f, 0.5f);
        textRt.pivot = new Vector2(0.5f, 0.5f);
        textRt.sizeDelta = new Vector2(44f, 50f);

        var stateText = textGo.GetComponent<TextMeshProUGUI>();
        stateText.fontSize = 28f;
        stateText.fontStyle = FontStyles.Bold;
        stateText.alignment = TextAlignmentOptions.Center;
        stateText.color = Color.white;
        stateText.raycastTarget = false;

        return new ToggleVisual { pill = pillImg, knob = knobRt, stateText = stateText };
    }

    private void ApplyVisual(ToggleVisual v, bool isOn)
    {
        if (v == null || v.pill == null || v.knob == null || v.stateText == null)
        {
            return;
        }

        v.pill.color = isOn ? onColor : offColor;
        v.knob.anchoredPosition = new Vector2(isOn ? knobOffsetX : -knobOffsetX, 0f);
        v.stateText.text = isOn ? "开" : "关";
        v.stateText.rectTransform.anchoredPosition = new Vector2(isOn ? -knobOffsetX : knobOffsetX, 0f);
        v.stateText.color = isOn ? new Color(1f, 1f, 1f, 1f) : new Color(0.85f, 0.84f, 0.92f, 1f);
    }

    /// <summary>运行时生成圆角/圆形 Sprite，不用额外美术资源</summary>
    private Sprite BuildRoundedSprite(int texSize, int radius)
    {
        var tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        var center = new Vector2(texSize / 2f - 0.5f, texSize / 2f - 0.5f);

        for (int y = 0; y < texSize; y++)
        {
            for (int x = 0; x < texSize; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x - center.x) - (texSize / 2f - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y - center.y) - (texSize / 2f - radius), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((radius - d) / 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0f, 0f, texSize, texSize), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = "SettingToggleRounded";
        return sprite;
    }
}
