using UnityEngine;

[RequireComponent(typeof(JobUnit))]
public class JobTargeting : MonoBehaviour
{
    private JobUnit unit;
    private Enemy currentTarget;
    // 대상이 없을 때 적 전체를 훑는 간격. 유닛 수 × 적 수 검사를 매 프레임 하지 않게.
    private const float SearchInterval = 0.1f;
    private float searchTimer;

    public Enemy CurrentTarget => currentTarget;

    private void Awake()
    {
        unit = GetComponent<JobUnit>();
        searchTimer = Random.Range(0f, SearchInterval);
    }

    private void Update()
    {
        // 아군 버프 직업은 피해량이 없을 때만 적을 노리지 않는다. 피해량이 있으면 체력 가장 많은 적을 때린다.
        JobData job = unit.JobData;
        if (job == null || (job.targetRule == TargetRule.AllyBuff && job.attackDamage <= 0f && job.spellPower <= 0f))
        {
            currentTarget = null;
            return;
        }

        searchTimer -= Time.deltaTime;

        // 공격 중인 적이 사거리 안에 살아 있으면 계속 그 적을 공격한다.
        if (currentTarget != null && currentTarget.IsAlive && InRange(currentTarget))
        {
            // 곤충학자·마술사: 노리던 적이 느려지거나 속박됐으면 아직 안 걸린 적으로 옮긴다. 모두 걸려 있으면 그대로 때린다.
            if (unit.JobData.targetRule == TargetRule.NotSlowed && currentTarget.IsControlled && searchTimer <= 0f)
            {
                Enemy next = FindTarget();
                if (!next.IsControlled)
                    currentTarget = next;
                searchTimer = SearchInterval;
            }
            return;
        }

        // 노리던 적이 죽거나 사거리를 벗어나면 바로 새로 찾고, 그 뒤 못 찾으면 0.1초마다 다시 찾는다.
        // 유닛마다 찾는 프레임이 겹치지 않게 첫 대기는 무작위로 흩는다.
        if (currentTarget == null && searchTimer > 0f)
            return;

        currentTarget = FindTarget();
        searchTimer = currentTarget == null ? SearchInterval : 0f;
    }

    public bool InRange(Enemy enemy)
    {
        // 사거리는 네모: 가로·세로 각각 사거리(칸) 안 (선택 시 보이는 사거리 네모와 같음)
        Vector2 d = enemy.transform.position - transform.position;
        return Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) <= unit.JobData.attackRange;
    }

    private Enemy FindTarget()
    {
        Enemy best = null;

        foreach (Enemy enemy in Enemy.Alive)
        {
            if (!InRange(enemy))
                continue;

            if (best == null || IsBetter(enemy, best))
                best = enemy;
        }

        return best;
    }

    private bool IsBetter(Enemy a, Enemy b)
    {
        switch (unit.JobData.targetRule)
        {
            case TargetRule.LeastHp:
                return a.CurrentHp < b.CurrentHp;
            case TargetRule.NotSlowed:
                return !a.IsControlled && b.IsControlled;
            case TargetRule.BossFirst:
                if (a.Data.isBoss != b.Data.isBoss)
                    return a.Data.isBoss;
                return a.CurrentHp > b.CurrentHp;
            default:
                return a.CurrentHp > b.CurrentHp;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (unit != null && unit.JobData != null)
            Gizmos.DrawWireCube(transform.position, Vector3.one * unit.JobData.attackRange * 2f);
    }
}
