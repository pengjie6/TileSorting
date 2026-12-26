using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 每日礼包按钮（手动挂接方案）：挂到任意 Button 上即可。
/// 文案与颜色会自动在「可领取 / 今日已领」之间切换，点击走激励视频发奖。
/// 自动生成的按钮（DailyGiftAutoSetup）内部也会挂这个组件来统一行为。
/// </summary>
[RequireComponent(typeof(Button))]
public class DailyGiftButton : MonoBehaviour
{
    [Header("奖励数量（默认三种道具各 1 个）")]
    public int magicWandAmount = 1;
    public int broomAmount = 1;
    public int magnetAmount = 1;

    [Header("按钮文案（留空则只在代码里记录，不显示文字）")]
    public TextMeshProUGUI label;

    [Header("按钮外观")]
    public Color canClaimColor = new Color(1f, 0.84f, 0.25f, 1f);   // 金黄色：可领取
    public Color claimedColor = new Color(0.62f, 0.62f, 0.62f, 0.9f); // 灰色：今日已领

    private Button button;
    private Image image;
    private bool lastCanClaim;
    private bool cached;

    private void Awake()
    {
        button = GetComponent<Button>();
        image = GetComponent<Image>();
        if (button != null)
        {
            button.onClick.AddListener(OnClick);
        }
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        // 领取状态每天才变一次，但广告回调是异步的，这里轻量轮询保证状态准确
        bool canClaim = DailyGiftData.CanClaimToday;
        if (!cached || canClaim != lastCanClaim)
        {
            Refresh();
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OnClick);
        }
    }

    private void OnClick()
    {
        DailyGiftReward.Claim(magicWandAmount, broomAmount, magnetAmount);
    }

    public void Refresh()
    {
        bool canClaim = DailyGiftData.CanClaimToday;
        lastCanClaim = canClaim;
        cached = true;

        if (label != null)
        {
            label.text = canClaim ? "看广告\n领今日礼包" : $"今日已领\n{DailyGiftData.GetNextClaimHint()}再来";
        }

        if (image != null)
        {
            image.color = canClaim ? canClaimColor : claimedColor;
        }
    }
}
