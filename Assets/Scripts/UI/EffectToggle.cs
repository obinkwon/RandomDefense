using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 설정 창의 이펙트 ON/OFF 한 줄. HudSetup.EffectRow가 깐다. 아이콘이나 스위치를 누르면 바뀐다.
// OFF는 모두 끄기가 아니라 줄이기: 기본공격 궤적·투사체, 적 처치·피격, 판매·소환·조합·히든 조합, 등급 강화, 균열 일렁임(열린 그림으로 멈춤),
// 난입 문 열림·닫힘, 난입 기운만 숨긴다. 직업 특수공격과 보스 이펙트 등 나머지는 그대로 나온다.
// 값은 기기에 저장해서 메인화면과 게임 중 설정 창이 같이 쓴다. 처음 값은 ON.
public class EffectToggle : MonoBehaviour
{
    private const string Key = "effect_on";
    private static readonly Color OffColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [SerializeField] private Button iconButton;
    [SerializeField] private Button switchButton;
    [SerializeField] private Image icon;
    [SerializeField] private GameObject fill;
    [SerializeField] private RectTransform knob;
    [SerializeField] private TMP_Text stateText;

    // 적이 매 프레임 읽으므로 한 번 읽은 값을 들고 있는다
    private static bool? on;

    public static bool On => on ??= PlayerPrefs.GetInt(Key, 1) == 1;

    private void Awake()
    {
        iconButton.onClick.AddListener(Toggle);
        switchButton.onClick.AddListener(Toggle);
        Show();
    }

    private void Toggle()
    {
        on = !On;
        PlayerPrefs.SetInt(Key, On ? 1 : 0);
        PlayerPrefs.Save();
        Show();
    }

    // ON이면 손잡이가 오른쪽 끝, OFF면 왼쪽 끝
    private void Show()
    {
        icon.color = On ? Color.white : OffColor;
        fill.SetActive(On);
        knob.anchorMin = knob.anchorMax = knob.pivot = new Vector2(On ? 1f : 0f, 0.5f);
        knob.anchoredPosition = Vector2.zero;
        stateText.text = On ? "ON" : "OFF";
    }
}
