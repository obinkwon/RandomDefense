using System;
using System.Collections;
using TMPro;
using UnityEngine;

// 잠깐 떴다 사라지는 메시지. 게임과 타이틀이 같이 쓴다. 기준: Design/Preview/common-ui.html "메시지".
//   Info(일반): 지금은 안 되는 일이나 알아둘 일. 짙은 갈색 꼬리표, 마나 결정 카운터 바로 위.
//   Warn(경고): 놔두면 지는 상황에만. 붉은 꼬리표가 화면 위쪽에 뜨고 화면 가장자리가 옅게 붉어진다.
//   Celebrate(축하): 히든 조합. 짙은 갈색 꼬리표에 금색 제목과 직업 이름, 화면 위쪽에서 살짝 커졌다 자리잡는다.
// 종류마다 하나만 띄운다. 떠 있는 동안 또 부르면 글자를 바꾸고 시간을 다시 잰다. 누르기는 막지 않는다.
// UI 연출이라 배속·일시정지와 상관없이 실제 시간으로 흐른다. 크기는 미리보기 px × 1.6.
// HudSetup·TitleSetup이 안전 영역을 꽉 채우는 칸에 붙이고, 자식은 여기서 만든다.
public class GameMessage : MonoBehaviour
{
    private static GameMessage instance;

    private const float SidePadding = 32f;
    private const float InfoHeight = 58f;
    private const float InfoRise = 10f;    // 나타날 때 떠오르는 높이
    private const float InfoGap = 13f;     // infoAbove와의 사이
    private const float WarnHeight = 70f;
    private const float WarnTop = 355f;    // 직업 정보가 떠서 내려온 보스 체력바보다 아래
    private const float CelebrateHeight = 80f;
    private const float CelebrateTop = 250f;  // 보스 체력바와 경고 메시지 사이
    private const float CelebrateDelay = 0.8f; // 조합 이펙트가 먼저 보이게 기다리는 시간
    private const float NumberGap = 16f;
    private const int BlinkCount = 3;      // 경고가 떠 있는 동안 깜박이는 횟수
    private const float BlinkAlpha = 0.5f; // 가장 흐려졌을 때 진하기

    [SerializeField] private TMP_FontAsset font;
    [Tooltip("일반 메시지를 이 칸 바로 위에 띄운다 (마나 결정 카운터). 비우면 infoBottom을 쓴다.")]
    [SerializeField] private RectTransform infoAbove;
    [Tooltip("infoAbove가 없을 때 안전 영역 바닥에서 띄우는 높이")]
    [SerializeField] private float infoBottom = 220f;

    private RectTransform rect;
    private RectTransform infoTag;
    private CanvasGroup infoGroup;
    private TMP_Text infoText;
    private Coroutine infoRoutine;

    private RectTransform warnTag;
    private CanvasGroup warnGroup;
    private TMP_Text warnText;
    private TMP_Text warnNumber;
    private Coroutine warnRoutine;

    private RectTransform celebrateTag;
    private CanvasGroup celebrateGroup;
    private TMP_Text celebrateText;
    private Coroutine celebrateRoutine;

    // 일반 메시지
    public static void Info(string message)
    {
        if (instance == null)
            return;

        if (instance.infoRoutine != null)
            instance.StopCoroutine(instance.infoRoutine);
        instance.infoRoutine = instance.StartCoroutine(instance.RunInfo(message));
    }

    // 경고 메시지. remaining을 주면 글자 옆에 줄어드는 남은 시간(초)을 보인다.
    // 보스 등장 연출 중이면 끝난 뒤에 띄운다.
    public static void Warn(string message, Func<float> remaining = null)
    {
        if (instance == null)
            return;

        if (instance.warnRoutine != null)
            instance.StopCoroutine(instance.warnRoutine);
        instance.warnRoutine = instance.StartCoroutine(instance.RunWarn(message, remaining));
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
        rect = (RectTransform)transform;
        Build();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private IEnumerator RunInfo(string message)
    {
        const float fadeIn = 0.12f, fadeOutAt = 1f, end = 1.25f;

        infoText.text = message;
        infoTag.sizeDelta = new Vector2(infoText.GetPreferredValues(message).x + SidePadding * 2f, InfoHeight);

        // 이미 떠 있으면 다시 나타나지 않고 시간만 새로 잰다.
        float start = infoGroup.gameObject.activeSelf ? fadeIn : 0f;
        infoGroup.gameObject.SetActive(true);
        for (float t = start; t < end; t += Time.unscaledDeltaTime)
        {
            float shown = Mathf.Clamp01(t / fadeIn);
            infoGroup.alpha = Mathf.Min(shown, Mathf.Clamp01((end - t) / (end - fadeOutAt)));
            infoTag.anchoredPosition = new Vector2(0f, InfoY() - InfoRise * (1f - shown));
            yield return null;
        }

        infoGroup.gameObject.SetActive(false);
        infoRoutine = null;
    }

    // 강화 창이 열리면 마나 결정 카운터가 올라가므로 떠 있는 동안 매 프레임 잰다.
    private float InfoY()
    {
        if (infoAbove == null)
            return infoBottom;

        Vector3 top = infoAbove.TransformPoint(new Vector3(0f, infoAbove.rect.yMax));
        return rect.InverseTransformPoint(top).y - rect.rect.yMin + InfoGap;
    }

    private IEnumerator RunWarn(string message, Func<float> remaining)
    {
        const float fadeIn = 0.15f, fadeOutAt = 1.8f, end = 2.1f;

        while (BossIntro.Instance != null && BossIntro.Instance.IsPlaying)
        {
            warnGroup.gameObject.SetActive(false);
            yield return null;
        }

        bool hasNumber = remaining != null;
        float textWidth = warnText.GetPreferredValues(message).x;
        float numberWidth = hasNumber ? warnNumber.GetPreferredValues("00.0").x : 0f;
        warnText.text = message;
        warnText.rectTransform.offsetMax = new Vector2(hasNumber ? -(numberWidth + NumberGap + SidePadding) : -SidePadding, 0f);
        warnNumber.gameObject.SetActive(hasNumber);
        warnNumber.rectTransform.sizeDelta = new Vector2(numberWidth, 0f);
        warnTag.sizeDelta = new Vector2(
            textWidth + SidePadding * 2f + (hasNumber ? numberWidth + NumberGap : 0f), WarnHeight);

        float start = warnGroup.gameObject.activeSelf ? fadeIn : 0f;
        warnGroup.gameObject.SetActive(true);
        float seconds = float.MaxValue;
        for (float t = start; t < end; t += Time.unscaledDeltaTime)
        {
            // 떠 있는 동안 세 번 살짝 흐려졌다 돌아온다. 글자는 계속 읽히게 BlinkAlpha까지만.
            float wave = Mathf.Cos((Mathf.Clamp(t, fadeIn, fadeOutAt) - fadeIn) / (fadeOutAt - fadeIn) * BlinkCount * 2f * Mathf.PI);
            float blink = Mathf.Lerp(BlinkAlpha, 1f, (wave + 1f) * 0.5f);
            warnGroup.alpha = blink * Mathf.Min(Mathf.Clamp01(t / fadeIn), Mathf.Clamp01((end - t) / (end - fadeOutAt)));
            if (hasNumber)
            {
                // 보여 주는 사이 다음 스테이지로 넘어가 시간이 다시 늘어도 숫자는 늘리지 않는다.
                seconds = Mathf.Min(seconds, Mathf.Max(0f, remaining()));
                warnNumber.SetText("{0:1}", seconds);
            }
            yield return null;
        }

        warnGroup.gameObject.SetActive(false);
        warnRoutine = null;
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
        infoTag = NewTag(infoGroup.transform, new Color32(0x1d, 0x14, 0x0d, 0x80));
        infoTag.anchorMin = infoTag.anchorMax = infoTag.pivot = new Vector2(0.5f, 0f);
        infoText = NewText("Text", infoTag, 27f);
        Stretch(infoText.rectTransform);

        warnGroup = NewGroup("Warning");
        RectTransform edge = NewRect("Edge", warnGroup.transform);
        Stretch(edge);
        edge.gameObject.AddComponent<MessageShape>().Set(MessageShape.Shape.Edge, new Color32(200, 30, 20, 255));
        edge.gameObject.AddComponent<SafeAreaBleed>(); // 안전 영역이 아니라 화면 끝에 두른다

        warnTag = NewTag(warnGroup.transform, new Color32(0x6e, 0x10, 0x10, 0x80));
        warnTag.anchorMin = warnTag.anchorMax = warnTag.pivot = new Vector2(0.5f, 1f);
        warnTag.anchoredPosition = new Vector2(0f, -WarnTop);
        warnText = NewText("Text", warnTag, 30f);
        Stretch(warnText.rectTransform);
        warnText.rectTransform.offsetMin = new Vector2(SidePadding, 0f);

        // 남은 시간: 오른쪽 끝, 시간 색
        warnNumber = NewText("Number", warnTag, 40f);
        warnNumber.color = new Color32(0xff, 0xd9, 0x8a, 0xff);
        RectTransform number = warnNumber.rectTransform;
        number.anchorMin = new Vector2(1f, 0f);
        number.anchorMax = Vector2.one;
        number.pivot = new Vector2(1f, 0.5f);
        number.anchoredPosition = new Vector2(-SidePadding, 0f);

        celebrateGroup = NewGroup("Celebrate");
        celebrateTag = NewTag(celebrateGroup.transform, new Color32(0x1d, 0x14, 0x0d, 0x99));
        celebrateTag.anchorMin = celebrateTag.anchorMax = new Vector2(0.5f, 1f);
        celebrateTag.pivot = new Vector2(0.5f, 0.5f);
        celebrateTag.anchoredPosition = new Vector2(0f, -CelebrateTop - CelebrateHeight * 0.5f);
        celebrateText = NewText("Text", celebrateTag, 35f);
        Stretch(celebrateText.rectTransform);

        infoGroup.gameObject.SetActive(false);
        warnGroup.gameObject.SetActive(false);
        celebrateGroup.gameObject.SetActive(false);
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
