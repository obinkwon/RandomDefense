using UnityEngine;
using UnityEngine.SceneManagement;

// 멀티 게임 한 판을 서버와 맞춘다. 기준: gameServer/Planning/03_통신_명세서.md 2.3
//   서버 → 게임: 스테이지와 남은 시간(StageManager가 읽어 간다), 배속, 모두의 결과
//   게임 → 서버: 라이프가 바뀔 때, 내 판이 끝났을 때
// 전투와 승패는 싱글과 같은 코드가 기기에서 계산한다. 결과 화면은 MultiPanel이 그린다.
// 대기방(LobbyScreen)이 Open을 부르고 InGame 씬을 열면 GameManager가 붙이고, 씬을 떠나면 없어진다.
// ponytail: 재접속(rejoin)·예상 패배(forecast)·관전은 아직 없다. 끊기면 메인화면으로 돌아간다.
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
        client.RoomChanged += OnRoomChanged;
        client.PlayerLeft += OnPlayerLeft;
        client.Rejected += OnRejected;
        client.Closed += OnClosed;
    }

    private void Start()
    {
        // 씬을 여는 사이에 끊겼다.
        if (client.Room == null)
            OnClosed(ServerError.Disconnected);
    }

    private void OnDestroy()
    {
        client.RoomChanged -= OnRoomChanged;
        client.PlayerLeft -= OnPlayerLeft;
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
    public void GoRoom()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(LobbyScene);
    }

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
