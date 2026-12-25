using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 설정 창의 음량 슬라이더 한 줄 (배경음 또는 효과음). HudSetup.VolumeRow가 깐다.
// 아이콘을 누르면 꺼지고(0), 다시 누르면 전에 맞춘 음량으로 돌아온다. 0이면 아이콘이 어둡다.
// 손잡이 위에 지금 음량을 0~100으로 보인다.
// 값(0~1)은 기기에 저장해서 메인화면과 게임 중 설정 창이 같이 쓴다. 처음 값은 1.
// 배경음은 BgmPlayer가 VolumeSlider.Get(BgmKey)를 음량으로 쓴다. 효과음은 아직 없다. 넣을 때 Get(SfxKey)를 쓴다.
public class VolumeSlider : MonoBehaviour, IPointerUpHandler
{
    public const string BgmKey = "volume_bgm";
    public const string SfxKey = "volume_sfx";

    private static readonly Color OffColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [SerializeField] private string key;
    [SerializeField] private Slider slider;
    [SerializeField] private Button iconButton;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text valueText;

    // 다시 켤 때 돌아갈 음량
    private string LastKey => key + "_last";

    public static float Get(string key) => PlayerPrefs.GetFloat(key, 1f);

    private void Awake()
    {
        slider.SetValueWithoutNotify(Get(key));
        Show(slider.value);
        slider.onValueChanged.AddListener(OnChanged);
        iconButton.onClick.AddListener(Toggle);
    }

    private void OnChanged(float value)
    {
        PlayerPrefs.SetFloat(key, value);
        Show(value);
    }

    private void Toggle()
    {
        if (slider.value > 0f)
        {
            PlayerPrefs.SetFloat(LastKey, slider.value);
            slider.value = 0f;
        }
        else
        {
            slider.value = PlayerPrefs.GetFloat(LastKey, 1f);
        }
    }

    // 손을 뗀 값만 기억한다. 0까지 끄는 동안 지나간 작은 값으로 켜지지 않게.
    public void OnPointerUp(PointerEventData eventData)
    {
        if (slider.value > 0f)
            PlayerPrefs.SetFloat(LastKey, slider.value);
    }

    private void Show(float value)
    {
        icon.color = value > 0f ? Color.white : OffColor;
        // 0은 꺼졌을 때만 보인다
        valueText.text = (value > 0f ? Mathf.Max(1, Mathf.RoundToInt(value * 100f)) : 0).ToString();
    }

    // 창을 닫거나 씬을 떠날 때 저장한다
    private void OnDisable()
    {
        PlayerPrefs.Save();
    }
}
