using System.Collections.Generic;
using UnityEngine;

// 아무 조작도 하지 않으면 필드가 어떻게 되는지 어림한다. 기준: gameServer/Planning/03_통신_명세서.md 2.3 "끊긴 동안의 패배"
//   예상 패배: 지금 필드를 2스테이지 뒤까지 돌려 언제 지는지 본다.
//   이어 하기: 저장한 필드를 서버의 지금 시점까지 돌려 놓친 시간을 메운다.
// 저장한 적(MultiSave)만 바꾼다. 직업은 필드에 서 있는 것의 능력치와 자리를 읽기만 한다.
// ponytail: 치명타는 평균값으로 치고 둔화·속박·리치 보호막·보석상 감정은 빼놓았다. 실제 결과와 자주 어긋나면 넣는다.
public static class FieldForecast
{
    private const float Step = 0.2f;      // 한 번에 돌리는 게임 시간(초)
    private const float Cell = 0.25f;     // 길을 이 간격(칸)으로 나눠 사거리를 미리 재 둔다
    private const float Kindness = 1.1f;  // 잠깐 끊긴 사람이 어림값 때문에 억울하게 지지 않게 피해를 조금 후하게 친다

    private class Job
    {
        public JobData data;
        public float speed;
        public float multiplier;
        public float harvest;
        public bool[] inRange; // 길의 칸마다
        public float wait;
        public float swarmWait;
        public int hits;
        public MultiSave.Foe target;
    }

    private static MultiSave save;
    private static StageManager stages;
    private static Vector2[] points;
    private static float lap;
    private static readonly List<Job> jobs = new List<Job>();
    private static readonly List<MultiSave.Foe> born = new List<MultiSave.Foe>();

    // state를 (stage, left)까지 돌린다. 그 전에 지면 진 시점에서 멈추고 true. byBoss는 보스 시간 초과로 졌는지.
    public static bool Run(MultiSave state, int stage, float left, out bool byBoss)
    {
        save = state;
        stages = StageManager.Instance;
        byBoss = false;
        ReadPath();
        ReadJobs();
        foreach (MultiSave.Foe foe in save.foes)
            foe.data = MultiView.FindEnemy(foe.id);
        foreach (MultiSave.Spawn spawn in save.spawns)
            spawn.data = MultiView.FindEnemy(spawn.id);
        save.foes.RemoveAll(foe => foe.data == null);
        save.spawns.RemoveAll(spawn => spawn.data == null);

        while (save.stage < stage || (save.stage == stage && save.left > left))
        {
            // 마지막 스테이지까지 다 잡았다. 클리어는 게임이 정한다.
            if (save.stage >= stages.MaxStage && save.foes.Count == 0 && save.spawns.Count == 0)
                return false;

            MoveFoes();
            foreach (Job job in jobs)
                Attack(job);
            Bury();
            UpdateIntrusion();
            if (LoseLife())
                return true;

            save.left -= Step;
            if (save.left > 0f)
                continue;

            if (save.foes.Exists(foe => foe.data.isBoss && !foe.intruder))
            {
                save.left = 0f;
                byBoss = true;
                return true;
            }
            if (save.stage >= stages.MaxStage)
                save.left = 0f;
            else
                NextStage();
        }

        return false;
    }

    private static void ReadPath()
    {
        lap = EnemySpawner.Instance.PathLength;
        points = new Vector2[Mathf.CeilToInt(lap / Cell)];
        for (int i = 0; i < points.Length; i++)
            points[i] = EnemySpawner.Instance.PathPoint(i * Cell, out _);
    }

    private static Vector2 PointOf(MultiSave.Foe foe) => points[CellOf(foe)];

    private static int CellOf(MultiSave.Foe foe) => Mathf.Min((int)(foe.distance / Cell), points.Length - 1);

    private static void ReadJobs()
    {
        jobs.Clear();
        foreach (JobUnit unit in SummonManager.Instance.Occupants)
        {
            if (unit == null)
                continue;

            JobData data = unit.JobData;
            JobAttack attack = unit.GetComponent<JobAttack>();
            Job job = new Job
            {
                data = data,
                speed = data.attackSpeed * attack.AttackSpeedMultiplier,
                multiplier = attack.DamageMultiplier,
                harvest = attack.HarvestPercent,
                inRange = new bool[points.Length]
            };
            Vector2 at = unit.transform.position;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 d = points[i] - at;
                job.inRange[i] = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) <= data.attackRange;
            }
            jobs.Add(job);
        }
    }

    private static void NextStage()
    {
        StageTable table = stages.Table;
        save.stage++;
        save.left += table.SecondsOf(save.stage);

        StageTable.Band band = table.BandOf(save.stage);
        AddSpawn(band.enemy, band.enemyCount, table.HpFor(save.stage, false));
        if (table.IsBossStage(save.stage))
            AddSpawn(band.boss, 1, table.HpFor(save.stage, true));

        foreach (Job job in jobs)
        {
            if (job.data.id == JobAttack.BusinessmanId)
                save.crystals += Mathf.RoundToInt(job.data.effectValue);
            if (job.data.id != JobAttack.FarmerId)
                continue;

            float grown = JobAttack.Harvest(job.data, job.harvest, 1);
            job.multiplier += (grown - job.harvest) / 100f;
            job.harvest = grown;
        }
    }

    private static void AddSpawn(EnemyData data, int count, float hp)
    {
        if (data != null)
            save.spawns.Add(new MultiSave.Spawn { id = data.id, data = data, count = count, hp = hp * stages.HpMultiplier });
    }

    private static MultiSave.Foe NewFoe(EnemyData data, float hp, float distance)
    {
        return new MultiSave.Foe { id = data.id, data = data, hp = hp, maxHp = hp, distance = distance };
    }

    private static void MoveFoes()
    {
        foreach (MultiSave.Foe foe in save.foes)
        {
            float speed = foe.data.moveSpeed * stages.SpeedMultiplier;
            if (foe.data.rageAtHalfHp && foe.hp <= foe.maxHp * 0.5f)
                speed *= foe.data.rageSpeedMultiplier;
            foe.distance = Mathf.Repeat(foe.distance + speed * Step, lap);
            foe.breakLeft -= Step;
            foe.corrodeLeft -= Step;
        }

        foreach (MultiSave.Spawn spawn in save.spawns)
        {
            spawn.wait -= Step;
            while (spawn.count > 0 && spawn.wait <= 0f)
            {
                spawn.count--;
                spawn.wait += stages.Table.spawnInterval;
                save.foes.Add(NewFoe(spawn.data, spawn.hp, 0f));
                if (stages.Table.spawnInterval <= 0f)
                    spawn.wait = 0f;
            }
        }
        save.spawns.RemoveAll(spawn => spawn.count <= 0);
    }

    // ---------- 공격 (JobAttack·JobTargeting과 같은 규칙) ----------

    private static void Attack(Job job)
    {
        job.wait -= Step;
        job.swarmWait -= Step;
        if (job.speed <= 0f || (job.data.attackDamage <= 0f && job.data.spellPower <= 0f))
            return;

        while (job.wait <= 0f)
        {
            if (!CanHit(job, job.target))
                job.target = FindTarget(job);
            if (job.target == null)
            {
                job.wait = 0f;
                return;
            }

            job.wait += 1f / job.speed;
            Hit(job, job.target);
        }
    }

    private static bool CanHit(Job job, MultiSave.Foe foe) => foe != null && foe.hp > 0f && job.inRange[CellOf(foe)];

    private static MultiSave.Foe FindTarget(Job job)
    {
        MultiSave.Foe best = null;
        foreach (MultiSave.Foe foe in save.foes)
        {
            if (CanHit(job, foe) && (best == null || IsBetter(job.data.targetRule, foe, best)))
                best = foe;
        }
        return best;
    }

    private static bool IsBetter(TargetRule rule, MultiSave.Foe a, MultiSave.Foe b)
    {
        if (rule == TargetRule.LeastHp)
            return a.hp < b.hp;
        if (rule == TargetRule.NotSlowed)
            return false;
        if (rule == TargetRule.BossFirst && a.data.isBoss != b.data.isBoss)
            return a.data.isBoss;
        return a.hp > b.hp;
    }

    private static void Hit(Job job, MultiSave.Foe target)
    {
        JobData data = job.data;
        bool nth = data.triggerValue > 0f
            && (data.id == JobAttack.GeologistId || data.id == JobAttack.DemolitionExpertId || data.id == JobAttack.SniperId)
            && ++job.hits >= data.triggerValue;

        float scale = job.multiplier * Kindness * (1f + data.critChance * (data.critDamage - 1f));
        if (nth || (data.id == JobAttack.KillerId && target.data.isBoss))
            scale *= data.specialMultiplier;

        if (data.id == JobAttack.BeekeeperId && job.swarmWait <= 0f)
        {
            // 벌떼가 머무는 동안의 피해를 한 번에 준다.
            job.swarmWait = data.triggerValue;
            HitPath(job, target.distance, scale * data.effectValue / 100f * Mathf.Floor(data.effectDuration));
        }

        if (nth)
            job.hits = 0;
        if (nth && data.id != JobAttack.SniperId)
            HitPath(job, target.distance, scale);
        else if (data.areaRadius > 0f)
            HitArea(job, PointOf(target), scale);
        else
            Strike(job, target, scale);
    }

    private static void HitPath(Job job, float center, float scale)
    {
        foreach (MultiSave.Foe foe in save.foes)
        {
            float gap = Mathf.Repeat(foe.distance - center, lap);
            if (Mathf.Min(gap, lap - gap) <= job.data.specialRange)
                Strike(job, foe, scale);
        }
    }

    private static void HitArea(Job job, Vector2 center, float scale)
    {
        foreach (MultiSave.Foe foe in save.foes)
        {
            if (Vector2.Distance(center, PointOf(foe)) <= job.data.areaRadius)
                Strike(job, foe, scale);
        }
    }

    private static void Strike(Job job, MultiSave.Foe foe, float scale)
    {
        if (foe.hp <= 0f)
            return;

        JobData data = job.data;
        if (data.id == JobAttack.MinerId)
        {
            foe.breakRate = data.effectValue / 100f;
            foe.breakLeft = data.effectDuration;
        }
        else if (data.id == JobAttack.ScientistId)
        {
            foe.corrodeRate = data.effectValue / 100f;
            foe.corrodeLeft = data.effectDuration;
        }

        float damage = data.attackDamage * scale * (foe.breakLeft > 0f ? 1f + foe.breakRate : 1f)
            + data.spellPower * scale * (foe.corrodeLeft > 0f ? 1f + foe.corrodeRate : 1f);
        if (foe.data.guardAtHalfHp && foe.hp <= foe.maxHp * 0.5f)
            damage *= 1f - foe.data.guardDamageReduction / 100f;

        float before = foe.hp;
        foe.hp -= damage;
        if (foe.hp > 0f)
            Split(foe, before);
    }

    // 분열 (슬라임 킹). 나온 적은 이번 차례의 공격이 끝난 뒤에 넣는다.
    private static void Split(MultiSave.Foe foe, float before)
    {
        EnemyData data = foe.data;
        if (data.splitEveryHpPercent <= 0f || data.splitEnemy == null)
            return;

        int count = (Enemy.SplitsAt(data, foe.hp, foe.maxHp) - Enemy.SplitsAt(data, before, foe.maxHp)) * data.splitCount;
        float hp = stages.Table.HpFor(Mathf.Max(1, save.stage - 1), false) * stages.HpMultiplier;
        for (int i = 0; i < count; i++)
            born.Add(NewFoe(data.splitEnemy, hp, foe.distance));
    }

    // 죽은 적을 치우고 보상을 준다.
    private static void Bury()
    {
        foreach (MultiSave.Foe foe in save.foes)
        {
            if (foe.hp <= 0f)
                save.crystals += foe.intruder ? IntrusionManager.Instance.RewardOf(save.intruderLevel) : foe.data.crystalReward;
        }
        save.foes.RemoveAll(foe => foe.hp <= 0f);
        save.foes.AddRange(born);
        born.Clear();
    }

    private static void UpdateIntrusion()
    {
        save.intrusionCooldown = Mathf.Max(0f, save.intrusionCooldown - Step);
        save.intruderLeft -= Step;
        if (save.intruderLeft <= 0f)
            save.foes.RemoveAll(foe => foe.intruder);
    }

    // 라이프가 0이 되면 true (StageManager.UpdateLifeLoss)
    private static bool LoseLife()
    {
        int count = 0;
        foreach (MultiSave.Foe foe in save.foes)
        {
            if (!foe.data.isBoss && !foe.intruder)
                count++;
        }

        if (count < stages.EnemyLimit)
        {
            save.lifeLoss = 0f;
            return false;
        }

        float seconds = GameManager.Instance.Rules.stoneLossSeconds;
        save.lifeLoss += Step;
        if (save.lifeLoss < seconds)
            return false;

        save.lifeLoss -= seconds;
        return --save.life <= 0;
    }
}
