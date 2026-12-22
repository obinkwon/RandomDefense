using UnityEngine;

// 올인(도박사) 수치. 확률은 밸런스 시트 '특수공격 설명'을 따른다. 나머지 확률은 모두 0배(꽝).
// 직업 데이터(Gambler.asset)의 gamble 칸에 연결한다. 에셋: Assets/Data/Rules/GambleTable.asset
[CreateAssetMenu(fileName = "GambleTable", menuName = "Random Job Defense/Gamble Table")]
public class GambleTable : ScriptableObject
{
    [Tooltip("한 번에 거는 마나 결정")]
    public int bet = 10;

    [Header("확률(%)")]
    public float samePercent = 9.5f;
    public float doublePercent = 0.09f;
    public float triplePercent = 0.01f;

    // roll(0~1)이 어느 배수인지. 낮을수록 큰 배수.
    public int MultiplierOf(float roll)
    {
        float percent = roll * 100f;
        if (percent < triplePercent)
            return 3;
        if (percent < triplePercent + doublePercent)
            return 2;
        return percent < triplePercent + doublePercent + samePercent ? 1 : 0;
    }
}
