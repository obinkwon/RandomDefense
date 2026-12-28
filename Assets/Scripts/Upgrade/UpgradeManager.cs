using UnityEngine;

// 등급 강화 단계 (한 판 안에서만, 저장하지 않음). 일반·고급·희귀·영웅 4갈래, 히든은 없음.
// 강화 %는 JobAttack에서 버프 %와 더한 뒤 기본값에 한 번 곱한다.
public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    public static readonly JobGrade[] Grades = { JobGrade.Normal, JobGrade.Advanced, JobGrade.Rare, JobGrade.Hero };

    public enum Result
    {
        Done,
        Max,
        NotEnough
    }

    [SerializeField] private UpgradeTable table;

    private readonly int[] levels = new int[4];

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static bool CanUpgrade(JobGrade grade) => grade >= JobGrade.Normal && grade <= JobGrade.Hero;

    public int MaxLevel => table != null ? table.maxLevel : 10;
    public float DamageStep => table != null ? table.damagePercentPerLevel : 10f;

    public int Level(JobGrade grade) => CanUpgrade(grade) ? levels[(int)grade] : 0;

    public bool IsMax(JobGrade grade) => Level(grade) >= MaxLevel;

    public int BaseCost(JobGrade grade)
    {
        int i = (int)grade;
        if (table != null && table.baseCosts != null && i < table.baseCosts.Length)
            return table.baseCosts[i];
        return 10 + 5 * i;
    }

    // 다음 단계로 올리는 비용 = 기본 비용 × 다음 단계 (오늘의 규칙 배율을 곱하고 소수점은 올린다)
    public int NextCost(JobGrade grade) => Mathf.CeilToInt(BaseCost(grade) * (Level(grade) + 1) * DailyTable.Now.upgradeCostMultiplier);

    // 그 등급 직업이 받는 강화 % (강화 매니저가 없거나 히든이면 0)
    public static float DamagePercent(JobGrade grade) => Instance != null ? Instance.Level(grade) * Instance.DamageStep : 0f;

    // 멀티에서 저장하고 되돌린다.
    public int[] Capture() => (int[])levels.Clone();

    public void Restore(int[] saved) => System.Array.Copy(saved, levels, Mathf.Min(saved.Length, levels.Length));

    public Result TryUpgrade(JobGrade grade)
    {
        if (!CanUpgrade(grade) || IsMax(grade))
            return Result.Max;

        // 모자라면 SpendCrystals를 부르지 않는다 (부족 로그가 쌓이지 않게).
        int cost = NextCost(grade);
        if (ManaCrystalManager.Instance.CurrentCrystals < cost || !ManaCrystalManager.Instance.SpendCrystals(cost))
            return Result.NotEnough;

        levels[(int)grade]++;
        if (IsMax(grade))
            RunRecord.OnUpgradeMaxed();
        return Result.Done;
    }
}
