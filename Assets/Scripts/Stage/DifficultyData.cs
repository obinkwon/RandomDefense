using UnityEngine;

[CreateAssetMenu(
    fileName = "DifficultyData",
    menuName = "Random Job Defense/Difficulty Data"
)]
public class DifficultyData : ScriptableObject
{
    // 홈 화면에서 고른 난이도 (F-02). 씬을 넘어가도 남는다. 비어 있으면(InGame 씬을 바로 실행) StageManager에 넣어 둔 값을 쓴다.
    public static DifficultyData Selected;

    public string displayName;
    public int maxStage = 40;

    [Header("Enemy Multipliers")]
    public float hpMultiplier = 1f;
    public float speedMultiplier = 1f;
}
