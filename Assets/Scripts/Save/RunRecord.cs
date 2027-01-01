using System.Collections.Generic;
using UnityEngine;

// 지금 하는 판에서 일어난 일을 모아 Records에 남긴다. 각 관리자가 일이 생길 때 부른다.
// 최고 웨이브는 웨이브가 시작될 때마다 저장하므로 도중에 그만두거나 앱이 꺼져도 남는다.
// 싱글의 기록이다. 멀티에서는 최고 웨이브, 별, 업적, 처치 수를 아무것도 남기지 않는다.
public static class RunRecord
{
    private static DifficultyData difficulty;
    private static int bestBefore;   // 이 판을 시작할 때의 최고 웨이브
    private static int stage;
    private static int kills;        // 아직 Records에 더하지 않은 처치 수
    private static bool stoneLost;
    private static bool sold;

    // 결과 창에 보이는 값
    public static bool IsNewBest => stage > bestBefore;
    // 하는 모드의 최고 웨이브. 오늘의 차원문은 판을 시작한 날의 것
    public static int Best => DailyTable.IsOn ? Records.DailyBest(DailyTable.Day) : Records.BestStage(difficulty, AugmentManager.IsOn);

    // 1스테이지가 시작될 때 (StageManager)
    public static void Begin(DifficultyData data)
    {
        if (MultiGame.IsOn)
            return;

        Save(); // 앞 판에서 남은 처치 수
        difficulty = data;
        bestBefore = Best;
        stage = 0;
        stoneLost = false;
        sold = false;
    }

    public static void OnStage(int number)
    {
        if (MultiGame.IsOn)
            return;

        stage = number;
        if (DailyTable.IsOn)
            Records.ReachDaily(DailyTable.Day, number);
        else
            Records.ReachStage(difficulty, number, AugmentManager.IsOn);
        Save();
    }

    public static void OnKill()
    {
        if (MultiGame.IsOn)
            return;

        kills++;
        if (Records.Kills + kills >= Records.KillGoal)
            Records.Unlock(Records.TotalKills);
    }

    public static void OnStoneLost() => stoneLost = true;

    public static void OnSold() => sold = true;

    public static void OnSummoned(JobData job)
    {
        if (job.grade == JobGrade.Rare)
            Unlock(Records.RareSummon);
    }

    public static void OnCombined(JobData result)
    {
        Unlock(Records.FirstCombine);
        if (result.grade == JobGrade.Hidden)
            Unlock(Records.FirstHidden);
    }

    // 직업이 새로 놓일 때마다 필드의 희귀 직업 종류를 센다.
    public static void OnFieldChanged(IEnumerable<JobUnit> field)
    {
        HashSet<string> rare = new HashSet<string>();
        foreach (JobUnit unit in field)
        {
            if (unit != null && unit.JobData.grade == JobGrade.Rare)
                rare.Add(unit.JobData.id);
        }

        if (rare.Count >= Records.RareCollectionGoal)
            Unlock(Records.RareCollection);
    }

    public static void OnUpgradeMaxed() => Unlock(Records.MaxUpgrade);

    public static void OnIntruderStopped(int level)
    {
        if (level >= Records.IntrusionLevelGoal)
            Unlock(Records.IntrusionFour);
    }

    public static void OnGambleWon(int multiplier)
    {
        if (multiplier >= Records.GambleMultiplierGoal)
            Unlock(Records.GambleDouble);
    }

    public static void OnClear()
    {
        if (MultiGame.IsOn)
            return;

        // 오늘의 차원문은 별과 난이도 클리어 업적이 없다.
        if (DailyTable.IsOn)
        {
            Records.ClearDaily(DailyTable.Day);
            Save();
            return;
        }

        // 증강 모드도 별과 난이도 클리어 업적이 없다.
        if (AugmentManager.IsOn)
        {
            Save();
            return;
        }

        int stars = Records.StarClear;
        if (!stoneLost)
            stars |= Records.StarNoStoneLost;
        if (!sold)
            stars |= Records.StarNoSell;

        Records.AddStars(difficulty, stars);

        if (difficulty.name == "Easy")
            Records.Unlock(Records.ClearEasy);
        else if (difficulty.name == "Normal")
            Records.Unlock(Records.ClearNormal);
        Save();
    }

    private static void Unlock(string achievement)
    {
        if (!MultiGame.IsOn)
            Records.Unlock(achievement);
    }

    // 처치 수를 더하고 디스크에 쓴다. 웨이브마다, 판이 끝나거나 그만둘 때.
    public static void Save()
    {
        Records.AddKills(kills);
        kills = 0;
        PlayerPrefs.Save();
    }
}
