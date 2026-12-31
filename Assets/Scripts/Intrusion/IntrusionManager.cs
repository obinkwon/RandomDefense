using System.Collections;
using TMPro;
using UnityEngine;

// 난입: 플레이어가 고른 단계의 강한 몬스터 1마리를 필드로 부른다 (Planning/06_난입_명세서.md).
// 제한 시간 안에 잡으면 마나 결정, 못 잡으면 문이 닫히며 사라진다. 상태는 한 판 안에서만 유지한다.
// 시간은 모두 게임 시간이라 배속·일시정지를 따른다. HUD 배치 메뉴가 ManaCrystalManager 옆에 붙인다.
public class IntrusionManager : MonoBehaviour
{
    public static IntrusionManager Instance { get; private set; }

    // 붉은 차원문: 소환 차원문과 같은 시간·높이 (SummonManager.SummonAt). 세 번째 장이 나올 때 몬스터가 나온다.
    private const float PortalFrameTime = 0.15f;
    private const float PortalRise = 0.36f;
    private const float EnterDelay = PortalFrameTime * 2f;
    private const int PortalOrder = -1;     // 적 몸 뒤
    private const int ClosePortalOrder = 40;

    private const float LabelGap = 0.05f;   // 체력바와 남은 초 사이 (칸)
    private const int UrgentSeconds = 10;   // 이만큼 남으면 빨간 숫자
    private static readonly Color LabelColor = new Color32(0xF3, 0xE6, 0xD0, 0xFF);
    private static readonly Color UrgentColor = new Color32(0xFF, 0x5A, 0x4A, 0xFF);

    [SerializeField] private IntrusionTable table;

    private float cooldownLeft;
    private float timeLeft;
    private bool opening;       // 문이 열리는 중 (몬스터가 아직 안 나옴)
    private Enemy intruder;
    private int intruderId;     // 적은 풀에서 돌려 쓰므로 SpawnId로 같은 적인지 확인한다.
    private int reward;
    private int calledLevel;    // 부른 단계 (1부터)
    private Sprite[] closeFrames;
    private TextMeshPro label;
    private int shownSeconds = -1;

    public IntrusionTable Table => table;
    public float CooldownLeft => cooldownLeft;
    public bool IsActive => opening || HasIntruder;
    // 마지막 스테이지는 남은 적이 없어야 클리어되므로 부를 수 없다.
    public bool IsLastStage => StageManager.Instance != null && StageManager.Instance.IsLastStage;
    public bool CanCall => table != null && cooldownLeft <= 0f && !IsActive && !IsLastStage
        && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing
        && StageManager.Instance != null && StageManager.Instance.CurrentStage > 0;

    private bool HasIntruder => intruder != null && intruder.IsAlive && intruder.SpawnId == intruderId;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // 난이도 배율을 곱한 실제 체력
    public float HpOf(IntrusionTable.Level level)
    {
        float multiplier = StageManager.Instance != null ? StageManager.Instance.HpMultiplier : 1f;
        return Mathf.Round(level.hp * multiplier);
    }

    // level: 1부터. 오늘의 규칙 배율을 곱한 실제 보상
    public int RewardOf(int level) => level > 0 && level <= table.levels.Length ? table.levels[level - 1].reward * DailyTable.Now.intrusionRewardMultiplier : 0;

    // 멀티에서 저장한다. 문이 열리는 중이었으면 부르지 않은 것으로 친다.
    public void Capture(MultiSave save)
    {
        save.intrusionCooldown = opening ? 0f : cooldownLeft;
        save.intruderLevel = calledLevel;
        save.intruderLeft = HasIntruder ? timeLeft : 0f;
    }

    // enemy: 되돌린 난입 몬스터. 없으면 null
    public void Restore(MultiSave save, Enemy enemy)
    {
        cooldownLeft = save.intrusionCooldown;
        if (enemy == null)
            return;

        enemy.MakeIntruder(table.bodyScale, table.bodyTint);
        intruder = enemy;
        intruderId = enemy.SpawnId;
        calledLevel = save.intruderLevel;
        timeLeft = save.intruderLeft;
        reward = RewardOf(calledLevel);
    }

    // index: 0 = 1단계. 불렀으면 true.
    public bool TryCall(int index)
    {
        if (!CanCall || EnemySpawner.Instance == null || index < 0 || index >= table.levels.Length || !table.levels[index].IsReady)
            return false;

        cooldownLeft = DailyTable.Pick(DailyTable.Now.intrusionCooldown, table.cooldown);
        opening = true;
        calledLevel = index + 1;
        StartCoroutine(Open(table.levels[index]));
        return true;
    }

    private IEnumerator Open(IntrusionTable.Level level)
    {
        Vector3 position = EnemySpawner.Instance.HalfwayPoint(out int nextWaypoint);
        Sfx.Play(Sfx.Intrusion);
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null && EffectToggle.On)
            EffectLibrary.Play(lib.intrusionPortal, position + new Vector3(0f, PortalRise, 0f), PortalOrder, 1f / PortalFrameTime);

        yield return new WaitForSeconds(EnterDelay);

        opening = false;
        intruder = EnemySpawner.Instance.SpawnIntruder(level.enemy, HpOf(level), StageManager.Instance.SpeedMultiplier, position, nextWaypoint);
        if (intruder == null)
            yield break;

        intruder.MakeIntruder(table.bodyScale, table.bodyTint);
        intruderId = intruder.SpawnId;
        timeLeft = DailyTable.Pick(DailyTable.Now.intrusionTimeLimit, table.timeLimit);
        reward = RewardOf(calledLevel);
        GameMessage.Info($"{level.enemy.enemyName} 난입!");
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            return;

        if (cooldownLeft > 0f)
            cooldownLeft = Mathf.Max(0f, cooldownLeft - Time.deltaTime);

        if (!HasIntruder)
            return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
            Fail();
    }

    // 처치: 단계 보상을 바로 준다. Enemy.Die가 일반 적 처치 보상 대신 부른다.
    public void OnIntruderKilled(Enemy enemy)
    {
        if (enemy != intruder || enemy.SpawnId != intruderId)
            return;

        intruder = null;
        ManaCrystalManager.Instance.AddCrystals(reward);
        Sfx.Play(Sfx.Crystal);
        GameMessage.Info($"난입 저지! 마나 결정 +{reward}");
        RunRecord.OnIntruderStopped(calledLevel);
    }

    // 시간 초과: 붉은 차원문이 거꾸로 재생되며 닫히고 몬스터가 사라진다. 보상도 벌칙도 없다.
    private void Fail()
    {
        Enemy enemy = intruder;
        intruder = null;

        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null && lib.intrusionPortal != null && EffectToggle.On)
        {
            if (closeFrames == null)
            {
                closeFrames = (Sprite[])lib.intrusionPortal.Clone();
                System.Array.Reverse(closeFrames);
            }
            EffectLibrary.Play(closeFrames, enemy.transform.position + new Vector3(0f, PortalRise, 0f), ClosePortalOrder, 1f / PortalFrameTime);
        }

        enemy.Vanish();
        GameMessage.Info("잘못된 문이 닫혔습니다");
    }

    // 머리 위 남은 초. 적이 움직인 뒤에 맞춘다.
    private void LateUpdate()
    {
        bool show = HasIntruder;
        if (label == null)
        {
            if (!show)
                return;
            label = CreateLabel();
        }

        if (label.gameObject.activeSelf != show)
            label.gameObject.SetActive(show);
        if (!show)
            return;

        label.transform.position = intruder.transform.position + new Vector3(0f, intruder.HeadEffectHeight + LabelGap, 0f);
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
        if (seconds == shownSeconds)
            return;

        shownSeconds = seconds;
        label.text = seconds.ToString();
        label.color = seconds <= UrgentSeconds ? UrgentColor : LabelColor;
    }

    private static TextMeshPro CreateLabel()
    {
        TextMeshPro text = new GameObject("IntruderTime", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null && lib.fieldFont != null)
            text.font = lib.fieldFont;
        text.fontSize = 3f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Bottom;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.pivot = new Vector2(0.5f, 0f);
        text.rectTransform.sizeDelta = new Vector2(1f, 0.4f);
        text.outlineColor = new Color32(0x1D, 0x14, 0x0D, 0xFF);
        text.outlineWidth = 0.25f;
        text.sortingOrder = 45;
        return text;
    }
}
