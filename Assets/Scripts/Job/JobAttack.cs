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
    private const string BeekeeperId = "beekeeper";
    private const string DemolitionExpertId = "demolition_expert";
    private const string KillerId = "killer";

    // 헤드샷 (저격수): triggerValue번째로 맞힌 공격마다 피해량 specialMultiplier배. 맞은 적 체력바 바로 위에 조준경 4장.
    // 적을 따라다니게 적에게 붙이고, 그 한 방에 처치되면 그 자리에 남긴다 (적을 풀에 돌려놓을 때 붙은 이펙트를 거두므로).
    private static readonly float[] HeadshotFrameTimes = { 0.1f, 0.1f, 0.1f, 0.2f };
    private int headshotHits;

    // 타겟 지정 표식 (킬러): 보스가 킬러 사거리 안에 있는 동안 보스 머리 위(헤드샷과 같은 자리)에 빨간 X 4장 반복, 한 장 0.12초. 때릴 때와 상관없다.
    // 킬러가 여럿이어도 보스마다 하나. 사거리를 벗어나면 거두고, 보스가 죽으면 적을 풀에 돌려놓을 때 붙은 이펙트와 같이 거둬진다.
    private const float TargetMarkFramesPerSecond = 1f / 0.12f;
    private struct TargetMark
    {
        public PooledEffect fx;
        public int useId; // 이펙트는 돌려 쓰므로 아직 이 표식인지 확인한다
        public int spawnId;
    }
    private static readonly System.Collections.Generic.Dictionary<Enemy, TargetMark> TargetMarks = new System.Collections.Generic.Dictionary<Enemy, TargetMark>();
    private static readonly System.Collections.Generic.List<Enemy> TargetMarkDrops = new System.Collections.Generic.List<Enemy>();
    private static int targetMarkFrame = -1;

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
    // 다이너마이트 (폭파 전문가)도 같은 방식: triggerValue번째 공격마다 맞은 적 앞뒤 길 specialRange칸씩 폭발, 피해량 specialMultiplier배. 그림만 다르다.
    private int faultHits;

    // 벌떼 (양봉가): 쿨타임(triggerValue초)이 끝난 뒤 처음 맞힌 공격에 맞은 적 앞뒤 길 specialRange칸씩에 벌떼가 effectDuration초 머문다. 그 위의 적은 1초마다 그 공격 피해의 effectValue% 피해.
    // 벌떼를 부르면 쿨타임이 다시 시작된다. 앞 벌떼와 겹쳐도 그대로 둔다 (겹친 곳의 적은 벌떼마다 피해). 그림은 단층처럼 길 한 칸 조각(가로·세로)을 칸 가운데에서 다음 칸 가운데까지 잇는다.
    // 날아다니는 벌이라 적 몸 위·체력바(30) 아래. 미리보기(combine-preview-portrait.html)처럼 조각마다 시작 장을 3장씩 어긋나게, 홀수 조각은 뒤집고,
    // 길을 따라 살짝 흔들고, 처음 0.2초 나타나고 마지막 0.4초 사라진다. 겹친 벌떼가 한 덩어리로 보이지 않게 벌떼마다 시작 장과 흔들림을 무작위로 어긋낸다.
    private float swarmCooldown;
    private const int SwarmOrder = 20;
    private const float SwarmFadeIn = 0.2f;
    private const float SwarmFadeOut = 0.4f;
    private const float SwarmSway = 0.06f; // 흔들리는 폭(칸)
    private const float SwarmSwaySpeed = 5f; // 라디안/초

    private class Swarm
    {
        public PooledEffect[] pieces;
        public int[] useIds;
        public Vector3[] centers;
        public Vector3[] directions;
        public float start;
        public float lap;
        public float age;
        public float life;
        public float phase;
        public int ticks;
        public Damage damage;
    }

    private readonly System.Collections.Generic.List<Swarm> swarms = new System.Collections.Generic.List<Swarm>();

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

    // 풍작 · 받은 든든한 한 끼 · 등급 강화로 늘어난 피해 배율 (모두 기본 피해의 %를 더한 뒤 한 번 곱함). 정보 창에도 보인다.
    public float DamageMultiplier => 1f + (harvestPercent + MealBonusPercent + UpgradeDamagePercent) / 100f;

    // 이 직업 등급의 강화 % (히든은 0). Planning/05_등급_강화_명세서.md
    public float UpgradeDamagePercent => unit != null && unit.JobData != null ? UpgradeManager.DamagePercent(unit.JobData.grade) : 0f;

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

    // 받은 집중 경호와 등급 강화로 늘어난 공격속도 배율 (%를 더한 뒤 한 번 곱함).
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
            case DemolitionExpertId:
                description = $"{job.triggerValue:0.##}번째 공격마다 맞은 적 앞뒤로 길 {job.specialRange:0.##}칸씩 폭발해 그 위의 적에게 {job.specialMultiplier:0.##}배 피해를 줘요.";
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
                description = $"{job.triggerValue:0.##}번째 공격마다 {job.specialMultiplier:0.##}배 피해를 줘요.";
                value = $"{job.triggerValue:0.##}번째마다 피해 {job.specialMultiplier:0.##}배";
                return true;
            case KillerId:
                description = $"보스에게 주는 피해가 {job.specialMultiplier:0.##}배가 돼요.";
                value = $"보스 피해 {job.specialMultiplier:0.##}배";
                return true;
            case BeekeeperId:
                description = $"{job.triggerValue:0.##}초마다 다음 공격에 맞은 적 앞뒤 길 {job.specialRange:0.##}칸에 벌떼가 {job.effectDuration:0.##}초 동안 머물러, 그 위의 적에게 1초마다 피해의 {job.effectValue:0.##}%를 줘요. 벌떼가 겹치면 피해도 겹쳐요.";
                value = $"쿨타임 {job.triggerValue:0.##}초 · 1초마다 피해 {job.effectValue:0.##}% · {job.effectDuration:0.##}초";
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
        EndSwarms();
        if (unit.JobData != null && unit.JobData.id == KillerId)
            UpdateTargetMarks(true); // 마지막 킬러가 빠져도 표식이 남지 않게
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
        UpdateTargetMarks(false);
        UpdateGuardPulse(job);
        UpdateMeal(job);
        UpdateSwarms();
        swarmCooldown -= Time.deltaTime;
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

        // ponytail: 특수공격은 농부 풍작 · 광부 곡괭이 깨기 · 과학자 부식 · 곤충학자 채집망 · 경호원 집중 경호 · 사업가 이자 · 지질학자 단층 · 보석상 감정 · 요리사 든든한 한 끼 · 저격수 헤드샷 · 양봉가 벌떼 · 폭파 전문가 다이너마이트만 구현. 나머지 직업은 데이터만 있다.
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

        bool fault = (job.id == GeologistId || job.id == DemolitionExpertId) && job.triggerValue > 0f && ++faultHits >= job.triggerValue;
        bool headshot = job.id == SniperId && job.triggerValue > 0f && ++headshotHits >= job.triggerValue;
        float multiplier = fault || headshot ? DamageMultiplier * job.specialMultiplier : DamageMultiplier;
        // 타겟 지정 (킬러): 보스에게 주는 피해 specialMultiplier배.
        if (job.id == KillerId && target.Data.isBoss)
            multiplier *= job.specialMultiplier;
        Damage damage = DamageCalculator.Calculate(job, multiplier);

        // 벌떼 자리는 때리기 전에 잡는다 (이번 타격에 처치되면 적이 풀로 돌아가므로).
        if (job.id == BeekeeperId && swarmCooldown <= 0f)
        {
            swarmCooldown = job.triggerValue;
            StartSwarm(job, target, damage);
        }

        if (headshot)
        {
            headshotHits = 0;
            HitHeadshot(job, target, damage);
        }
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

    // 프레임마다 한 번만 (직업 아무나의 Update에서). force면 이번 프레임에 이미 했어도 다시 한다.
    private static void UpdateTargetMarks(bool force)
    {
        if (!force && targetMarkFrame == Time.frameCount)
            return;
        targetMarkFrame = Time.frameCount;

        TargetMarkDrops.Clear();
        foreach (System.Collections.Generic.KeyValuePair<Enemy, TargetMark> pair in TargetMarks)
        {
            Enemy enemy = pair.Key;
            TargetMark mark = pair.Value;
            bool ours = mark.fx != null && mark.fx.UseId == mark.useId;
            if (ours && enemy != null && enemy.IsAlive && enemy.SpawnId == mark.spawnId && InKillerRange(enemy))
                continue;
            if (ours)
                mark.fx.Release();
            TargetMarkDrops.Add(enemy);
        }
        foreach (Enemy enemy in TargetMarkDrops)
            TargetMarks.Remove(enemy);

        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null || lib.killerTarget == null || lib.killerTarget.Length == 0)
            return;

        foreach (Enemy enemy in Enemy.Alive)
        {
            if (enemy == null || !enemy.IsAlive || enemy.Data == null || !enemy.Data.isBoss || TargetMarks.ContainsKey(enemy) || !InKillerRange(enemy))
                continue;

            GameObject go = EffectLibrary.Loop(lib.killerTarget, enemy.transform.position + new Vector3(0f, enemy.HeadEffectHeight, 0f), 50);
            PooledEffect fx = go.GetComponent<PooledEffect>();
            fx.Animator.FramesPerSecond = TargetMarkFramesPerSecond;
            go.transform.SetParent(enemy.transform, true);
            TargetMarks[enemy] = new TargetMark { fx = fx, useId = fx.UseId, spawnId = enemy.SpawnId };
        }
    }

    private static bool InKillerRange(Enemy enemy)
    {
        foreach (JobAttack attack in All)
        {
            JobData job = attack.unit.JobData;
            if (job != null && job.id == KillerId && attack.targeting.InRange(enemy))
                return true;
        }
        return false;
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
        bool dynamite = job.id == DemolitionExpertId;
        for (int i = 0; lib != null && i < cells; i++)
        {
            Vector3 from = target.PointOnPath(start + i);
            Vector3 to = target.PointOnPath(start + i + 1);
            bool vertical = Mathf.Abs(to.y - from.y) > Mathf.Abs(to.x - from.x);
            Sprite[] frames = dynamite
                ? (vertical ? lib.demolitionExpertDynamiteVertical : lib.demolitionExpertDynamite)
                : (vertical ? lib.geologistFaultVertical : lib.geologistFault);
            EffectLibrary.Play(frames, (from + to) * 0.5f, -1, FaultFrameTimes);
        }

        // 처치되면 Alive에서 빠지므로 뒤에서부터 돈다.
        for (int i = Enemy.Alive.Count - 1; i >= 0; i--)
        {
            Enemy enemy = Enemy.Alive[i];

            if (Mathf.Repeat(enemy.PathDistance - start, lap) <= cells)
                Strike(job, enemy, damage);
        }
    }

    private void StartSwarm(JobData job, Enemy target, Damage damage)
    {
        EffectLibrary lib = EffectLibrary.Instance;
        if (job.effectDuration <= 0f || lib == null)
            return;

        float scale = job.effectValue / 100f;
        // 단층처럼: 앞뒤 specialRange칸 → 길 조각 specialRange*2개 (1.5칸이면 3조각).
        int cells = Mathf.Max(1, Mathf.RoundToInt(job.specialRange * 2f));
        Swarm swarm = new Swarm
        {
            pieces = new PooledEffect[cells],
            useIds = new int[cells],
            centers = new Vector3[cells],
            directions = new Vector3[cells],
            damage = new Damage { physical = damage.physical * scale, magic = damage.magic * scale },
            start = Mathf.Round(target.PathDistance - job.specialRange),
            lap = target.PathLength,
            life = job.effectDuration,
            phase = Random.value * Mathf.PI * 2f,
        };
        int frameShift = Random.Range(0, 4);

        for (int i = 0; i < swarm.pieces.Length; i++)
        {
            Vector3 from = target.PointOnPath(swarm.start + i);
            Vector3 to = target.PointOnPath(swarm.start + i + 1);
            bool vertical = Mathf.Abs(to.y - from.y) > Mathf.Abs(to.x - from.x);
            Sprite[] frames = vertical ? lib.beekeeperSwarmVertical : lib.beekeeperSwarm;
            if (frames == null || frames.Length == 0)
                continue;

            // 길 칸 번호(4개마다 되풀이)로 시작 장과 뒤집기를 정한다. 그래서 옆 조각과 날갯짓이 어긋난다.
            int cell = Mathf.RoundToInt(Mathf.Repeat(swarm.start + i, swarm.lap)) % 4;
            Sprite[] shifted = new Sprite[frames.Length];
            for (int f = 0; f < frames.Length; f++)
                shifted[f] = frames[(f + cell * 3 + frameShift) % frames.Length];

            PooledEffect fx = PooledEffect.Get((from + to) * 0.5f, SwarmOrder);
            fx.Animator.PlayLoop(shifted);
            if (cell % 2 == 1)
            {
                fx.Renderer.flipX = !vertical;
                fx.Renderer.flipY = vertical;
            }
            fx.Renderer.color = new Color(1f, 1f, 1f, 0f);
            swarm.pieces[i] = fx;
            swarm.useIds[i] = fx.UseId;
            swarm.centers[i] = (from + to) * 0.5f;
            swarm.directions[i] = (to - from).normalized;
        }

        swarms.Add(swarm);
    }

    private void UpdateSwarms()
    {
        for (int s = swarms.Count - 1; s >= 0; s--)
        {
            Swarm swarm = swarms[s];
            swarm.age += Time.deltaTime;

            // 1초마다 벌떼 위의 적에게 피해. 처치되면 Alive에서 빠지므로 뒤에서부터 돈다.
            while (swarm.ticks < Mathf.FloorToInt(Mathf.Min(swarm.age, swarm.life)))
            {
                swarm.ticks++;
                for (int i = Enemy.Alive.Count - 1; i >= 0; i--)
                {
                    Enemy enemy = Enemy.Alive[i];
                    if (Mathf.Repeat(enemy.PathDistance - swarm.start, swarm.lap) <= swarm.pieces.Length)
                        enemy.TakeDamage(swarm.damage);
                }
            }

            if (swarm.age >= swarm.life)
            {
                ReleaseSwarm(swarm);
                swarms.RemoveAt(s);
                continue;
            }

            float alpha = Mathf.Min(swarm.age / SwarmFadeIn, (swarm.life - swarm.age) / SwarmFadeOut, 1f);
            for (int i = 0; i < swarm.pieces.Length; i++)
            {
                PooledEffect fx = swarm.pieces[i];
                if (fx == null || fx.UseId != swarm.useIds[i])
                    continue;

                fx.Renderer.color = new Color(1f, 1f, 1f, alpha);
                float sway = Mathf.Sin(swarm.age * SwarmSwaySpeed + swarm.phase + i * 1.7f) * SwarmSway;
                fx.transform.position = swarm.centers[i] + swarm.directions[i] * sway;
            }
        }
    }

    private static void ReleaseSwarm(Swarm swarm)
    {
        for (int i = 0; i < swarm.pieces.Length; i++)
        {
            if (swarm.pieces[i] != null && swarm.pieces[i].UseId == swarm.useIds[i])
                swarm.pieces[i].Release();
            swarm.pieces[i] = null;
        }
    }

    // 유닛이 사라질 때(판매·조합) 남은 벌떼를 모두 거둔다.
    private void EndSwarms()
    {
        foreach (Swarm swarm in swarms)
            ReleaseSwarm(swarm);
        swarms.Clear();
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
