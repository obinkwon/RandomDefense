using UnityEngine;

// 등급 강화 수치 (Planning/05_등급_강화_명세서.md). 에셋: Assets/Data/Upgrades/UpgradeTable.asset (HUD 배치 메뉴가 없으면 만든다).
// 비용 = 기본 비용 × 다음 단계. 히든은 강화가 없다.
[CreateAssetMenu(
    fileName = "UpgradeTable",
    menuName = "Random Job Defense/Upgrade Table"
)]
public class UpgradeTable : ScriptableObject
{
    [Tooltip("0단계 → 1단계 비용. 일반·고급·희귀·영웅 순서")]
    public int[] baseCosts = { 10, 15, 20, 25 };
    [Tooltip("1단계마다 늘어나는 피해량 %")]
    public float damagePercentPerLevel = 10f;
    [Tooltip("1단계마다 늘어나는 공격속도 %")]
    public float speedPercentPerLevel = 10f;
    public int maxLevel = 10;
}
