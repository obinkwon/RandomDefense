using System.Collections;
using TMPro;
using UnityEngine;

// 잠깐 떴다 사라지는 메시지. 게임과 메인화면이 같이 쓴다. 기준: Design/Preview/common-ui.html "메시지".
//   Info(일반): 지금은 안 되는 일이나 알아둘 일. 짙은 갈색 꼬리표, 경고와 같은 화면 위쪽 자리 (경고가 떠 있으면 그 아래).
//   CrowdWarning·BossWarning(경고): 놔두면 지는 상황에만. 붉은 꼬리표가 화면 위쪽에 뜨고 화면 가장자리가 옅게 붉어진다.
//     그 상황이 끝날 때까지 숫자(마리 수·남은 시간)가 바뀌면서 계속 깜박인다. 같이 뜨면 먼저 뜬 것이 위.
//   Celebrate(축하): 히든 조합. 짙은 갈색 꼬리표에 금색 제목과 직업 이름, 화면 위쪽에서 살짝 커졌다 자리잡는다.
// 종류마다 하나만 띄운다. 일반·축하는 떠 있는 동안 또 부르면 글자를 바꾸고 시간을 다시 잰다. 누르기는 막지 않는다.
// UI 연출이라 배속·일시정지와 상관없이 실제 시간으로 흐른다. 크기는 미리보기 px × 1.6.
// HudSetup·LobbySetup이 안전 영역을 꽉 채우는 칸에 붙이고, 자식은 여기서 만든다.
public class GameMessage : MonoBehaviour
{
    private static GameMessage instance;

    private const float SidePadding = 32f;
    private const float InfoHeight = 58f;
    private const float InfoRise = 10f;    // 나타날 때 떠오르는 높이
    private const float StackGap = 13f;    // 위쪽 메시지가 같이 떴을 때 사이
    private const float WarnHeight = 70f;
    private const float MessageTop = 355f;  // 직업 정보가 떠서 내려온 보스 체력바보다 아래
    private const float CelebrateHeight = 80f;
    private const float CelebrateTop = 250f;  // 보스 체력바와 경고 메시지 사이
    private const float CelebrateDelay = 0.8f; // 조합 이펙트가 먼저 보이게 기다리는 시간
    private const float NumberGap = 16f;
    private const float BlinkPeriod = 0.55f; // 경고가 한 번 깜박이는 시간
    private const float BlinkAlpha = 0.5f; // 가장 흐려졌을 때 진하기

    [SerializeField] private TMP_FontAsset font;

    private RectTransform infoTag;
    private CanvasGroup infoGroup;
    private TMP_Text infoText;
    private Coroutine infoRoutine;

    // 경고 한 벌. 매 프레임 상태(on)를 받아 떠 있는 동안 계속 깜박인다.
    private class Warning
    {
        public CanvasGroup group;
        public GameObject edge;
        public RectTransform tag;
        public TMP_Text number;
        public bool on;
        public float fade; // 나타난 정도 0~1

        public bool Visible => group.gameObject.activeSelf;
    }

    private Warning crowd;
    private int crowdCount, crowdLimit;
    private Warning boss;
    private float bossSeconds;
    private bool bossFirst; // 보스 경고가 몬스터 경고보다 먼저 떴다 (위에 놓는다)

    private RectTransform celebrateTag;
    private CanvasGroup celebrateGroup;
    private TMP_Text celebrateText;
    private Coroutine celebrateRoutine;

    // 일반 메시지. seconds: 사라지기 시작할 때까지의 시간. 여러 줄이면 꼬리표가 그만큼 높아진다.
    public static void Info(string message, float seconds = 1f)
    {
        if (instance == null)
            return;

        if (instance.infoRoutine != null)
            instance.StopCoroutine(instance.infoRoutine);
        instance.infoRoutine = instance.StartCoroutine(instance.RunInfo(message, seconds));
    }

    // 일반 메시지가 떠 있으면 그것이 사라진 뒤에 띄운다 (업적 달성이 방금 뜬 안내를 덮지 않게).
    public static void InfoLater(string message)
    {
        if (instance != null)
            instance.StartCoroutine(instance.RunInfoLater(message));
    }

    private IEnumerator RunInfoLater(string message)
    {
        while (infoRoutine != null)
            yield return null;
        Info(message);
    }

    // 몬스터 경고. 매 프레임 지금 마리 수를 넘긴다. count가 0이면 사라진다.
    public static void CrowdWarning(int count, int limit)
    {
        if (instance == null)
            return;

        instance.crowd.on = count > 0;
        if (count <= 0)
            return; // 사라지는 동안에는 마지막 숫자를 그대로 둔다

        instance.crowdCount = count;
        instance.crowdLimit = limit;
    }

    // 보스 시간 경고. 매 프레임 남은 시간(초)을 넘긴다. 0 이하면 사라진다.
    public static void BossWarning(float seconds)
    {
        if (instance == null)
            return;

        instance.boss.on = seconds > 0f;
        if (seconds > 0f)
            instance.bossSeconds = seconds;
    }

    // 축하 메시지. title은 금색, name은 기본 글자색으로 한 줄에.
    public static void Celebrate(string title, string name)
    {
        if (instance == null)
            return;

        if (instance.celebrateRoutine != null)
            instance.StopCoroutine(instance.celebrateRoutine);
        instance.celebrateRoutine = instance.StartCoroutine(instance.RunCelebrate($"<color=#F2C230>{title}</color>  {name}"));
    }

    private void Awake()
    {
        instance = this;
        Build();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Update()
    {
        // 둘 중 하나만 떠 있을 때 그것이 먼저 뜬 것이다. 둘이 같이 있는 동안에는 순서를 바꾸지 않는다.
        bool crowdUp = crowd.on || crowd.Visible;
        bool bossUp = boss.on || boss.Visible;
        if (!(crowdUp && bossUp))
            bossFirst = bossUp;

        if (UpdateWarning(crowd, WarningTop(boss, !bossFirst)))
            crowd.number.SetText("{0}/{1}", crowdCount, crowdLimit);

        if (UpdateWarning(boss, WarningTop(crowd, bossFirst)))
        {
            boss.number.SetText("{0:1}", bossSeconds);
            boss.edge.SetActive(!crowd.Visible); // 붉은 테가 두 겹으로 진해지지 않게
        }
    }

    // 나타나고 사라지기, 깜박임, 자리. 보이고 있으면 true. 보스 등장 연출 중에는 숨겼다가 끝나면 다시 띄운다.
    private static bool UpdateWarning(Warning warning, float top)
    {
        bool show = warning.on && !(BossIntro.Instance != null && BossIntro.Instance.IsPlaying);
        if (!show && !warning.Visible)
            return false;
        if (show && !warning.Visible)
            Sfx.Play(Sfx.Warning);

        warning.fade = Mathf.MoveTowards(warning.fade, show ? 1f : 0f, Time.unscaledDeltaTime / (show ? 0.15f : 0.3f));
        // 둘이 같이 떠도 박자가 맞게 같은 시계로 깜박인다. 글자는 계속 읽히게 BlinkAlpha까지만.
        float wave = (Mathf.Cos(Time.unscaledTime / BlinkPeriod * 2f * Mathf.PI) + 1f) * 0.5f;
        warning.group.alpha = warning.fade * Mathf.Lerp(BlinkAlpha, 1f, wave);
        warning.tag.anchoredPosition = new Vector2(0f, -top);
        warning.group.gameObject.SetActive(show || warning.fade > 0f);
        return warning.Visible;
    }

    private IEnumerator RunInfo(string message, float fadeOutAt)
    {
        const float fadeIn = 0.12f;
        float end = fadeOutAt + 0.25f;

        infoText.text = message;
        Vector2 size = infoText.GetPreferredValues(message);
        infoTag.sizeDelta = new Vector2(size.x + SidePadding * 2f, message.Contains("\n") ? size.y + 20f : InfoHeight);

        // 이미 떠 있으면 다시 나타나지 않고 시간만 새로 잰다.
        float start = infoGroup.gameObject.activeSelf ? fadeIn : 0f;
        infoGroup.gameObject.SetActive(true);
        for (float t = start; t < end; t += Time.unscaledDeltaTime)
        {
            float shown = Mathf.Clamp01(t / fadeIn);
            infoGroup.alpha = Mathf.Min(shown, Mathf.Clamp01((end - t) / (end - fadeOutAt)));
            infoTag.anchoredPosition = new Vector2(0f, -InfoTop() - InfoRise * (1f - shown));
            yield return null;
        }

        infoGroup.gameObject.SetActive(false);
        infoRoutine = null;
    }

    // 겹치지 않게 먼저 뜬 경고 → 나중에 뜬 경고 → 일반 순서로 쌓는다. 위의 것이 사라지면 아래 것이 올라온다.
    // 도중에 뜨고 꺼질 수 있어 매 프레임 잰다.
    private static float WarningTop(Warning other, bool first)
    {
        return first || !other.Visible ? MessageTop : MessageTop + WarnHeight + StackGap;
    }

    private float InfoTop()
    {
        int warnings = (crowd.Visible ? 1 : 0) + (boss.Visible ? 1 : 0);
        return MessageTop + warnings * (WarnHeight + StackGap);
    }

    private IEnumerator RunCelebrate(string message)
    {
        const float fadeIn = 0.16f, fadeOutAt = 1.7f, end = 2f;

        celebrateGroup.gameObject.SetActive(false);
        for (float t = 0f; t < CelebrateDelay; t += Time.unscaledDeltaTime)
            yield return null;

        celebrateText.text = message;
        celebrateTag.sizeDelta = new Vector2(celebrateText.GetPreferredValues(message).x + SidePadding * 2f, CelebrateHeight);
        celebrateGroup.gameObject.SetActive(true);
        for (float t = 0f; t < end; t += Time.unscaledDeltaTime)
        {
            celebrateGroup.alpha = Mathf.Min(Mathf.Clamp01(t / fadeIn), Mathf.Clamp01((end - t) / (end - fadeOutAt)));
            // 0.8배에서 1.08배까지 커졌다가 제 크기로
            float scale = t < fadeIn
                ? Mathf.Lerp(0.8f, 1.08f, t / fadeIn)
                : Mathf.Lerp(1.08f, 1f, (t - fadeIn) / 0.12f);
            celebrateTag.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        celebrateGroup.gameObject.SetActive(false);
        celebrateRoutine = null;
    }

    private void Build()
    {
        infoGroup = NewGroup("Info");
        infoTag = NewTag(infoGroup.transform, new Color32(0x1d, 0x14, 0x0d, 0xb3)); // 70%
        infoTag.anchorMin = infoTag.anchorMax = infoTag.pivot = new Vector2(0.5f, 1f);
        infoText = NewText("Text", infoTag, 27f);
        Stretch(infoText.rectTransform);

        // 자릿수가 바뀌어도 폭이 흔들리지 않게 가장 긴 숫자로 폭을 잡는다.
        crowd = BuildWarning("CrowdWarning", "몬스터가 너무 많습니다!", "000/000");
        boss = BuildWarning("BossWarning", "보스를 잡지 못하면 패배합니다!", "00.0");

        celebrateGroup = NewGroup("Celebrate");
        celebrateTag = NewTag(celebrateGroup.transform, new Color32(0x1d, 0x14, 0x0d, 0xb3)); // 70%
        celebrateTag.anchorMin = celebrateTag.anchorMax = new Vector2(0.5f, 1f);
        celebrateTag.pivot = new Vector2(0.5f, 0.5f);
        celebrateTag.anchoredPosition = new Vector2(0f, -CelebrateTop - CelebrateHeight * 0.5f);
        celebrateText = NewText("Text", celebrateTag, 35f);
        Stretch(celebrateText.rectTransform);

        infoGroup.gameObject.SetActive(false);
        crowd.group.gameObject.SetActive(false);
        boss.group.gameObject.SetActive(false);
        celebrateGroup.gameObject.SetActive(false);
    }

    // 경고 한 벌: 화면 끝 붉은 테 + 붉은 꼬리표 (글자, 오른쪽 숫자). numberSample은 숫자 자리의 가장 긴 글자.
    private Warning BuildWarning(string objectName, string message, string numberSample)
    {
        Warning warning = new Warning { group = NewGroup(objectName) };
        RectTransform edge = NewRect("Edge", warning.group.transform);
        Stretch(edge);
        edge.gameObject.AddComponent<MessageShape>().Set(MessageShape.Shape.Edge, new Color32(200, 30, 20, 255));
        edge.gameObject.AddComponent<SafeAreaBleed>(); // 안전 영역이 아니라 화면 끝에 두른다
        warning.edge = edge.gameObject;

        RectTransform tag = NewTag(warning.group.transform, new Color32(0x6e, 0x10, 0x10, 0xb3)); // 70%
        tag.anchorMin = tag.anchorMax = tag.pivot = new Vector2(0.5f, 1f);
        warning.tag = tag;

        TMP_Text text = NewText("Text", tag, 30f);
        text.text = message;

        // 숫자(남은 시간·마리 수): 오른쪽 끝, 시간 색
        TMP_Text number = NewText("Number", tag, 40f);
        number.color = new Color32(0xff, 0xd9, 0x8a, 0xff);
        float numberWidth = number.GetPreferredValues(numberSample).x;
        RectTransform rt = number.rectTransform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(numberWidth, 0f);
        rt.anchoredPosition = new Vector2(-SidePadding, 0f);
        warning.number = number;

        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(SidePadding, 0f);
        text.rectTransform.offsetMax = new Vector2(-(numberWidth + NumberGap + SidePadding), 0f);
        tag.sizeDelta = new Vector2(
            text.GetPreferredValues(message).x + NumberGap + numberWidth + SidePadding * 2f, WarnHeight);
        return warning;
    }

    private CanvasGroup NewGroup(string objectName)
    {
        RectTransform rt = NewRect(objectName, transform);
        Stretch(rt);
        CanvasGroup group = rt.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        return group;
    }

    private static RectTransform NewTag(Transform parent, Color color)
    {
        RectTransform rt = NewRect("Tag", parent);
        rt.gameObject.AddComponent<MessageShape>().Set(MessageShape.Shape.Tag, color);
        return rt;
    }

    private TMP_Text NewText(string objectName, Transform parent, float size)
    {
        TextMeshProUGUI text = NewRect(objectName, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform NewRect(string objectName, Transform parent)
    {
        RectTransform rt = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
