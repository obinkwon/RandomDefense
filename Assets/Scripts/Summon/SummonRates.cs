using UnityEngine;

// 소환 등급 확률. 소환으로는 일반·고급·희귀만 나온다 (요구사항 F-20).
[CreateAssetMenu(
    fileName = "SummonRates",
    menuName = "Random Job Defense/Summon Rates"
)]
public class SummonRates : ScriptableObject
{
    public float normal = 95f;
    public float advanced = 4f;
    public float rare = 1f;

    public JobGrade RollGrade(float roll) => RollGrade(roll, normal, advanced, rare);

    // roll: 0 이상 1 이하 (Random.value는 1도 나온다). 확률이 0인 뒤쪽 등급은 1이 나와도 뽑히지 않는다.
    public static JobGrade RollGrade(float roll, float normal, float advanced, float rare)
    {
        float r = roll * (normal + advanced + rare);

        if (r <= normal)
            return JobGrade.Normal;

        if (r <= normal + advanced)
            return JobGrade.Advanced;

        return JobGrade.Rare;
    }
}
