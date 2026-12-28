using UnityEngine;

[CreateAssetMenu(
    fileName = "DifficultyData",
    menuName = "Random Job Defense/Difficulty Data"
)]
public class DifficultyData : ScriptableObject
{
    // 메인화면(LobbyScreen)에서 고른 난이도 (F-02). 씬을 넘어가도 남는다. 비어 있으면(InGame 씬을 바로 실행) StageManager에 넣어 둔 값을 쓴다.
    public static DifficultyData Selected;
    // 메인화면에서 무한 방어를 골랐는지 (F-63). 켜져 있으면 난이도의 배율만 쓰고 maxStage는 쓰지 않는다.
    public static bool EndlessSelected;
    // 오늘의 차원문을 골랐는지는 DailyTable.IsOn이다 (F-64). 그때 Selected는 Daily.asset이다.

    public string displayName;
    public int maxStage = 40;
    [Tooltip("적까지 다 만들어져 고를 수 있는 난이도. 끄면 메인화면에서 버튼이 흐려지고, 누르면 미완성 안내만 뜬다.")]
    public bool isReady = true;

    [Header("Enemy Multipliers")]
    public float hpMultiplier = 1f;
    public float speedMultiplier = 1f;
}
