using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 보스 등장 연출 (3.2초). 기준: DesignPreview/combine-preview.html "보스 등장".
// 화면이 붉게 어두워지고 → 경고 띠가 위아래로 들어와 세 번 깜빡이고 → 가운데 균열이 4프레임으로 벌어지고
// → 보스 이름 현판이 위에서 떨어져 튕긴 뒤 머문다 → 끝에 모두 사라진다.
// 미리보기는 1200×675 화면이라 1920×1080에 맞춰 1.6배로 키웠다. 자식 UI는 처음 재생할 때 만든다.
public class BossIntro : MonoBehaviour
{
    public static BossIntro Instance { get; private set; }

    private const float Duration = 3.2f;

    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite bannerSprite;

    private Image dim;
    private RectTransform topBand;
    private RectTransform bottomBand;
    private CanvasGroup bands;
    private Image crack;
    private RectTransform banner;
    private CanvasGroup bannerGroup;
    private TMP_Text bannerText;
    private Coroutine running;

    private void Awake()
    {
        Instance = this;
    }

    public void Show(string bossName)
    {
        if (dim == null)
            Build();

        if (running != null)
            StopCoroutine(running);
        running = StartCoroutine(Run(bossName));
    }

    private IEnumerator Run(string bossName)
    {
        bannerText.text = bossName;
        SetVisible(true);

        // UI 연출이라 배속·일시정지와 상관없이 실제 시간으로 흐른다 (N-04).
        for (float time = 0f; time < Duration; time += Time.unscaledDeltaTime)
        {
            Apply(time / Duration);
            yield return null;
        }

        SetVisible(false);
        running = null;
    }

    // t: 0~1. 미리보기 CSS 키프레임을 그대로 옮겼다 (띠·균열은 계단식, 어둠·현판은 선형).
    private void Apply(float t)
    {
        // 어둠: 8%까지 밝아지고 88%부터 사라진다.
        float dimAlpha = t < 0.08f ? t / 0.08f : t < 0.88f ? 1f : 1f - (t - 0.88f) / 0.12f;
        dim.color = new Color(20f / 255f, 4f / 255f, 4f / 255f, 0.35f * dimAlpha);

        // 경고 띠: 4%에 반쯤, 8%에 다 들어오고, 20~50% 동안 0.35로 세 번 깜빡, 95%에 나간다.
        float inside = t < 0.04f || t >= 0.95f ? 0f : t < 0.08f ? 0.5f : 1f;
        float height = topBand.sizeDelta.y;
        topBand.anchoredPosition = new Vector2(0f, (1f - inside) * height);
        bottomBand.anchoredPosition = new Vector2(0f, -(1f - inside) * height);
        bool blinkOff = t >= 0.2f && t < 0.5f && (int)((t - 0.2f) / 0.06f) % 2 == 0;
        bands.alpha = t >= 0.95f ? 0f : blinkOff ? 0.35f : 1f;

        // 균열: 12%부터 6%마다 다음 프레임, 마지막 프레임은 95%까지.
        Sprite[] frames = EffectLibrary.Instance.bossCrack;
        int frame = t < 0.12f || t >= 0.95f ? -1 : Mathf.Min(frames.Length - 1, (int)((t - 0.12f) / 0.06f));
        crack.enabled = frame >= 0;
        if (frame >= 0)
            crack.sprite = frames[frame];

        // 현판: 18%에 높이의 2.2배 위에서 나타나 25%에 6% 아래로 떨어지고, 28%에 4% 위로 튕긴 뒤 30%에 자리잡는다.
        float drop = Keyframes(t, new[] { 0.18f, 0.25f, 0.28f, 0.30f }, new[] { -2.2f, 0.06f, -0.04f, 0f });
        banner.anchoredPosition = new Vector2(0f, -drop * banner.sizeDelta.y);
        bannerGroup.alpha = t < 0.17f ? 0f : t < 0.18f ? (t - 0.17f) / 0.01f : t < 0.88f ? 1f : Mathf.Max(0f, 1f - (t - 0.88f) / 0.07f);
    }

    // 키프레임 사이를 선형으로 잇는다. 처음 앞은 첫 값, 끝 뒤는 끝 값.
    private static float Keyframes(float t, float[] times, float[] values)
    {
        if (t <= times[0])
            return values[0];
        for (int i = 1; i < times.Length; i++)
        {
            if (t <= times[i])
                return Mathf.Lerp(values[i - 1], values[i], (t - times[i - 1]) / (times[i] - times[i - 1]));
        }

        return values[values.Length - 1];
    }

    private void SetVisible(bool on)
    {
        for (int i = 0; i < transform.childCount; i++)
            transform.GetChild(i).gameObject.SetActive(on);
    }

    private void Build()
    {
        dim = NewImage("Dim", transform);
        Stretch(dim.rectTransform);

        GameObject bandRoot = new GameObject("Bands", typeof(RectTransform), typeof(CanvasGroup));
        bandRoot.transform.SetParent(transform, false);
        Stretch((RectTransform)bandRoot.transform);
        bands = bandRoot.GetComponent<CanvasGroup>();
        bands.blocksRaycasts = false;
        topBand = Band("TopBand", bandRoot.transform, 1f);
        bottomBand = Band("BottomBand", bandRoot.transform, 0f);

        // 균열: 화면 위에서 44% 지점이 가운데, 512×512 안에 비율 그대로
        crack = NewImage("Crack", transform);
        crack.preserveAspect = true;
        RectTransform crackRect = crack.rectTransform;
        crackRect.anchorMin = crackRect.anchorMax = new Vector2(0.5f, 0.56f);
        crackRect.sizeDelta = new Vector2(512f, 512f);

        // 현판: 위쪽 모서리가 화면 위에서 40% 지점, 832×230 (세로 36칸 × 6.4). 양 끝 보석은 그대로, 가운데만 늘린다
        GameObject bannerObject = new GameObject("Banner", typeof(RectTransform), typeof(CanvasGroup));
        bannerObject.transform.SetParent(transform, false);
        banner = (RectTransform)bannerObject.transform;
        banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0.6f);
        banner.pivot = new Vector2(0.5f, 1f);
        banner.sizeDelta = new Vector2(832f, 230.4f);
        bannerGroup = bannerObject.GetComponent<CanvasGroup>();
        bannerGroup.blocksRaycasts = false;
        Image bannerImage = NewImage("Frame", banner);
        Stretch(bannerImage.rectTransform);
        bannerImage.sprite = bannerSprite;
        bannerImage.type = Image.Type.Sliced;
        bannerImage.pixelsPerUnitMultiplier = 1f / 6.4f;

        TextMeshProUGUI text = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(banner, false);
        Stretch(text.rectTransform);
        text.font = font;
        text.fontSize = 48;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(1f, 0.886f, 0.659f); // #ffe2a8
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        bannerText = text;

        SetVisible(false);
    }

    // 경고 띠: 화면 폭으로 band 그림을 이어 붙인다 (높이 70 = 미리보기 44px × 1.6). edge 1이면 위, 0이면 아래.
    private RectTransform Band(string name, Transform parent, float edge)
    {
        Image image = NewImage(name, parent);
        Sprite sprite = EffectLibrary.Instance.bossBand;
        image.sprite = sprite;
        image.type = Image.Type.Tiled;
        const float height = 70f;
        float referencePixelsPerUnit = GetComponentInParent<Canvas>().referencePixelsPerUnit;
        if (sprite != null)
            image.pixelsPerUnitMultiplier = sprite.rect.height * referencePixelsPerUnit / (sprite.pixelsPerUnit * height);

        RectTransform rt = image.rectTransform;
        rt.anchorMin = new Vector2(0f, edge);
        rt.anchorMax = new Vector2(1f, edge);
        rt.pivot = new Vector2(0.5f, edge);
        rt.sizeDelta = new Vector2(0f, height);
        return rt;
    }

    private static Image NewImage(string name, Transform parent)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
