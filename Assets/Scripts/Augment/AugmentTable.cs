using System;
using System.Collections.Generic;
using UnityEngine;

// 증강 목록과 뽑기 수치 (Planning/09_증강_모드_명세서.md). 에셋: Assets/Data/Augments/AugmentTable.asset
// 효과 수치는 효과가 있는 증강(IsReady)만 있다. 효과는 AugmentManager가 낸다.
[CreateAssetMenu(fileName = "AugmentTable", menuName = "Random Job Defense/Augment Table")]
public class AugmentTable : ScriptableObject
{
    public enum Tier { Silver, Gold, Prism }
    public enum Kind { Attack, Economy, Defense, Summon, Control, Gamble }

    [Serializable]
    public class Augment
    {
        public int id;
        public string name;
        [Tooltip("카드에 보이는 글. 숫자는 금색으로 나온다")]
        public string effect;
        public Tier tier;
        public Kind kind;
    }

    [Tooltip("실버, 골드, 프리즘 확률")]
    public float[] tierRates = { 50f, 35f, 15f };
    [Tooltip("증강을 고를 때마다 다시 뽑을 수 있는 횟수. 안 쓴 횟수는 다음으로 넘어가지 않는다")]
    public int rerolls = 1;
    public Augment[] augments;

    [Header("34 운명의 주사위")]
    [Tooltip("눈 하나당 모든 직업 피해량 +%")]
    public float dicePercentPerPip = 20f;

    [Header("35 폭설주의보")]
    public float snowInterval = 10f;
    public float snowDuration = 2f;
    [Tooltip("적 이동속도 -%")]
    public float snowSlowPercent = 80f;

    [Header("37 묵직한 한 방")]
    [Tooltip("지정한 직업의 공격속도 (회/초). 버프를 받아도 그대로다")]
    public float heavyAttackSpeed = 0.2f;
    [Tooltip("느려진 만큼 피해량을 높인 뒤 곱하는 배율 (+200% = 3)")]
    public float heavyDamageMultiplier = 3f;

    [Header("39 명당 자리")]
    public int spotCount = 2;
    public float spotDamageMultiplier = 3f;

    // ponytail: 효과 코드가 있는 증강만 카드에 나온다. 39개를 모두 만들면 이 조건을 지운다.
    private static bool IsReady(int id) =>
        id == AugmentManager.Dice || id == AugmentManager.Snow || id == AugmentManager.Heavy || id == AugmentManager.Roulette || id == AugmentManager.Spot;

    // 그 등급에서 아직 고를 수 있는 증강
    public List<Augment> Pool(Tier tier, HashSet<int> taken)
    {
        List<Augment> pool = new List<Augment>();
        foreach (Augment augment in augments)
        {
            if (augment.tier == tier && IsReady(augment.id) && !taken.Contains(augment.id))
                pool.Add(augment);
        }
        return pool;
    }

    // 고를 증강이 남은 등급끼리 확률 비율대로 뽑는다. 아무것도 안 남았으면 false.
    public bool TryRollTier(HashSet<int> taken, out Tier tier)
    {
        float total = 0f;
        for (int i = 0; i < tierRates.Length; i++)
        {
            if (Pool((Tier)i, taken).Count > 0)
                total += tierRates[i];
        }

        tier = Tier.Silver;
        float roll = UnityEngine.Random.Range(0f, total);
        for (int i = 0; i < tierRates.Length; i++)
        {
            if (Pool((Tier)i, taken).Count == 0)
                continue;
            tier = (Tier)i;
            roll -= tierRates[i];
            if (roll < 0f)
                break;
        }
        return total > 0f;
    }

    // 이미 고른 증강(taken)을 빼고 서로 다른 증강을 shown에 채운다. 바로 전에 보인 카드(shown)는 다른 것이 모자랄 때만 다시 나온다.
    // 남은 증강이 카드 수보다 적으면 뒤쪽은 null이다.
    public void Draw(Tier tier, HashSet<int> taken, Augment[] shown)
    {
        List<Augment> again = Pool(tier, taken);
        List<Augment> fresh = again.FindAll(augment => Array.IndexOf(shown, augment) < 0);
        again.RemoveAll(fresh.Contains);

        for (int i = 0; i < shown.Length; i++)
        {
            List<Augment> from = fresh.Count > 0 ? fresh : again;
            int pick = UnityEngine.Random.Range(0, from.Count);
            shown[i] = from.Count > 0 ? from[pick] : null;
            if (from.Count > 0)
                from.RemoveAt(pick);
        }
    }
}
