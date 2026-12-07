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

    private SpriteRenderer spriteRenderer;
    private FrameAnimator animator;
    // 머리 위 체력바의 빨간 칸. 남은 체력 비율만큼 가로로 줄인다.
    private Transform hpFill;

    public void Init(EnemyData data, Transform[] path, float hp, float speedMultiplier)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.flipX = false; // 처음엔 오른쪽을 본다
        enemyData = data;
        name = data.id;
        waypoints = path;
        nextWaypoint = path.Length > 1 ? 1 : 0;
        maxHp = hp;
        currentHp = maxHp;
        moveSpeed = enemyData.moveSpeed * speedMultiplier;
        Alive.Add(this);

        animator = TryGetComponent(out FrameAnimator a) ? a : gameObject.AddComponent<FrameAnimator>();
        animator.SetSprite(data.idleSprite);
        animator.PlayLoop(data.moveFrames);
        // 보스는 머리 위 작은 바 대신 화면 위쪽 큰 바(BossHpBar)에 체력을 보인다.
        if (data.isBoss && BossHpBar.Instance != null)
            BossHpBar.Instance.Track(this);
        else
            CreateHpBar(data);
    }

    // 체력바 (미리보기 .cp-hp): 바탕 24×5px 위에 빨간 칸 22×3px, 1칸 = 45px 크기. 머리 위 0.07칸.
    // 적 그림 위(정렬 30)에 그리고 적이 뒤집혀도 그대로.
    private void CreateHpBar(EnemyData data)
    {
        EffectLibrary lib = EffectLibrary.Instance;
        if (lib == null || lib.hpBarBack == null || lib.hpBarFill == null || hpFill != null)
            return;

        float top = data.idleSprite != null ? data.idleSprite.bounds.max.y : 0.5f;
        float half = lib.hpBarBack.bounds.extents.y;

        SpriteRenderer back = new GameObject("HpBar", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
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

    private void UpdateHpBar()
    {
        if (hpFill != null)
            hpFill.localScale = new Vector3(Mathf.Clamp01(currentHp / maxHp), 1f, 1f);
    }

    private void OnDestroy()
    {
        Alive.Remove(this);
    }

    private void Update()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f)
                slowRate = 1f;
        }

        Vector3 target = waypoints[nextWaypoint].position;

        // 원본 그림은 오른쪽을 본다. 왼쪽으로 갈 때만 뒤집고, 위아래로 갈 때는 직전 방향 유지.
        float dx = target.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.01f)
            spriteRenderer.flipX = dx < 0f;

        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * slowRate * HopFactor() * Time.deltaTime);

        if (transform.position == target)
            nextWaypoint = (nextWaypoint + 1) % waypoints.Length;
    }

    // 뛰는 적은 도약·공중(1, 2번 프레임)에만 2배로 가고 눌림·착지 때는 멈춘다. 평균 속도는 그대로.
    private float HopFactor()
    {
        if (!enemyData.hopMovement || animator.FrameIndex < 0)
            return 1f;

        return animator.FrameIndex == 1 || animator.FrameIndex == 2 ? 2f : 0f;
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || !IsAlive)
            return;

        currentHp -= damage;
        UpdateHpBar();

        if (currentHp <= 0f)
            Die();
    }

    // rate: 이동 속도 배율 (0.5 = 50% 속도).
    public void ApplySlow(float rate, float duration)
    {
        if (slowTimer > 0f && rate > slowRate)
            return;

        if (rate < slowRate || duration > slowTimer)
            slowTimer = duration;

        slowRate = rate;
    }

    private void Die()
    {
        if (ManaCrystalManager.Instance != null)
            ManaCrystalManager.Instance.AddCrystals(enemyData.crystalReward);

        // 적마다 키가 다르므로 기본 그림의 세로 가운데(몸 가운데)에서 재생한다.
        float bodyY = enemyData.idleSprite != null ? enemyData.idleSprite.bounds.center.y : 0f;
        EffectLibrary.Play(EffectLibrary.Instance.enemyDeath, transform.position + new Vector3(0f, bodyY, 0f));

        Alive.Remove(this);
        Destroy(gameObject);
    }
}
