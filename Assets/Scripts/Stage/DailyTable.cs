using System;
using UnityEngine;

// 오늘의 차원문 (F-64, Planning/08_오늘의_차원문_명세서.md): 날마다 바뀌는 규칙 목록. 에셋: Assets/Data/Rules/DailyTable.asset
// 원래 에셋의 값은 고치지 않는다. 값을 읽는 곳에서 DailyTable.Now를 거친다. 꺼져 있으면 Now는 아무것도 바꾸지 않는 규칙이다.
[CreateAssetMenu(fileName = "DailyTable", menuName = "Random Job Defense/Daily Table")]
public class DailyTable : ScriptableObject
{
    // 0(확률은 0, 0, 0)이면 원래 값을 쓰고, 배율은 1이면 그대로다.
    [Serializable]
    public class Rule
    {
        public string name;
        [Tooltip("화면에 보이는 좋은 점")]
        public string good;
        [Tooltip("화면에 보이는 나쁜 점")]
        public string bad;

        [Header("소환과 마나 결정")]
        public int summonCost;
        [Tooltip("일반, 고급, 희귀 확률")]
        public Vector3 summonRates;
        public int startCrystals;
        [Tooltip("일반 적 처치 보상")]
        public int killReward;
        public bool noSell;

        [Header("적과 라이프")]
        public float hpMultiplier = 1f;
        public int enemyLimit;
        [Tooltip("맵에 놓인 결계석 수보다 많게 하지 않는다")]
        public int wardStones;

        [Header("강화와 피해량")]
        public float upgradeCostMultiplier = 1f;
        public bool noUpgrade;
        [Tooltip("모든 직업의 피해량 +%")]
        public float damagePercent;

        [Header("난입")]
        public float intrusionCooldown;
        public float intrusionTimeLimit;
        public int intrusionRewardMultiplier = 1;

        public string Title => "오늘의 차원문 · " + name;

        // 좋은 점(금색)과 나쁜 점(붉은색)
        public string Describe(string separator) => $"<color=#f2c230>{good}</color>{separator}<color=#ff8a7a>{bad}</color>";
    }

    [Tooltip("이 모드의 웨이브 수와 적 체력 배율")]
    public DifficultyData difficulty;
    [Tooltip("날짜 순서대로 돌아간다. 더하거나 순서를 바꾸면 날짜와 규칙의 짝도 바뀐다")]
    public Rule[] rules;

    private static readonly Rule Unchanged = new Rule();
    private static DailyTable running; // 하는 중인 모드. 꺼져 있으면 null
    private static Rule rule = Unchanged;

    public static bool IsOn => running != null;
    public static Rule Now => rule;
    // 판을 시작한 날. 자정을 넘겨도 바뀌지 않는다.
    public static int Day { get; private set; }

    // 2026년 1월 1일부터 지난 날 수 (기기 날짜)
    public static int Today => (DateTime.Today - new DateTime(2026, 1, 1)).Days;

    // 오늘의 규칙이 value를 정했으면 그 값, 아니면 원래 값
    public static int Pick(int value, int original) => value > 0 ? value : original;
    public static float Pick(float value, float original) => value > 0f ? value : original;

    // 기기 날짜가 2026년보다 앞이어도 0 이상이 되게 한다.
    public Rule RuleOf(int day) => rules[(day % rules.Length + rules.Length) % rules.Length];

    public void Begin(int day)
    {
        running = this;
        rule = RuleOf(day);
        Day = day;
    }

    // 다시하기: 지금 날짜로 규칙을 다시 정한다. 다른 모드를 하는 중이면 아무 일도 없다.
    public static void BeginAgain()
    {
        if (IsOn)
            running.Begin(Today);
    }

    // 다른 모드를 시작할 때 반드시 부른다.
    public static void End()
    {
        running = null;
        rule = Unchanged;
    }
}
