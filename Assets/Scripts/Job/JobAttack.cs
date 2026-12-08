using UnityEngine;

// 투사체 없이 공격 모션의 타격 장면(공격 3)에서 피해를 주는 공격 (요구사항 F-21).
[RequireComponent(typeof(JobUnit), typeof(JobTargeting))]
public class JobAttack : MonoBehaviour
{
    private JobUnit unit;
    private JobTargeting targeting;
    private SpriteRenderer spriteRenderer;
    private float attackTimer;
    // 휘두르는 중인 공격: 노린 적과 타격까지 남은 시간. 휘두르는 중이 아니면 hitPending은 false.
    private Enemy hitTarget;
    private float hitTimer;
    private bool hitPending;

    // 공격 4장을 보여 줄 시간(초): 준비 → 빠른 휘두르기 → 타격 장면에서 잠깐 멈춤 → 마무리(쉬는 자세).
    // 미리보기 Design/Preview/unit-motion.html의 "② 장마다 다른 시간"과 같은 값. 4장이 아니면 10프레임/초로 똑같이 넘긴다.
    private static readonly float[] AttackFrameTimes = { 0.08f, 0.06f, 0.14f, 0.10f };
    private static readonly float HitDelay = AttackFrameTimes[0] + AttackFrameTimes[1];

    private void Awake()
    {
        unit = GetComponent<JobUnit>();
        targeting = GetComponent<JobTargeting>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.flipX = true; // 기본은 왼쪽을 본다
    }

    private void Update()
    {
        JobData job = unit.JobData;

        if (job == null)
            return;

        Face(targeting.CurrentTarget);
        attackTimer -= Time.deltaTime;

        if (hitPending)
        {
            hitTimer -= Time.deltaTime;

            // 다음 공격이 먼저 준비되면 그 전에 때린다 (공격 속도가 아주 빠를 때 피해가 사라지지 않게).
            if (hitTimer <= 0f || attackTimer <= 0f)
                Hit(job);
        }

        if (attackTimer > 0f)
            return;

        Enemy target = targeting.CurrentTarget;

        if (target == null || !target.IsAlive || !targeting.InRange(target))
            return;

        // ponytail: 특수공격(skill 열)과 버프 효과는 데이터만 있고 동작은 미구현. 직업별 컴포넌트로 추가 예정.
        unit.Animator.PlayOnce(job.attackFrames, job.RestSprite, AttackFrameTimes);
        attackTimer = 1f / job.attackSpeed;

        hitTarget = target;
        hitTimer = HitDelay;
        hitPending = true;

        // 공격 그림이 4장이 아니면 타격 장면이 없으므로 바로 때린다.
        if (job.attackFrames == null || job.attackFrames.Length != AttackFrameTimes.Length)
            Hit(job);
    }

    private void Hit(JobData job)
    {
        hitPending = false;

        // 휘두르는 사이 노린 적이 죽었으면 사거리 안의 다음 적을 때린다. 없으면 빗나간다.
        Enemy target = hitTarget;

        if (target == null || !target.IsAlive)
            target = targeting.CurrentTarget;

        if (target == null || !target.IsAlive || (target != hitTarget && !targeting.InRange(target)))
            return;

        float damage = DamageCalculator.Calculate(job);

        if (job.areaRadius > 0f)
            HitArea(target.transform.position, job.areaRadius, damage);
        else
            target.TakeDamage(damage);
    }

    // 기본은 왼쪽. 대상이 조금(0.2칸) 넘게 오른쪽에 있을 때만 오른쪽을 본다. 원본 그림은 오른쪽을 본다.
    private void Face(Enemy target)
    {
        if (target != null)
            spriteRenderer.flipX = target.transform.position.x <= transform.position.x + 0.2f;
    }

    private static void HitArea(Vector2 center, float radius, float damage)
    {
        // 처치되면 Alive에서 빠지므로 뒤에서부터 돈다.
        for (int i = Enemy.Alive.Count - 1; i >= 0; i--)
        {
            Enemy enemy = Enemy.Alive[i];

            if (Vector2.Distance(center, enemy.transform.position) <= radius)
                enemy.TakeDamage(damage);
        }
    }
}
