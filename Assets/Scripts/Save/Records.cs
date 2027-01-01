using UnityEngine;

// 판 밖에 남는 기록: 난이도별 최고 웨이브와 별, 오늘의 차원문 기록, 업적, 고른 칭호, 누적 처치 수 (Planning/07_기록_업적_명세서.md).
// PlayerPrefs에 저장한다. 한 판 동안의 조건은 RunRecord가 재고, 보는 화면은 메인화면(LobbyScreen)이다.
public static class Records
{
    public class Achievement
    {
        public readonly string id;          // 저장 키. 바꾸면 이미 달성한 기록이 사라진다
        public readonly string name;
        public readonly string description;
        public readonly string title;       // 보상 칭호

        public Achievement(string id, string name, string description, string title)
        {
            this.id = id;
            this.name = name;
            this.description = description;
            this.title = title;
        }
    }

    public const string FirstCombine = "first_combine";
    public const string ClearEasy = "clear_easy";
    public const string ClearNormal = "clear_normal";
    public const string RareSummon = "rare_summon";
    public const string RareCollection = "rare_collection";
    public const string FirstHidden = "first_hidden";
    public const string MaxUpgrade = "max_upgrade";
    public const string IntrusionFour = "intrusion_4";
    public const string GambleDouble = "gamble_double";
    public const string TotalKills = "total_kills";

    public const int RareCollectionGoal = 5;  // 한 필드에 모을 희귀 직업 종류 수
    public const int IntrusionLevelGoal = 4;
    public const int GambleMultiplierGoal = 2;
    public const int KillGoal = 10000;

    // 업적 창에 보이는 순서. 더하거나 빼면 메뉴 RandomDefense > 메인화면 씬 만들기 를 다시 실행한다.
    public static readonly Achievement[] Achievements =
    {
        new Achievement(FirstCombine, "첫 조합", "조합에 처음 성공", "견습 소환술사"),
        new Achievement(ClearEasy, "첫 방어선", "쉬움 클리어", "방어선의 수호자"),
        new Achievement(ClearNormal, "익숙한 방어선", "보통 클리어", "숙련된 소환술사"),
        new Achievement(RareSummon, "뜻밖의 손님", "희귀 직업을 소환으로 뽑기", "행운의 문"),
        new Achievement(RareCollection, "희귀한 모임", $"희귀 직업 {RareCollectionGoal}종을 한 필드에 모으기", "수집가"),
        new Achievement(FirstHidden, "알 수 없는 조합", "히든 직업 처음 만들기", "특이 공명"),
        new Achievement(MaxUpgrade, "끝까지 한길", "한 등급을 최대 단계까지 강화", "한 우물"),
        new Achievement(IntrusionFour, "문 앞의 결투", $"난입 {IntrusionLevelGoal}단계 이상 저지", "문지기"),
        new Achievement(GambleDouble, "대박", $"도박 {GambleMultiplierGoal}배 이상 당첨", "타짜"),
        new Achievement(TotalKills, "끝없는 사냥", $"몬스터 누적 {KillGoal:N0}마리 처치", "결정 사냥꾼"),
    };

    // 별 3개의 조건. 비트 자리 = 순서. 한 판에 다 모으지 않아도 된다.
    public const int StarClear = 1, StarNoStoneLost = 2, StarNoSell = 4;
    public static readonly string[] StarNames = { "클리어", "결계석을 잃지 않고 클리어", "직업을 팔지 않고 클리어" };

    private const string TitleKey = "title";
    private const string KillsKey = "kills";

    // 난이도는 에셋 파일 이름(Easy·Normal·Hard)으로 구분한다. 파일 이름을 바꾸면 기록이 끊긴다.
    // 증강 모드의 최고 웨이브는 싱글과 따로 남긴다.
    private static string BestKey(DifficultyData difficulty, bool augment) => (augment ? "augment_best_" : "best_") + difficulty.name;
    private static string StarsKey(DifficultyData difficulty) => "stars_" + difficulty.name;
    private static string AchievementKey(string id) => "achievement_" + id;

    public static int BestStage(DifficultyData difficulty, bool augment = false) => PlayerPrefs.GetInt(BestKey(difficulty, augment), 0);

    public static void ReachStage(DifficultyData difficulty, int stage, bool augment = false)
    {
        if (stage > BestStage(difficulty, augment))
            PlayerPrefs.SetInt(BestKey(difficulty, augment), stage);
    }

    // 오늘의 차원문 (F-64): 마지막으로 한 날의 기록만 남는다. day는 DailyTable.Today와 같은 날 번호. 다른 날이면 기록이 없는 것이다.
    private const string DailyDayKey = "daily_day";
    private const string DailyBestKey = "daily_best";
    private const string DailyClearKey = "daily_clear";
    private const string DailyClearDaysKey = "daily_clear_days";

    private static bool IsDailyDay(int day) => PlayerPrefs.GetInt(DailyDayKey, int.MinValue) == day;

    public static int DailyBest(int day) => IsDailyDay(day) ? PlayerPrefs.GetInt(DailyBestKey, 0) : 0;

    public static bool DailyCleared(int day) => IsDailyDay(day) && PlayerPrefs.GetInt(DailyClearKey, 0) == 1;

    // 클리어한 날 수. 기록 창을 열 때 거기에 보여 준다.
    public static int DailyClearDays => PlayerPrefs.GetInt(DailyClearDaysKey, 0);

    public static void ReachDaily(int day, int stage)
    {
        if (!IsDailyDay(day))
        {
            PlayerPrefs.SetInt(DailyDayKey, day);
            PlayerPrefs.SetInt(DailyBestKey, 0);
            PlayerPrefs.SetInt(DailyClearKey, 0);
        }

        if (stage > DailyBest(day))
            PlayerPrefs.SetInt(DailyBestKey, stage);
    }

    // 하루에 여러 번 깨도 1일로 센다. ReachDaily 뒤에 부른다.
    public static void ClearDaily(int day)
    {
        if (DailyCleared(day))
            return;

        PlayerPrefs.SetInt(DailyClearKey, 1);
        PlayerPrefs.SetInt(DailyClearDaysKey, DailyClearDays + 1);
    }

    // 얻은 별 (StarClear 등을 더한 값)
    public static int Stars(DifficultyData difficulty) => PlayerPrefs.GetInt(StarsKey(difficulty), 0);

    public static void AddStars(DifficultyData difficulty, int stars)
    {
        PlayerPrefs.SetInt(StarsKey(difficulty), Stars(difficulty) | stars);
    }

    public static int StarCount(int stars)
    {
        int count = 0;
        for (int i = 0; i < StarNames.Length; i++)
        {
            if ((stars & (1 << i)) != 0)
                count++;
        }

        return count;
    }

    // 별 하나 (얻었으면 금색 채운 별, 아니면 회색 빈 별)
    public static string StarMark(int stars, int index)
    {
        return (stars & (1 << index)) != 0 ? "<color=#f2c230>★</color>" : "<color=#8a8072>☆</color>";
    }

    public static int Kills => PlayerPrefs.GetInt(KillsKey, 0);

    public static void AddKills(int count)
    {
        if (count > 0)
            PlayerPrefs.SetInt(KillsKey, Kills + count);
    }

    public static bool IsUnlocked(string id) => PlayerPrefs.GetInt(AchievementKey(id), 0) == 1;

    // 업적 콘텐츠를 열기 전이라 달성도 알림도 막아 둔다. 업적 창을 열 때(LobbyScreen) true로 바꾼다.
    private static readonly bool AchievementsOpen = false;

    // 새로 달성했으면 알리고 바로 저장한다. 이미 달성한 업적이면 아무 일도 없다.
    public static void Unlock(string id)
    {
        if (!AchievementsOpen || IsUnlocked(id))
            return;

        PlayerPrefs.SetInt(AchievementKey(id), 1);
        PlayerPrefs.Save();
        Achievement achievement = System.Array.Find(Achievements, a => a.id == id);
        if (achievement != null)
            GameMessage.InfoLater($"업적 달성! 칭호 '{achievement.title}'");
    }

    // 고른 칭호의 업적. 없으면 null.
    public static Achievement Title
    {
        get
        {
            string id = PlayerPrefs.GetString(TitleKey, "");
            return System.Array.Find(Achievements, a => a.id == id && IsUnlocked(a.id));
        }
    }

    // 업적 id의 칭호. 멀티에서 다른 사람의 칭호를 보여 줄 때 쓴다. 없거나 모르는 id면 빈 글자.
    public static string TitleOf(string id)
    {
        return System.Array.Find(Achievements, a => a.id == id)?.title ?? "";
    }

    // null이면 칭호를 뗀다.
    public static void SetTitle(Achievement achievement)
    {
        PlayerPrefs.SetString(TitleKey, achievement != null ? achievement.id : "");
        PlayerPrefs.Save();
    }
}
