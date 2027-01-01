using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 증강 모드에서 고른 증강의 효과 (Planning/09_증강_모드_명세서.md). 수치는 AugmentTable에 있다.
// 모드를 켜고 시작하면 GameManager가 붙인다. 다른 모드에서는 Instance가 없고, 값을 묻는 static은 모두 "바뀌는 것 없음"을 돌려준다.
// 지금 있는 효과: 운명의 주사위, 폭설주의보, 묵직한 한 방, 스킬 룰렛, 명당 자리. 나머지 증강은 카드에 나오지 않는다 (AugmentTable.IsReady).
public class AugmentManager : MonoBehaviour
{
    public const int Dice = 34, Snow = 35, Heavy = 37, Roulette = 38, Spot = 39;

    // 증강 모드로 시작했는지. 다시하기에서도 남고, 메인화면에서 모드를 시작할 때마다 다시 정한다.
    public static bool IsOn { get; set; }
    public static AugmentManager Instance { get; private set; }

    private const float FirstChoiceDelay = 3f; // 1웨이브가 시작되고 첫 카드 창이 열릴 때까지 (초)
    private const float FrameTime = 0.1f;
    private const int SpotOrder = -12;     // 유닛 그림자(-11) 아래, 맵 바닥 위
    private const int SnowOrder = 55;      // 필드의 모든 것 위
    private const float SnowAlpha = 0.6f;
    private const float ShowY = -560f;     // 주사위·룰렛 가운데: 화면 위에서 이만큼 아래 (일반 메시지 밑)
    private const float DiceSize = 128f, RouletteSize = 256f, SkillIconSize = 64f; // 그림의 2배

    private AugmentPanel panel;
    private AugmentTable table;

    private bool hasDice;
    private int pips; // 이번 웨이브의 눈. 아직 안 굴렸으면 0

    private bool hasSnow;
    private float snowTime;
    private bool snowing;
    private SpriteRenderer snow;

    private bool pickingHeavy; // 묵직한 한 방을 골랐고 아직 직업을 지정하지 않음
    private JobUnit heavy;

    private bool hasRoulette;
    private JobData rolledSkill; // 이번 웨이브에 뽑힌 스킬을 원래 가진 직업

    private readonly List<int> spots = new List<int>();

    // 모든 직업의 피해량 +% (강화·버프와 더한다)
    public static float DamagePercent => Instance != null ? Instance.pips * Instance.DicePercent : 0f;
    private float DicePercent => table != null ? table.dicePercentPerPip : 0f;

    // 폭설 중인지, 그때 적 이동속도 배율
    public static bool IsSnowing => Instance != null && Instance.snowing;
    public static float SnowRate => IsSnowing ? 1f - Instance.table.snowSlowPercent / 100f : 1f;

    // 이번 웨이브에 나온 주사위 눈. 아직 안 굴렸으면 0
    public static int Pips => Instance != null ? Instance.pips : 0;

    // 룰렛으로 모든 직업이 이번 웨이브 동안 더 얻은 스킬. 없으면 null
    public static JobData RolledSkill => Instance != null ? Instance.rolledSkill : null;

    public static bool IsPickingHeavy => Instance != null && Instance.pickingHeavy;
    // 묵직한 한 방을 받은 직업. 팔거나 조합할 수 없다.
    public static bool IsHeavy(JobUnit unit) => Instance != null && unit != null && Instance.heavy == unit;
    // 직업 1명을 지정하는 증강인지, 지정한 직업 (아직 없으면 null)
    public static bool HasTarget(int id) => id == Heavy;
    public static JobUnit TargetOf(int id) => Instance != null && id == Heavy ? Instance.heavy : null;
    public static float HeavyAttackSpeed => Instance.table.heavyAttackSpeed; // IsHeavy일 때만 쓴다

    // "+%"를 모두 더한 뒤에 곱하는 배율 (명당 자리, 묵직한 한 방)
    public static float DamageMultiplierOf(JobUnit unit) => SpotMultiplierOf(unit) * HeavyMultiplierOf(unit);

    public static float SpotMultiplierOf(JobUnit unit) =>
        Instance != null && unit != null && Instance.spots.Contains(unit.SlotIndex) ? Instance.table.spotDamageMultiplier : 1f;

    public static float HeavyMultiplierOf(JobUnit unit) =>
        IsHeavy(unit) ? unit.JobData.attackSpeed / HeavyAttackSpeed * Instance.table.heavyDamageMultiplier : 1f;

    private void Awake()
    {
        Instance = this;
        panel = FindFirstObjectByType<AugmentPanel>();
        if (panel != null)
            table = panel.Table;
        else
            Debug.LogError("InGame 씬에 증강 카드 창이 없어 증강을 고를 수 없습니다. 메뉴 RandomDefense > HUD 배치를 실행하고 씬을 저장하세요.");
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // 첫 증강은 1웨이브가 시작되고 몇 초 뒤에 고른다.
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(FirstChoiceDelay);
        yield return new WaitUntil(IsPlaying); // 설정 창 등으로 멈춰 있으면 기다린다
        if (panel == null || !panel.Open())
            yield break;

        yield return new WaitUntil(IsPlaying);
        OnStage(); // 1웨이브는 이미 시작했으므로 고른 주사위·룰렛을 여기서 굴린다
    }

    private static bool IsPlaying() => GameManager.Instance.CurrentState == GameState.Playing;

    // wave를 시작하기 전에 StageManager가 부른다. 고르는 웨이브(11·21·31·41)면 카드 창을 띄우고 true. 고르고 나면 게임이 다시 돈다.
    public bool Choose(int wave) => wave > 1 && wave % 10 == 1 && panel != null && panel.Open();

    // 카드를 고른 순간 (AugmentPanel)
    public void Apply(int id)
    {
        switch (id)
        {
            case Dice:
                hasDice = true; // 눈은 웨이브가 시작될 때 굴린다
                break;
            case Snow:
                hasSnow = true;
                break;
            case Heavy:
                pickingHeavy = true; // 안내는 웨이브가 시작될 때
                break;
            case Roulette:
                hasRoulette = true;
                break;
            case Spot:
                PlaceSpots();
                break;
        }
    }

    // 웨이브가 시작될 때마다 StageManager가 부른다. 앞 웨이브가 끝날 때 주는 이자(StageStarted)보다 뒤여야 한다.
    public void OnStage()
    {
        if (pickingHeavy)
            GameMessage.Info("묵직한 한 방을 받을 직업을 눌러 지정하세요", 3.5f);

        // 둘 다 있으면 주사위는 왼쪽, 룰렛은 오른쪽
        bool both = hasDice && hasRoulette;
        if (hasDice)
        {
            pips = Random.Range(1, 7);
            StartCoroutine(ShowDice(both ? -136f : 0f));
        }

        if (hasRoulette)
        {
            List<JobData> pool = SkillPool();
            if (pool.Count > 0)
            {
                rolledSkill = pool[Random.Range(0, pool.Count)];
                StartCoroutine(ShowRoulette(both ? 72f : 0f, pool));
            }
        }
    }

    // 고른 직업에 묵직한 한 방을 준다. 판이 끝날 때까지 바꿀 수 없다.
    public void SetHeavy(JobUnit unit)
    {
        heavy = unit;
        pickingHeavy = false;
        GameMessage.Info($"{unit.JobData.jobName}: 묵직한 한 방", 2f);
    }

    // 게임에 있는 직업의 특수공격·패시브. 도박사의 올인은 뺀다.
    private static List<JobData> SkillPool()
    {
        List<JobData> pool = new List<JobData>();
        foreach (JobData job in SummonManager.Instance.AllJobs)
        {
            if (job != null && job.idleSprite != null && job.skillIcon != null && job.id != JobAttack.GamblerId && !pool.Contains(job))
                pool.Add(job);
        }
        return pool;
    }

    // 빈 칸을 포함해 무작위 칸을 명당으로 정하고 바닥 그림을 깐다.
    private void PlaceSpots()
    {
        SummonManager summon = SummonManager.Instance;
        int total = summon.Occupants.Count;
        while (spots.Count < Mathf.Min(table.spotCount, total))
        {
            int slot = Random.Range(0, total);
            if (spots.Contains(slot))
                continue;

            spots.Add(slot);
            SpriteRenderer floor = new GameObject("AugmentSpot", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            floor.transform.position = summon.SlotPosition(slot);
            floor.sprite = EffectLibrary.Instance.augmentSpot;
            floor.sortingOrder = SpotOrder;
        }
    }

    // 폭설: 고르고 snowInterval초 뒤부터 snowInterval초마다 snowDuration초 동안 내린다.
    private void Update()
    {
        if (!hasSnow || GameManager.Instance.CurrentState != GameState.Playing)
            return;

        snowTime += Time.deltaTime;
        float age = snowTime % table.snowInterval;
        bool now = snowTime >= table.snowInterval && age < table.snowDuration;
        if (now != snowing)
        {
            snowing = now;
            ShowSnow();
            Enemy.RefreshLooks(); // 느려진 적의 하늘색 몸
        }

        if (snowing)
        {
            Sprite[] frames = EffectLibrary.Instance.augmentSnow;
            snow.sprite = frames[(int)(age / FrameTime) % frames.Length];
        }
    }

    private void ShowSnow()
    {
        if (snow == null)
        {
            snow = new GameObject("AugmentSnow", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            snow.sprite = EffectLibrary.Instance.augmentSnow[0];
            snow.drawMode = SpriteDrawMode.Tiled;
            snow.color = new Color(1f, 1f, 1f, SnowAlpha);
            snow.sortingOrder = SnowOrder;
        }

        // 카메라는 움직이지 않으므로 내리기 시작할 때 한 번 화면 전체에 맞춘다.
        Camera cam = Camera.main;
        float height = cam.orthographicSize * 2f;
        snow.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        snow.size = new Vector2(height * cam.aspect, height);
        snow.enabled = snowing;
    }

    // 구르는 두 장을 0.8초 번갈아 보인 뒤 나온 눈
    private IEnumerator ShowDice(float x)
    {
        EffectLibrary lib = EffectLibrary.Instance;
        Image dice = NewImage("AugmentDice", panel.transform, DiceSize, new Vector2(x, ShowY));
        WaitForSecondsRealtime frame = new WaitForSecondsRealtime(FrameTime);
        for (int i = 0; i < 8; i++)
        {
            dice.sprite = lib.augmentDiceRoll[i % lib.augmentDiceRoll.Length];
            yield return frame;
        }

        dice.sprite = lib.augmentDice[pips - 1];
        yield return new WaitForSecondsRealtime(1.5f);
        Destroy(dice.gameObject);
    }

    // 스킬 아이콘이 점점 느리게 바뀌다 뽑힌 것에서 멈춘다 (약 1.3초).
    private IEnumerator ShowRoulette(float x, List<JobData> pool)
    {
        Image wheel = NewImage("AugmentRoulette", panel.transform, RouletteSize, new Vector2(x, ShowY));
        wheel.sprite = EffectLibrary.Instance.augmentRoulette;
        Image icon = NewImage("Skill", wheel.transform, SkillIconSize, Vector2.zero);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        int shown = Random.Range(0, pool.Count);
        for (float wait = 0.05f; wait < 0.25f; wait *= 1.2f)
        {
            icon.sprite = pool[shown++ % pool.Count].skillIcon;
            yield return new WaitForSecondsRealtime(wait);
        }

        icon.sprite = rolledSkill.skillIcon;
        GameMessage.Info($"스킬 룰렛: {rolledSkill.skillName}", 2.5f);
        yield return new WaitForSecondsRealtime(1.5f);
        Destroy(wheel.gameObject);
    }

    // 부모 위쪽 가운데에서 offset만큼 떨어진 네모 그림. 누르기를 막지 않는다.
    private static Image NewImage(string name, Transform parent, float size, Vector2 offset)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.SetAsFirstSibling(); // 카드 창보다 아래
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = offset;
        return image;
    }
}
