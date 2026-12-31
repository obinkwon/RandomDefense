using System.Collections;
using Newtonsoft.Json.Linq;
using UnityEngine;

// 멀티 게임 한 판을 서버와 맞춘다. 기준: gameServer/Planning/03_통신_명세서.md 2.3
//   서버 → 게임: 스테이지와 남은 시간(StageManager가 읽어 간다), 배속, 모두의 결과
//   게임 → 서버: 라이프가 바뀔 때, 영웅·히든 조합을 했을 때, 내 판이 끝났을 때, 3초마다 예상 패배
// 전투와 승패는 싱글과 같은 코드가 기기에서 계산한다. 결과 화면은 MultiPanel, 다른 사람의 화면은 MultiView가 그린다.
// 대기방(LobbyScreen)이 Open을 부르고 InGame 씬을 열면 GameManager가 붙이고, 씬을 떠나면 없어진다.
// 끊기면 RoomClient가 다시 연결한다. 그동안 게임은 마지막 배속으로 계속되고 조작은 막힌다 (ReconnectPanel).
// 앱이 멈췄다 돌아오면 다시 연결한 뒤 씬을 새로 열고, 저장한 필드(MultiSave)를 서버의 지금 시점까지 돌려서 되돌린다.
// 앱이 꺼졌으면 MultiLobby가 저장한 것을 읽어 같은 길로 들어온다.
public class MultiGame : MonoBehaviour
{
    private const string LobbyScene = "Lobby";
    private const string GameScene = "InGame";
    private const int StagesAhead = 2;         // 예상 패배를 몇 스테이지 뒤까지 볼지. 서버가 돌아오기를 기다리는 만큼
    private const float ForecastSeconds = 3f;  // 필드를 저장하고 예상 패배를 보내는 간격 (실제 시간)

    // 다음에 열리는 InGame 씬에서 되돌릴 판. 없으면 null
    public static MultiSave Resume { get; set; }

    // 지금(또는 곧 열릴) InGame 씬이 멀티 게임인지
    public static bool IsOn { get; private set; }
    // 멀티 게임이 아니면 null
    public static MultiGame Instance { get; private set; }

    private static string notice; // 메인화면으로 돌아간 뒤 띄울 안내

    private RoomClient client;
    private const float OverdueSeconds = 3f; // 다음 스테이지 소식이 이만큼 늦으면 연결이 죽은 것으로 본다
    private int sentLife;
    private bool resultSent;
    private const float FieldSeconds = 1f; // 필드를 보내는 간격 (실제 시간)
    private float nextField;
    private float nextForecast;
    private MultiSave saved;    // 앱이 멈출 때의 필드
    private MultiSave restoring; // 이 씬에서 되돌릴 판. 되돌렸으면 null
    private RoomInfo before; // 바로 앞에 받은 방 정보. 다른 사람에게 바뀐 것이 있는지 견준다

    public RoomInfo Room => client.Room;
    public int PlayerId => client.PlayerId;
    // Room을 받은 때. 바뀌었으면 다시 그린다.
    public float RoomTime => client.RoomTime;
    // 끊겨서 다시 연결하는 중
    public static bool IsOffline => Instance != null && Instance.client.IsReconnecting;
    // 앱이 멈췄다 돌아와, 저장한 필드로 씬을 새로 열 때까지 스테이지를 세워 둔다.
    public bool IsFrozen { get; private set; }
    // 내 판이 끝났다
    public bool IsFinished { get; private set; }
    // 모두 끝났을 때의 방 정보. 그 전에는 null. 그 뒤에 누가 나가거나 준비해도 바뀌지 않는다.
    public RoomInfo Final { get; private set; }

    // 서버의 스테이지. 게임이 끝났으면 0
    public int Stage => Clock().stage;

    // 이 스테이지에 남은 게임 시간(초)
    public float StageLeft => Mathf.Max(0f, Clock().left);

    // 스테이지와 남은 게임 시간. 방 정보를 받은 때부터 배속만큼 줄인다. 서버의 소식이 늦으면 left가 0보다 작다.
    // 끊겨 있으면 서버 대신 여기서 다음 스테이지로 넘긴다. 돌아오면 서버의 값을 다시 쓴다.
    private (int stage, float left) Clock()
    {
        RoomGame game = client.Room?.Game;
        if (game == null)
            return (0, 0f);

        int stage = game.Stage;
        float left = game.StageLeftMs / 1000f - (Time.realtimeSinceStartup - client.RoomTime) * SpeedOf(game);
        while (client.IsReconnecting && left <= 0f && stage < game.MaxStage)
            left += StageManager.Instance.Table.SecondsOf(++stage);
        return (stage, left);
    }

    private static float SpeedOf(RoomGame game)
    {
        GameRules rules = GameManager.Instance.Rules;
        return game.Speed == RoomGame.Fast ? rules.fastSpeed : rules.slowSpeed;
    }

    // 배속은 플레이 중인 호스트만 바꾼다.
    public bool CanChangeSpeed => client.IsHost && !IsFinished && !client.IsReconnecting;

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
        restoring = Resume;
        Resume = null;
        if (restoring != null && client.Me != null)
        {
            sentLife = client.Me.Life;
            resultSent = !string.IsNullOrEmpty(client.Me.Result);
        }
        client.Joined += OnJoined;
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
        else if (!client.Room.IsPlaying)
            OnJoined();
        gameObject.AddComponent<MultiView>();
        gameObject.AddComponent<ReconnectPanel>();
    }

    private void OnDestroy()
    {
        client.Joined -= OnJoined;
        client.RoomChanged -= OnRoomChanged;
        client.PlayerLeft -= OnPlayerLeft;
        client.PlayerCombined -= OnPlayerCombined;
        client.Rejected -= OnRejected;
        client.Closed -= OnClosed;
        Instance = null;
        IsOn = Resume != null; // 되돌리려고 씬을 새로 여는 중이면 다음 씬도 멀티다
    }

    // 앱이 멈춘 동안에는 전투도 멈춘다. 돌아오면 멈추기 전의 필드를 놓친 시간만큼 돌려서 잇는다 (OnJoined).
    private void OnApplicationPause(bool paused)
    {
        if (!paused || IsFrozen || Final != null || client.Room == null || restoring != null || StageManager.Instance.CurrentStage == 0)
            return;

        saved = Capture();
        saved.Write();
        IsFrozen = GameManager.Instance.CurrentState == GameState.Playing;
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        if (client.Room == null || Final != null || IsFrozen || restoring != null)
            return;

        RoomGame info = client.Room.Game;
        if (info != null && game.IsFast != (info.Speed == RoomGame.Fast))
            game.SetFast(!game.IsFast);

        bool cleared = game.CurrentState == GameState.Cleared;
        if (cleared || game.CurrentState == GameState.GameOver)
            IsFinished = true;

        if (info != null && Time.realtimeSinceStartup >= nextForecast && StageManager.Instance.CurrentStage > 0)
        {
            nextForecast = Time.realtimeSinceStartup + ForecastSeconds;
            SaveAndForecast();
        }

        // 여기부터는 서버에 보내는 것이다. 끊겨 있으면 돌아온 뒤에 보낸다.
        if (info == null || client.IsReconnecting)
            return;

        if (info.Stage < info.MaxStage && Clock().left < -OverdueSeconds * SpeedOf(info))
        {
            client.Reconnect();
            return;
        }

        if (game.Life != sentLife)
        {
            sentLife = game.Life;
            client.SetLife(sentLife);
        }

        // 끊긴 사이 배속이 느려졌으면 기기의 스테이지가 서버보다 앞설 수 있다. 서버는 앞선 스테이지와 이른 클리어를 받지 않는다.
        if (IsFinished && !resultSent && (!cleared || info.Stage >= info.MaxStage))
        {
            resultSent = true;
            client.Finish(cleared, Mathf.Min(StageManager.Instance.CurrentStage, info.Stage));
        }

        if (client.FieldWanted && !IsFinished && Time.realtimeSinceStartup >= nextField)
        {
            nextField = Time.realtimeSinceStartup + FieldSeconds;
            client.SendField(CurrentField());
        }
    }

    // ---------- 저장과 예상 패배 ----------

    private MultiSave Capture()
    {
        MultiSave save = new MultiSave
        {
            code = client.Room.Code,
            token = client.Token,
            life = GameManager.Instance.Life,
            crystals = ManaCrystalManager.Instance.CurrentCrystals,
            upgrades = UpgradeManager.Instance.Capture()
        };
        StageManager.Instance.Capture(save);
        SummonManager.Instance.Capture(save);
        IntrusionManager.Instance.Capture(save);
        return save;
    }

    private void SaveAndForecast()
    {
        MultiSave save = Capture();
        save.Write();

        // 스테이지가 바뀌는 순간에는 서버와 어긋날 수 있다. 다음 차례에 보낸다.
        RoomGame info = client.Room.Game;
        if (IsFinished || client.IsReconnecting || info == null || info.Stage != save.stage)
            return;

        bool lost = FieldForecast.Run(save, Mathf.Min(save.stage + StagesAhead, info.MaxStage), 0f, out bool byBoss);
        // 마지막 스테이지 시간이 끝난 뒤의 패배는 남은 시간으로 나타낼 수 없어 보내지 않는다.
        if (lost && !byBoss && save.left <= 0f)
            lost = false;
        // 0은 보스 시간 초과라는 뜻이라 라이프가 다한 패배는 1 이상으로 보낸다.
        client.SendForecast(lost ? save.stage : 0, lost && !byBoss ? Mathf.Max(1, Mathf.FloorToInt(save.left * 1000f)) : 0);
    }

    // 되돌릴 판이 있으면 되돌리고 true (StageManager가 첫 Update에서 부른다. 다른 관리자의 Start가 모두 끝난 뒤다).
    public bool TryRestore()
    {
        if (restoring == null)
            return false;
        if (client.Me == null)
            return true; // 그사이 방에서 빠졌다. 곧 메인화면으로 간다 (Start)

        MultiSave save = restoring;
        restoring = null;
        UpgradeManager.Instance.Restore(save.upgrades);
        SummonManager.Instance.Restore(save);

        // 이미 결과가 나왔으면 서버를 따른다. 아니면 놓친 시간만큼 돌린다.
        RoomPlayer me = client.Me;
        bool byBoss = false, lost = me.Result == RoomPlayer.Defeat, cleared = me.Result == RoomPlayer.Clear;
        if (lost || cleared)
        {
            save.stage = me.Stage;
            save.life = me.Life;
        }
        else
        {
            int from = save.stage;
            (int stage, float left) = Clock();
            lost = FieldForecast.Run(save, stage, left, out byBoss);
            foreach (JobUnit unit in SummonManager.Instance.Occupants)
            {
                if (unit != null && unit.TryGetComponent(out JobAttack attack))
                    attack.HarvestPercent = JobAttack.Harvest(unit.JobData, attack.HarvestPercent, save.stage - from);
            }
        }

        ManaCrystalManager.Instance.Restore(save.crystals);
        GameManager.Instance.RestoreLife(save.life);
        IntrusionManager.Instance.Restore(save, StageManager.Instance.Restore(save));

        if (lost)
            Lose(byBoss);
        else if (cleared)
            GameManager.Instance.ClearGame();
        else
            GameMessage.Info("이어서 시작합니다");
        return true;
    }

    // 끊긴 사이에 졌다. 결과 화면 없이 바로 관전한다.
    private void Lose(bool byBoss)
    {
        GameManager.Instance.GameOver(byBoss);
        GameMessage.Info($"연결이 끊긴 사이 웨이브 {StageManager.Instance.CurrentStage}에서 패배했습니다");
        StartCoroutine(WatchSoon());
    }

    // MultiView가 내 판이 끝난 것을 알고 내 화면으로 돌려놓은 뒤에 연다.
    private IEnumerator WatchSoon()
    {
        yield return null;
        yield return null;
        MultiView.Instance.WatchFirst();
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
        {
            GameMessage.Info("배속은 호스트만 바꿀 수 있습니다");
            Sfx.Play(Sfx.Deny);
        }
    }

    // 방에 남은 채 대기방으로 돌아간다. MultiLobby가 방을 보고 대기방을 띄운다.
    public void GoRoom() => SceneFade.Load(LobbyScene);

    // 방에서도 나가고 메인화면으로 간다.
    public void Quit()
    {
        MultiSave.Delete();
        client.Leave();
        GoRoom();
    }

    // 재접속했다. 끊기기 직전에 보낸 것은 못 갔을 수 있으므로 서버가 아는 값과 다르면 다시 보낸다 (Update).
    private void OnJoined()
    {
        if (!client.Room.IsPlaying)
        {
            // 끊긴 사이 게임이 끝나 대기방으로 새로 들어왔다.
            MultiSave.Delete();
            notice = "게임이 끝나 대기방으로 돌아왔습니다";
            GoRoom();
            return;
        }

        before = client.Room;
        sentLife = client.Me.Life;
        resultSent = !string.IsNullOrEmpty(client.Me.Result);
        if (IsFrozen && !resultSent)
        {
            Resume = saved;
            SceneFade.Load(GameScene);
            return;
        }

        IsFrozen = false;
        if (client.Me.Result == RoomPlayer.Defeat && GameManager.Instance.CurrentState == GameState.Playing && restoring == null)
            Lose(false);
        else
            GameMessage.Info("다시 연결되었습니다");
    }

    private void OnRoomChanged()
    {
        if (Final == null && !client.Room.IsPlaying)
        {
            Final = client.Room;
            MultiSave.Delete();
        }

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
        MultiSave.Delete();
        notice = ServerError.Text(code);
        GoRoom();
    }
}
