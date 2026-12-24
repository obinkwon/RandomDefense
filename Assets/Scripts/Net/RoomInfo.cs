using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// 서버가 보내는 방 정보. 기준: gameServer/Planning/03_통신_명세서.md 2.2, 2.3
// 서버는 바뀐 부분만이 아니라 전체를 보내므로, 받을 때마다 통째로 새로 만든다.
public class RoomInfo
{
    public const string Waiting = "waiting", Playing = "playing";

    [JsonProperty("code")] public string Code;
    [JsonProperty("difficulty")] public string Difficulty; // easy, normal, hard
    [JsonProperty("status")] public string Status;
    [JsonProperty("hostId")] public int HostId;
    [JsonProperty("maxPlayers")] public int MaxPlayers;
    [JsonProperty("game")] public RoomGame Game;           // 대기 중에는 null
    [JsonProperty("players")] public List<RoomPlayer> Players = new List<RoomPlayer>(); // 들어온 순서

    [JsonIgnore] public bool IsPlaying => Status == Playing;

    public RoomPlayer Find(int id) => Players.Find(player => player.Id == id);

    // 닉네임이 겹칠 때만 "소환술사 #1"처럼 번호를 붙인다.
    public string NameOf(RoomPlayer player)
    {
        bool same = Players.Exists(other => other.Id != player.Id && other.Nickname == player.Nickname);
        return same ? $"{player.Nickname} #{player.Id}" : player.Nickname;
    }
}

public class RoomGame
{
    public const string Slow = "slow", Fast = "fast";

    [JsonProperty("speed")] public string Speed;
    [JsonProperty("stage")] public int Stage;
    [JsonProperty("maxStage")] public int MaxStage;
    [JsonProperty("stageLeftMs")] public long StageLeftMs; // 배속 1배 기준의 게임 시간
}

public class RoomPlayer
{
    public const string Clear = "clear", Defeat = "defeat";

    [JsonProperty("id")] public int Id;
    [JsonProperty("nickname")] public string Nickname;
    [JsonProperty("title")] public string Title;           // 고른 칭호의 업적 id (Records.TitleOf). 없으면 빈 값
    [JsonProperty("ready")] public bool Ready;             // 호스트는 늘 false
    [JsonProperty("kickAfterMs")] public long KickAfterMs; // 강퇴할 수 있을 때까지. 받은 때(RoomClient.RoomTime)부터 직접 줄인다
    [JsonProperty("connected")] public bool Connected;
    [JsonProperty("life")] public int Life;
    [JsonProperty("result")] public string Result;         // 플레이 중이면 빈 값
    [JsonProperty("stage")] public int Stage;              // 도달한 스테이지
}

// 방에서 빠진 사람 (player_left)
public class RoomLeft
{
    [JsonProperty("playerId")] public int PlayerId;
    [JsonProperty("nickname")] public string Nickname;
    [JsonProperty("reason")] public string Reason;

    [JsonIgnore]
    public string Message => Reason switch
    {
        "kick" => $"{Nickname} 님이 강퇴되었습니다",
        "disconnect" => $"{Nickname} 님의 연결이 끊겨 방에서 나갔습니다",
        _ => $"{Nickname} 님이 나갔습니다"
    };
}

// 다른 사람이 영웅이나 히든 직업을 조합했다 (player_combined). Job은 직업 id (JobData.id)
public class RoomCombined
{
    public const string Hero = "hero", Hidden = "hidden";

    [JsonProperty("playerId")] public int PlayerId;
    [JsonProperty("grade")] public string Grade;
    [JsonProperty("job")] public string Job;
}

// 다른 사람에게 보여 줄 필드 한 장면. 기준: 통신 명세서 2.4
public class FieldInfo
{
    // 메시지가 4KB를 넘으면 서버가 연결을 끊는다.
    public const int MaxEnemies = 200;

    [JsonProperty("crystals")] public int Crystals;
    [JsonProperty("enemyCount")] public int EnemyCount;     // 한계 수에 들어가는 적
    [JsonProperty("jobs")] public List<JArray> Jobs = new List<JArray>(); // [배치 칸 번호, 직업 id]
    [JsonProperty("enemies")] public List<FieldEnemies> Enemies = new List<FieldEnemies>();
}

// 같은 종류의 적 묶음
public class FieldEnemies
{
    [JsonProperty("id")] public string Id;
    [JsonProperty("intruder", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Intruder;
    [JsonProperty("at")] public List<float[]> At = new List<float[]>(); // 한 마리마다 [길을 따라 온 거리, 남은 체력 %]
}
