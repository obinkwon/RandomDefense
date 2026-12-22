using UnityEngine;

// 한 판의 공통 규칙 수치. GameManager가 들고 있고 다른 곳은 GameManager.Instance.Rules로 읽는다.
// 에셋: Assets/Data/Rules/GameRules.asset
[CreateAssetMenu(fileName = "GameRules", menuName = "Random Job Defense/Game Rules")]
public class GameRules : ScriptableObject
{
    [Header("마나 결정")]
    [Tooltip("게임 시작 시 마나 결정 (소환 3번 분량)")]
    public int startCrystals = 18;
    [Tooltip("소환 한 번 비용")]
    public int summonCost = 6;

    [Header("라이프")]
    [Tooltip("시작 라이프 = 길 위 결계석 수. 바꾸면 메뉴 RandomDefense > 맵 배치 를 다시 실행한다")]
    public int wardStones = 5;
    [Tooltip("맵에 남은 적이 이만큼이면 결계석이 깨지기 시작한다")]
    public int enemyLimit = 100;
    [Tooltip("결계석이 하나씩 깨지는 간격(초)")]
    public float stoneLossSeconds = 1f;

    [Header("배속 (천천히 / 빨리)")]
    public float slowSpeed = 1f;
    public float fastSpeed = 2f;
}
