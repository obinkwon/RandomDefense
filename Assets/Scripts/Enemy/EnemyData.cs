using UnityEngine;

// 필드는 밸런스 시트 "스테이지 적" 열을 따른다. 체력은 스테이지 공식으로 정해지므로 StageTable.HpFor 참고.
[CreateAssetMenu(
    fileName = "EnemyData",
    menuName = "Random Job Defense/Enemy Data"
)]
public class EnemyData : ScriptableObject
{
    [Header("Basic Info")]
    public string id;
    public string enemyName;
    [Tooltip("보스는 한계 수에 포함하지 않는다")]
    public bool isBoss;

    [Header("Stats")]
    [Tooltip("칸/초")]
    public float moveSpeed = 1f;
    public float defense;
    public float magicResist;
    [Tooltip("이동 프레임이 눌림·도약·공중·착지 순서일 때, 도약·공중 동안에만 앞으로 간다 (슬라임)")]
    public bool hopMovement;

    [Header("Reward")]
    public int crystalReward = 2;

    [Header("Sprites")]
    public Sprite idleSprite;
    public Sprite[] moveFrames;

    [Header("Boss")]
    [Tooltip("보스 체력바 밑 특수공격 설명 창의 설명 글")]
    [TextArea] public string gimmick;
    [Tooltip("보스 체력바 밑 특수공격 이름 (분열, 분노, 철벽, 보호막)")]
    public string gimmickName;
    [Tooltip("보스 체력바 밑 특수공격 아이콘 icon_boss_* (32×32). 없으면 아이콘을 띄우지 않는다")]
    public Sprite gimmickIcon;
    [Tooltip("체력이 절반 아래로 내려가면 분노: 분노 시작 이펙트를 한 번 내고, 몸이 붉어지고, 이동 속도에 rageSpeedMultiplier를 곱하고, 발 뒤에 흙먼지를 반복한다 (고블린 족장)")]
    public bool rageAtHalfHp;
    public float rageSpeedMultiplier = 2f;

    [Tooltip("체력이 절반 아래로 내려가면 철벽: 철벽 시작 이펙트를 한 번 내고, 몸이 쇠 회색이 되고, 받는 피해를 guardDamageReduction%만큼 줄인다 (오크 대장)")]
    public bool guardAtHalfHp;
    [Tooltip("철벽 중 받는 피해 감소 % (10 = 10% 덜 받음). 밸런스 시트 '보스 기믹' 시트 오크 대장 줄의 값")]
    public float guardDamageReduction = 10f;

    [Tooltip("이 초마다 보호막을 켠다. 남아 있으면 쌓지 않고 가득 채운다. 0이면 안 함 (리치). 밸런스 시트 '보스 기믹' 시트의 주기(초)")]
    public float shieldInterval;
    [Tooltip("보호막이 유지되는 시간(초). 다 닳지 않아도 이 시간이 지나면 사라진다. 0이면 다 닳을 때까지")]
    public float shieldDuration = 5f;
    [Tooltip("보호막이 흡수하는 피해 = 최대 체력의 이 % (5 = 5%). 밸런스 시트 '보스 기믹' 시트 리치 줄의 값")]
    public float shieldHpPercent = 5f;

    [Tooltip("이 초마다 포효해 맵의 모든 직업 특수공격을 sealDuration초 동안 봉인한다. 0이면 안 함 (고대 드래곤). 밸런스 시트 '보스 기믹' 시트의 주기(초)")]
    public float roarInterval;
    [Tooltip("포효에 특수공격이 봉인되는 시간(초). 밸런스 시트 '보스 기믹' 시트의 지속(초)")]
    public float sealDuration = 1.5f;

    [Tooltip("체력이 이 %만큼 줄 때마다 분열: 분열 이펙트를 내고 웅덩이 자리에서 splitEnemy를 splitCount마리 소환한다. 0이면 안 함 (슬라임 킹). 밸런스 시트 '보스 기믹' 시트의 발동 체력(%)")]
    public float splitEveryHpPercent;
    [Tooltip("한 번 분열할 때 소환하는 수 (시트 '보스 기믹'의 소환 수)")]
    public int splitCount = 1;
    [Tooltip("분열로 소환하는 적. 체력은 보스 직전 스테이지의 일반 적과 같다 (난이도 배율 포함)")]
    public EnemyData splitEnemy;
}
