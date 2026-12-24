using Newtonsoft.Json.Linq;
using UnityEngine;

// 멀티 게임 한 판을 서버와 맞춘다. 기준: gameServer/Planning/03_통신_명세서.md 2.3
//   서버 → 게임: 스테이지와 남은 시간(StageManager가 읽어 간다), 배속, 모두의 결과
//   게임 → 서버: 라이프가 바뀔 때, 영웅·히든 조합을 했을 때, 내 판이 끝났을 때
// 전투와 승패는 싱글과 같은 코드가 기기에서 계산한다. 결과 화면은 MultiPanel, 다른 사람의 화면은 MultiView가 그린다.
// 대기방(LobbyScreen)이 Open을 부르고 InGame 씬을 열면 GameManager가 붙이고, 씬을 떠나면 없어진다.
// ponytail: 재접속(rejoin)·예상 패배(forecast)는 아직 없다. 끊기면 메인화면으로 돌아간다.
public class MultiGame : MonoBehaviour
{
    private const string LobbyScene = "Lobby";

    // 지금(또는 곧 열릴) InGame 씬이 멀티 게임인지
    public static bool IsOn { get; private set; }
    // 멀티 게임이 아니면 null
    public static MultiGame Instance { get; private set; }

    private static string notice; // 메인화면으로 돌아간 뒤 띄울 안내

    private RoomClient client;
    private int sentLife;
    private const float FieldSeconds = 1f; // 필드를 보내는 간격 (실제 시간)
    private float nextField;
    private RoomInfo before; // 바로 앞에 받은 방 정보. 다른 사람에게 바뀐 것이 있는지 견준다

    public RoomInfo Room => client.Room;
    public int PlayerId => client.PlayerId;
    // Room을 받은 때. 바뀌었으면 다시 그린다.
    public float RoomTime => client.RoomTime;
    // 내 결과를 서버에 보냈다
    public bool IsFinished { get; private set; }
    // 모두 끝났을 때의 방 정보. 그 전에는 null. 그 뒤에 누가 나가거나 준비해도 바뀌지 않는다.
    public RoomInfo Final { get; private set; }

    // 서버의 스테이지. 게임이 끝났거나 연결이 끊겼으면 0
    public int Stage => client.Room?.Game?.Stage ?? 0;

    // 이 스테이지에 남은 게임 시간(초). 방 정보를 받은 때부터 배속만큼 줄인다.
    public float StageLeft
    {
        get
        {
            RoomGame game = client.Room?.Game;
            if (game == null)
                return 0f;

            GameRules rules = GameManager.Instance.Rules;
            float speed = game.Speed == RoomGame.Fast ? rules.fastSpeed : rules.slowSpeed;
            return Mathf.Max(0f, game.StageLeftMs / 1000f - (Time.realtimeSinceStartup - client.RoomTime) * speed);
        }
    }

    // 배속은 플레이 중인 호스트만 바꾼다.
    public bool CanChangeSpeed => client.IsHost && !IsFinished;

    // 나 말고 모두 결과가 나왔다. 내가 마지막이면 기다리는 화면 없이 바로 최종 결과를 본다.
    public bool OthersDone => client.Room == null
        || !client.Room.Players.Exists(player => player.Id != client.PlayerId && string.IsNullOrEmpty(player.Result));

    // InGame 씬을 열기 전에 부른다.
    public static void Open() => IsOn = true;

    // 메인화면이 밝아진 뒤에 부른다.
    public static void ShowNotice()
    {
        if (notice != null)
            GameMessage.Info(notice);
        notice = null;
    }

    private void Awake()
    {
        Instance = this;
        sentLife = GameManager.Instance.Life;

        client = RoomClient.Instance;
        before = client.Room;
        client.RoomChanged += OnRoomChanged;
        client.PlayerLeft += OnPlayerLeft;
        client.PlayerCombined += OnPlayerCombined;
        client.Rejected += OnRejected;
        client.Closed += OnClosed;
    }

    private void Start()
    {
        // 씬을 여는 사이에 끊겼다.
        if (client.Room == null)
            OnClosed(ServerError.Disconnected);
        gameObject.AddComponent<MultiView>();
    }

    private void OnDestroy()
    {
        client.RoomChanged -= OnRoomChanged;
        client.PlayerLeft -= OnPlayerLeft;
        client.PlayerCombined -= OnPlayerCombined;
        client.Rejected -= OnRejected;
        client.Closed -= OnClosed;
        Instance = null;
        IsOn = false;
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        if (client.Room == null || Final != null)
            return;

        RoomGame info = client.Room.Game;
        if (info != null && game.IsFast != (info.Speed == RoomGame.Fast))
            game.SetFast(!game.IsFast);

        if (game.Life != sentLife)
        {
            sentLife = game.Life;
            client.SetLife(sentLife);
        }

        bool cleared = game.CurrentState == GameState.Cleared;
        if (!IsFinished && (cleared || game.CurrentState == GameState.GameOver))
        {
            IsFinished = true;
            client.Finish(cleared, StageManager.Instance.CurrentStage);
        }

        if (client.FieldWanted && !IsFinished && Time.realtimeSinceStartup >= nextField)
        {
            nextField = Time.realtimeSinceStartup + FieldSeconds;
            client.SendField(CurrentField());
        }
    }

    // 지금 내 필드. 나를 보는 사람에게 보낸다.
    private static FieldInfo CurrentField()
    {
        FieldInfo field = new FieldInfo
        {
            Crystals = ManaCrystalManager.Instance.CurrentCrystals,
            EnemyCount = StageManager.Instance.CountTowardLimit()
        };
        foreach (JobUnit unit in SummonManager.Instance.Occupants)
        {
            if (unit != null)
                field.Jobs.Add(new JArray(unit.SlotIndex, unit.JobData.id));
        }

        int count = 0;
        foreach (Enemy enemy in Enemy.Alive)
        {
            if (!enemy.IsAlive)
                continue;
            if (++count > FieldInfo.MaxEnemies)
                break;

            FieldEnemies group = field.Enemies.Find(g => g.Id == enemy.Data.id && g.Intruder == enemy.IsIntruder);
            if (group == null)
            {
                group = new FieldEnemies { Id = enemy.Data.id, Intruder = enemy.IsIntruder };
                field.Enemies.Add(group);
            }
            group.At.Add(new[] { Mathf.Round(enemy.PathDistance * 10f) / 10f, Mathf.Ceil(enemy.CurrentHp / enemy.MaxHp * 100f) });
        }

        return field;
    }

    // 배속 버튼. 실제 배속은 서버의 답을 받고 모두 함께 바뀐다.
    public void PressSpeed()
    {
        if (CanChangeSpeed)
            client.SetSpeed(!GameManager.Instance.IsFast);
        else
            GameMessage.Info("배속은 호스트만 바꿀 수 있습니다");
    }

    // 방에 남은 채 대기방으로 돌아간다. MultiLobby가 방을 보고 대기방을 띄운다.
    public void GoRoom() => SceneFade.Load(LobbyScene);

    // 방에서도 나가고 메인화면으로 간다.
    public void Quit()
    {
        client.Leave();
        GoRoom();
    }

    private void OnRoomChanged()
    {
        if (Final == null && !client.Room.IsPlaying)
            Final = client.Room;

        // 내 판이 끝나면 MultiPanel이 모두의 상황을 보여주므로 알리지 않는다.
        if (Final == null && !IsFinished)
            NoticeOthers();
        before = client.Room;
    }

    // 다른 사람의 라이프가 줄었거나 졌으면 알린다. 클리어는 알리지 않는다. 내 안내를 덮지 않게 차례로 띄운다.
    private void NoticeOthers()
    {
        foreach (RoomPlayer player in client.Room.Players)
        {
            RoomPlayer old = before?.Find(player.Id);
            if (old == null || player.Id == client.PlayerId)
                continue;

            string playerName = client.Room.NameOf(player);
            if (player.Result == RoomPlayer.Defeat && old.Result != RoomPlayer.Defeat)
                GameMessage.InfoLater($"{playerName} 님 패배");
            else if (player.Life < old.Life && player.Life > 0 && MultiView.Target != player.Id) // 0이면 곧 패배 알림이 온다. 보고 있는 사람은 화면에 보인다
                GameMessage.InfoLater($"{playerName} 님 라이프 {player.Life}");
        }
    }

    // 내가 조합했다 (SummonManager.Combine). 영웅과 히든만 다른 사람에게 알린다.
    public void OnCombined(JobData job)
    {
        if (job.grade == JobGrade.Hero)
            client.SendCombined(RoomCombined.Hero, job.id);
        else if (job.grade == JobGrade.Hidden)
            client.SendCombined(RoomCombined.Hidden, job.id);
    }

    private void OnPlayerCombined(RoomCombined combined)
    {
        RoomPlayer player = client.Room?.Find(combined.PlayerId);
        if (player == null || IsFinished)
            return;

        string grade = combined.Grade == RoomCombined.Hidden ? "히든" : "영웅";
        // 모르는 직업이면 등급만 알린다.
        CombinationTable.Recipe recipe = System.Array.Find(SummonManager.Instance.Combinations.recipes, r => r.result != null && r.result.id == combined.Job);
        GameMessage.InfoLater($"{client.Room.NameOf(player)} 님 {grade} 조합 성공! {recipe?.result.jobName}");
    }

    private void OnPlayerLeft(RoomLeft left) => GameMessage.Info(left.Message);

    private void OnRejected(string code) => GameMessage.Info(ServerError.Text(code));

    // 끊겼거나 강퇴당했다.
    private void OnClosed(string code)
    {
        notice = ServerError.Text(code);
        GoRoom();
    }
}
