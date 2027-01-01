using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 인게임 HUD (세로형). 기준: Design/Preview/combine-preview-portrait.html
//   위쪽 두 줄: 시간 바(흐른 만큼 참), 몬스터 바. 웨이브와 라이프(결계석)는 맵에 있다 (FieldStatus).
//   직업을 고르면 위쪽 바 자리에 직업 정보, 직업 옆에 판매·조합 버튼 (UnitActions).
//   맨 아래: 마나 결정, 그 밑에 조합표·강화·난입·배속·설정 버튼 줄.
public class GameUI : MonoBehaviour
{
    private static GameUI instance;

    [Header("Counters")]
    [SerializeField] private TMP_Text crystalText;
    [Tooltip("마나 결정 카운터. 강화 창을 열면 그 위로 올라간다")]
    [SerializeField] private RectTransform crystalCounter;
    [Tooltip("마나 결정 위의 고른 증강 줄")]
    [SerializeField] private AugmentList augmentList;

    [Header("Top Bars (직업 정보를 띄우면 숨김)")]
    [SerializeField] private GameObject topBars;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private Image timeFill;
    [SerializeField] private TMP_Text enemyText;
    [SerializeField] private Image enemyFill;
    [SerializeField] private Sprite timeFillSprite;
    [SerializeField] private Sprite enemyFillSprite;
    [Tooltip("빨간 바: 보스 스테이지 시간, 몬스터 80마리부터")]
    [SerializeField] private Sprite dangerFillSprite;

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

    [Header("Buttons")]
    [SerializeField] private Button fastButton;
    [SerializeField] private Button tableButton;

    [Header("Panels")]
    [SerializeField] private RecipeTablePanel tablePanel;
    [Tooltip("등급별 강화 창 (아래쪽 UI 자리를 꽉 채움)")]
    [SerializeField] private UpgradePanel upgradePanel;
    [Tooltip("조합표 버튼 오른쪽 강화 버튼")]
    [SerializeField] private Button upgradeButton;
    [Tooltip("난입 창 (강화 창과 같은 자리)")]
    [SerializeField] private IntrusionPanel intrusionPanel;
    [SerializeField] private Button intrusionButton;
    [Tooltip("난입 버튼 가운데 남은 대기 초")]
    [SerializeField] private TMP_Text intrusionCooldown;

    [Header("Speed Icon")]
    [SerializeField] private Sprite fastSprite;
    [SerializeField] private Sprite normalSprite;

    // 마지막으로 쓴 값. 바뀔 때만 글자를 새로 만든다 (매 프레임 문자열 생성 방지).
    private int shownCrystals = -1, shownTime = -1, shownEnemies = -1, shownEnemyLimit = -1, shownCooldown = -1;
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
        fastButton.onClick.AddListener(PressFast);
        // 조합표·강화·난입 창은 하나만 연다.
        tableButton.onClick.AddListener(() =>
        {
            if (upgradePanel != null)
                upgradePanel.Close();
            if (intrusionPanel != null)
                intrusionPanel.Close();
            tablePanel.Toggle();
        });
        if (upgradeButton != null && upgradePanel != null)
            upgradeButton.onClick.AddListener(() =>
            {
                tablePanel.Close();
                if (intrusionPanel != null)
                    intrusionPanel.Close();
                if (DailyTable.Now.noUpgrade)
                {
                    GameMessage.Info("오늘은 강화할 수 없습니다");
                    Sfx.Play(Sfx.Deny);
                    return;
                }
                upgradePanel.Toggle();
            });
        if (intrusionButton != null && intrusionPanel != null)
            intrusionButton.onClick.AddListener(() =>
            {
                tablePanel.Close();
                if (upgradePanel != null)
                    upgradePanel.Close();
                intrusionPanel.Toggle();
            });
        if (infoSkillButton != null)
            infoSkillButton.onClick.AddListener(() => TogglePopup(skillPopup));
        if (infoBuffButton != null)
            infoBuffButton.onClick.AddListener(() => TogglePopup(buffPopup));
        if (infoDebuffButton != null)
            infoDebuffButton.onClick.AddListener(() => TogglePopup(debuffPopup));
    }

    // 열려 있는 조합표·강화·난입 창을 닫는다 (다른 사람 화면으로 넘어갈 때).
    public static void ClosePanels()
    {
        instance.tablePanel.Close();
        instance.upgradePanel.Close();
        if (instance.intrusionPanel != null)
            instance.intrusionPanel.Close();
    }

    private void Update()
    {
        // 다른 사람의 화면을 보는 동안에는 그 사람의 마나 결정, 적 수, 시간을 보이고 버튼 줄을 숨긴다.
        bool viewing = MultiView.IsViewing;
        GameManager game = GameManager.Instance;
        StageManager stage = StageManager.Instance;

        int crystals = viewing ? MultiView.Crystals : ManaCrystalManager.Instance.CurrentCrystals;
        if (crystals != shownCrystals)
        {
            shownCrystals = crystals;
            crystalText.text = crystals.ToString();
        }

        int time = Mathf.CeilToInt(Mathf.Max(0f, viewing ? MultiView.StageLeft : stage.RemainingTime));
        if (time != shownTime)
        {
            shownTime = time;
            timeText.text = $"{time / 60}:{time % 60:00}";
        }
        // 보스가 살아 있는 동안만 빨강, 마지막 10초는 깜박임. 잡은 뒤에는 시간이 다 돼도 지지 않으므로 평소 호박색.
        bool bossAlive = viewing ? MultiView.BossAlive : StageManager.IsBossAlive();
        SetGauge(timeFill, viewing ? MultiView.Progress : stage.Progress, bossAlive ? dangerFillSprite : timeFillSprite, bossAlive && time <= 10);

        int mine = stage.CountTowardLimit();
        int enemies = viewing ? MultiView.EnemyCount : mine;
        if (enemies != shownEnemies || stage.EnemyLimit != shownEnemyLimit)
        {
            shownEnemies = enemies;
            shownEnemyLimit = stage.EnemyLimit;
            enemyText.text = $"{enemies}/{shownEnemyLimit}";
        }

        bool crowded = enemies >= stage.EnemyLimit * CrowdRatio;
        SetGauge(enemyFill, (float)enemies / stage.EnemyLimit, crowded ? dangerFillSprite : enemyFillSprite, crowded);
        // 위험한 동안 경고가 계속 떠 있다. 결과 화면이 나오면 끈다.
        bool ended = game.CurrentState == GameState.Cleared || game.CurrentState == GameState.GameOver;
        // 경고는 다른 사람을 보는 동안에도 내 것이다.
        GameMessage.CrowdWarning(mine >= stage.EnemyLimit * CrowdRatio && !ended ? mine : 0, stage.EnemyLimit);

        GameObject buttonRow = tableButton.transform.parent.gameObject;
        if (buttonRow.activeSelf == viewing)
            buttonRow.SetActive(!viewing);

        // 버튼은 누르면 바뀔 상태를 보여준다: 빨리 감기 중이면 일반 속도 아이콘
        fastButton.image.sprite = game.IsFast ? normalSprite : fastSprite;
        // 멀티에서 호스트가 아니면 어둡게. 누르면 까닭을 알려 준다.
        bool locked = MultiGame.Instance != null && !MultiGame.Instance.CanChangeSpeed;
        fastButton.image.color = locked ? new Color(0.4f, 0.4f, 0.4f) : Color.white;

        UpdateInfo(SummonManager.Instance.Selected);

        Color open = new Color(1f, 0.85f, 0.4f);
        bool upgradeOpen = upgradePanel.IsOpen;
        tableButton.image.color = tablePanel.IsOpen ? open : Color.white;
        upgradeButton.image.color = DailyTable.Now.noUpgrade ? new Color(0.4f, 0.4f, 0.4f) : upgradeOpen ? open : Color.white;
        bool intrusionOpen = intrusionPanel != null && intrusionPanel.IsOpen;
        UpdateIntrusionButton(intrusionOpen, open);

        // 마나 결정: 버튼 줄 바로 위. 강화·난입 창이 열려 있으면 창 위 10 (미리보기 6px)
        bool raised = upgradeOpen || intrusionOpen;
        crystalCounter.anchorMin = crystalCounter.anchorMax = new Vector2(0.5f, raised ? 1f : 0f);
        crystalCounter.anchoredPosition = new Vector2(0f, raised ? 10f : CrystalBottom);
        // 강화·난입 창이 열리면 줄이 필드까지 올라가므로 숨긴다.
        if (augmentList != null)
            augmentList.Show(!raised);
    }

    private static void PressFast()
    {
        if (MultiGame.Instance != null)
            MultiGame.Instance.PressSpeed();
        else
            GameManager.Instance.SetFast(!GameManager.Instance.IsFast);
    }

    // 난입 버튼: 부를 수 없으면 어둡게, 대기 중이면 가운데에 남은 초. 어두워도 눌러서 창을 볼 수 있다.
    private void UpdateIntrusionButton(bool isOpen, Color openColor)
    {
        IntrusionManager intrusion = IntrusionManager.Instance;
        if (intrusionButton == null || intrusion == null)
            return;

        bool ready = intrusion.CooldownLeft <= 0f && !intrusion.IsLastStage;
        intrusionButton.image.color = !ready ? new Color(0.4f, 0.4f, 0.4f) : isOpen ? openColor : Color.white;

        int seconds = intrusion.IsLastStage ? 0 : Mathf.CeilToInt(intrusion.CooldownLeft);
        if (intrusionCooldown == null || seconds == shownCooldown)
            return;

        shownCooldown = seconds;
        intrusionCooldown.text = seconds > 0 ? seconds.ToString() : "";
    }

    private const float CrowdRatio = 0.8f;       // 몬스터가 한도의 이만큼이면 위험
    private const float CrystalBottom = 150f; // 미리보기 bottom 94
    private const float InfoTop = 10f;          // 정보 창 위 끝 (미리보기 6px)
    private const float InfoScale = 0.83f;      // 맵과 같은 배율
    private const float InfoSideMargin = 13f;
    private const float BossBarTop = 122f;      // 보스 체력바 위 끝. 정보 창이 떠 있으면 그 아래 3

    // 위쪽 바 하나. 위험하면 0.5초마다 깜빡인다 (배속·일시정지와 상관없이).
    private static void SetGauge(Image fill, float ratio, Sprite sprite, bool warn)
    {
        fill.fillAmount = Mathf.Clamp01(ratio);
        if (fill.sprite != sprite)
            fill.sprite = sprite;
        fill.color = warn && Time.unscaledTime % 0.5f < 0.25f ? new Color(0.6f, 0.6f, 0.6f) : Color.white;
    }

    // 직업 정보 (F-23). 화면 맨 위, 시간·몬스터 바를 대신한다. 보스 체력바는 정보 창 아래로 내리고, 자세히 창이 열리면 숨긴다.
    private void UpdateInfo(JobUnit unit)
    {
        bool show = unit != null;
        infoPanel.SetActive(show);
        topBars.SetActive(!show);
        if (!show)
        {
            skillUnit = null;
            if (BossHpBar.Instance != null)
                BossHpBar.Instance.Place(BossBarTop, MultiView.IsViewing); // 내 보스는 숨긴다
            return;
        }

        RectTransform infoRect = (RectTransform)infoPanel.transform;
        infoRect.anchoredPosition = new Vector2(0f, -InfoTop);
        infoRect.localScale = Vector3.one * InfoScale;
        // 통째로 줄여도 보이는 폭은 화면 좌우 여백 InfoSideMargin에 맞게. 줄인 만큼 폭을 늘려 둔다.
        float hudWidth = ((RectTransform)infoRect.parent).rect.width;
        infoRect.sizeDelta = new Vector2((hudWidth - InfoSideMargin * 2f) / InfoScale - hudWidth, infoRect.sizeDelta.y);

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
        // 늘어난 값(농부 풍작, 받은 든든한 한 끼, 받은 성장 촉진제, 받은 집중 경호, 등급 강화)은 더한 값 하나로 숫자 아래 초록 글씨. 피해량·사거리는 정수, 공격속도는 소수 둘째 자리, 0이면 안 씀.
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

            // 미리보기처럼 특수공격이 있는 직업이면 칸을 보인다. 설명은 데이터(밸런스 시트 문구), 값은 동작하는 특수공격만 JobAttack에서.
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
                    string value = null;
                    if (hasAttack)
                        attack.TryGetSkillValue(out value);
                    skillPopupIcon.sprite = job.skillIcon;
                    skillPopupIcon.gameObject.SetActive(hasIcon);
                    skillPopupName.text = job.skillName;
                    skillPopupDesc.text = job.skillDescription;
                    skillPopupValue.text = value;
                    skillPopupValue.gameObject.SetActive(!string.IsNullOrEmpty(value));
                }
            }
        }

        // 받은 버프▲ 칸: 오늘의 규칙, 경호원 집중 경호, 요리사 든든한 한 끼, 종자 연구원 성장 촉진제, 증강. 받은 게 없으면 칸과 목록을 숨긴다. 여럿이면 한 줄씩.
        if (infoBuffButton != null)
        {
            float meal = hasAttack ? attack.MealBonusPercent : 0f;
            float growth = hasAttack ? attack.GrowthBonusPercent : 0f;
            rows.Clear();
            if (hasAttack && DailyTable.Now.damagePercent > 0f)
                rows.Add((DailyTable.Now.name, $"피해량 +{DailyTable.Now.damagePercent:0.##}%"));
            if (growth > 0f)
                rows.Add(("성장 촉진제", $"피해량 +{growth:0.##}%"));
            if (meal > 0f)
                rows.Add(("든든한 한 끼", $"피해량 +{meal:0.##}%"));
            if (guard > 0f)
                rows.Add(("집중 경호", $"공격속도 +{guard:0.##}%"));
            if (AugmentManager.DamagePercent > 0f)
                rows.Add(("운명의 주사위", $"피해량 +{AugmentManager.DamagePercent:0.##}%"));
            if (AugmentManager.SpotMultiplierOf(unit) > 1f)
                rows.Add(("명당 자리", $"피해량 {AugmentManager.SpotMultiplierOf(unit):0.##}배"));
            if (AugmentManager.IsHeavy(unit))
                rows.Add(("묵직한 한 방", $"피해량 {AugmentManager.HeavyMultiplierOf(unit):0.##}배"));
            // 뽑힌 스킬을 원래 가진 직업은 더 얻는 것이 없다.
            JobData rolled = AugmentManager.RolledSkill;
            if (rolled != null && rolled.id != job.id)
                rows.Add(("스킬 룰렛", rolled.skillName));
            ShowList(infoBuffButton, buffPopup, buffPopupNames, buffPopupValues);
        }

        // 받은 디버프▼ 칸: 철벽 중인 오크 대장이 있으면 모든 아군에게. 받은 게 없으면 칸과 목록을 숨긴다.
        if (infoDebuffButton != null)
        {
            rows.Clear();
            if (ironWall > 0f)
                rows.Add(("철벽", $"보스 피해량 -{ironWall:0.##}%"));
            ShowList(infoDebuffButton, debuffPopup, debuffPopupNames, debuffPopupValues);
        }
        infoPrice.text = job.sellPrice.ToString();

        if (BossHpBar.Instance != null)
        {
            bool popup = skillPopup.activeSelf || buffPopup.activeSelf || debuffPopup.activeSelf;
            BossHpBar.Instance.Place(InfoTop + infoRect.rect.height * InfoScale + 3f, popup);
        }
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
}
