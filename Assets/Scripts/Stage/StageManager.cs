using UnityEngine;

// 스테이지 진행: 1분마다 다음 스테이지로 넘어가고, 못 잡은 적은 맵에 남아 쌓인다.
// 적 구성과 체력은 밸런스 시트 "스테이지 적"을 따른다.
public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }
    // 새 스테이지가 시작될 때 (번호). 2 이상이면 앞 스테이지가 지난 것 (농부 풍작).
    public static event System.Action<int> StageStarted;

    [SerializeField] private DifficultyData difficulty;
    [SerializeField] private EnemySpawner enemySpawner;

    [Header("Enemies (10스테이지 단위)")]
    [Tooltip("1~10, 11~20 ... 구간마다 나오는 일반 적")]
    [SerializeField] private EnemyData[] normalEnemies;
    [Tooltip("10, 20 ... 스테이지에 나오는 보스")]
    [SerializeField] private EnemyData[] bosses;

    [Header("Rules")]
    [Tooltip("보스 스테이지 제한 시간(초)")]
    [SerializeField] private float stageDuration = 60f;
    [Tooltip("보스 없는 스테이지 시간(초)")]
    [SerializeField] private float normalStageDuration = 30f;
    [SerializeField] private int enemyLimit = 100;
    // 이름을 바꿔 씬에 남은 옛 값(5초)을 쓰지 않게 했다.
    [Tooltip("적이 한계 수 이상일 때 결계석(라이프)이 하나씩 깨지는 간격(초)")]
    [SerializeField] private float stoneLossSeconds = 1f;

    private int currentStage;
    private float stageTimer;
    private float lifeLossTimer;

    public int CurrentStage => currentStage;
    public float HpMultiplier => difficulty != null ? difficulty.hpMultiplier : 1f;
    public float SpeedMultiplier => difficulty != null ? difficulty.speedMultiplier : 1f;
    // 난이도마다 다르다: 쉬움 30, 보통 40, 어려움 50 (F-02, 밸런스 시트 "스테이지 적").
    // ponytail: 오크 대장(30) 다음 스테이지(31~)부터 적은 이미지가 없어 Enemy 프리팹의 기본 그림(슬라임)으로 나온다. 적 이미지가 생기면 데이터에 넣기만 하면 된다.
    public int MaxStage => difficulty.maxStage;
    public string DifficultyName => difficulty.displayName;
    public float RemainingTime => stageTimer;
    // 지금 스테이지 시간이 흐른 만큼 (0~1). 위쪽 시간 바
    public float Progress => currentStage == 0 ? 0f : Mathf.Clamp01(1f - stageTimer / DurationOf(currentStage));
    public int EnemyLimit => enemyLimit;
    public bool IsLastStage => currentStage >= MaxStage;

    private void Awake()
    {
        Instance = this;

        if (DifficultyData.Selected != null)
            difficulty = DifficultyData.Selected;
    }

    public void SetDifficulty(DifficultyData data)
    {
        difficulty = data;
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            return;

        if (currentStage == 0)
        {
            StartNextStage();
            return;
        }

        UpdateLifeLoss();

        if (IsLastStage && !enemySpawner.IsSpawning && Enemy.Alive.Count == 0)
        {
            GameManager.Instance.ClearGame();
            return;
        }

        if (stageTimer <= 0f)
            return;

        stageTimer -= Time.deltaTime;

        if (stageTimer > 0f)
            return;

        // 보스 스테이지 제한 시간 안에 보스를 못 잡으면 패배 (F-09).
        if (IsBossAlive())
        {
            GameManager.Instance.GameOver(true);
            return;
        }

        // 마지막 스테이지는 남은 적을 다 잡을 때까지 기다린다.
        if (!IsLastStage)
            StartNextStage();
    }

    private void StartNextStage()
    {
        currentStage++;
        stageTimer = DurationOf(currentStage);

        int band = Mathf.Min((currentStage - 1) / 10, normalEnemies.Length - 1);
        float hpMul = difficulty.hpMultiplier;
        float speedMul = difficulty.speedMultiplier;

        enemySpawner.Spawn(normalEnemies[band], EnemyCountFor(currentStage), HpFor(currentStage, false) * hpMul, speedMul);

        if (IsBossStage(currentStage))
            enemySpawner.Spawn(bosses[band], 1, HpFor(currentStage, true) * hpMul, speedMul);

        StageStarted?.Invoke(currentStage);
    }

    private float DurationOf(int stage)
    {
        return IsBossStage(stage) ? stageDuration : normalStageDuration;
    }

    // 1~40스테이지 30마리, 41스테이지부터 50마리 (F-07).
    public static int EnemyCountFor(int stage)
    {
        return stage <= 40 ? 30 : 50;
    }

    public static bool IsBossStage(int stage)
    {
        return stage % 10 == 0;
    }

    // 시트 공식: ROUND(50 × 1.1^(스테이지-1) × 보스면 20), 쉬움 난이도(체력 배율 1) 기준.
    public static float HpFor(int stage, bool boss)
    {
        return Mathf.Round(50f * Mathf.Pow(1.1f, stage - 1) * (boss ? 20f : 1f));
    }

    public static bool IsBossAlive()
    {
        foreach (Enemy enemy in Enemy.Alive)
        {
            if (enemy.Data.isBoss)
                return true;
        }

        return false;
    }

    private void UpdateLifeLoss()
    {
        if (CountTowardLimit() < enemyLimit)
        {
            lifeLossTimer = 0f;
            return;
        }

        lifeLossTimer += Time.deltaTime;

        if (lifeLossTimer >= stoneLossSeconds)
        {
            lifeLossTimer -= stoneLossSeconds;
            GameManager.Instance.LoseLife();
        }
    }

    // 보스와 난입 몬스터는 세지 않는다.
    public int CountTowardLimit()
    {
        int count = 0;

        foreach (Enemy enemy in Enemy.Alive)
        {
            if (!enemy.Data.isBoss && !enemy.IsIntruder)
                count++;
        }

        return count;
    }
}
