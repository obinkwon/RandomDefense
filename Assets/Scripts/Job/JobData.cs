using UnityEngine;

public enum JobGrade
{
    Normal,
    Advanced,
    Rare,
    Hero,
    Hidden
}

// 직업 데이터에 번호로 저장되므로 번호를 바꾸지 않는다. 1번(다중 딜)은 없앤 역할. 화면에 보이는 이름은 JobTag.
public enum JobRole
{
    SingleTarget = 0,
    Area = 2,
    Slow = 3,
    Buff = 4
}

public enum TargetRule
{
    MostHp,
    LeastHp,
    NotSlowed,
    AllyBuff,
    BossFirst
}

public enum SpecialTrigger
{
    Always,
    EveryNthAttack,
    EveryNSeconds,
    Chance
}

// 필드는 밸런스 시트 "직업 스탯" 열 순서를 따른다. 거리 단위 1칸 = 1 유닛.
[CreateAssetMenu(
    fileName = "JobData",
    menuName = "Random Job Defense/Job Data"
)]
public class JobData : ScriptableObject
{
    [Header("Basic Info")]
    [Tooltip("조합 키에 쓰는 ID (예: archer)")]
    public string id;
    public string jobName;
    public JobGrade grade;
    public JobRole role;

    [Header("Combat Stats")]
    public float attackDamage = 10f;
    public float spellPower;
    public float attackRange = 3f;
    public float attackSpeed = 1f;
    public TargetRule targetRule;
    [Tooltip("0이면 단일 대상")]
    public float areaRadius;
    public int targetCount = 1;
    public int sellPrice;

    [Header("Critical / Penetration")]
    [Range(0f, 1f)] public float critChance;
    public float critDamage = 1.5f;
    public float armorPenetration;
    public float magicPenetration;

    [Header("Sprites")]
    [Tooltip("기본 이미지. 정보 팝업 등에 쓰고, 필드에서는 쓰지 않는다")]
    public Sprite idleSprite;
    [Tooltip("조합표 얼굴: 기본 이미지 위에서부터 얼굴 아래(턱 바로 밑)까지 픽셀 수. 이 줄을 얼굴 칸 아래에 맞춰 위로 48px만 보인다. 0이면 그림 맨 위부터 48px")]
    public int faceBottom;
    [Tooltip("공격 1~4. 필드에서는 4(쉬는 자세)-1-2-3-4 순서로 반복한다")]
    public Sprite[] attackFrames;

    [Tooltip("켜면 쉬는 자세로 공격 4 대신 기본 이미지를 쓴다. 지금은 켠 직업이 없다")]
    public bool restWithIdle;

    // 공격하지 않을 때 필드에서 보이는 그림: 공격 마지막 장. 공격 그림이 없거나 restWithIdle이면 기본 이미지.
    public Sprite RestSprite => !restWithIdle && attackFrames != null && attackFrames.Length > 0 ? attackFrames[attackFrames.Length - 1] : idleSprite;

    [Header("Special Attack")]
    public string skillName;
    [Tooltip("밸런스 시트 '직업 스탯'의 '특수공격 설명' 열 문구를 그대로 넣는다. 게임에 이 글이 그대로 보인다")]
    [TextArea] public string skillDescription;
    [Tooltip("정보 창 특수공격 칸에 넣는 아이콘 (32×32, UI/icon_skill_<이름>)")]
    public Sprite skillIcon;
    public SpecialTrigger trigger;
    public float triggerValue;
    public float specialMultiplier;
    public float specialRange;
    public float effectValue;
    public float effectDuration;
    [Tooltip("쌓이는 효과의 최대치 (농부 풍작 100 = 최대 +100%). 0이면 한도 없음")]
    public float effectMax;
    [Tooltip("도박사만: 올인 배팅과 확률")]
    public GambleTable gamble;
}
