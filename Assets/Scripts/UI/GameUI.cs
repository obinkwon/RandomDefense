using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 인게임 HUD (세로형). 기준: Design/Preview/combine-preview-portrait.html
//   위쪽 한 줄: 라이프·스테이지·시간 카운터 + 오른쪽 끝 < 버튼 (누르면 아래로 일시정지·배속·설정).
//   아래쪽: 조합표 버튼(왼쪽 끝)과 마나 결정·적 수 카운터(오른쪽), 그 아래 버튼 줄.
//   버튼 줄은 직업을 고르면 조합·판매·이동(하나 골랐을 때만)·취소로 바뀌고, 고른 게 없으면 비어 있다.
//   직업을 고르면 위쪽 한 줄 자리에 마지막에 고른 직업 정보가 뜨고, 위 카운터와 < 버튼은 숨는다.
public class GameUI : MonoBehaviour
{
    private static GameUI instance;

    [Header("Counters")]
    [SerializeField] private TMP_Text crystalText;
    [SerializeField] private TMP_Text lifeText;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text enemyText;

    [Header("Job Info (직업을 고르면 위쪽 한 줄 자리에)")]
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private Image infoPortrait;
    [SerializeField] private TMP_Text infoName;
    [SerializeField] private JobTag gradeTag;
    [SerializeField] private JobTag roleTag;
    [SerializeField] private JobTag attackTypeTag;
    [Tooltip("수치 숫자: 피해량 · 공격속도 · 사거리")]
    [SerializeField] private TMP_Text statDamage;
    [SerializeField] private TMP_Text statSpeed;
    [SerializeField] private TMP_Text statRange;
    [Tooltip("숫자 바로 아래 늘어난 값(+ 초록) · 줄어든 값(- 빨강). 0이면 안 씀")]
    [SerializeField] private TMP_Text deltaDamage;
    [SerializeField] private TMP_Text deltaSpeed;
    [SerializeField] private TMP_Text deltaRange;
    [Tooltip("특수공격 칸: 스킬 아이콘 네모. 누르면 자세한 설명이 열리고 닫힌다. 특수공격이 없는 직업이면 숨긴다(자리는 비워 둠).")]
    [SerializeField] private Button infoSkillButton;
    [SerializeField] private Image infoSkillIcon;
    [Tooltip("스킬 아이콘이 아직 없으면 이름 첫 글자")]
    [SerializeField] private TMP_Text infoSkillLetter;
    [Tooltip("특수공격 자세히: 정보 창 아래에 뜨는 창 (아이콘 · 이름 · 설명 · 값)")]
    [SerializeField] private GameObject skillPopup;
    [SerializeField] private Image skillPopupIcon;
    [SerializeField] private TMP_Text skillPopupName;
    [SerializeField] private TMP_Text skillPopupDesc;
    [SerializeField] private TMP_Text skillPopupValue;
    [Tooltip("받은 버프▲ 칸 (오른쪽 정렬). 받은 게 없으면 숨긴다. 누르면 받은 것 전체 목록.")]
    [SerializeField] private Button infoBuffButton;
    [SerializeField] private GameObject buffPopup;
    [Tooltip("받은 버프 목록: 줄마다 이름(왼쪽) · 값(오른쪽). 줄 칸은 글의 부모")]
    [SerializeField] private TMP_Text[] buffPopupNames;
    [SerializeField] private TMP_Text[] buffPopupValues;
    [Tooltip("받은 디버프▼ 칸 (오른쪽 끝). 받은 게 없으면 숨긴다. 누르면 받은 것 전체 목록.")]
    [SerializeField] private Button infoDebuffButton;
    [SerializeField] private GameObject debuffPopup;
    [SerializeField] private TMP_Text[] debuffPopupNames;
    [SerializeField] private TMP_Text[] debuffPopupValues;
    [SerializeField] private TMP_Text infoPrice;

    [Header("Top Menu (오른쪽 위)")]
    [Tooltip("< 버튼. 누르면 일시정지·배속·설정이 아래로 펼쳐진다.")]
    [SerializeField] private Button menuToggle;
    [SerializeField] private RectTransform menuChevron;
    [SerializeField] private GameObject topMenu;
    [Tooltip("펼쳤을 때 토글 버튼 그림 (X). 배속 > 아이콘과 헷갈리지 않게.")]
    [SerializeField] private Sprite closeSprite;
    private Sprite menuSprite;

    [Header("Buttons")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button fastButton;
    [SerializeField] private Button tableButton;

    [Header("Action Bar (직업을 골랐을 때 아래 버튼 줄)")]
    [SerializeField] private GameObject actionBar;
    [SerializeField] private Button combineButton;
    [SerializeField] private Button sellButton;
    [SerializeField] private Button moveButton;
    [SerializeField] private Button cancelButton;

    [Header("Panels")]
    [SerializeField] private RecipeTablePanel tablePanel;
    [Tooltip("등급별 강화 창 (아래쪽 UI 자리를 꽉 채움)")]
    [SerializeField] private UpgradePanel upgradePanel;
    [Tooltip("조합표 버튼 오른쪽 강화 버튼")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private SettingsPanel settingsPanel;
    [Tooltip("일시정지 팻말: 화면 전체를 덮는 어두운 막. 누르면 이어서 진행한다.")]
    [SerializeField] private Button pausePanel;
    [Tooltip("잠깐 떴다 사라지는 안내 글자")]
    [SerializeField] private TMP_Text toastText;

    [Header("Pause Icon")]
    [SerializeField] private Sprite pauseSprite;
    [SerializeField] private Sprite playSprite;

    [Header("Speed Icon")]
    [SerializeField] private Sprite fastSprite;
    [SerializeField] private Sprite normalSprite;

    private TMP_Text combineLabel;
    private TMP_Text sellLabel;
    private Outline moveOutline;
    private CanvasGroup combineGroup;
    private Button[] actionButtons;
    // 위쪽·아래쪽 카운터에 마지막으로 쓴 값. 바뀔 때만 글자를 새로 만든다 (매 프레임 문자열 생성 방지).
    private int shownCrystals = -1, shownLife = -1, shownStage = -1, shownMaxStage = -1, shownTime = -1;
    private int shownEnemies = -1, shownEnemyLimit = -1, shownCombineCount = -1, shownSell = -1;
    private float toastUntil;
    private const float PortraitScale = 138f * 1.6f / 128f;
    private JobUnit skillUnit; // 특수공격 자세히를 연 직업. 바뀌면 닫는다.

    private void Awake()
    {
        instance = this;

        // 씬에 EventSystem이 없으면 버튼이 눌리지 않는다. 새 Input System용 모듈로 만든다.
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private void Start()
    {
        menuSprite = menuToggle.image.sprite;
        menuToggle.onClick.AddListener(() => SetMenuOpen(!topMenu.activeSelf));
        SetMenuOpen(false);
        pauseButton.onClick.AddListener(TogglePause);
        if (pausePanel != null)
            pausePanel.onClick.AddListener(() => GameManager.Instance.ResumeGame());
        fastButton.onClick.AddListener(() => GameManager.Instance.SetFast(!GameManager.Instance.IsFast));
        // 조합표와 강화 창은 하나만 연다.
        tableButton.onClick.AddListener(() =>
        {
            if (upgradePanel != null)
                upgradePanel.Close();
            tablePanel.Toggle();
        });
        if (upgradeButton != null && upgradePanel != null)
            upgradeButton.onClick.AddListener(() =>
            {
                tablePanel.Close();
                upgradePanel.Toggle();
            });
        if (infoSkillButton != null)
            infoSkillButton.onClick.AddListener(() => TogglePopup(skillPopup));
        if (infoBuffButton != null)
            infoBuffButton.onClick.AddListener(() => TogglePopup(buffPopup));
        if (infoDebuffButton != null)
            infoDebuffButton.onClick.AddListener(() => TogglePopup(debuffPopup));

        combineButton.onClick.AddListener(OnCombine);
        sellButton.onClick.AddListener(() => SummonManager.Instance.SellSelected());
        moveButton.onClick.AddListener(() => SummonManager.Instance.SetMoving(!SummonManager.Instance.Moving));
        cancelButton.onClick.AddListener(() => SummonManager.Instance.ClearSelection());
        combineLabel = combineButton.GetComponentInChildren<TMP_Text>();
        sellLabel = sellButton.GetComponentInChildren<TMP_Text>();
        combineGroup = combineButton.GetComponent<CanvasGroup>();
        actionButtons = new[] { combineButton, sellButton, moveButton, cancelButton };
        moveOutline = moveButton.gameObject.AddComponent<Outline>();
        moveOutline.effectColor = new Color(0.184f, 0.49f, 0.878f); // #2f7de0
        moveOutline.effectDistance = new Vector2(4f, -4f);
        toastText.gameObject.SetActive(false);
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        StageManager stage = StageManager.Instance;

        int crystals = ManaCrystalManager.Instance.CurrentCrystals;
        if (crystals != shownCrystals)
        {
            shownCrystals = crystals;
            crystalText.text = crystals.ToString();
        }

        if (game.Life != shownLife)
        {
            shownLife = game.Life;
            lifeText.text = shownLife.ToString();
        }

        if (stage.CurrentStage != shownStage || stage.MaxStage != shownMaxStage)
        {
            shownStage = stage.CurrentStage;
            shownMaxStage = stage.MaxStage;
            stageText.text = $"{shownStage}/{shownMaxStage}";
        }

        int time = (int)Mathf.Max(0f, stage.RemainingTime);
        if (time != shownTime)
        {
            shownTime = time;
            timeText.text = $"{time / 60}:{time % 60:00}";
        }

        int enemies = stage.CountTowardLimit();
        if (enemies != shownEnemies || stage.EnemyLimit != shownEnemyLimit)
        {
            shownEnemies = enemies;
            shownEnemyLimit = stage.EnemyLimit;
            enemyText.text = $"{enemies}/{shownEnemyLimit}";
        }

        pauseButton.image.sprite = game.CurrentState == GameState.Paused ? playSprite : pauseSprite;
        // 설정 창도 게임을 멈추지만 그때는 설정 창만 보인다.
        if (pausePanel != null)
            pausePanel.gameObject.SetActive(game.CurrentState == GameState.Paused && !settingsPanel.IsOpen);
        // 버튼은 누르면 바뀔 상태를 보여준다: 빨리 감기 중이면 일반 속도 아이콘
        fastButton.image.sprite = game.IsFast ? normalSprite : fastSprite;

        SummonManager summon = SummonManager.Instance;
        UpdateInfo(summon.LastSelected);

        // 아래 버튼 줄: 고른 직업이 있을 때만. 조합은 2개 이상일 때 또렷, 이동은 하나만 골랐을 때만.
        int count = summon.SelectedCount;
        bool tableOpen = tablePanel.IsOpen;
        actionBar.SetActive(count > 0);
        if (count > 0)
        {
            if (count != shownCombineCount)
            {
                shownCombineCount = count;
                combineLabel.text = count >= 2 ? $"조합 {count}" : "조합";
            }
            combineGroup.alpha = count >= 2 ? 1f : 0.6f;
            if (summon.SellTotal != shownSell)
            {
                shownSell = summon.SellTotal;
                sellLabel.text = $"판매 +{shownSell}";
            }
            moveButton.gameObject.SetActive(count == 1);
            moveOutline.enabled = summon.Moving;
            foreach (Button button in actionButtons)
                button.interactable = !tableOpen;
        }

        tableButton.image.color = tableOpen ? new Color(1f, 0.85f, 0.4f) : Color.white;

        if (toastText.gameObject.activeSelf && Time.unscaledTime > toastUntil)
            toastText.gameObject.SetActive(false);
    }

    // 직업 정보 창 아래로 배치 칸 바로 위 길이 InfoRoadPeek칸만큼 보이게 하는 배율 (위 끝 기준으로 통째로 줄인다). 넘지 않으면 1.
    private const float InfoRoadPeek = 0.4f; // 칸 (1 = 길 한 줄 전부)
    private const float InfoSideMargin = 13f; // 위 카운터 줄·< 버튼의 화면 좌우 여백과 같다

    private static float InfoFitScale(RectTransform info, float top)
    {
        Camera cam = Camera.main;
        RectTransform parent = info.parent as RectTransform;
        Canvas canvas = info.GetComponentInParent<Canvas>();
        float slotTop = SummonManager.Instance.SlotTopY;
        if (cam == null || parent == null || canvas == null || float.IsNaN(slotTop))
            return 1f;

        Canvas root = canvas.rootCanvas;
        Camera uiCam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        Vector3 screen = cam.WorldToScreenPoint(new Vector3(0f, slotTop + InfoRoadPeek, 0f));
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCam, out Vector2 local))
            return 1f;

        float room = parent.rect.yMax + top - local.y; // 창 위 끝부터 보이는 길 위 끝까지
        return Mathf.Clamp(room / info.rect.height, 0.1f, 1f);
    }

    // 직업 정보 (F-23). 위쪽 카운터 바로 아래(미리보기 y 72 → 115), 보스 체력바가 떠 있으면 그 아래(108 → 173).
    // 카운터와 < 버튼은 그대로 보이고, 펼친 메뉴만 접는다 (창이 메뉴 자리를 덮으므로).
    private void UpdateInfo(JobUnit unit)
    {
        bool show = unit != null;
        infoPanel.SetActive(show);
        if (show && topMenu.activeSelf)
            SetMenuOpen(false);
        if (!show)
        {
            skillUnit = null;
            return;
        }

        RectTransform infoRect = (RectTransform)infoPanel.transform;
        bool bossBar = BossHpBar.Instance != null && BossHpBar.Instance.Showing;
        float infoTop = bossBar ? -173f : -115f;
        infoRect.anchoredPosition = new Vector2(0f, infoTop);
        float infoScale = InfoFitScale(infoRect, infoTop);
        infoRect.localScale = Vector3.one * infoScale;
        // 통째로 줄여도 보이는 폭은 위 카운터 줄과 같게 (좌우 여백 InfoSideMargin). 줄인 만큼 폭을 늘려 둔다.
        float hudWidth = ((RectTransform)infoRect.parent).rect.width;
        infoRect.sizeDelta = new Vector2((hudWidth - InfoSideMargin * 2f) / infoScale - hudWidth, infoRect.sizeDelta.y);

        JobData job = unit.JobData;
        // 모든 직업 같은 배율: 그림 1px = 1.725 (미리보기 256 그림을 138px × 1.6, 게임 그림은 128 기준)
        // 가로는 미리보기처럼 몸(불투명한 곳)의 가운데를 칸 가운데에 맞춘다.
        Sprite portrait = unit.Portrait;
        infoPortrait.sprite = portrait;
        if (portrait != null)
        {
            RectTransform rt = infoPortrait.rectTransform;
            rt.sizeDelta = portrait.rect.size * PortraitScale;
            rt.anchoredPosition = new Vector2(-BodyCenterX(portrait) * PortraitScale, rt.anchoredPosition.y);
        }
        infoName.text = job.jobName;
        gradeTag.SetGrade(job.grade);
        roleTag.SetRole(job.role);
        // 실제 피해는 공격력과 주문력을 더한 값이다 (DamageCalculator).
        // 늘어난 값(농부 풍작, 받은 든든한 한 끼, 받은 집중 경호, 등급 강화)은 더한 값 하나로 숫자 아래 초록 글씨. 피해량·사거리는 정수, 공격속도는 소수 둘째 자리, 0이면 안 씀.
        float baseDamage = job.attackDamage + job.spellPower;
        bool hasAttack = unit.TryGetComponent(out JobAttack attack);
        float bonus = hasAttack ? baseDamage * (attack.DamageMultiplier - 1f) : 0f;
        attackTypeTag.SetAttackType(job.spellPower > job.attackDamage);
        statDamage.text = $"{baseDamage:0.##}";
        statSpeed.text = $"{job.attackSpeed:0.##}";
        statRange.text = $"{job.attackRange:0.##}";
        // 줄어든 값(철벽 중인 오크 대장)은 빨간 글씨로 늘어난 값 옆에. 실제로는 그 보스가 받는 피해만 줄어든다 (Enemy).
        float ironWall = Enemy.GuardDebuffPercent;
        string damageUp = DeltaText(bonus, 0);
        string damageDown = DeltaText(-baseDamage * ironWall / 100f, 0);
        deltaDamage.text = damageUp.Length > 0 && damageDown.Length > 0 ? damageUp + " " + damageDown : damageUp + damageDown;
        float guard = hasAttack ? attack.GuardBonusPercent : 0f;
        float speedBonus = hasAttack ? job.attackSpeed * (attack.AttackSpeedMultiplier - 1f) : 0f;
        deltaSpeed.text = DeltaText(speedBonus, 2);
        deltaRange.text = DeltaText(0f, 0);

        // 특수공격 칸: 다른 직업을 고르면 자세한 설명은 닫는다. 값(풍작 %)은 열려 있는 동안 매 프레임 새로.
        if (infoSkillButton != null)
        {
            if (unit != skillUnit)
            {
                skillUnit = unit;
                skillPopup.SetActive(false);
                if (buffPopup != null)
                    buffPopup.SetActive(false);
                if (debuffPopup != null)
                    debuffPopup.SetActive(false);
            }

            // 미리보기처럼 특수공격이 있는 직업이면 칸을 보인다. 설명·값은 동작하는 특수공격이면 JobAttack, 아니면 데이터의 설명만.
            bool hasSkill = !string.IsNullOrEmpty(job.skillName);
            infoSkillButton.gameObject.SetActive(hasSkill);
            if (!hasSkill)
                skillPopup.SetActive(false);
            else
            {
                bool hasIcon = job.skillIcon != null;
                infoSkillIcon.sprite = job.skillIcon;
                infoSkillIcon.enabled = hasIcon;
                infoSkillLetter.text = hasIcon ? "" : job.skillName.Substring(0, 1);
                if (skillPopup.activeSelf)
                {
                    string description = null, value = null;
                    if (!hasAttack || !attack.TryGetSkillLine(out description, out value))
                        description = job.skillDescription;
                    skillPopupIcon.sprite = job.skillIcon;
                    skillPopupIcon.gameObject.SetActive(hasIcon);
                    skillPopupName.text = job.skillName;
                    skillPopupDesc.text = description;
                    skillPopupValue.text = value;
                    skillPopupValue.gameObject.SetActive(!string.IsNullOrEmpty(value));
                }
            }
        }

        // 받은 버프▲ 칸: 경호원 집중 경호와 요리사 든든한 한 끼. 받은 게 없으면 칸과 목록을 숨긴다. 여럿이면 한 줄씩.
        if (infoBuffButton != null)
        {
            float meal = hasAttack ? attack.MealBonusPercent : 0f;
            rows.Clear();
            if (meal > 0f)
                rows.Add(("든든한 한 끼 (요리사)", $"피해량 +{meal:0.##}%"));
            if (guard > 0f)
                rows.Add(("집중 경호 (경호원)", $"공격속도 +{guard:0.##}%"));
            ShowList(infoBuffButton, buffPopup, buffPopupNames, buffPopupValues);
        }

        // 받은 디버프▼ 칸: 철벽 중인 오크 대장이 있으면 모든 아군에게. 받은 게 없으면 칸과 목록을 숨긴다.
        if (infoDebuffButton != null)
        {
            rows.Clear();
            if (ironWall > 0f)
                rows.Add(("철벽 (오크 대장)", $"보스 피해량 -{ironWall:0.##}%"));
            ShowList(infoDebuffButton, debuffPopup, debuffPopupNames, debuffPopupValues);
        }
        infoPrice.text = job.sellPrice.ToString();
    }

    // 받은 버프·디버프 목록 줄 (이름, 값). 매 프레임 다시 쓰는 임시 목록.
    private readonly System.Collections.Generic.List<(string name, string value)> rows = new System.Collections.Generic.List<(string, string)>();

    // rows가 비면 칸과 목록을 숨긴다. 목록이 열려 있으면 줄마다 이름·값을 쓰고 남는 줄은 숨긴다.
    private void ShowList(Button slot, GameObject popup, TMP_Text[] names, TMP_Text[] values)
    {
        bool has = rows.Count > 0;
        slot.gameObject.SetActive(has);
        if (!has)
        {
            popup.SetActive(false);
            return;
        }
        if (!popup.activeSelf)
            return;
        for (int i = 0; i < names.Length; i++)
        {
            bool used = i < rows.Count;
            names[i].transform.parent.gameObject.SetActive(used);
            if (!used)
                continue;
            names[i].text = rows[i].name;
            values[i].text = rows[i].value;
        }
    }

    // 자세히 창은 하나만: 열면 다른 창은 닫는다.
    private void TogglePopup(GameObject open)
    {
        bool show = !open.activeSelf;
        foreach (GameObject popup in new[] { skillPopup, buffPopup, debuffPopup })
            if (popup != null)
                popup.SetActive(false);
        open.SetActive(show);
    }

    // 늘어난 값(+ 초록)과 줄어든 값(- 빨강). digits 자리에서 반올림해 0이면 빈 글자.
    private static string DeltaText(float change, int digits)
    {
        float rounded = (float)System.Math.Round(change, digits);
        if (rounded > 0f)
            return $"<color=#7DFF8A>+{rounded:0.##}</color>";
        if (rounded < 0f)
            return $"<color=#FF8A8A>-{-rounded:0.##}</color>";
        return "";
    }

    // 그림 몸(불투명한 곳) 좌우 가운데의 x (그림 px, 기준점에서). 타이트 메시 꼭짓점으로 잰다.
    private static float BodyCenterX(Sprite sprite)
    {
        Vector2[] vertices = sprite.vertices;
        if (vertices == null || vertices.Length == 0)
            return 0f;

        float min = float.MaxValue, max = float.MinValue;
        foreach (Vector2 v in vertices)
        {
            min = Mathf.Min(min, v.x);
            max = Mathf.Max(max, v.x);
        }
        return (min + max) * 0.5f * sprite.pixelsPerUnit;
    }

    // 펼치면 < 대신 X 버튼이 된다.
    private void SetMenuOpen(bool open)
    {
        topMenu.SetActive(open);
        menuToggle.image.sprite = open ? closeSprite : menuSprite;
        menuChevron.gameObject.SetActive(!open);
    }

    // 잠깐 떴다 사라지는 안내 글자 (화면 가운데)
    public static void Toast(string message)
    {
        if (instance == null)
            return;

        instance.toastText.text = message;
        instance.toastText.gameObject.SetActive(true);
        instance.toastUntil = Time.unscaledTime + 2f;
    }

    private void OnCombine()
    {
        SummonManager summon = SummonManager.Instance;
        if (summon.SelectedCount < 2)
            Toast("조합할 유닛을 2개 이상 고르세요");
        else if (!summon.CombineSelected())
            Toast("이 재료로 만들 수 있는 조합이 없어요");
    }

    private void TogglePause()
    {
        if (GameManager.Instance.CurrentState == GameState.Paused)
            GameManager.Instance.ResumeGame();
        else
            GameManager.Instance.PauseGame();
    }
}
