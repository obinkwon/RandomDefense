using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

// 멀티 게임 한 판의 내 필드. 앱이 꺼지거나 멈췄다가 돌아왔을 때 이어 한다. 기준: gameServer/Planning/03_통신_명세서.md 2.3 "재접속"
// 서버는 필드를 저장하지 않으므로 기기의 파일 하나에 둔다. MultiGame이 몇 초마다, 앱이 멈출 때 쓰고, 판이 끝나거나 나가면 지운다.
// 예상 패배(FieldForecast)도 이것을 앞으로 돌려서 구한다.
public class MultiSave
{
    // 2스테이지가 지나면 서버가 받아 주지 않으므로 이보다 오래된 것은 버린다.
    private const long MaxAgeSeconds = 300;

    public class Job
    {
        public int slot;
        public string id;
        public float harvest; // 농부 풍작 %
    }

    public class Foe
    {
        public string id;
        public float distance; // 길을 따라 온 거리 (칸)
        public float hp;
        public float maxHp;
        public bool intruder;

        // 아래는 FieldForecast가 돌리는 동안에만 쓴다.
        [JsonIgnore] public EnemyData data;
        [JsonIgnore] public float breakRate, breakLeft;
        [JsonIgnore] public float corrodeRate, corrodeLeft;
    }

    // 아직 균열에서 다 나오지 않은 적
    public class Spawn
    {
        public string id;
        public int count;
        public float hp;
        [JsonIgnore] public EnemyData data;
        [JsonIgnore] public float wait;
    }

    public string code;
    public string token; // 자리로 돌아오는 비밀값. 로그에 남기지 않는다
    public long savedAt;

    public int stage;
    public float left;
    public int life;
    public float lifeLoss; // 라이프가 깎이기까지 센 시간
    public int crystals;
    public int[] upgrades;
    public float intrusionCooldown;
    public int intruderLevel;
    public float intruderLeft;
    public List<Job> jobs = new List<Job>();
    public List<Foe> foes = new List<Foe>();
    public List<Spawn> spawns = new List<Spawn>();

    private static string FilePath => Path.Combine(Application.persistentDataPath, "multi_save.json");
    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    public void Write()
    {
        savedAt = Now;
        try
        {
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(this));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"멀티 게임을 저장하지 못했습니다: {e.Message}");
        }
    }

    // 이어 할 판. 없거나, 오래됐거나, 쓰다가 끊긴 파일이면 null
    public static MultiSave Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return null;

            MultiSave save = JsonConvert.DeserializeObject<MultiSave>(File.ReadAllText(FilePath));
            if (save != null && Math.Abs(Now - save.savedAt) <= MaxAgeSeconds)
                return save;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"저장한 멀티 게임을 읽지 못했습니다: {e.Message}");
        }

        Delete();
        return null;
    }

    public static void Delete()
    {
        try
        {
            File.Delete(FilePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"저장한 멀티 게임을 지우지 못했습니다: {e.Message}");
        }
    }
}
