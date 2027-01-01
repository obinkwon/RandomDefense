using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 증강 뽑기 확인: 다 떨어질 때까지 고르기를 여러 판 되풀이하며 같은 카드가 두 번 나오거나 이미 고른 카드가 나오는지 본다.
public static class AugmentCheck
{
    [MenuItem("RandomDefense/증강 뽑기 확인")]
    private static void Run()
    {
        AugmentTable table = AssetDatabase.LoadAssetAtPath<AugmentTable>("Assets/Data/Augments/AugmentTable.asset");
        int bad = 0;
        for (int game = 0; game < 200; game++)
        {
            HashSet<int> taken = new HashSet<int>();
            while (table.TryRollTier(taken, out AugmentTable.Tier tier))
            {
                AugmentTable.Augment[] shown = new AugmentTable.Augment[3];
                int expected = Mathf.Min(shown.Length, table.Pool(tier, taken).Count);
                table.Draw(tier, taken, shown);
                table.Draw(tier, taken, shown); // 다시 뽑기

                HashSet<int> ids = new HashSet<int>();
                foreach (AugmentTable.Augment augment in shown)
                {
                    if (augment != null && (taken.Contains(augment.id) || augment.tier != tier || !ids.Add(augment.id)))
                        bad++;
                }
                if (ids.Count != expected || shown[0] == null)
                {
                    bad++;
                    break;
                }
                taken.Add(shown[0].id);
            }
        }

        if (bad == 0)
            Debug.Log("증강 뽑기 이상 없음");
        else
            Debug.LogError($"증강 뽑기가 잘못됨: {bad}번");
    }
}
