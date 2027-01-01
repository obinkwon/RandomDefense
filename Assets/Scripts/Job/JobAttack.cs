using UnityEngine;

// 공격 모션의 타격 장면(공격 4)에서 궤적(근거리)이나 투사체(원거리)가 적에게 날아가고, 닿을 때 피해를 주는 공격 (요구사항 F-21).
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

    // 공격 6장을 보여 줄 시간(초): 자세 잡기 → 준비 → 시작 → 최대 동작(타격) → 회수 → 복귀. 끝나면 다음 공격까지 6번 그림으로 서 있는다 (JobUnit.FieldSprite).
    // 60프레임/초 기준 3·4·3·2·4·4프레임 (Design/PIXEL_RULES.md, 미리보기 unit-<id>-6f.html과 같은 값). 6장이 아니면 10프레임/초로 똑같이 넘긴다.
    private static readonly float[] AttackFrameTimes = { 3f / 60f, 4f / 60f, 3f / 60f, 2f / 60f, 4f / 60f, 4f / 60f };
    private static readonly float HitDelay = AttackFrameTimes[0] + AttackFrameTimes[1] + AttackFrameTimes[2];

    // 날아가는 중인 궤적·투사체. 그림·떠나는 자리는 JobData.shot*, 미리보기는 attack-trail-motion.html (화면 px의 절반 = 게임 px).
    // 노린 적을 따라간다. 도중에 그 적이 죽으면 단일 공격은 사라지고, 범위 공격은 죽은 자리까지 날아가 범위 피해를 준다.
    private const float TrailTime = 0.08f;
    private const float ShotTime = 0.12f;
    private const float PixelsPerCell = 109f;
    private const float TrailBodyRise = 38f / PixelsPerCell; // 궤적이 지나는 높이: 발밑에서 몸 가운데까지
    private const float TrailStart = 44f / PixelsPerCell;    // 몸 가운데에서 궤적이 나오는 곳까지 (무기 끝)
    private const int ShotOrder = 25; // 적 몸·벌떼(20) 위, 체력바(30) 아래
    private const float HeavyShotTime = 0.35f; // 묵직한 한 방 (증강 37): 천천히 날고, 감싸는 그림이 바로 뒤에서 같이 간다

    private class Shot
    {
        public JobData job;
        public PooledEffect fx;
        public PooledEffect cover; // 묵직한 한 방의 감싸는 그림. 아니면 null
        public float flyTime;
        public Vector3 from;
        public bool left;
        public float age;
        public Enemy target;
        public int targetId;
        public Vector3 aim;  // 적 몸 가운데 (죽었으면 마지막 자리)
        public Vector3 feet; // 적 발밑 (범위 피해의 가운데)

        public bool TargetAlive => target != null && target.IsAlive && target.SpawnId == targetId;
    }

    private readonly System.Collections.Generic.List<Shot> shots = new System.Collections.Generic.List<Shot>();

    // 특수공격 (밸런스 시트 '특수공격' 열). 직업 id로 고른다. 수치는 JobData.effectValue·effectDuration.
    public const string FarmerId = "farmer";
    public const string MinerId = "miner";
    public const string ScientistId = "scientist";
    private const string EntomologistId = "entomologist";
    private const string BodyguardId = "bodyguard";
    public const string BusinessmanId = "businessman";
    public const string GeologistId = "geologist";
    private const string JewelerId = "jeweler";
    private const string ChefId = "chef";
    private const string SeedResearcherId = "seed_researcher";
    public const string SniperId = "sniper";
    public const string BeekeeperId = "beekeeper";
    public const string DemolitionExpertId = "demolition_expert";
    public const string KillerId = "killer";
    private const string MagicianId = "magician";
    public const string GamblerId = "gambler";

    // 헤드샷 (저격수): triggerValue번째로 맞힌 공격마다 피해량 specialMultiplier배. 맞은 적 체력바 바로 위에 조준경 4장.
    // 적을 따라다니게 적에게 붙이고, 그 한 방에 처치되면 그 자리에 남긴다 (적을 풀에 돌려놓을 때 붙은 이펙트를 거두므로).
    private static readonly float[] HeadshotFrameTimes = { 0.1f, 0.1f, 0.1f, 0.2f };
    private int headshotHits;

    // 이 직업이 지금 쓰는 스킬의 데이터. 원래 가진 스킬이거나, 스킬 룰렛(증강 38)으로 이번 웨이브 동안 얻은 스킬. 없으면 null.
    private JobData SkillOf(string id) => unit.JobData.id == id ? unit.JobData : RolledSkillOf(id);

    // 룰렛으로 얻은 스킬만. 원래 가진 스킬이 뽑혔으면 겹쳐 쓰지 않으므로 null.
    private JobData RolledSkillOf(string id)
    {
        JobData rolled = AugmentManager.RolledSkill;
        return rolled != null && rolled.id == id && unit.JobData.id != id ? rolled : null;
    }

    // 맞힌 공격을 세어 triggerValue번째면 그 스킬을, 아니면 null을 준다.
    private JobData CountHit(string id, ref int hits)
    {
        JobData skill = SkillOf(id);
        if (skill == null || skill.triggerValue <= 0f || ++hits < skill.triggerValue)
            return null;
        hits = 0;
        return skill;
    }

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

    // 봉인 (고대 드래곤 포효): 봉인된 동안 특수공격이 나가지 않고 일반 공격만 한다. 다시 걸리면 시간만 처음부터. 포효 뒤에 놓인 직업은 걸리지 않는다.
    // 주변 버프(집중 경호·든든한 한 끼·성장 촉진제)는 주는 쪽이 봉인되면 꺼지고, N번째 공격은 세지 않는다. 이미 부른 벌떼와 이미 걸린 디버프는 남는다.
    // 스테이지가 넘어갈 때 한 번 나오는 풍작·이자는 막지 않는다. 머리 위(풍작과 같은 자리)에 사슬 자물쇠 4장 반복, 한 장 0.15초.
    private const float SealFramesPerSecond = 1f / 0.15f;
    private float sealTimer;
    private PooledEffect sealFx;
    private int sealFxUse;
    public bool IsSealed => sealTimer > 0f;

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
    private int dynamiteHits;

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

    // 풍작 (농부): 스테이지가 지날 때마다 이 유닛의 피해량 +effectValue% 영구 증가, 최대 +effectMax% (0이면 한도 없음).
    private static readonly float[] HarvestFrameTimes = { 0.15f, 0.15f, 0.15f, 0.3f };
    // 이펙트 아래 가운데: 발밑에서 90.5px 위 (job-skill-motion.html: 128 그림 위쪽 114.5 - 32 + 8)
    private const float HarvestRise = 90.5f / 109f;
    private float harvestPercent;
    // 멀티에서 이어 할 때 되돌린다 (SummonManager.Restore).
    public float HarvestPercent { get => harvestPercent; set => harvestPercent = value; }

    // stages번 스테이지가 지난 뒤의 풍작 %. 농부가 아니면 그대로
    public static float Harvest(JobData job, float percent, int stages)
    {
        if (job.id != FarmerId)
            return percent;
        float grown = percent + job.effectValue * stages;
        return job.effectMax > 0f ? Mathf.Min(grown, job.effectMax) : grown;
    }

    // 든든한 한 끼 (요리사): 둘레 specialRange칸(네모) 안 다른 아군의 피해량 +effectValue%, 계속 유지.
    // 요리사가 여럿이면 둘레 안 요리사 수만큼 더한다. 공격과 상관없이 놓이자마자 한 번, 그 뒤 10초마다 머리 위에 국그릇 4장.
    // 성장 촉진제 (종자 연구원)도 같은 방식이고 그림(씨앗 꼬투리)과 수치만 다르다. 든든한 한 끼와 겹치면 더한다.
    private const float MealInterval = 10f;
    private static readonly float[] MealFrameTimes = { 0.12f, 0.12f, 0.12f, 0.3f };
    private float mealTimer;

    // 풍작 · 받은 든든한 한 끼 · 받은 성장 촉진제 · 등급 강화 · 오늘의 규칙 · 운명의 주사위로 늘어난 피해 배율 (모두 기본 피해의 %를 더한 뒤 한 번 곱함). 정보 창에도 보인다.
    // 명당 자리와 묵직한 한 방은 그 결과에 곱한다.
    public float DamageMultiplier => (1f + (harvestPercent + RolledHarvestPercent + MealBonusPercent + GrowthBonusPercent + UpgradeDamagePercent + DailyTable.Now.damagePercent + AugmentManager.DamagePercent) / 100f)
        * AugmentManager.DamageMultiplierOf(unit);

    // 룰렛으로 얻은 풍작은 웨이브가 끝나면 사라지므로, 그 웨이브 동안 한 스테이지만큼만 늘린다.
    private float RolledHarvestPercent
    {
        get
        {
            JobData skill = RolledSkillOf(FarmerId);
            return skill != null ? skill.effectValue : 0f;
        }
    }

    // 이 직업 등급의 강화 % (히든은 0). Planning/05_등급_강화_명세서.md
    public float UpgradeDamagePercent => unit != null && unit.JobData != null ? UpgradeManager.DamagePercent(unit.JobData.grade) : 0f;

    // 받은 집중 경호(공격속도 %). 둘레 안 다른 경호원 값의 합, 없으면 0. 정보 창 받은 버프 칸에도 보인다.
    public float GuardBonusPercent => AuraBonus(BodyguardId);

    // 받은 든든한 한 끼(피해량 %). 둘레 안 다른 요리사 값의 합, 없으면 0. 정보 창 받은 버프 칸에도 보인다.
    public float MealBonusPercent => AuraBonus(ChefId);

    // 받은 성장 촉진제(피해량 %). 둘레 안 다른 종자 연구원 값의 합, 없으면 0. 정보 창 받은 버프 칸에도 보인다.
    public float GrowthBonusPercent => AuraBonus(SeedResearcherId);

    // 둘레 안에 있는 다른 아군 중 그 직업의 effectValue 합 (집중 경호, 든든한 한 끼, 성장 촉진제).
    private float AuraBonus(string sourceId)
    {
        float total = 0f;
        foreach (JobAttack other in All)
        {
            JobData source = other.unit.JobData;
            if (other == this || source == null || source.id != sourceId || other.IsSealed)
                continue;

            Vector2 d = other.transform.position - transform.position;
            if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) <= source.specialRange)
                total += source.effectValue;
        }

        // 룰렛으로 얻으면 자기에게만 걸린다. 같은 버프를 아군에게도 받으면 더하지 않고 큰 쪽만.
        JobData rolled = IsSealed ? null : RolledSkillOf(sourceId);
        return rolled != null ? Mathf.Max(total, rolled.effectValue) : total;
    }

    // 받은 집중 경호와 등급 강화로 늘어난 공격속도 배율 (%를 더한 뒤 한 번 곱함). 묵직한 한 방을 받은 직업은 무엇을 받아도 정해진 공격속도 그대로다.
    public float AttackSpeedMultiplier => AugmentManager.IsHeavy(unit)
        ? AugmentManager.HeavyAttackSpeed / unit.JobData.attackSpeed
        : 1f + GuardBonusPercent / 100f;

    // 정보 창 특수공격 자세히의 값 줄 (combine-preview-portrait.html). 동작이 있는 특수공격만, 없으면 false. 설명은 JobData.skillDescription (밸런스 시트 '특수공격 설명' 그대로).
    public bool TryGetSkillValue(out string value)
    {
        JobData job = unit != null ? unit.JobData : null;
        value = null;

        if (job == null)
            return false;

        switch (job.id)
        {
            case FarmerId:
                value = $"지금 +{harvestPercent:0.##}%";
                return true;
            case MinerId:
                value = $"물리 피해 +{job.effectValue:0.##}% · {job.effectDuration:0.##}초";
                return true;
            case ScientistId:
                value = $"마법 피해 +{job.effectValue:0.##}% · {job.effectDuration:0.##}초";
                return true;
            case EntomologistId:
                value = $"적 이동속도 -{job.effectValue:0.##}% · {job.effectDuration:0.##}초";
                return true;
            case MagicianId:
                value = $"속박 {job.effectDuration:0.##}초";
                return true;
            case BusinessmanId:
                value = $"스테이지마다 마나 결정 +{job.effectValue:0.##}";
                return true;
            case JewelerId:
                value = $"처치 시 {job.triggerValue:0.##}% · 마나 결정 +{job.effectValue:0.##}";
                return true;
            case GamblerId:
                value = job.gamble != null ? $"배팅 {job.gamble.bet} · 0~3배" : null;
                return job.gamble != null;
            case GeologistId:
                value = $"{job.triggerValue:0.##}번째마다 피해 {job.specialMultiplier:0.##}배 · 길 앞뒤 {job.specialRange:0.##}칸";
                return true;
            case DemolitionExpertId:
                value = $"{job.triggerValue:0.##}번째마다 피해 {job.specialMultiplier:0.##}배 · 길 앞뒤 {job.specialRange:0.##}칸";
                return true;
            case BodyguardId:
                value = $"주변 공격속도 +{job.effectValue:0.##}% · 영구";
                return true;
            case ChefId:
            case SeedResearcherId:
                value = $"범위 {job.specialRange:0.##}칸 · 피해량 +{job.effectValue:0.##}%";
                return true;
            case SniperId:
                value = $"{job.triggerValue:0.##}번째마다 피해 {job.specialMultiplier:0.##}배";
                return true;
            case KillerId:
                value = $"보스 피해 {job.specialMultiplier:0.##}배";
                return true;
            case BeekeeperId:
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
        EndShots();
        EndSeal();
        if (unit.JobData != null && SkillOf(KillerId) != null)
            UpdateTargetMarks(true); // 마지막 킬러가 빠져도 표식이 남지 않게
        StageManager.StageStarted -= OnStageStarted;
    }

    // 맵의 모든 직업을 봉인한다 (Enemy의 포효가 부른다).
    public static void SealAll(float duration)
    {
        foreach (JobAttack attack in All)
            attack.Seal(duration);
    }

    private void Seal(float duration)
    {
        if (duration <= 0f || unit.JobData == null)
            return;

        sealTimer = duration;
        EffectLibrary lib = EffectLibrary.Instance;
        // 특수공격이 없는 직업(검사·궁수)은 막을 것이 없으므로 표시하지 않는다.
        if (sealFx != null || (string.IsNullOrEmpty(unit.JobData.skillName) && AugmentManager.RolledSkill == null) || lib == null || lib.ancientDragonSeal == null || lib.ancientDragonSeal.Length == 0)
            return;

        sealFx = EffectLibrary.Loop(lib.ancientDragonSeal, SealPosition, 50).GetComponent<PooledEffect>();
        sealFx.Animator.FramesPerSecond = SealFramesPerSecond;
        sealFxUse = sealFx.UseId;
    }

    private Vector3 SealPosition => transform.position + new Vector3(0f, HarvestRise, 0f);

    private void UpdateSeal()
    {
        if (!IsSealed)
            return;

        sealTimer -= Time.deltaTime;
        if (!IsSealed)
            EndSeal();
        else if (sealFx != null)
            sealFx.transform.position = SealPosition; // 봉인 중에 칸을 옮겨도 따라간다
    }

    private void EndSeal()
    {
        sealTimer = 0f;
        if (sealFx != null && sealFx.UseId == sealFxUse)
            sealFx.Release();
        sealFx = null;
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

    // 든든한 한 끼 국그릇 · 성장 촉진제 씨앗 꼬투리: 놓이자마자 한 번, 그 뒤 10초마다 머리 위 (이자·감정과 같은 자리, 0.12·0.12·0.12·0.3초). 글씨·숫자는 띄우지 않음.
    private void UpdateMeal(JobData job)
    {
        if ((job.id != ChefId && job.id != SeedResearcherId) || job.specialRange <= 0f)
            return;

        mealTimer -= Time.deltaTime;
        if (mealTimer > 0f)
            return;

        mealTimer = MealInterval;
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null)
            EffectLibrary.Play(job.id == ChefId ? lib.chefMeal : lib.seedResearcherGrowth, transform.position + new Vector3(0f, HarvestRise, 0f), 50, MealFrameTimes);
    }

    // 다음 스테이지가 시작되는 순간 = 앞 스테이지가 끝난 순간. 풍작(농부)과 이자(사업가)가 여기서 나온다.
    private void OnStageStarted(int stage)
    {
        JobData job = unit.JobData;

        if (stage <= 1 || job == null)
            return;

        // 룰렛으로 얻은 이자도 여기서 준 뒤에 사라진다 (다음 룰렛은 StageStarted 뒤에 돈다).
        JobData interest = SkillOf(BusinessmanId);
        if (interest != null)
            PayInterest(interest);

        if (job.id != FarmerId)
            return;

        float grown = Harvest(job, harvestPercent, 1);
        if (grown <= harvestPercent)
            return;

        harvestPercent = grown;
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
        Sfx.Play(Sfx.Crystal);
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
            JobData job = jeweler.unit.JobData != null ? jeweler.SkillOf(JewelerId) : null;
            if (job == null || jeweler.IsSealed)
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
        Sfx.Play(Sfx.Crystal);
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null)
            EffectLibrary.Play(lib.jewelerAppraise, transform.position + new Vector3(0f, HarvestRise, 0f), 50, AppraiseFrameTimes);
    }

    // 올인 (도박사): 공격과 상관없이, 도박사를 고르면 뜨는 도박 버튼(UnitActions)을 누를 때마다 한 번.
    // 마나 결정 GambleBet개를 걸고 그 0~3배를 받는다. 배팅과 확률은 GambleTable (JobData.gamble).
    public int GambleBet => unit.JobData.gamble.bet; // CanGamble일 때만 쓴다

    // 이펙트 가운데 = 몸 가운데: 이펙트 아래 끝이 발밑에서 22px 위 (머리 위는 판매 버튼에 가린다. job-skill-motion.html)
    private const float GambleRise = 22f / 109f;
    private PooledEffect gambleFx;
    private int gambleFxUse;
    private Coroutine gambleDim;

    public bool CanGamble => unit.JobData != null && unit.JobData.id == GamblerId && unit.JobData.gamble != null;

    public void Gamble()
    {
        ManaCrystalManager mana = ManaCrystalManager.Instance;
        if (!CanGamble || mana == null || GameManager.Instance.CurrentState != GameState.Playing)
            return;

        if (IsSealed)
        {
            GameMessage.Info("특수공격이 봉인되었습니다");
            Sfx.Play(Sfx.Deny);
            return;
        }

        if (mana.CurrentCrystals < GambleBet)
        {
            GameMessage.Info("마나 결정이 부족합니다");
            Sfx.Play(Sfx.Deny);
            return;
        }

        if (!mana.SpendCrystals(GambleBet))
            return;

        EndGambleEffect(); // 연달아 누르면 앞 그림은 거두고 새로
        int multiplier = unit.JobData.gamble.MultiplierOf(Random.value);
        if (multiplier == 0)
        {
            GameMessage.Info("도박 실패");
            Sfx.Play(Sfx.GambleLose);
            return;
        }

        int won = GambleBet * multiplier;
        mana.AddCrystals(won);
        GameMessage.Info($"도박 {multiplier}배! 마나 결정 +{won}");
        Sfx.Play(Sfx.GambleWin);
        RunRecord.OnGambleWon(multiplier);

        // 배수마다 다른 그림. 0배는 그림 없음. 시간은 감정(보석상)과 같고, 나오는 동안 도박사는 어두워진다.
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null)
            return;
        Sprite[] frames = multiplier == 1 ? lib.gamblerAllinCoin : multiplier == 2 ? lib.gamblerAllinCash : lib.gamblerAllinBag;
        GameObject fx = EffectLibrary.Play(frames, transform.position + new Vector3(0f, GambleRise, 0f), 50, AppraiseFrameTimes);
        if (fx == null)
            return;
        gambleFx = fx.GetComponent<PooledEffect>();
        gambleFxUse = gambleFx.UseId;
        gambleDim = StartCoroutine(DimWhileGambleEffect());
    }

    private System.Collections.IEnumerator DimWhileGambleEffect()
    {
        unit.SetDimmed(true);
        float total = 0f;
        foreach (float t in AppraiseFrameTimes)
            total += t;
        yield return new WaitForSeconds(total);
        unit.SetDimmed(false);
        gambleDim = null;
    }

    private void EndGambleEffect()
    {
        // 이펙트는 돌려 쓰므로 아직 같은 재생일 때만 거둔다.
        if (gambleFx != null && gambleFx.UseId == gambleFxUse)
            gambleFx.Release();
        gambleFx = null;
        if (gambleDim == null)
            return;
        StopCoroutine(gambleDim);
        gambleDim = null;
        unit.SetDimmed(false);
    }

    private void Update()
    {
        JobData job = unit.JobData;

        if (job == null)
            return;

        if (!unit.Held)
            Face(targeting.CurrentTarget);
        UpdateSeal();
        UpdateTargetMarks(false);
        if (!IsSealed)
        {
            UpdateGuardPulse(job);
            UpdateMeal(job);
        }
        UpdateSwarms();
        UpdateShots();
        swarmCooldown -= Time.deltaTime;
        attackTimer -= Time.deltaTime;

        // 꾹 눌러 옮기는 동안은 대기. 휘두르던 공격은 취소하고(이미 날아간 것은 그대로), 놓으면 다시 공격한다.
        if (unit.Held)
        {
            hitPending = false;
            return;
        }

        if (hitPending)
        {
            hitTimer -= Time.deltaTime;

            // 다음 공격이 먼저 준비되면 그 전에 날린다 (공격 속도가 아주 빠를 때 피해가 사라지지 않게).
            if (hitTimer <= 0f || attackTimer <= 0f)
                Launch(job);
        }

        if (attackTimer > 0f)
            return;

        Enemy target = targeting.CurrentTarget;

        if (target == null || !target.IsAlive || !targeting.InRange(target))
            return;

        // ponytail: 특수공격은 농부 풍작 · 광부 곡괭이 깨기 · 과학자 부식 · 곤충학자 채집망 · 경호원 집중 경호 · 사업가 이자 · 지질학자 단층 · 보석상 감정 · 요리사 든든한 한 끼 · 종자 연구원 성장 촉진제 · 저격수 헤드샷 · 양봉가 벌떼 · 폭파 전문가 다이너마이트 · 킬러 타겟 지정 · 마술사 링 연결 마술만 구현. 나머지 직업은 데이터만 있다.
        unit.Animator.PlayOnce(job.attackFrames, unit.FieldSprite, AttackFrameTimes);
        attackTimer = 1f / (job.attackSpeed * AttackSpeedMultiplier);

        hitTarget = target;
        hitTargetId = target.SpawnId;
        hitTimer = HitDelay;
        hitPending = true;

        // 이번에 맞히면 헤드샷일 때 조준하는 철컥 소리. 쏘는 소리는 Launch에서 그대로 난다.
        JobData headshot = IsSealed ? null : SkillOf(SniperId);
        if (headshot != null && headshot.triggerValue > 0f && headshotHits + 1 >= headshot.triggerValue)
            Sfx.Play(Sfx.SkillHeadshot);

        // 공격 그림이 6장이 아니면 타격 장면이 없으므로 바로 날린다.
        if (job.attackFrames == null || job.attackFrames.Length != AttackFrameTimes.Length)
            Launch(job);
    }

    // 타격 장면: 궤적이나 투사체를 날린다. 그림이 없는 직업은 바로 맞는다.
    private void Launch(JobData job)
    {
        hitPending = false;

        // 휘두르는 사이 노린 적이 죽었으면 사거리 안의 다음 적에게 날린다. 없으면 빗나간다.
        Enemy target = hitTarget;
        bool sameSwing = target != null && target.IsAlive && target.SpawnId == hitTargetId;

        if (!sameSwing)
            target = targeting.CurrentTarget;

        if (target == null || !target.IsAlive || (!sameSwing && !targeting.InRange(target)))
            return;

        // 투사체(1장)면 원거리, 나머지는 근거리 소리
        Sfx.Play(job.shotFrames != null && job.shotFrames.Length == 1 ? Sfx.AttackRanged : Sfx.AttackMelee, true);

        if (job.shotFrames == null || job.shotFrames.Length == 0)
        {
            Hit(job, target);
            return;
        }

        bool left = spriteRenderer.flipX;
        Vector2 origin = job.shotOrigin / PixelsPerCell;
        EffectLibrary lib = EffectLibrary.Instance;
        bool heavy = AugmentManager.IsHeavy(unit);
        PooledEffect cover = null;
        if (heavy && lib != null && lib.augmentHeavyShot != null && lib.augmentHeavyShot.Length > 0)
        {
            cover = PooledEffect.Get(transform.position, ShotOrder - 1);
            cover.Animator.PlayLoop(lib.augmentHeavyShot); // 한 장 0.1초
        }

        Shot shot = new Shot
        {
            job = job,
            fx = PooledEffect.Get(transform.position, ShotOrder),
            cover = cover,
            flyTime = heavy ? HeavyShotTime : FlyTime(job),
            from = transform.position + (IsTrail(job) ? new Vector3(0f, TrailBodyRise, 0f) : new Vector3(left ? -origin.x : origin.x, origin.y, 0f)),
            left = left,
            target = target,
            targetId = target.SpawnId,
            aim = target.BodyCenter,
            feet = target.transform.position,
        };
        shots.Add(shot);
        DrawShot(shot);
    }

    private static bool IsTrail(JobData job) => job.shotFrames.Length > 1;
    private static float FlyTime(JobData job) => IsTrail(job) ? TrailTime : ShotTime;

    private void UpdateShots()
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot shot = shots[i];
            bool alive = shot.TargetAlive;
            if (alive)
            {
                shot.aim = shot.target.BodyCenter;
                shot.feet = shot.target.transform.position;
            }

            bool area = shot.job.areaRadius > 0f;
            shot.age += Time.deltaTime;
            if ((alive || area) && shot.age < shot.flyTime)
            {
                DrawShot(shot);
                continue;
            }

            shots.RemoveAt(i);
            EndShot(shot);

            if (alive)
                Hit(shot.job, shot.target);
            else if (area) // 특수공격은 맞은 적이 있어야 하므로 세지 않고 범위 피해만 준다
                HitArea(shot.feet, shot.job.areaRadius, DamageCalculator.Calculate(shot.job, DamageMultiplier));
        }
    }

    private static void DrawShot(Shot shot)
    {
        if (shot.fx == null)
            return;

        JobData job = shot.job;
        float t = Mathf.Clamp01(shot.age / shot.flyTime);
        Vector3 way = shot.aim - shot.from;
        Vector3 at = Vector3.Lerp(shot.from, shot.aim, t);
        if (IsTrail(job))
        {
            // 무기 끝에서 나와, 앞쪽 끝이 적 몸 가운데에 닿는 곳까지
            float end = Mathf.Max(0f, way.magnitude - job.shotTip / PixelsPerCell);
            at = shot.from + way.normalized * Mathf.Lerp(Mathf.Min(TrailStart, end), end, t);
        }

        shot.fx.Renderer.enabled = EffectToggle.On; // OFF면 그림만 숨긴다. 맞는 때와 피해는 그대로
        shot.fx.transform.position = at;
        shot.fx.Renderer.sprite = job.shotFrames[Mathf.Min((int)(t * job.shotFrames.Length), job.shotFrames.Length - 1)];
        // 그림은 오른쪽을 본다.
        Quaternion turn = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        if (job.shotTurns)
            shot.fx.transform.rotation = turn;
        else
            shot.fx.Renderer.flipX = shot.left;

        if (shot.cover != null)
        {
            shot.cover.Renderer.enabled = EffectToggle.On;
            shot.cover.transform.SetPositionAndRotation(at, turn);
        }
    }

    private static void EndShot(Shot shot)
    {
        if (shot.fx != null)
            shot.fx.Release();
        if (shot.cover != null)
            shot.cover.Release();
    }

    // 유닛이 사라질 때(판매·조합) 날아가던 것도 거둔다.
    private void EndShots()
    {
        foreach (Shot shot in shots)
            EndShot(shot);
        shots.Clear();
    }

    // 닿는 순간: 피해와, 공격할 때 나가는 특수공격
    private void Hit(JobData job, Enemy target)
    {
        // 룰렛으로 스킬을 하나 더 얻으면 한 번에 둘이 나갈 수도 있다.
        bool canSkill = !IsSealed;
        JobData fault = canSkill ? CountHit(GeologistId, ref faultHits) : null;
        JobData dynamite = canSkill ? CountHit(DemolitionExpertId, ref dynamiteHits) : null;
        JobData headshot = canSkill ? CountHit(SniperId, ref headshotHits) : null;
        JobData swarm = canSkill && swarmCooldown <= 0f ? SkillOf(BeekeeperId) : null;
        Damage damage = DamageCalculator.Calculate(job, DamageMultiplier * (headshot != null ? headshot.specialMultiplier : 1f));

        // 벌떼 자리와 길 위의 자리는 때리기 전에 잡는다 (이번 타격에 처치되면 적이 풀로 돌아가므로).
        float distance = target.PathDistance;
        int spawnId = target.SpawnId;
        if (swarm != null)
        {
            swarmCooldown = swarm.triggerValue;
            StartSwarm(swarm, target, damage);
        }

        GameObject mark = headshot != null ? PlayHeadshot(target) : null;

        // 단층·다이너마이트는 그 공격을 대신한다.
        if (fault != null)
            HitFault(fault, target, distance, damage * fault.specialMultiplier);
        if (dynamite != null)
            HitFault(dynamite, target, distance, damage * dynamite.specialMultiplier);
        if (fault == null && dynamite == null)
        {
            if (job.areaRadius > 0f)
                HitArea(target.transform.position, job.areaRadius, damage);
            else
                Strike(target, damage);
        }

        if (mark != null && target.IsAlive && target.SpawnId == spawnId)
            mark.transform.SetParent(target.transform, true);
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
            if (attack.unit.JobData != null && attack.SkillOf(KillerId) != null && !attack.IsSealed && attack.targeting.InRange(enemy))
                return true;
        }
        return false;
    }

    private static GameObject PlayHeadshot(Enemy target)
    {
        EffectLibrary lib = EffectLibrary.Instance;
        return lib != null
            ? EffectLibrary.Play(lib.sniperHeadshot, target.transform.position + new Vector3(0f, target.HeadEffectHeight, 0f), 50, HeadshotFrameTimes)
            : null;
    }

    // job: 단층이나 다이너마이트를 원래 가진 직업의 데이터. distance: 맞은 적이 있던 길 위의 자리
    private void HitFault(JobData job, Enemy target, float distance, Damage damage)
    {
        int cells = Mathf.RoundToInt(job.specialRange * 2f);
        float start = Mathf.Round(distance - job.specialRange);
        float lap = target.PathLength;

        EffectLibrary lib = EffectLibrary.Instance;
        bool dynamite = job.id == DemolitionExpertId;
        Sfx.Play(dynamite ? Sfx.SkillDynamite : Sfx.SkillFault);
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
                Strike(enemy, damage);
        }
    }

    private void StartSwarm(JobData job, Enemy target, Damage damage)
    {
        EffectLibrary lib = EffectLibrary.Instance;
        if (job.effectDuration <= 0f || lib == null)
            return;

        Sfx.Play(Sfx.SkillSwarm);
        float scale = job.effectValue / 100f;
        // 단층처럼: 앞뒤 specialRange칸 → 길 조각 specialRange*2개 (1.5칸이면 3조각).
        int cells = Mathf.Max(1, Mathf.RoundToInt(job.specialRange * 2f));
        Swarm swarm = new Swarm
        {
            pieces = new PooledEffect[cells],
            useIds = new int[cells],
            centers = new Vector3[cells],
            directions = new Vector3[cells],
            damage = damage * scale,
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
    // 곤충 채집 (곤충학자): 맞은 적 이동속도 감소. 링 연결 마술 (마술사): 맞은 적을 effectDuration초 속박(제자리에 멈춤).
    // 타겟 지정 (킬러): 보스에게 주는 피해 specialMultiplier배.
    // 봉인된 동안에는 피해만 준다.
    private void Strike(Enemy enemy, Damage damage)
    {
        if (IsSealed)
        {
            enemy.TakeDamage(damage);
            return;
        }

        JobData skill = SkillOf(MinerId);
        if (skill != null)
            enemy.ApplyBreak(skill.effectValue, skill.effectDuration);
        skill = SkillOf(ScientistId);
        if (skill != null)
            enemy.ApplyCorrode(skill.effectValue, skill.effectDuration);
        skill = SkillOf(EntomologistId);
        if (skill != null)
            enemy.ApplyNet(skill.effectValue, skill.effectDuration);
        skill = SkillOf(MagicianId);
        if (skill != null)
            enemy.ApplyBind(skill.effectDuration);
        skill = SkillOf(KillerId);
        if (skill != null && enemy.Data.isBoss)
            damage *= skill.specialMultiplier;

        enemy.TakeDamage(damage);
    }

    // 기본은 왼쪽. 대상이 조금(0.2칸) 넘게 오른쪽에 있을 때만 오른쪽을 본다. 원본 그림은 오른쪽을 본다.
    private void Face(Enemy target)
    {
        if (target != null)
            spriteRenderer.flipX = target.transform.position.x <= transform.position.x + 0.2f;
    }

    private void HitArea(Vector2 center, float radius, Damage damage)
    {
        // 처치되면 Alive에서 빠지므로 뒤에서부터 돈다.
        for (int i = Enemy.Alive.Count - 1; i >= 0; i--)
        {
            Enemy enemy = Enemy.Alive[i];

            if (Vector2.Distance(center, enemy.transform.position) <= radius)
                Strike(enemy, damage);
        }
    }
}
