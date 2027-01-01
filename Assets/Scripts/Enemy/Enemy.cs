using System.Collections.Generic;
using UnityEngine;

// 필드 둘레의 순환 경로(웨이포인트 루프)를 계속 도는 적.
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> Alive = new List<Enemy>();

    [SerializeField] private EnemyData enemyData;

    private Transform[] waypoints;
    private int nextWaypoint;
    private float maxHp;
    private float currentHp;
    private float moveSpeed;

    // 둔화는 중첩되지 않고 가장 강한 것 하나만 적용한다.
    private float slowRate = 1f;
    private float slowTimer;

    public EnemyData Data => enemyData;
    public float CurrentHp => currentHp;
    public float MaxHp => maxHp;
    public bool IsAlive => currentHp > 0f;
    public bool IsSlowed => slowTimer > 0f;
    // 군중제어(둔화·속박)에 걸려 있음. 타깃 규칙 "군중제어 없는"이 본다.
    public bool IsControlled => IsSlowed || IsBound;

    // 속박 (마술사 링 연결 마술): 제자리에 멈추고 움직임 그림도 멈춘다. 속박 중에 다시 맞아도 시간이 늘지 않고, 풀린 뒤 맞으면 다시 걸린다. 둔화와 따로 센다.
    // 링 그림은 앞쪽(몸 위·체력바 아래)과 뒤쪽(몸 뒤) 두 장을 같은 자리에 겹친다. 1·2장 0.1초씩 → 3장은 풀릴 때까지 → 4장 0.15초.
    // 128 그림 가운데가 발밑에서 30.5px 위 (job-skill-motion.html). 일반 적 크기(72×83px)보다 큰 보스는 그 비율만큼 키운다.
    private const float BindFrameTime = 0.1f;
    private const float BindEndFramesPerSecond = 1f / 0.15f;
    private const float BindRise = 30.5f / 109f;
    private const int BindFrontOrder = 20;
    private float bindTimer;
    private float bindAge;
    private PooledEffect bindFront;
    private PooledEffect bindBack;
    public bool IsBound => bindTimer > 0f;

    // 피격 번쩍임 (적 공통): 체력이 닳을 때 몸을 잠깐 빨갛게 보인다. HitFlashGap초 안에 또 맞으면 번쩍이지 않는다.
    // 처치될 때와 보호막이 다 막았을 때는 번쩍이지 않는다. 미리보기는 enemy-hit-motion.html.
    private const float HitFlashTime = 0.06f;
    private const float HitFlashGap = 0.2f; // 번쩍이기 시작한 때부터 센다
    private float hitFlashTimer;
    private float hitFlashWait;

    // 처치 연출 (적·보스 공통): 몸이 하얗게 번쩍인 뒤 그 자리에서 투명해지고, 작은 마나 결정이 머리 위로 떠오른다.
    // 폭발 같은 특수공격 이펙트에 묻히지 않게 섬광·연기 그림은 쓰지 않는다. 미리보기는 enemy-hit-motion.html.
    private const float DeathFlashTime = 0.08f;
    private const float DeathFadeTime = 0.3f;
    private const float DeathCrystalDelay = 0.2f;
    private const float DeathCrystalTime = 0.3f;
    private const float DeathCrystalSize = 32f / 109f; // 결정 그림 한 변 (칸)
    private const float DeathCrystalRise = 12f / 109f; // 머리 끝에서 결정 가운데까지
    private const int DeathCrystalOrder = 50;

    // 적은 풀에서 돌려 쓰므로 같은 오브젝트가 다른 적이 될 수 있다. 나올 때마다 새 번호를 받는다.
    private static int nextSpawnId;
    public int SpawnId { get; private set; }
    // 난입 몬스터 (IntrusionManager). 한계 수에 세지 않고, 처치 보상은 단계 보상으로 대신한다.
    public bool IsIntruder { get; private set; }
    // 난입 몬스터의 붉은 기운: 144×128 그림 가운데가 발밑에서 48px 위 (아래 끝은 발밑에서 16px 아래). 몸과 속박 링(-1) 뒤.
    private const float IntruderAuraRise = 48f / 109f;
    private const float IntruderAuraFramesPerSecond = 1f / 0.15f;
    private const int IntruderAuraOrder = -2;

    // 곡괭이 깨기 (광부): 받는 물리 피해 증가. 중첩되지 않는다. 다시 맞으면 시간만 처음부터 (값은 가장 큰 것).
    private float breakRate;
    private float breakTimer;
    public float PhysicalVulnerability => breakTimer > 0f ? breakRate : 0f;

    // 부식 (과학자): 받는 마법 피해 증가. 곡괭이 깨기와 같은 방식 (중첩 없음, 다시 맞으면 시간만 처음부터).
    private float corrodeRate;
    private float corrodeTimer;
    public float MagicVulnerability => corrodeTimer > 0f ? corrodeRate : 0f;

    // 곡괭이 깨기와 부식은 이펙트 없이 체력바 테두리 색으로 보인다 (깨기 주황, 부식 산성 연두).
    // 둘 다 걸려 있으면 마지막에 걸린 쪽(다시 맞은 것 포함) 색. 하나가 끝나면 남은 쪽 색으로 돌아간다.
    public enum DebuffBorder { None, Corrode, Break }
    private float breakAt;
    private float corrodeAt;

    public DebuffBorder Border
    {
        get
        {
            bool broken = breakTimer > 0f, corroded = corrodeTimer > 0f;
            if (broken && corroded)
                return breakAt >= corrodeAt ? DebuffBorder.Break : DebuffBorder.Corrode;
            return broken ? DebuffBorder.Break : corroded ? DebuffBorder.Corrode : DebuffBorder.None;
        }
    }

    private SpriteRenderer spriteRenderer;
    private FrameAnimator animator;
    private Color baseColor;
    private Material baseMaterial;
    private Vector3 baseScale;
    // 머리 위 체력바 바탕과 빨간 칸. 빨간 칸은 남은 체력 비율만큼 가로로 줄인다.
    private GameObject hpBack;
    private SpriteRenderer hpBackRenderer;
    private Transform hpFill;

    // 분노 (고블린 족장). 보스 이펙트 미리보기(boss-effect-motion.html)의 위치를 게임 px ÷ 109로 옮겼다.
    private static readonly Color RageTint = new Color(1f, 0.55f, 0.5f);
    private const float RageStartRise = 16f / 109f; // 분노 시작: 발밑에서 16px 위가 이펙트 아래 가운데
    private const float DustBehind = 52f / 109f;    // 흙먼지: 발 뒤(이동 반대쪽)로 52px
    private bool raged;
    private SpriteRenderer dust;
    private SpriteRenderer intruderAura;

    // 철벽 (오크 대장). 미리보기: 이펙트 아래 가운데가 발밑에서 20px 아래, 한 장 0.12초. 철벽 중에는 몸이 쇠 회색, 몸 뒤에서 방패 오라가 반복된다.
    private static readonly Color GuardTint = new Color(0.7f, 0.72f, 0.78f);
    private const float GuardStartDrop = 20f / 109f;
    private const float GuardAuraDrop = 2f / 109f; // 그림 아래 빈 줄만큼 내려 방패 끝을 발밑에 맞춘다
    private const float GuardFramesPerSecond = 1f / 0.12f;
    private bool guarded;

    // 철벽 중인 보스가 받는 피해 감소 % (여럿이면 가장 큰 값, 없으면 0).
    // 정보 창은 이 값을 모든 아군의 디버프 "철벽 보스 피해량 -N%"로 보여 준다. 실제로 줄이는 건 그 보스가 받는 피해뿐.
    public static float GuardDebuffPercent
    {
        get
        {
            float percent = 0f;
            foreach (Enemy enemy in Alive)
                if (enemy.guarded && enemy.IsAlive)
                    percent = Mathf.Max(percent, enemy.enemyData.guardDamageReduction);
            return percent;
        }
    }

    // 보호막 (리치). 미리보기: 이펙트 아래 가운데가 발밑에서 31px 아래(고리 가운데 = 몸 가운데), 한 장 0.1초 반복.
    private const float ShieldDrop = 31f / 109f;
    private float shieldTimer; // 다음 보호막까지 남은 시간
    private float shieldLeft;  // 켜진 보호막이 사라질 때까지 남은 시간
    private float shieldHp;    // 남은 흡수량
    private GameObject shield;

    // 포효 (고대 드래곤): roarInterval초마다 맵 가운데(적이 도는 길의 가운데)에 용 머리 이펙트, 3번째 장(포효)에서 맵의 모든 직업 특수공격을 봉인한다.
    // 화면을 덮는 이펙트라 맵이 비치도록 살짝 투명하게 그린다. 미리보기는 boss-effect-motion.html.
    private static readonly float[] RoarFrameTimes = { 0.12f, 0.12f, 0.3f, 0.12f };
    private const float RoarAlpha = 0.75f;
    private const int RoarOrder = 60; // 다른 이펙트(50)보다 앞
    // 일반 적(0) < 난입 몬스터 < 보스. 순서가 같으면 겹쳤을 때 앞뒤가 바뀌며 깜박인다
    private const int IntruderOrder = 1;
    private const int BossOrder = 2;
    private float roarTimer; // 다음 포효까지 남은 시간

    // 분열 (슬라임 킹). 미리보기: 한 장 0.12초, 이펙트 아래 가운데가 보스 발밑에서 앞으로 24px, 4번째 장(웅덩이)에서 작은 슬라임이 나옴.
    private const float SplitFrameTime = 0.12f;
    private const float SplitAhead = 24f / 109f;
    private float speedMultiplier = 1f;
    private int splitsDone;
    // 재생 중인 분열 이펙트와 그때의 재생 번호. 보스가 죽으면 같이 지운다 (웅덩이 전에 죽으면 슬라임도 안 나옴).
    // 이펙트는 풀에서 돌려 쓰므로 번호가 그대로일 때만 거둔다 (이미 끝나 다른 이펙트가 된 것은 두기).
    private readonly List<(PooledEffect fx, int use)> splitEffects = new List<(PooledEffect fx, int use)>();

    // startWaypoint: 처음 향할 지점. -1이면 출발점(0번)에서 나와 1번으로 간다. 보스가 낳은 적은 보스가 가던 지점.
    public void Init(EnemyData data, Transform[] path, float hp, float speedMultiplier, int startWaypoint = -1)
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseColor = spriteRenderer.color;
            baseMaterial = spriteRenderer.sharedMaterial;
            baseScale = transform.localScale;
        }
        spriteRenderer.flipX = false; // 처음엔 오른쪽을 본다
        spriteRenderer.color = baseColor;
        spriteRenderer.sortingOrder = data.isBoss ? BossOrder : 0;
        spriteRenderer.sharedMaterial = baseMaterial;
        transform.localScale = baseScale;
        IsIntruder = false;
        SpawnId = ++nextSpawnId;

        // 풀에서 다시 쓰는 적이면 지난번 상태를 지운다.
        slowRate = 1f;
        slowTimer = 0f;
        hitFlashTimer = hitFlashWait = 0f;
        bindTimer = bindAge = 0f;
        bindFront = bindBack = null;
        breakRate = breakTimer = 0f;
        corrodeRate = corrodeTimer = 0f;
        breakAt = corrodeAt = 0f;
        raged = false;
        guarded = false;
        dust = null;
        intruderAura = null;
        shieldTimer = data.shieldInterval;
        shieldLeft = 0f;
        shieldHp = 0f;
        shield = null;
        roarTimer = data.roarInterval;
        splitsDone = 0;
        splitEffects.Clear();
        enemyData = data;
        name = data.id;
        waypoints = path;
        nextWaypoint = startWaypoint >= 0 ? startWaypoint % path.Length : (path.Length > 1 ? 1 : 0);
        maxHp = hp;
        currentHp = maxHp;
        this.speedMultiplier = speedMultiplier;
        moveSpeed = enemyData.moveSpeed * speedMultiplier;
        Alive.Add(this);
        UpdateBodyLook(); // 폭설 중에 나온 적

        animator = TryGetComponent(out FrameAnimator a) ? a : gameObject.AddComponent<FrameAnimator>();
        animator.enabled = true; // 속박된 채 처치된 적을 다시 쓸 때
        animator.SetSprite(data.idleSprite);
        animator.PlayLoop(data.moveFrames);
        // 보스는 머리 위 작은 바 대신 화면 위쪽 큰 바(BossHpBar)에 체력을 보인다.
        bool bossBar = data.isBoss && BossHpBar.Instance != null;
        if (bossBar)
            BossHpBar.Instance.Track(this);
        SetupHpBar(data, !bossBar);
        UpdateHpBar();
    }

    // Init 바로 뒤에 불러 멀티에서 저장한 체력으로 되돌린다. 지나간 분열은 다시 하지 않고, 분노·철벽은 다시 켠다.
    public void Restore(float hp)
    {
        currentHp = hp;
        UpdateHpBar();
        if (enemyData.splitEveryHpPercent > 0f)
            splitsDone = SplitsAt(enemyData, hp, maxHp);
        if (enemyData.rageAtHalfHp && hp <= maxHp * 0.5f)
            Rage();
        if (enemyData.guardAtHalfHp && hp <= maxHp * 0.5f)
            Guard();
    }

    // Init 바로 뒤에 불러 난입 몬스터로 바꾼다: 크게, 옅은 붉은빛, 몸 뒤에 붉은 기운. 다음 Init에서 원래대로 돌아가고, 기운은 Remove에서 거둔다.
    public void MakeIntruder(float scale, Color tint)
    {
        IsIntruder = true;
        spriteRenderer.sortingOrder = IntruderOrder;
        transform.localScale = baseScale * scale;
        spriteRenderer.color = baseColor * tint;

        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null || lib.intrusionAura == null || lib.intrusionAura.Length == 0)
            return;

        GameObject aura = EffectLibrary.Loop(lib.intrusionAura, transform.position, IntruderAuraOrder);
        aura.GetComponent<FrameAnimator>().FramesPerSecond = IntruderAuraFramesPerSecond;
        aura.transform.SetParent(transform, false); // 몸 크기를 따라 커진다
        aura.transform.localPosition = new Vector3(0f, IntruderAuraRise, 0f);
        intruderAura = aura.GetComponent<SpriteRenderer>();
        intruderAura.enabled = EffectToggle.On;
    }

    // 체력바 (미리보기 .cp-hp): 바탕 24×5px 위에 빨간 칸 22×3px, 1칸 = 45px 크기. 머리 위 0.07칸.
    // 적 그림 위(정렬 30)에 그리고 적이 뒤집혀도 그대로. 한 번 만들고 풀에서 다시 쓸 때는 높이만 맞춘다.
    private void SetupHpBar(EnemyData data, bool show)
    {
        if (!show)
        {
            if (hpBack != null)
                hpBack.SetActive(false);
            return;
        }

        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null || lib.hpBarBack == null || lib.hpBarFill == null)
            return;

        float top = data.idleSprite != null ? data.idleSprite.bounds.max.y : 0.5f;
        float half = lib.hpBarBack.bounds.extents.y;

        if (hpBack != null)
        {
            hpBack.SetActive(true);
            hpBack.transform.localPosition = new Vector3(0f, top + 0.07f + half, 0f);
            hpBackRenderer.sprite = lib.hpBarBack;
            return;
        }

        SpriteRenderer back = new GameObject("HpBar", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        hpBack = back.gameObject;
        hpBackRenderer = back;
        back.transform.SetParent(transform, false);
        back.transform.localPosition = new Vector3(0f, top + 0.07f + half, 0f);
        back.sprite = lib.hpBarBack;
        back.sortingOrder = 30;

        SpriteRenderer fill = new GameObject("Fill", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        fill.transform.SetParent(back.transform, false);
        fill.transform.localPosition = new Vector3(lib.hpBarBack.bounds.min.x + 1f / lib.hpBarBack.pixelsPerUnit, 0f, 0f);
        fill.sprite = lib.hpBarFill;
        fill.sortingOrder = 31;
        hpFill = fill.transform;
    }

    // 머리 위 이펙트(헤드샷 등)의 아래 끝 높이 (적 발밑 기준, 난입 몬스터는 커진 만큼 곱함). 머리 위 체력바가 있으면 그 바로 위, 없으면(보스) 머리 위 0.07칸.
    public float HeadEffectHeight
    {
        get
        {
            float top = enemyData != null && enemyData.idleSprite != null ? enemyData.idleSprite.bounds.max.y : 0.5f;
            float y = top + 0.07f;
            if (hpBack != null && hpBack.activeSelf && hpBackRenderer != null && hpBackRenderer.sprite != null)
                y += hpBackRenderer.sprite.bounds.size.y + 0.03f;
            return y * transform.localScale.y;
        }
    }

    // 몸 가운데 (궤적·투사체가 닿는 자리). 난입 몬스터는 커진 만큼 곱한다.
    public Vector3 BodyCenter
    {
        get
        {
            float y = enemyData != null && enemyData.idleSprite != null ? enemyData.idleSprite.bounds.center.y : 0.35f;
            return transform.position + new Vector3(0f, y * transform.localScale.y, 0f);
        }
    }

    private void UpdateHpBar()
    {
        if (hpFill != null)
            hpFill.localScale = new Vector3(Mathf.Clamp01(currentHp / maxHp), 1f, 1f);
    }

    private void OnDestroy()
    {
        Alive.Remove(this);
        StopSplitEffects();
    }

    private void StopSplitEffects()
    {
        foreach ((PooledEffect fx, int use) in splitEffects)
        {
            if (fx != null && fx.UseId == use)
                fx.Release();
        }
        splitEffects.Clear();
    }

    private void Update()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        UpdateHitFlash(); // 속박 중에도 시간은 간다
        if (intruderAura != null)
            intruderAura.enabled = EffectToggle.On; // 도는 중에 설정을 바꿔도 바로 따른다

        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f)
            {
                slowRate = 1f;
                UpdateBodyLook();
            }
        }

        if (breakTimer > 0f)
        {
            breakTimer -= Time.deltaTime;
            if (breakTimer <= 0f)
            {
                breakRate = 0f;
                UpdateBorderLook();
            }
        }

        if (corrodeTimer > 0f)
        {
            corrodeTimer -= Time.deltaTime;
            if (corrodeTimer <= 0f)
            {
                corrodeRate = 0f;
                UpdateBorderLook();
            }
        }

        UpdateShield(); // 속박 중에도 보호막 시간은 간다
        UpdateRoar();   // 포효도 마찬가지

        if (IsBound)
        {
            UpdateBind();
            if (IsBound)
                return;
        }

        Vector3 target = waypoints[nextWaypoint].position;

        // 원본 그림은 오른쪽을 본다. 왼쪽으로 갈 때만 뒤집고, 위아래로 갈 때는 직전 방향 유지.
        float dx = target.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.01f)
            spriteRenderer.flipX = dx < 0f;
        UpdateDust();

        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Mathf.Min(slowRate, AugmentManager.SnowRate) * HopFactor() * Time.deltaTime);

        if (transform.position == target)
            nextWaypoint = (nextWaypoint + 1) % waypoints.Length;
    }

    // 순환 경로 한 바퀴 길이(칸).
    public float PathLength
    {
        get
        {
            float total = 0f;
            for (int i = 0; i < waypoints.Length; i++)
                total += Vector2.Distance(waypoints[i].position, waypoints[(i + 1) % waypoints.Length].position);
            return total;
        }
    }

    // 첫 지점에서 길을 따라 지금 자리까지의 거리(칸).
    public float PathDistance
    {
        get
        {
            int previous = (nextWaypoint + waypoints.Length - 1) % waypoints.Length;
            float walked = 0f;
            for (int i = 0; i < previous; i++)
                walked += Vector2.Distance(waypoints[i].position, waypoints[i + 1].position);
            return walked + Vector2.Distance(waypoints[previous].position, transform.position);
        }
    }

    // 첫 지점에서 길을 따라 distance칸 간 자리. 한 바퀴를 넘거나 음수여도 된다.
    public Vector3 PointOnPath(float distance)
    {
        distance = Mathf.Repeat(distance, PathLength);
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector3 from = waypoints[i].position;
            Vector3 to = waypoints[(i + 1) % waypoints.Length].position;
            float length = Vector2.Distance(from, to);
            if (distance <= length)
                return Vector3.MoveTowards(from, to, distance);
            distance -= length;
        }
        return waypoints[0].position;
    }

    // ---------- 다른 사람 화면의 적 (MultiView) ----------
    // 그림과 체력바만 쓴다. Alive에 넣지 않고 꺼 두어 스스로 움직이거나 맞지 않는다.

    public void InitCopy(Transform[] path)
    {
        enabled = false;
        waypoints = path;
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseColor = spriteRenderer.color;
        baseScale = transform.localScale;
        animator = TryGetComponent(out FrameAnimator a) ? a : gameObject.AddComponent<FrameAnimator>();
        animator.UnscaledTime = true; // 내 판이 끝나 게임 시간이 멈춰도 움직인다
        maxHp = 100f;
    }

    public void ShowCopy(EnemyData data, float hpPercent, bool intruder, float scale, Color tint)
    {
        if (enemyData != data || animator.FrameIndex < 0)
        {
            enemyData = data;
            animator.SetSprite(data.idleSprite);
            animator.PlayLoop(data.moveFrames);
            SetupHpBar(data, true);
        }
        spriteRenderer.sortingOrder = intruder ? IntruderOrder : data.isBoss ? BossOrder : 0;
        transform.localScale = baseScale * scale;
        spriteRenderer.color = baseColor * tint;
        currentHp = hpPercent;
        UpdateHpBar();
    }

    public void MoveCopy(float distance)
    {
        Vector3 position = PointOnPath(distance);
        float dx = PointOnPath(distance + 0.05f).x - position.x;
        if (Mathf.Abs(dx) > 0.01f)
            spriteRenderer.flipX = dx < 0f;
        transform.position = position;
    }

    // 뛰는 적은 도약·공중(1, 2번 프레임)에만 2배로 가고 눌림·착지 때는 멈춘다. 평균 속도는 그대로.
    private float HopFactor()
    {
        if (!enemyData.hopMovement || animator.FrameIndex < 0)
            return 1f;

        return animator.FrameIndex == 1 || animator.FrameIndex == 2 ? 2f : 0f;
    }

    public void TakeDamage(Damage hit)
    {
        TakeDamage(hit.physical * (1f + PhysicalVulnerability) + hit.magic * (1f + MagicVulnerability));
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || !IsAlive)
            return;

        if (guarded)
            damage *= 1f - enemyData.guardDamageReduction / 100f;

        damage = AbsorbByShield(damage);
        if (damage <= 0f)
            return;

        currentHp -= damage;
        UpdateHpBar();

        if (currentHp <= 0f)
        {
            Die();
            return;
        }

        FlashHit();

        // 소리는 여기서만 낸다 (이어 하기로 되돌릴 때의 Rage·Guard는 조용히)
        if (enemyData.rageAtHalfHp && !raged && currentHp <= maxHp * 0.5f)
        {
            Rage();
            Sfx.Play(Sfx.BossRage);
        }
        if (enemyData.guardAtHalfHp && !guarded && currentHp <= maxHp * 0.5f)
        {
            Guard();
            Sfx.Play(Sfx.BossGuard);
        }
        CheckSplit();
    }

    // 철벽: 철벽 시작 이펙트 한 번(몸 뒤) → 몸이 쇠 회색, 이후 받는 피해 감소. 이동 속도는 그대로.
    private void Guard()
    {
        guarded = true;
        spriteRenderer.color = GuardTint;
        UpdateBodyLook();

        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null)
            return;

        GameObject burst = EffectLibrary.Play(lib.orcChiefGuardStart, transform.position - new Vector3(0f, GuardStartDrop, 0f), -1, GuardFramesPerSecond);
        if (burst != null)
            burst.transform.SetParent(transform, true);
        if (lib.orcChiefGuardAura != null && lib.orcChiefGuardAura.Length > 0)
            StartCoroutine(GuardAura(lib.orcChiefGuardAura));
    }

    // 시작 이펙트가 쇳조각으로 흩어질 때(4번째 장)부터 방패 오라를 몸 뒤에서 반복한다. 죽으면 Remove가 거둔다.
    private System.Collections.IEnumerator GuardAura(Sprite[] frames)
    {
        yield return new WaitForSeconds(3f / GuardFramesPerSecond);
        GameObject aura = EffectLibrary.Loop(frames, transform.position - new Vector3(0f, GuardAuraDrop, 0f), -2);
        aura.transform.SetParent(transform, true);
    }

    // 보호막: shieldInterval초마다 최대 체력의 shieldHpPercent%만큼 흡수하는 보호막을 켠다. 남아 있으면 쌓지 않고 가득 채운다.
    // shieldDuration초가 지나면 다 닳지 않아도 사라진다.
    private void UpdateShield()
    {
        if (enemyData.shieldInterval <= 0f || !IsAlive)
            return;

        if (shieldHp > 0f && enemyData.shieldDuration > 0f)
        {
            shieldLeft -= Time.deltaTime;
            if (shieldLeft <= 0f)
                RemoveShield();
        }

        shieldTimer -= Time.deltaTime;
        if (shieldTimer > 0f)
            return;

        Sfx.Play(Sfx.BossShield);
        shieldTimer += enemyData.shieldInterval;
        shieldHp = maxHp * enemyData.shieldHpPercent / 100f;
        shieldLeft = enemyData.shieldDuration;

        EffectLibrary lib = EffectLibrary.Instance;
        if (shieldHp <= 0f || shield != null || lib == null || lib.lichShield == null || lib.lichShield.Length == 0)
            return;

        shield = EffectLibrary.Loop(lib.lichShield, transform.position - new Vector3(0f, ShieldDrop, 0f), -1);
        shield.transform.SetParent(transform, true);
    }

    private void RemoveShield()
    {
        shieldHp = 0f;
        EffectLibrary.Release(shield);
        shield = null;
    }

    private void UpdateRoar()
    {
        if (enemyData.roarInterval <= 0f || !IsAlive)
            return;

        roarTimer -= Time.deltaTime;
        if (roarTimer > 0f)
            return;

        Sfx.Play(Sfx.BossRoar);
        roarTimer += enemyData.roarInterval;
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib != null)
        {
            GameObject fx = EffectLibrary.Play(lib.ancientDragonRoar, PathCenter(), RoarOrder, RoarFrameTimes);
            if (fx != null)
                fx.GetComponent<PooledEffect>().Renderer.color = new Color(1f, 1f, 1f, RoarAlpha);
        }
        StartCoroutine(SealJobs(enemyData.sealDuration));
    }

    // 입을 끝까지 벌리는 3번째 장에서 봉인한다. 그 전에 보스가 죽으면 봉인하지 않는다 (Remove가 코루틴을 멈춤).
    private System.Collections.IEnumerator SealJobs(float duration)
    {
        yield return new WaitForSeconds(RoarFrameTimes[0] + RoarFrameTimes[1]);
        JobAttack.SealAll(duration);
    }

    // 적이 도는 길을 둘러싼 네모의 가운데 = 맵 가운데
    private Vector3 PathCenter()
    {
        Bounds bounds = new Bounds(waypoints[0].position, Vector3.zero);
        foreach (Transform point in waypoints)
            bounds.Encapsulate(point.position);
        return bounds.center;
    }

    // 보호막이 먼저 피해를 받고, 넘친 만큼만 돌려준다. 다 닳으면 이펙트를 거둔다.
    private float AbsorbByShield(float damage)
    {
        if (shieldHp <= 0f)
            return damage;

        float absorbed = Mathf.Min(shieldHp, damage);
        shieldHp -= absorbed;
        if (shieldHp <= 0f)
            RemoveShield();
        return damage - absorbed;
    }

    // 체력이 splitEveryHpPercent만큼 줄 때마다 한 번씩 분열. 한 번에 크게 맞아 여러 칸을 넘으면 그만큼 분열한다.
    private void CheckSplit()
    {
        float step = enemyData.splitEveryHpPercent;
        if (step <= 0f || enemyData.splitEnemy == null)
            return;

        int due = SplitsAt(enemyData, currentHp, maxHp);
        if (due > splitsDone)
        {
            Split(due - splitsDone);
            Sfx.Play(Sfx.BossSplit);
            splitsDone = due;
        }
    }

    // 체력이 hp까지 줄면 모두 몇 번 분열하는지. splitEveryHpPercent가 있는 적만
    public static int SplitsAt(EnemyData data, float hp, float maxHp)
    {
        return Mathf.FloorToInt((1f - hp / maxHp) * 100f / data.splitEveryHpPercent + 0.0001f);
    }

    // 분열: 가는 쪽 앞 발밑에 분열 이펙트(왼쪽으로 가면 좌우 반전), 웅덩이가 남는 4번째 장에서 그 자리에 적이 나온다.
    private void Split(int times)
    {
        Vector3 target = waypoints[nextWaypoint].position;
        Vector3 toTarget = target - transform.position;
        Vector3 spot = toTarget.magnitude <= SplitAhead ? target : transform.position + toTarget.normalized * SplitAhead;

        EffectLibrary lib = EffectLibrary.Instance;
        int frames = 0;
        if (lib != null && lib.slimeKingSplit != null && lib.slimeKingSplit.Length > 0)
        {
            frames = lib.slimeKingSplit.Length;
            GameObject fx = EffectLibrary.Play(lib.slimeKingSplit, spot, 50, 1f / SplitFrameTime);
            PooledEffect pooled = fx.GetComponent<PooledEffect>();
            pooled.Renderer.flipX = spriteRenderer.flipX;
            splitEffects.RemoveAll(e => e.fx == null || e.fx.UseId != e.use);
            splitEffects.Add((pooled, pooled.UseId));
        }

        // 보스 코루틴이라 보스가 죽으면 멈춘다: 웅덩이 전에 죽으면 슬라임은 안 나온다.
        StartCoroutine(SpawnSplit(Mathf.Max(0, frames - 1) * SplitFrameTime, enemyData.splitCount * times, spot, nextWaypoint));
    }

    private System.Collections.IEnumerator SpawnSplit(float delay, int count, Vector3 spot, int waypoint)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        if (EnemySpawner.Instance != null)
            EnemySpawner.Instance.SpawnAt(enemyData.splitEnemy, count, SplitHp(), speedMultiplier, spot, waypoint);
    }

    // 보스 직전 스테이지의 일반 적 체력 (시트 공식 × 난이도 체력 배율). 10스테이지 슬라임 킹이면 9스테이지 슬라임.
    private float SplitHp()
    {
        StageManager stage = StageManager.Instance;
        if (stage == null || stage.CurrentStage <= 1)
            return Mathf.Max(1f, Mathf.Round(maxHp / 22f));

        return stage.Table.HpFor(stage.CurrentStage - 1, false) * stage.HpMultiplier;
    }

    // 분노: 분노 시작 이펙트 한 번(몸 뒤) → 몸이 붉어지고 속도 배수 → 발 뒤 흙먼지 반복(몸 뒤).
    private void Rage()
    {
        raged = true;
        moveSpeed *= enemyData.rageSpeedMultiplier;
        spriteRenderer.color = RageTint;
        UpdateBodyLook();

        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null)
            return;

        GameObject burst = EffectLibrary.Play(lib.goblinChiefRageStart, transform.position + new Vector3(0f, RageStartRise, 0f), -1);
        if (burst != null)
            burst.transform.SetParent(transform, true);

        if (lib.goblinChiefDust != null && lib.goblinChiefDust.Length > 0)
        {
            GameObject loop = EffectLibrary.Loop(lib.goblinChiefDust, transform.position, -1);
            loop.transform.SetParent(transform, true);
            dust = loop.GetComponent<SpriteRenderer>();
            if (IsBound)
                dust.color = Color.clear; // 속박 중 분노하면 풀릴 때 보인다
            UpdateDust();
        }
    }

    // 흙먼지 그림은 오른쪽으로 달릴 때 모양이다. 왼쪽으로 가면 좌우를 뒤집고 반대쪽 발 뒤에 둔다.
    private void UpdateDust()
    {
        if (dust == null)
            return;

        bool left = spriteRenderer.flipX;
        dust.flipX = left;
        dust.transform.localPosition = new Vector3(left ? DustBehind : -DustBehind, 0f, 0f);
    }

    // rate: 이동 속도 배율 (0.5 = 50% 속도).
    public void ApplySlow(float rate, float duration)
    {
        if (slowTimer > 0f && rate > slowRate)
            return;

        if (rate < slowRate || duration > slowTimer)
            slowTimer = duration;

        slowRate = rate;
        UpdateBodyLook();
    }

    private void FlashHit()
    {
        if (hitFlashWait > 0f || !EffectToggle.On)
            return;

        hitFlashTimer = HitFlashTime;
        hitFlashWait = HitFlashGap;
        UpdateBodyLook();
    }

    private void UpdateHitFlash()
    {
        if (hitFlashWait > 0f)
            hitFlashWait -= Time.deltaTime;

        if (hitFlashTimer <= 0f)
            return;

        hitFlashTimer -= Time.deltaTime;
        if (hitFlashTimer <= 0f)
            UpdateBodyLook();
    }

    // 폭설(증강)이 내리기 시작하거나 그칠 때 모든 적의 몸 색을 다시 정한다.
    public static void RefreshLooks()
    {
        foreach (Enemy enemy in Alive)
            enemy.UpdateBodyLook();
    }

    // 몸 재질을 고른다: 피격(빨강) > 느려짐(하늘색) > 기본.
    // 분노·철벽 중인 보스는 느려져도 그 색(붉은색·쇠 회색) 그대로 둔다.
    private void UpdateBodyLook()
    {
        EffectLibrary lib = EffectLibrary.Instance;
        Material look = baseMaterial;
        if (lib != null)
        {
            if (hitFlashTimer > 0f && lib.enemyHit != null)
                look = lib.enemyHit;
            else if ((IsSlowed || AugmentManager.IsSnowing) && !raged && !guarded && lib.enemySlow != null)
                look = lib.enemySlow;
        }
        spriteRenderer.sharedMaterial = look;
    }

    // 곡괭이 깨기. percent: 받는 물리 피해 증가(20 = +20%), duration: 초. 걸려 있는 동안 다시 맞으면 시간만 처음부터 (%는 늘지 않음).
    public void ApplyBreak(float percent, float duration)
    {
        if (!ApplyDebuff(ref breakRate, ref breakTimer, percent, duration))
            return;

        breakAt = Time.time;
        UpdateBorderLook();
    }

    // 부식. percent: 받는 마법 피해 증가(20 = +20%), duration: 초. 곡괭이 깨기와 같은 방식.
    public void ApplyCorrode(float percent, float duration)
    {
        if (!ApplyDebuff(ref corrodeRate, ref corrodeTimer, percent, duration))
            return;

        corrodeAt = Time.time;
        UpdateBorderLook();
    }

    // 머리 위 체력바 바탕을 Border에 맞춘다. 보스는 화면 위 큰 체력바(BossHpBar)가 Border를 보고 바꾼다.
    private void UpdateBorderLook()
    {
        EffectLibrary lib = EffectLibrary.Instance;
        if (hpBackRenderer == null || lib == null)
            return;

        Sprite sprite = Border switch
        {
            DebuffBorder.Break => lib.hpBarBackBreak,
            DebuffBorder.Corrode => lib.hpBarBackCorrode,
            _ => null
        };
        hpBackRenderer.sprite = sprite != null ? sprite : lib.hpBarBack;
    }

    // 채집망. percent: 이동 속도 감소(30 = -30%), duration: 초. 다시 맞으면 시간만 처음부터. 이펙트 없이 몸 색으로만 보인다.
    public void ApplyNet(float percent, float duration)
    {
        if (IsAlive && percent > 0f && duration > 0f)
            ApplySlow(1f - Mathf.Min(percent, 100f) / 100f, duration);
    }

    // 속박. duration: 초. 걸려 있는 동안 다시 맞은 것은 무시한다 (혼자 남은 적이 계속 멈춰 있지 않게).
    public void ApplyBind(float duration)
    {
        if (!IsAlive || IsBound || duration <= 0f)
            return;

        Sfx.Play(Sfx.SkillLink);
        bindTimer = duration;
        bindAge = 0f;
        animator.enabled = false;
        if (dust != null)
            dust.color = Color.clear; // 멈춘 동안 달리는 흙먼지를 숨긴다

        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null)
            return;

        bindFront = AttachBind(lib.magicianLink, BindFrontOrder);
        bindBack = AttachBind(lib.magicianLinkBack, -1);
        ShowBindFrame(lib);
    }

    private PooledEffect AttachBind(Sprite[] frames, int order)
    {
        if (frames == null || frames.Length < 4)
            return null;

        float scale = BindScale();
        PooledEffect fx = PooledEffect.Get(transform.position + new Vector3(0f, BindRise * scale, 0f), order);
        fx.transform.localScale = Vector3.one * scale;
        fx.transform.SetParent(transform, true);
        return fx;
    }

    private float BindScale()
    {
        float body = transform.localScale.y;
        if (enemyData.idleSprite == null)
            return body;

        Rect size = enemyData.idleSprite.rect;
        return Mathf.Max(1f, size.width / 72f, size.height / 83f) * body;
    }

    private void ShowBindFrame(EffectLibrary lib)
    {
        int frame = Mathf.Min((int)(bindAge / BindFrameTime), 2);
        if (bindFront != null)
            bindFront.Renderer.sprite = lib.magicianLink[frame];
        if (bindBack != null)
            bindBack.Renderer.sprite = lib.magicianLinkBack[frame];
    }

    private void UpdateBind()
    {
        bindTimer -= Time.deltaTime;
        bindAge += Time.deltaTime;

        EffectLibrary lib = EffectLibrary.Instance;
        if (IsBound)
        {
            if (lib != null)
                ShowBindFrame(lib);
            return;
        }

        animator.enabled = true;
        if (dust != null)
            dust.color = Color.white;
        if (lib != null)
        {
            EndBind(bindFront, lib.magicianLink);
            EndBind(bindBack, lib.magicianLinkBack);
        }
        bindFront = bindBack = null;
    }

    // 풀림: 4번째 장을 0.15초 보이고 저절로 사라진다.
    private static void EndBind(PooledEffect fx, Sprite[] frames)
    {
        if (fx == null)
            return;

        fx.Animator.FramesPerSecond = BindEndFramesPerSecond;
        fx.Animator.PlayOnce(new[] { frames[3] }, null);
        fx.ReleaseAfter(1f / BindEndFramesPerSecond);
    }

    // 걸렸으면 true (죽었거나 값이 없으면 false). 다시 맞으면 시간만 처음부터 (값은 가장 큰 것, 쌓이지 않음).
    private bool ApplyDebuff(ref float rate, ref float timer, float percent, float duration)
    {
        if (!IsAlive || percent <= 0f || duration <= 0f)
            return false;

        rate = timer <= 0f ? percent / 100f : Mathf.Max(rate, percent / 100f);
        timer = duration;
        return true;
    }

    // 적은 바로 풀로 돌아가므로 죽는 순간의 몸 그림을 이펙트로 옮겨 재생한다.
    private void PlayDeath()
    {
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null || !EffectToggle.On)
            return;

        // 번쩍인 뒤에는 피격 빨강이 아니라 원래 몸 색(느려짐·분노·철벽 포함)으로 투명해진다.
        hitFlashTimer = 0f;
        UpdateBodyLook();
        Material bodyMaterial = spriteRenderer.sharedMaterial;
        Material flashMaterial = lib.enemyDeathFlash != null ? lib.enemyDeathFlash : bodyMaterial;
        Color bodyColor = spriteRenderer.color;

        PooledEffect body = PooledEffect.Get(transform.position, spriteRenderer.sortingOrder);
        body.transform.localScale = transform.lossyScale;
        body.Renderer.sprite = spriteRenderer.sprite;
        body.Renderer.flipX = spriteRenderer.flipX;
        body.Animate(DeathFlashTime + DeathFadeTime, (fx, time) =>
        {
            fx.Renderer.sharedMaterial = time < DeathFlashTime ? flashMaterial : bodyMaterial;
            Color color = bodyColor;
            color.a *= 1f - Mathf.Clamp01((time - DeathFlashTime) / DeathFadeTime);
            fx.Renderer.color = color;
        });

        if (lib.enemyDeathCrystal == null)
            return;

        // 적마다 키가 다르므로 기본 그림의 몸 가운데에서 나와 머리 끝 위까지 오른다.
        Bounds bounds = enemyData.idleSprite != null ? enemyData.idleSprite.bounds : new Bounds(Vector3.zero, Vector3.one);
        Vector3 from = transform.position + new Vector3(0f, bounds.center.y * transform.localScale.y, 0f);
        float rise = bounds.extents.y * transform.localScale.y + DeathCrystalRise;
        float fullScale = DeathCrystalSize / lib.enemyDeathCrystal.bounds.size.x;

        PooledEffect crystal = PooledEffect.Get(from, DeathCrystalOrder);
        crystal.Renderer.sprite = lib.enemyDeathCrystal;
        crystal.Animate(DeathCrystalDelay + DeathCrystalTime, (fx, time) =>
        {
            float t = (time - DeathCrystalDelay) / DeathCrystalTime;
            fx.Renderer.enabled = t >= 0f;
            t = Mathf.Clamp01(t);
            // 튀어나오며 커짐 → 그대로 → 작아지며 사라짐
            float grow = t < 0.2f ? 0.5f + 2.5f * t : t > 0.75f ? 1f - 2.8f * (t - 0.75f) : 1f;
            fx.transform.localScale = Vector3.one * (fullScale * grow);
            fx.transform.position = from + new Vector3(0f, rise * (1f - (1f - t) * (1f - t)), 0f);
        });
    }

    private void Die()
    {
        StopSplitEffects();

        if (IsIntruder)
        {
            if (IntrusionManager.Instance != null)
                IntrusionManager.Instance.OnIntruderKilled(this);
        }
        else if (ManaCrystalManager.Instance != null)
            ManaCrystalManager.Instance.AddCrystals(enemyData.isBoss ? enemyData.crystalReward : DailyTable.Pick(DailyTable.Now.killReward, enemyData.crystalReward));
        JobAttack.OnEnemyKilled(transform.position); // 감정 (보석상)
        RunRecord.OnKill();

        Sfx.Play(Sfx.EnemyDie, true);
        PlayDeath();
        Remove();
    }

    // 처치가 아니라 그냥 사라진다 (난입 시간 초과): 보상·처치 연출·감정 없음.
    public void Vanish()
    {
        if (!IsAlive)
            return;

        currentHp = 0f; // 노리던 직업이 다음 대상을 찾게
        StopSplitEffects();
        Remove();
    }

    private void Remove()
    {
        Alive.Remove(this);
        StopAllCoroutines();
        // 몸에 붙은 이펙트(분노 흙먼지 등)는 거두고, 적은 지우지 않고 풀에 돌려놓는다.
        EffectLibrary.ReleaseChildren(transform);
        dust = null;
        intruderAura = null;
        shieldHp = 0f;
        shield = null;
        bindTimer = 0f;
        bindFront = bindBack = null;
        if (EnemySpawner.Instance != null)
            EnemySpawner.Instance.Release(this);
        else
            Destroy(gameObject);
    }
}
