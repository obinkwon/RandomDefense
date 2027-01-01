using UnityEngine;

// 공격력은 물리 피해, 주문력은 마법 피해. 적이 받는 피해 증가(곡괭이 깨기 등)는 Enemy.TakeDamage에서 종류별로 곱한다.
public struct Damage
{
    public float physical;
    public float magic;

    public float Total => physical + magic;

    public static Damage operator *(Damage damage, float scale) => new Damage { physical = damage.physical * scale, magic = damage.magic * scale };
}

public static class DamageCalculator
{
    // ponytail: 방어력·마법 저항·관통은 아직 미적용. 적 방어 공식 확정 후 추가.
    // multiplier: 직업 자신의 피해량 증가 (농부 풍작 1.3 = +30%).
    public static Damage Calculate(JobData job, float multiplier = 1f)
    {
        if (job == null)
            return default;

        float scale = multiplier;

        if (Random.value < job.critChance)
            scale *= job.critDamage;

        return new Damage { physical = job.attackDamage * scale, magic = job.spellPower * scale };
    }
}
