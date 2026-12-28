using UnityEngine;

// 스테이지 수치: 구간마다 나오는 적, 적 체력 공식, 시간. 밸런스 시트 "스테이지 적"을 따른다.
// 난이도마다 다른 값(최대 스테이지, 체력 배율)은 DifficultyData에 있다. 에셋: Assets/Data/Stages/StageTable.asset
[CreateAssetMenu(fileName = "StageTable", menuName = "Random Job Defense/Stage Table")]
public class StageTable : ScriptableObject
{
    [System.Serializable]
    public class Band
    {
        [Tooltip("이 구간의 마지막 스테이지. 앞 구간 다음부터 여기까지")]
        public int lastStage;
        public EnemyData enemy;
        [Tooltip("스테이지마다 나오는 일반 적 수")]
        public int enemyCount;
        [Tooltip("구간 안의 보스 스테이지에 나오는 보스")]
        public EnemyData boss;
    }

    [Tooltip("스테이지 구간. 앞에서부터 순서대로. 마지막 구간을 넘으면 첫 구간부터 되풀이한다 (무한 방어)")]
    public Band[] bands;
    [Tooltip("몇 스테이지마다 보스가 나오는지")]
    public int bossEvery = 10;

    [Header("체력 = 반올림(기본 × 증가율^(스테이지-1) × 보스면 보스 배수). 여기에 난이도 배율을 곱한다")]
    public float baseHp = 50f;
    public float hpGrowth = 1.1f;
    public float bossHpMultiplier = 20f;

    [Header("시간(초)")]
    [Tooltip("보스 없는 스테이지")]
    public float normalSeconds = 30f;
    [Tooltip("보스 스테이지 = 보스를 잡아야 하는 제한 시간")]
    public float bossSeconds = 60f;
    [Tooltip("적이 한 마리씩 나오는 간격")]
    public float spawnInterval = 0.5f;

    public Band BandOf(int stage)
    {
        // 51 → 1, 100 → 50, 101 → 1
        stage = (stage - 1) % bands[bands.Length - 1].lastStage + 1;

        foreach (Band band in bands)
        {
            if (stage <= band.lastStage)
                return band;
        }

        return bands[bands.Length - 1];
    }

    public bool IsBossStage(int stage) => bossEvery > 0 && stage % bossEvery == 0;

    public float SecondsOf(int stage) => IsBossStage(stage) ? bossSeconds : normalSeconds;

    // 난이도 배율을 곱하기 전 체력
    public float HpFor(int stage, bool boss)
    {
        return Mathf.Round(baseHp * Mathf.Pow(hpGrowth, stage - 1) * (boss ? bossHpMultiplier : 1f));
    }
}
