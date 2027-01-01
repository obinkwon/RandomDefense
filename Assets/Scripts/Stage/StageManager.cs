using UnityEngine;

// 스테이지 진행: 1분마다 다음 스테이지로 넘어가고, 못 잡은 적은 맵에 남아 쌓인다.
// 적 구성과 체력은 밸런스 시트 "스테이지 적"을 따른다.
// 멀티에서는 스테이지와 남은 시간만 서버를 따르고(MultiGame), 나머지 규칙은 싱글과 같다.
public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }
    // 새 스테이지가 시작될 때 (번호). 2 이상이면 앞 스테이지가 지난 것 (농부 풍작).
    public static event System.Action<int> StageStarted;

    [SerializeField] private DifficultyData difficulty;
    [SerializeField] private EnemySpawner enemySpawner;

    [Tooltip("구간별 적, 체력 공식, 시간 (Assets/Data/Stages/StageTable.asset)")]
    [SerializeField] private StageTable table;

    private int currentStage;
    private float stageTimer;
    private float lifeLossTimer;
    private bool choosing; // 증강 카드 창을 띄웠고, 고르고 나면 다음 웨이브를 시작한다

    public StageTable Table => table;
    public int CurrentStage => currentStage;
    public float HpMultiplier => (difficulty != null ? difficulty.hpMultiplier : 1f) * DailyTable.Now.hpMultiplier;
    public float SpeedMultiplier => difficulty != null ? difficulty.speedMultiplier : 1f;
    // 난이도마다 다르다: 쉬움 30, 보통 40, 어려움 50 (F-02, 밸런스 시트 "스테이지 적").
    public int MaxStage => difficulty.maxStage;
    public DifficultyData Difficulty => difficulty;
    public string DifficultyName => difficulty.displayName;
    public float RemainingTime => stageTimer;
    // 지금 스테이지 시간이 흐른 만큼 (0~1). 위쪽 시간 바
    public float Progress => currentStage == 0 ? 0f : Mathf.Clamp01(1f - stageTimer / table.SecondsOf(currentStage));
    public int EnemyLimit => DailyTable.Pick(DailyTable.Now.enemyLimit, GameManager.Instance.Rules.enemyLimit);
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

        if (MultiGame.Instance != null)
        {
            UpdateMulti(MultiGame.Instance);
            return;
        }

        if (currentStage == 0 || choosing)
        {
            ChooseThenStart();
            return;
        }

        UpdateLifeLoss();

        if (IsAllCleared())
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
            ChooseThenStart();
    }

    // 증강을 고르는 웨이브면 카드 창부터 띄운다. 그동안 게임이 멈춰 있다가, 고른 뒤 다시 돌 때 웨이브를 시작한다.
    private void ChooseThenStart()
    {
        choosing = !choosing && AugmentManager.Instance != null && AugmentManager.Instance.Choose(currentStage + 1);
        if (!choosing)
            StartNextStage();
    }

    // 멀티에서 저장한다. 판이 시작됐을 때만 부른다.
    public void Capture(MultiSave save)
    {
        save.stage = currentStage;
        save.left = stageTimer;
        save.lifeLoss = lifeLossTimer;
        foreach (EnemySpawner.Pending pending in enemySpawner.pending)
        {
            if (pending.count > 0)
                save.spawns.Add(new MultiSave.Spawn { id = pending.data.id, count = pending.count, hp = pending.hp });
        }
        foreach (Enemy enemy in Enemy.Alive)
        {
            if (enemy.IsAlive)
                save.foes.Add(new MultiSave.Foe { id = enemy.Data.id, distance = enemy.PathDistance, hp = enemy.CurrentHp, maxHp = enemy.MaxHp, intruder = enemy.IsIntruder });
        }
    }

    // 저장한 스테이지와 적으로 되돌린다. 난입 몬스터가 있었으면 돌려준다.
    public Enemy Restore(MultiSave save)
    {
        currentStage = save.stage;
        stageTimer = save.left;
        lifeLossTimer = save.lifeLoss;

        Enemy intruder = null;
        foreach (MultiSave.Foe foe in save.foes)
        {
            EnemyData data = MultiView.FindEnemy(foe.id);
            if (data == null)
                continue;
            Enemy enemy = enemySpawner.SpawnSaved(data, foe.maxHp, foe.hp, foe.distance);
            if (foe.intruder)
                intruder = enemy;
        }
        foreach (MultiSave.Spawn spawn in save.spawns)
        {
            EnemyData data = MultiView.FindEnemy(spawn.id);
            if (data != null)
                enemySpawner.Spawn(data, spawn.count, spawn.hp, SpeedMultiplier, table.spawnInterval);
        }
        return intruder;
    }

    // 다음 스테이지로 스스로 넘기지 않고 서버가 넘길 때를 기다린다.
    private void UpdateMulti(MultiGame multi)
    {
        // 앱이 멈췄다 돌아와 필드를 되돌리기를 기다리거나, 방금 되돌렸다.
        if (multi.IsFrozen || multi.TryRestore())
            return;

        int serverStage = multi.Stage;
        if (serverStage == 0)
            return;

        float left = multi.StageLeft;
        if (currentStage > 0)
        {
            UpdateLifeLoss();
            if (GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (IsAllCleared())
            {
                GameManager.Instance.ClearGame();
                return;
            }

            // 기기의 시계보다 서버의 다음 스테이지가 먼저 올 수도 있다.
            // 재접속한 직후에는 기기의 스테이지가 앞설 수도 있다. 그때는 서버가 따라올 때까지 기다린다.
            if ((serverStage > currentStage || (serverStage == currentStage && left <= 0f)) && IsBossAlive())
            {
                stageTimer = 0f;
                GameManager.Instance.GameOver(true);
                return;
            }
        }

        // 앱이 오래 멈춰 여러 스테이지가 지났으면 그동안의 적도 모두 나온다.
        while (currentStage < serverStage)
            StartNextStage();
        stageTimer = left;
    }

    // 마지막 스테이지의 적까지 모두 잡았다.
    private bool IsAllCleared() => IsLastStage && !enemySpawner.IsSpawning && Enemy.Alive.Count == 0;

    private void StartNextStage()
    {
        currentStage++;
        stageTimer = table.SecondsOf(currentStage);

        StageTable.Band band = table.BandOf(currentStage);
        float hpMul = HpMultiplier;
        float speedMul = difficulty.speedMultiplier;

        enemySpawner.Spawn(band.enemy, band.enemyCount, table.HpFor(currentStage, false) * hpMul, speedMul, table.spawnInterval);

        if (table.IsBossStage(currentStage))
            enemySpawner.Spawn(band.boss, 1, table.HpFor(currentStage, true) * hpMul, speedMul, table.spawnInterval);

        if (currentStage == 1)
        {
            RunRecord.Begin(difficulty);
            // 두 줄을 읽을 수 있게 다른 안내보다 오래 띄운다.
            if (DailyTable.IsOn)
                GameMessage.Info($"{DailyTable.Now.Title}\n{DailyTable.Now.Describe("   ")}", 3.5f);
        }
        RunRecord.OnStage(currentStage);
        StageStarted?.Invoke(currentStage);
        if (AugmentManager.Instance != null)
            AugmentManager.Instance.OnStage();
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
        float stoneLossSeconds = GameManager.Instance.Rules.stoneLossSeconds;
        if (CountTowardLimit() < EnemyLimit)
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
