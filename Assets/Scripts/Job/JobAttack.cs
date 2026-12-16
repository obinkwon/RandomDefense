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
    private int hitTargetId; // 적은 풀에서 돌려 쓰므로, 노린 그 적이 맞는지 SpawnId로 확인한다.
    private float hitTimer;
    private bool hitPending;

    // 공격 4장을 보여 줄 시간(초): 준비 → 빠른 휘두르기 → 타격 장면에서 잠깐 멈춤 → 마무리(쉬는 자세).
    // 미리보기 Design/Preview/unit-motion.html의 "② 장마다 다른 시간"과 같은 값. 4장이 아니면 10프레임/초로 똑같이 넘긴다.
    private static readonly float[] AttackFrameTimes = { 0.08f, 0.06f, 0.14f, 0.10f };
    private static readonly float HitDelay = AttackFrameTimes[0] + AttackFrameTimes[1];

    // 특수공격 (밸런스 시트 '특수공격' 열). 직업 id로 고른다. 수치는 JobData.effectValue·effectDuration.
    private const string FarmerId = "farmer";
    private const string MinerId = "miner";
    private const string ScientistId = "scientist";
    private const string EntomologistId = "entomologist";
    private const string BodyguardId = "bodyguard";
    private const string BusinessmanId = "businessman";
    private const string GeologistId = "geologist";
    private const string JewelerId = "jeweler";
    private const string ChefId = "chef";
    private const string SniperId = "sniper";

    // 헤드샷 (저격수): 맞힐 때마다 triggerValue% 확률로 피해량 specialMultiplier배. 맞은 적 체력바 바로 위에 조준경 4장.
    // 적을 따라다니게 적에게 붙이고, 그 한 방에 처치되면 그 자리에 남긴다 (적을 풀에 돌려놓을 때 붙은 이펙트를 거두므로).
    private static readonly float[] HeadshotFrameTimes = { 0.1f, 0.1f, 0.1f, 0.2f };

    // 배치된 모든 직업 (집중 경호가 둘레 아군을 찾을 때)
    private static readonly System.Collections.Generic.List<JobAttack> All = new System.Collections.Generic.List<JobAttack>();

    // 집중 경호 (경호원): 둘레 specialRange칸(사거리처럼 네모) 안 다른 아군의 공격속도 +effectValue%, 계속 유지.
    // 경호원이 여럿이면 둘레 안 경호원 수만큼 더한다 (40% × 2명 = 80%). 공격과 상관없이 10초마다 발밑에 고리 파동.
    private const float GuardPulseInterval = 10f;
    // 128 그림의 고리가 가장 클 때(3번째 장) 폭 124px → 지름이 (둘레 × 2)칸이 되게 키운다.
    private const float GuardRingWidth = 124f / 109f;
    private float guardPulseTimer;

    // 단층 (지질학자): triggerValue번째로 맞힌 공격마다 맞은 적 앞뒤로 길이 specialRange칸씩 갈라지고, 그 길 위의 적이 피해량 specialMultiplier배를 받는다.
    // 그림은 길 한 칸짜리 조각(가로·세로)을 칸 가운데에서 다음 칸 가운데까지 이어 놓는다. 그래서 모서리에서도 길을 따라 꺾인다.
    private static readonly float[] FaultFrameTimes = { 0.1f, 0.1f, 0.15f, 0.15f };
    private int faultHits;

    // 풍작 (농부): 스테이지가 지날 때마다 이 유닛의 피해량 +effectValue% 영구 증가, 최대 +100%.
    private const float HarvestMaxPercent = 100f;
    private static readonly float[] HarvestFrameTimes = { 0.15f, 0.15f, 0.15f, 0.3f };
    // 이펙트 아래 가운데: 발밑에서 90.5px 위 (job-skill-motion.html: 128 그림 위쪽 114.5 - 32 + 8)
    private const float HarvestRise = 90.5f / 109f;
    private float harvestPercent;

    // 든든한 한 끼 (요리사): 둘레 specialRange칸(네모) 안 다른 아군의 피해량 +effectValue%, 계속 유지.
    // 요리사가 여럿이면 둘레 안 요리사 수만큼 더한다. 공격과 상관없이 놓이자마자 한 번, 그 뒤 10초마다 머리 위에 국그릇 4장.
    private const float MealInterval = 10f;
    private static readonly float[] MealFrameTimes = { 0.12f, 0.12f, 0.12f, 0.3f };
    private float mealTimer;

    // 풍작과 받은 든든한 한 끼로 늘어난 피해 배율 (둘 다 기본 피해의 %를 더함). 정보 창에도 보인다.
    public float DamageMultiplier => 1f + (harvestPercent + MealBonusPercent) / 100f;

    // 받은 집중 경호(공격속도 %). 둘레 안 다른 경호원 값의 합, 없으면 0. 정보 창 받은 버프 칸에도 보인다.
    public float GuardBonusPercent => AuraBonus(BodyguardId);

    // 받은 든든한 한 끼(피해량 %). 둘레 안 다른 요리사 값의 합, 없으면 0. 정보 창 받은 버프 칸에도 보인다.
    public float MealBonusPercent => AuraBonus(ChefId);

    // 둘레 안에 있는 다른 아군 중 그 직업의 effectValue 합 (집중 경호, 든든한 한 끼).
    private float AuraBonus(string sourceId)
    {
        float total = 0f;
        foreach (JobAttack other in All)
        {
            JobData source = other.unit.JobData;
            if (other == this || source == null || source.id != sourceId)
                continue;

            Vector2 d = other.transform.position - transform.position;
            if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) <= source.specialRange)
                total += source.effectValue;
        }
        return total;
    }

    public float AttackSpeedMultiplier => 1f + GuardBonusPercent / 100f;

    // 정보 창 특수공격 칸을 누르면 뜨는 자세한 설명과 값 (combine-preview-portrait.html). 동작이 있는 특수공격만, 없으면 false.
    public bool TryGetSkillLine(out string description, out string value)
    {
        JobData job = unit != null ? unit.JobData : null;
        description = value = null;

        if (job == null)
            return false;

        switch (job.id)
        {
            case FarmerId:
                description = $"스테이지가 바뀔 때마다 이 농부의 피해가 {job.effectValue:0.##}%씩 늘어나요.";
                value = $"지금 +{harvestPercent:0.##}%";
                return true;
            case MinerId:
                description = $"공격할 때마다 맞은 적이 받는 물리 피해가 {job.effectDuration:0.##}초 동안 {job.effectValue:0.##}% 늘어나요. 걸려 있는 동안 다시 맞으면 {job.effectDuration:0.##}초만 새로 시작해요.";
                value = $"물리 피해 +{job.effectValue:0.##}% · {job.effectDuration:0.##}초";
                return true;
            case ScientistId:
                description = $"공격할 때마다 맞은 적이 받는 마법 피해가 {job.effectDuration:0.##}초 동안 {job.effectValue:0.##}% 늘어나요. 걸려 있는 동안 다시 맞으면 {job.effectDuration:0.##}초만 새로 시작해요.";
                value = $"마법 피해 +{job.effectValue:0.##}% · {job.effectDuration:0.##}초";
                return true;
            case EntomologistId:
                description = $"공격할 때마다 맞은 적의 이동속도가 {job.effectDuration:0.##}초 동안 {job.effectValue:0.##}% 느려져요. 걸려 있는 동안 다시 맞으면 {job.effectDuration:0.##}초만 새로 시작해요.";
                value = $"적 이동속도 -{job.effectValue:0.##}% · {job.effectDuration:0.##}초";
                return true;
            case BusinessmanId:
                description = $"스테이지가 끝날 때마다 마나 결정을 {job.effectValue:0.##}개 더 받아요.";
                value = $"스테이지마다 마나 결정 +{job.effectValue:0.##}";
                return true;
            case JewelerId:
                description = $"둘레 {job.specialRange:0.##}칸 안에서 적이 처치되면 {job.triggerValue:0.##}% 확률로 마나 결정을 {job.effectValue:0.##}개 더 받아요.";
                value = $"처치 시 {job.triggerValue:0.##}% · 마나 결정 +{job.effectValue:0.##}";
                return true;
            case GeologistId:
                description = $"{job.triggerValue:0.##}번째 공격마다 맞은 적 앞뒤로 길이 {job.specialRange:0.##}칸씩 갈라져 그 위의 적에게 {job.specialMultiplier:0.##}배 피해를 줘요.";
                value = $"{job.triggerValue:0.##}번째마다 피해 {job.specialMultiplier:0.##}배 · 길 앞뒤 {job.specialRange:0.##}칸";
                return true;
            case BodyguardId:
                description = $"둘레 {job.specialRange:0.##}칸 안 아군의 공격속도가 {job.effectValue:0.##}% 빨라져요. 계속 유지돼요.";
                value = $"주변 공격속도 +{job.effectValue:0.##}% · 영구";
                return true;
            case ChefId:
                description = $"둘레 {job.specialRange:0.##}칸 안에 있는 직업들의 피해량이 {job.effectValue:0.##}% 올라요.";
                value = $"범위 {job.specialRange:0.##}칸 · 피해량 +{job.effectValue:0.##}%";
                return true;
            case SniperId:
                description = $"공격할 때 {job.triggerValue:0.##}% 확률로 {job.specialMultiplier:0.##}배 피해를 줘요.";
                value = $"{job.triggerValue:0.##}% · 피해 {job.specialMultiplier:0.##}배";
                return true;
            default:
                return false;
        }
    }

    private void Awake()
    {
        unit = GetComponent<JobUnit>();
        targeting = GetComponent<JobTargeting>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.flipX = true; // 기본은 왼쪽을 본다
    }

    private void OnEnable()
    {
        All.Add(this);
        StageManager.StageStarted += OnStageStarted;
    }

    private void OnDisable()
    {
        All.Remove(this);
        StageManager.StageStarted -= OnStageStarted;
    }

    // 집중 경호 고리 파동: 놓이자마자 한 번, 그 뒤 10초마다. 가운데 = 발밑, 몸 뒤(정렬 -1), 한 장 0.1초.
    private void UpdateGuardPulse(JobData job)
    {
        if (job.id != BodyguardId || job.specialRange <= 0f)
            return;

        guardPulseTimer -= Time.deltaTime;
        if (guardPulseTimer > 0f)
            return;

        guardPulseTimer = GuardPulseInterval;
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null)
            return;

        GameObject fx = EffectLibrary.Play(lib.bodyguardGuard, transform.position, -1, 10f);
        if (fx != null)
            fx.transform.localScale = Vector3.one * (job.specialRange * 2f / GuardRingWidth);
    }

    // 든든한 한 끼 국그릇: 놓이자마자 한 번, 그 뒤 10초마다 머리 위 (이자·감정과 같은 자리, 0.12·0.12·0.12·0.3초). 글씨·숫자는 띄우지 않음.
    private void UpdateMeal(JobData job)
    {
        if (job.id != ChefId || job.specialRange <= 0f)
            return;

        mealTimer -= Time.deltaTime;
        if (mealTimer > 0f)
            return;

        mealTimer = MealInterval;
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null)
            EffectLibrary.Play(lib.chefMeal, transform.position + new Vector3(0f, HarvestRise, 0f), 50, MealFrameTimes);
    }

    // 다음 스테이지가 시작되는 순간 = 앞 스테이지가 끝난 순간. 풍작(농부)과 이자(사업가)가 여기서 나온다.
    private void OnStageStarted(int stage)
    {
        JobData job = unit.JobData;

        if (stage <= 1 || job == null)
            return;

        if (job.id == BusinessmanId)
        {
            PayInterest(job);
            return;
        }

        if (job.id != FarmerId || harvestPercent >= HarvestMaxPercent)
            return;

        float add = Mathf.Min(job.effectValue, HarvestMaxPercent - harvestPercent);
        if (add <= 0f)
            return;

        harvestPercent += add;
        Vector3 at = transform.position + new Vector3(0f, HarvestRise, 0f);
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null)
            EffectLibrary.Play(lib.farmerHarvest, at, 50, HarvestFrameTimes); // 글씨·숫자는 띄우지 않음
    }

    // 이자: 마나 결정 +effectValue개, 머리 위에 막대 그래프 4장 (풍작과 같은 자리·시간). 글씨·숫자는 띄우지 않음.
    private void PayInterest(JobData job)
    {
        int amount = Mathf.RoundToInt(job.effectValue);
        if (amount <= 0 || ManaCrystalManager.Instance == null)
            return;

        ManaCrystalManager.Instance.AddCrystals(amount);
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null)
            EffectLibrary.Play(lib.businessmanInterest, transform.position + new Vector3(0f, HarvestRise, 0f), 50, HarvestFrameTimes);
    }

    // 감정 (보석상): 둘레 specialRange칸(사각형) 안에서 적이 처치되면 보석상마다 triggerValue% 확률로 마나 결정 +effectValue개.
    // 머리 위에 루비 4장 (이자와 같은 자리, 0.12·0.12·0.12·0.3초). 글씨·숫자는 띄우지 않음. Enemy.Die가 부른다.
    private static readonly float[] AppraiseFrameTimes = { 0.12f, 0.12f, 0.12f, 0.3f };

    public static void OnEnemyKilled(Vector3 position)
    {
        foreach (JobAttack jeweler in All)
        {
            JobData job = jeweler.unit.JobData;
            if (job == null || job.id != JewelerId)
                continue;

            Vector2 d = position - jeweler.transform.position;
            if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) > job.specialRange)
                continue;
            if (Random.value * 100f >= job.triggerValue)
                continue;

            jeweler.PayAppraise(job);
        }
    }

    private void PayAppraise(JobData job)
    {
        int amount = Mathf.RoundToInt(job.effectValue);
        if (amount <= 0 || ManaCrystalManager.Instance == null)
            return;

        ManaCrystalManager.Instance.AddCrystals(amount);
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null)
            EffectLibrary.Play(lib.jewelerAppraise, transform.position + new Vector3(0f, HarvestRise, 0f), 50, AppraiseFrameTimes);
    }

    private void Update()
    {
        JobData job = unit.JobData;

        if (job == null)
            return;

        Face(targeting.CurrentTarget);
        UpdateGuardPulse(job);
        UpdateMeal(job);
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

        // ponytail: 특수공격은 농부 풍작 · 광부 곡괭이 깨기 · 과학자 부식 · 곤충학자 채집망 · 경호원 집중 경호 · 사업가 이자 · 지질학자 단층 · 보석상 감정 · 요리사 든든한 한 끼 · 저격수 헤드샷만 구현. 나머지 직업은 데이터만 있다.
        unit.Animator.PlayOnce(job.attackFrames, job.RestSprite, AttackFrameTimes);
        attackTimer = 1f / (job.attackSpeed * AttackSpeedMultiplier);

        hitTarget = target;
        hitTargetId = target.SpawnId;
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
        bool sameSwing = target != null && target.IsAlive && target.SpawnId == hitTargetId;

        if (!sameSwing)
            target = targeting.CurrentTarget;

        if (target == null || !target.IsAlive || (!sameSwing && !targeting.InRange(target)))
            return;

        bool fault = job.id == GeologistId && job.triggerValue > 0f && ++faultHits >= job.triggerValue;
        bool headshot = job.id == SniperId && Random.value * 100f < job.triggerValue;
        float multiplier = fault || headshot ? DamageMultiplier * job.specialMultiplier : DamageMultiplier;
        Damage damage = DamageCalculator.Calculate(job, multiplier);

        if (headshot)
            HitHeadshot(job, target, damage);
        else if (fault)
        {
            faultHits = 0;
            HitFault(job, target, damage);
        }
        else if (job.areaRadius > 0f)
            HitArea(job, target.transform.position, job.areaRadius, damage);
        else
            Strike(job, target, damage);
    }

    private static void HitHeadshot(JobData job, Enemy target, Damage damage)
    {
        EffectLibrary lib = EffectLibrary.Instance;
        GameObject fx = lib != null
            ? EffectLibrary.Play(lib.sniperHeadshot, target.transform.position + new Vector3(0f, target.HeadEffectHeight, 0f), 50, HeadshotFrameTimes)
            : null;

        Strike(job, target, damage);

        if (fx != null && target.IsAlive)
            fx.transform.SetParent(target.transform, true);
    }

    private static void HitFault(JobData job, Enemy target, Damage damage)
    {
        int cells = Mathf.RoundToInt(job.specialRange * 2f);
        float start = Mathf.Round(target.PathDistance - job.specialRange);
        float lap = target.PathLength;

        EffectLibrary lib = EffectLibrary.Instance;
        for (int i = 0; lib != null && i < cells; i++)
        {
            Vector3 from = target.PointOnPath(start + i);
            Vector3 to = target.PointOnPath(start + i + 1);
            bool vertical = Mathf.Abs(to.y - from.y) > Mathf.Abs(to.x - from.x);
            EffectLibrary.Play(vertical ? lib.geologistFaultVertical : lib.geologistFault, (from + to) * 0.5f, -1, FaultFrameTimes);
        }

        // 처치되면 Alive에서 빠지므로 뒤에서부터 돈다.
        for (int i = Enemy.Alive.Count - 1; i >= 0; i--)
        {
            Enemy enemy = Enemy.Alive[i];

            if (Mathf.Repeat(enemy.PathDistance - start, lap) <= cells)
                Strike(job, enemy, damage);
        }
    }

    // 곡괭이 깨기 (광부) / 부식 (과학자): 때릴 때마다 맞은 적이 받는 물리 / 마법 피해 +effectValue% (effectDuration초). 이번 타격부터 적용.
    private static void Strike(JobData job, Enemy enemy, Damage damage)
    {
        if (job.id == MinerId)
            enemy.ApplyBreak(job.effectValue, job.effectDuration);
        else if (job.id == ScientistId)
            enemy.ApplyCorrode(job.effectValue, job.effectDuration);
        else if (job.id == EntomologistId)
            enemy.ApplyNet(job.effectValue, job.effectDuration);

        enemy.TakeDamage(damage);
    }

    // 기본은 왼쪽. 대상이 조금(0.2칸) 넘게 오른쪽에 있을 때만 오른쪽을 본다. 원본 그림은 오른쪽을 본다.
    private void Face(Enemy target)
    {
        if (target != null)
            spriteRenderer.flipX = target.transform.position.x <= transform.position.x + 0.2f;
    }

    private static void HitArea(JobData job, Vector2 center, float radius, Damage damage)
    {
        // 처치되면 Alive에서 빠지므로 뒤에서부터 돈다.
        for (int i = Enemy.Alive.Count - 1; i >= 0; i--)
        {
            Enemy enemy = Enemy.Alive[i];

            if (Vector2.Distance(center, enemy.transform.position) <= radius)
                Strike(job, enemy, damage);
        }
    }
}
