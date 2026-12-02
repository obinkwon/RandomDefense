using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 인게임 HUD: 위쪽 카운터, 오른쪽 위 진행 버튼, 아래쪽 조합표·소환·조합·판매·취소 버튼 (취소는 늘 보이고 모드일 때만 눌린다).
// 조합: 조합 버튼으로 조합 모드에 들어가 필드 직업을 눌러 재료를 고르고(최대 4), "조합하기"로 조합한다.
// 조합 모드 동안 조합 버튼은 "조합하기"로 바뀌고 마나 결정 색 테두리로 깜빡인다. 고른 개수는 숨긴다 (히든 재료 수가 드러나지 않게).
// 기준: DesignPreview/combine-preview.html
// 조합표를 열어도 조합 모드는 유지되고, 열려 있는 동안 조합·취소 버튼과 필드 선택만 막힌다.
public class GameUI : MonoBehaviour
{
    [Header("Counters (위쪽)")]
    [SerializeField] private TMP_Text crystalText;
    [SerializeField] private TMP_Text lifeText;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text enemyText;

    [Tooltip("카운터 5개를 담은 가운데 줄. 오른쪽 위 버튼과 겹치면 왼쪽으로 민다.")]
    [SerializeField] private RectTransform counterRow;

    [Header("Job Info (직업을 고르면 카운터 자리에)")]
    [SerializeField] private GameObject counterGroup;
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private Image infoPortrait;
    [SerializeField] private TMP_Text infoName;
    [SerializeField] private Image infoGradeTag;
    [SerializeField] private TMP_Text infoGrade;
    [SerializeField] private TMP_Text infoRole;
    [SerializeField] private TMP_Text infoDamage;
    [SerializeField] private TMP_Text infoSpeed;
    [SerializeField] private TMP_Text infoPrice;

    [Header("Top Menu (오른쪽 위)")]
    [Tooltip("< 버튼. 누르면 일시정지·배속·설정이 왼쪽으로 펼쳐진다.")]
    [SerializeField] private Button menuToggle;
    [SerializeField] private RectTransform menuChevron;
    [SerializeField] private GameObject topMenu;
    [Tooltip("펼쳤을 때 토글 버튼 그림 (X). 배속 > 아이콘과 헷갈리지 않게.")]
    [SerializeField] private Sprite closeSprite;
    private Sprite menuSprite;

    [Header("Buttons")]
    [SerializeField] private Button summonButton;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button fastButton;
    [SerializeField] private Button combineButton;
    [SerializeField] private Button sellButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button tableButton;

    [Header("Panels")]
    [SerializeField] private RecipeTablePanel tablePanel;
    [SerializeField] private SettingsPanel settingsPanel;
    [Tooltip("일시정지 팻말: 화면 전체를 덮는 어두운 막. 누르면 이어서 진행한다.")]
    [SerializeField] private Button pausePanel;
    [Tooltip("잠깐 떴다 사라지는 안내 글자")]
    [SerializeField] private TMP_Text toastText;

    [Header("Pause Icon")]
    [SerializeField] private Sprite pauseSprite;
    [SerializeField] private Sprite playSprite;

    private TMP_Text combineLabel;
    private Outline combineOutline;
    private TMP_Text sellLabel;
    private Outline sellOutline;
    private LayoutElement combineSize;
    private LayoutElement sellSize;
    private float toastUntil;

    [Header("Speed Icon")]
    [SerializeField] private Sprite fastSprite;
    [SerializeField] private Sprite normalSprite;

    private void Awake()
    {
        // 씬에 EventSystem이 없으면 버튼이 눌리지 않는다. 새 Input System용 모듈로 만든다.
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private void Start()
    {
        menuSprite = menuToggle.image.sprite;
        menuToggle.onClick.AddListener(() => SetMenuOpen(!topMenu.activeSelf));
        SetMenuOpen(false);
        summonButton.onClick.AddListener(OnSummon);
        pauseButton.onClick.AddListener(TogglePause);
        if (pausePanel != null)
            pausePanel.onClick.AddListener(() => GameManager.Instance.ResumeGame());
        fastButton.onClick.AddListener(() => GameManager.Instance.SetFast(!GameManager.Instance.IsFast));
        combineButton.onClick.AddListener(OnCombine);
        sellButton.onClick.AddListener(OnSell);
        cancelButton.onClick.AddListener(() =>
        {
            SummonManager.Instance.SetCombineMode(false);
            SummonManager.Instance.SetSellMode(false);
        });
        tableButton.onClick.AddListener(tablePanel.Toggle);
        combineLabel = combineButton.GetComponentInChildren<TMP_Text>();
        combineOutline = combineButton.gameObject.AddComponent<Outline>();
        combineOutline.effectColor = new Color(0.184f, 0.49f, 0.878f); // #2f7de0
        combineOutline.effectDistance = new Vector2(4f, -4f);
        sellLabel = sellButton.GetComponentInChildren<TMP_Text>();
        combineSize = combineButton.GetComponent<LayoutElement>();
        sellSize = sellButton.GetComponent<LayoutElement>();
        sellOutline = sellButton.gameObject.AddComponent<Outline>();
        sellOutline.effectColor = new Color(0.91f, 0.639f, 0.227f); // #e8a33a
        sellOutline.effectDistance = new Vector2(4f, -4f);
        toastText.gameObject.SetActive(false);

        // 카운터 글자 크기를 하나로: 적 수 칸에 가장 긴 값("한도/한도")이 들어가는 자동 크기를 모두에 고정한다.
        int limit = StageManager.Instance.EnemyLimit;
        enemyText.text = $"{limit}/{limit}";
        enemyText.enableAutoSizing = true; // HudSetup이 꺼서 저장해 두므로 잴 때만 켠다
        enemyText.ForceMeshUpdate();
        float counterSize = enemyText.fontSize;
        foreach (TMP_Text counter in new[] { crystalText, lifeText, stageText, timeText, enemyText })
        {
            counter.enableAutoSizing = false;
            counter.fontSize = counterSize;
        }
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        StageManager stage = StageManager.Instance;

        crystalText.text = ManaCrystalManager.Instance.CurrentCrystals.ToString();
        lifeText.text = game.Life.ToString();

        float time = Mathf.Max(0f, stage.RemainingTime);
        stageText.text = $"{stage.CurrentStage}/{stage.MaxStage}";
        timeText.text = $"{(int)time / 60}:{(int)time % 60:00}";
        enemyText.text = $"{stage.CountTowardLimit()}/{stage.EnemyLimit}";

        pauseButton.image.sprite = game.CurrentState == GameState.Paused ? playSprite : pauseSprite;
        // 설정 창도 게임을 멈추지만 그때는 설정 창만 보인다.
        if (pausePanel != null)
            pausePanel.gameObject.SetActive(game.CurrentState == GameState.Paused && !settingsPanel.IsOpen);
        // 버튼은 누르면 바뀔 상태를 보여준다: 빨리 감기 중이면 일반 속도 아이콘
        fastButton.image.sprite = game.IsFast ? normalSprite : fastSprite;

        SummonManager summon = SummonManager.Instance;
        UpdateInfo(summon.SelectedUnit);
        bool tableOpen = tablePanel.IsOpen;
        combineLabel.text = summon.CombineMode ? "조합하기" : "조합";
        sellLabel.text = summon.SellMode ? $"판매하기 +{summon.SellTotal}" : "판매";
        summonButton.interactable = !summon.CombineMode && !summon.SellMode;
        // 한 모드에 있는 동안 다른 모드 버튼은 흐리게 막는다.
        // 한 모드에 있는 동안 다른 모드 버튼은 흐리게 막는다. 취소는 모드일 때만 또렷해진다.
        combineButton.interactable = !tableOpen && !summon.SellMode;
        sellButton.interactable = !tableOpen && !summon.CombineMode;
        cancelButton.interactable = !tableOpen && (summon.CombineMode || summon.SellMode);
        // 막힌 버튼은 테두리만 흐려지므로 글자도 같이 흐리게 한다.
        foreach (Button button in new[] { combineButton, sellButton, cancelButton })
            button.GetComponentInChildren<TMP_Text>().alpha = button.interactable ? 1f : 0.5f;
        // 조합 모드면 파란 테두리를 두르고 0.6초마다 살짝 흐려진다.
        combineOutline.enabled = summon.CombineMode;
        bool dim = summon.CombineMode && (int)(Time.unscaledTime / 0.6f) % 2 == 1;
        combineButton.image.color = dim ? new Color(1f, 1f, 1f, 0.8f) : Color.white;
        sellOutline.enabled = summon.SellMode;
        // 미리보기처럼 모드일 때 버튼이 넓어진다 (조합 160→210, 판매 150→200px의 1.6배).
        if (combineSize != null)
            combineSize.preferredWidth = summon.CombineMode ? 336f : 256f;
        if (sellSize != null)
            sellSize.preferredWidth = summon.SellMode ? 320f : 240f;
        bool sellDim = summon.SellMode && (int)(Time.unscaledTime / 0.6f) % 2 == 1;
        sellButton.image.color = sellDim ? new Color(1f, 1f, 1f, 0.8f) : Color.white;
        tableButton.image.color = tableOpen ? new Color(1f, 0.85f, 0.4f) : Color.white;

        if (toastText.gameObject.activeSelf && Time.unscaledTime > toastUntil)
            toastText.gameObject.SetActive(false);

        AvoidTopButtons();
    }

    // JobGrade, JobRole 순서
    private static readonly string[] GradeNames = { "일반", "고급", "희귀", "영웅", "히든" };
    private static readonly string[] RoleNames = { "단일 딜", "다중 딜", "광역", "둔화", "버프" };

    // 직업 정보 (DesignPreview combine-preview.html "C 상단 카운터 자리"). 떠 있는 동안 카운터를 가린다.
    private void UpdateInfo(JobUnit unit)
    {
        if (infoPanel == null)
            return;

        infoPanel.SetActive(unit != null);
        counterGroup.SetActive(unit == null);
        if (unit == null)
            return;

        JobData job = unit.JobData;
        infoPortrait.sprite = unit.Portrait;
        infoName.text = job.jobName;
        infoGrade.text = GradeNames[(int)job.grade];
        infoGradeTag.color = RecipeTablePanel.GradeColor(job.grade);
        infoRole.text = "역할  " + RoleNames[(int)job.role];
        // 실제 피해는 공격력과 주문력을 더한 값이다 (DamageCalculator).
        infoDamage.text = $"공격력 {job.attackDamage + job.spellPower:0.##} · 사거리 {job.attackRange:0.##}칸";
        infoSpeed.text = $"공격 속도  1초에 {job.attackSpeed:0.##}번";
        if (infoPrice != null)
            infoPrice.text = job.sellPrice.ToString();
    }

    // 펼치면 < 대신 X 버튼이 된다.
    private void SetMenuOpen(bool open)
    {
        topMenu.SetActive(open);
        menuToggle.image.sprite = open ? closeSprite : menuSprite;
        menuChevron.gameObject.SetActive(!open);
    }

    // 카운터 줄은 화면 가운데에 두되, 오른쪽 위 버튼(접힘: < 하나, 펼침: 메뉴까지)과 12px 안으로 붙으면 그만큼 왼쪽으로 민다.
    // 화면 비율이 바뀌어도 맞도록 매 프레임 실제 위치로 계산한다.
    private void AvoidTopButtons()
    {
        RectTransform parent = (RectTransform)counterRow.parent;
        RectTransform leftmost = topMenu.activeSelf ? (RectTransform)topMenu.transform : (RectTransform)menuToggle.transform;
        float buttonsLeft = LeftEdge(leftmost, parent);
        float rowRight = parent.rect.center.x + counterRow.rect.width / 2f;
        float shift = Mathf.Max(0f, rowRight - (buttonsLeft - 12f));
        counterRow.anchoredPosition = new Vector2(-shift, counterRow.anchoredPosition.y);
    }

    // rt의 왼쪽 끝을 parent 좌표로.
    private static readonly Vector3[] corners = new Vector3[4];

    private static float LeftEdge(RectTransform rt, RectTransform parent)
    {
        rt.GetWorldCorners(corners);
        return parent.InverseTransformPoint(corners[0]).x;
    }

    private void Toast(string message)
    {
        toastText.text = message;
        toastText.gameObject.SetActive(true);
        toastUntil = Time.unscaledTime + 2f;
    }

    // 빈 칸이 없으면 소환하지 않고 안내만 띄운다 (F-16). 마나 결정은 쓰지 않는다.
    private void OnSummon()
    {
        SummonManager summon = SummonManager.Instance;
        if (GameManager.Instance.CurrentState == GameState.Playing && !summon.HasEmptySlot)
            Toast("빈 칸이 없어 소환할 수 없어요");
        else if (GameManager.Instance.CurrentState == GameState.Playing && ManaCrystalManager.Instance.CurrentCrystals < summon.SummonCost)
            Toast("마나 결정이 부족합니다");
        else
            summon.TrySummon();
    }

    private void OnCombine()
    {
        SummonManager summon = SummonManager.Instance;
        if (!summon.CombineMode)
            summon.SetCombineMode(true);
        else if (summon.PickCount < 2)
            Toast("조합할 유닛을 2개 이상 고르세요");
        else if (!summon.CombinePicked())
            Toast("이 재료로 만들 수 있는 조합이 없어요");
    }

    private void OnSell()
    {
        SummonManager summon = SummonManager.Instance;
        if (!summon.SellMode)
            summon.SetSellMode(true);
        else if (!summon.SellPicked())
            Toast("판매할 유닛을 1개 이상 고르세요");
    }

    private void TogglePause()
    {
        if (GameManager.Instance.CurrentState == GameState.Paused)
            GameManager.Instance.ResumeGame();
        else
            GameManager.Instance.PauseGame();
    }
}
