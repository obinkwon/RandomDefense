using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 증강 카드 창 (Planning/09_증강_모드_명세서.md). 기준: Design/Preview/augment-preview.html (게임 좌표 720×1560 그대로).
// 등급 하나를 뽑아 카드 3장을 보여 준다. 누르면 확인 없이 고르고 창이 내려간다. 다시 뽑기는 고를 때마다 1번, "필드 보기"는 창을 잠시 내린다.
// 열려 있는 동안 게임을 멈춘다. 그래서 움직임은 모두 실제 시간으로 흐른다.
// 고르는 웨이브가 시작되기 전에 AugmentManager가 연다. 증강 모드를 하는 중에는 메뉴 RandomDefense > 증강 카드 창 열기 로 아무 때나 열어 볼 수 있다.
public class AugmentPanel : MonoBehaviour
{
    [Serializable]
    public class Card
    {
        public Button button;
        public CanvasGroup group;
        public LobbyBackground.Sheet swirl;
        public Image icon;
        public Image gate;
        public TMP_Text nameText;
        public TMP_Text kindText;
        public TMP_Text effectText;

        // y: 제자리에서 위로 올라간 높이
        public void Place(float y, float alpha)
        {
            RectTransform rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            group.alpha = alpha;
        }
    }

    public static readonly string[] KindNames = { "공격", "경제", "수비", "소환", "제어", "도박" };
    private static readonly string[] TierNames =
    {
        "<color=#D8DEE6>실버</color>",
        "<color=#FBD964>골드</color>",
        "<color=#FF86B4>프</color><color=#FFBE58>리</color><color=#74E4AC>즘</color>",
    };
    private static readonly Color LabelColor = new Color32(0xf3, 0xe6, 0xd0, 0xff);

    private const float DimAlpha = 0.72f;
    private const float SlideTime = 0.25f;

    [SerializeField] private AugmentTable table;
    [Tooltip("고른 증강을 늘어놓는 줄 (마나 결정 왼쪽)")]
    [SerializeField] private AugmentList list;
    [SerializeField] private GameObject window;
    [Tooltip("창 뒤를 어둡게 가리는 막. 필드를 보는 동안에는 투명해지지만 뒤 버튼은 계속 막는다")]
    [SerializeField] private Image dim;
    [Tooltip("내리고 올리는 부분 (제목, 카드, 아래 버튼 2개)")]
    [SerializeField] private RectTransform content;
    [SerializeField] private TMP_Text headText;
    [SerializeField] private Card[] cards;
    [SerializeField] private Button rerollButton;
    [SerializeField] private TMP_Text rerollText;
    [SerializeField] private Button hideButton;
    [SerializeField] private Button showButton;
    [Tooltip("실버, 골드, 프리즘 차원문 틀")]
    [SerializeField] private Sprite[] gateSprites;
    [Tooltip("공격, 경제, 수비, 소환, 제어, 도박")]
    [SerializeField] private Sprite[] kindSprites;

    private readonly HashSet<int> taken = new HashSet<int>();
    private AugmentTable.Augment[] shown;
    private AugmentTable.Tier tier;
    private int rerollsLeft;
    private bool busy; // 골라서 닫히는 중, 또는 내리고 올리는 중
    private float firstX, stepX; // 첫 카드 자리의 x와 카드 사이 간격

    public AugmentTable Table => table;

    private void Awake()
    {
        window.SetActive(false);
        firstX = Slot(0).anchoredPosition.x;
        stepX = Slot(1).anchoredPosition.x - firstX;
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].button.onClick.AddListener(() => Pick(index));
        }
        rerollButton.onClick.AddListener(Reroll);
        hideButton.onClick.AddListener(() => ShowField(true));
        showButton.onClick.AddListener(() => ShowField(false));
    }

    // 카드가 들어 있는 자리
    private RectTransform Slot(int index) => (RectTransform)cards[index].button.transform.parent;

    private void Update()
    {
        if (!window.activeSelf)
            return;
        foreach (Card card in cards)
            card.swirl.Show(Time.unscaledTime);
    }

    // 게임을 멈추고 새 등급으로 카드를 띄운다. 증강 모드에서 게임이 돌고 있고 고를 증강이 남았을 때만 열리고 true.
    public bool Open(int wave)
    {
        GameManager game = GameManager.Instance;
        if (window.activeSelf || AugmentManager.Instance == null || game == null || game.CurrentState != GameState.Playing || !table.TryRollTier(taken, out tier))
            return false;

        game.PauseGame();
        if (SummonManager.Instance != null)
            SummonManager.Instance.ClearSelection();
        if (list != null)
            list.Close();

        busy = false;
        rerollsLeft = table.rerolls;
        shown = new AugmentTable.Augment[cards.Length];
        headText.text = $"{wave}웨이브 · {TierNames[(int)tier]}";
        showButton.gameObject.SetActive(false);
        window.SetActive(true);
        Slide(0f);
        Deal();
        return true;
    }

    private void Reroll()
    {
        if (busy || rerollsLeft <= 0)
            return;
        rerollsLeft--;
        Deal();
    }

    private void Deal()
    {
        table.Draw(tier, taken, shown);
        int count = Array.FindAll(shown, augment => augment != null).Length;
        for (int i = 0; i < cards.Length; i++)
        {
            // 남은 증강이 3개보다 적으면 그만큼만, 가운데로 모아 보인다.
            RectTransform slot = Slot(i);
            slot.gameObject.SetActive(shown[i] != null);
            slot.anchoredPosition = new Vector2(firstX + stepX * (i + (cards.Length - count) * 0.5f), slot.anchoredPosition.y);
            if (shown[i] == null)
                continue;

            cards[i].gate.sprite = gateSprites[(int)tier];
            cards[i].icon.sprite = kindSprites[(int)shown[i].kind];
            cards[i].nameText.text = shown[i].name;
            cards[i].kindText.text = KindNames[(int)shown[i].kind];
            cards[i].effectText.text = Mark(shown[i].effect);
        }

        rerollText.text = $"다시 뽑기 {rerollsLeft}/{table.rerolls}";
        bool canReroll = rerollsLeft > 0 && table.Pool(tier, taken).Count > count; // 바꿀 카드가 남았을 때만
        rerollText.color = canReroll ? LabelColor : LabelColor * new Color(0.55f, 0.55f, 0.55f, 1f);
        rerollButton.interactable = canReroll;

        StopAllCoroutines();
        StartCoroutine(Rise());
    }

    // 낱말 가운데서 줄이 바뀌지 않게 묶고, 숫자는 금색으로.
    public static string Mark(string effect)
    {
        string[] words = effect.Split(' ');
        for (int i = 0; i < words.Length; i++)
            words[i] = "<nobr>" + Regex.Replace(words[i], @"[+-]?\d+(\.\d+)?(%|개|초|마리|명|칸|배)?", "<color=#F2C230><b>$0</b></color>") + "</nobr>";
        return string.Join(" ", words);
    }

    private void Pick(int index)
    {
        if (busy)
            return;
        busy = true;
        taken.Add(shown[index].id);
        StopAllCoroutines();
        StartCoroutine(RunPick(index));
    }

    private void ShowField(bool field)
    {
        if (busy)
            return;
        StopAllCoroutines();
        foreach (Card card in cards)
            card.Place(0f, 1f);
        StartCoroutine(RunShowField(field));
    }

    // 카드가 왼쪽부터 0.1초씩 늦게 아래에서 떠오른다.
    private IEnumerator Rise()
    {
        for (float time = 0f; ; time += Time.unscaledDeltaTime)
        {
            float left = 0f;
            for (int i = 0; i < cards.Length; i++)
            {
                left = 1f - Mathf.Clamp01((time - 0.1f * i) / 0.35f);
                left *= left;
                cards[i].Place(-60f * left, 1f - left);
            }
            if (left <= 0f) // 마지막 카드까지 자리잡음
                yield break;
            yield return null;
        }
    }

    // 고른 카드는 올라가고 나머지는 흐려진 뒤 창이 내려간다.
    private IEnumerator RunPick(int index)
    {
        for (float time = 0f; time < 0.6f; time += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, time / 0.2f);
            for (int i = 0; i < cards.Length; i++)
                cards[i].Place(i == index ? 24f * t : 0f, i == index ? 1f : Mathf.Lerp(1f, 0.2f, t));
            yield return null;
        }

        GameMessage.Info("증강 적용: " + shown[index].name, 2f);
        yield return RunSlide(0f, 1f);
        window.SetActive(false);
        AugmentManager.Instance.Apply(shown[index].id);
        if (list != null)
            list.Add(shown[index], kindSprites[(int)shown[index].kind]);
        else
            Debug.LogError("InGame 씬에 고른 증강 줄이 없습니다. 메뉴 RandomDefense > HUD 배치를 실행하고 씬을 저장하세요.");
        GameManager.Instance.ResumeGame();
    }

    private IEnumerator RunShowField(bool field)
    {
        busy = true;
        showButton.gameObject.SetActive(field);
        yield return RunSlide(field ? 0f : 1f, field ? 1f : 0f);
        busy = false;
    }

    private IEnumerator RunSlide(float from, float to)
    {
        for (float time = 0f; time < SlideTime; time += Time.unscaledDeltaTime)
        {
            float t = time / SlideTime;
            Slide(Mathf.Lerp(from, to, t * t));
            yield return null;
        }
        Slide(to);
    }

    // down: 0이면 제자리, 1이면 화면 아래로 다 내려감
    private void Slide(float down)
    {
        // 화면이 기준보다 길어도 다 나가게 창과 내용 높이의 절반씩
        float distance = (((RectTransform)window.transform).rect.height + content.rect.height) * 0.5f;
        content.anchoredPosition = new Vector2(0f, -distance * down);
        Color color = dim.color;
        color.a = DimAlpha * (1f - down);
        dim.color = color;
    }
}
