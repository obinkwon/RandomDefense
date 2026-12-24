using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

// 멀티 서버와의 연결 하나와 지금 들어가 있는 방. 기준: gameServer/Planning/03_통신_명세서.md
// 처음 부를 때 스스로 만들어지고 씬이 바뀌어도 남는다. 화면은 이벤트를 듣고 Room을 읽어 그린다.
//   방 만들기: HTTP로 코드를 받은 뒤 그 코드로 바로 들어간다 (맨 처음 들어온 사람이 호스트).
//   들어가기: 웹소켓을 열고 join → 서버가 joined → 그 뒤로 방이 바뀔 때마다 room_state.
// await 뒤도 유니티 메인 스레드에서 이어지므로 이벤트 안에서 화면을 바로 바꿔도 된다. 그래서 ConfigureAwait(false)를 쓰지 않는다.
//   재접속: 게임 중에 끊기면 Room을 그대로 둔 채(IsReconnecting) 1, 2, 4, 8초, 그다음은 10초마다 rejoin을 보낸다. 되면 Joined가 다시 온다.
//     그사이 게임이 끝났으면(cannot_rejoin) 같은 코드로 새로 들어가고, 그것도 안 되면 Closed. 대기 중에 끊기면 바로 Closed.
public class RoomClient : MonoBehaviour
{
    private const int ProtocolVersion = 1;
    private const int ConnectSeconds = 10; // 연결해서 joined를 받을 때까지. 서버도 join을 10초만 기다린다
    private const int LeaveSeconds = 5;    // leave를 보낸 뒤 서버가 닫기를 기다리는 시간

    private const float KeepAliveSeconds = 5f; // 죽은 연결에는 이 신호가 실패해서 끊긴 것을 안다
    private static readonly float[] RetrySeconds = { 1f, 2f, 4f, 8f, 10f };

    private static RoomClient instance;

    public static RoomClient Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("RoomClient");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<RoomClient>();
#if UNITY_EDITOR
                // 브라우저(서버의 /preview)로 다른 사람 역할을 하는 동안에도 메시지를 처리한다. 이번 플레이에만 적용된다.
                Application.runInBackground = true;
#endif
            }
            return instance;
        }
    }

    // 웹소켓 하나. 나가고 바로 다른 방에 들어가도 섞이지 않게 연결마다 따로 둔다.
    private class Connection
    {
        public readonly ClientWebSocket socket = new ClientWebSocket();
        public readonly CancellationTokenSource cancel = new CancellationTokenSource();
        public readonly Queue<string> outbox = new Queue<string>();
        public bool sending;
        public bool joined; // joined를 받았다

        public Connection() => socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(KeepAliveSeconds);
    }

    private Connection current;
    private string myNickname, myTitle; // 다시 들어갈 때 쓴다
    private int retries;
    private float nextRetry;
    private float nextNetworkCheck;
    private NetworkReachability network; // 방에 들어왔을 때 쓰던 인터넷
    private string resumeCode; // 앱이 꺼졌다 켜져서 다시 들어가는 중인 방. 아니면 null
    private int attempt; // 방 만들기 응답을 기다리는 사이 취소했는지 확인하는 번호

    // 방에 들어갔거나 재접속했다. Room과 PlayerId가 채워져 있다.
    public event Action Joined;
    // 방 정보가 바뀌었다. 게임 시작과 끝도 이것으로 안다 (Room.Status).
    public event Action RoomChanged;
    public event Action<RoomLeft> PlayerLeft;
    public event Action<RoomCombined> PlayerCombined;
    // Watch로 고른 사람의 필드 (그 사람 번호, 필드). 1초마다 온다.
    public event Action<int, FieldInfo> FieldReceived;
    // 요청이 거절됐다 (오류 코드). 방에는 그대로 있다.
    public event Action<string> Rejected;
    // 방에 들어가지 못했거나, 강퇴당했거나, 끊겼다 (오류 코드). Leave로 스스로 나갈 때는 부르지 않는다.
    public event Action<string> Closed;

    // 들어가 있는 방. 없으면 null
    public RoomInfo Room { get; private set; }
    // Room을 받은 때 (Time.realtimeSinceStartup). 남은 시간을 여기부터 줄인다.
    public float RoomTime { get; private set; }
    public int PlayerId { get; private set; }
    // 게임 중 끊겼을 때 자리로 돌아오는 비밀값. 로그에 남기지 않는다.
    public string Token { get; private set; }
    // 누가 내 화면을 보고 있어 필드를 보내야 한다
    public bool FieldWanted { get; private set; }
    // 게임 중에 끊겨 다시 연결하는 중. Room은 끊기기 전의 것이고, 보내는 것은 모두 버린다.
    public bool IsReconnecting { get; private set; }
    // 방을 만들거나 들어가는 중
    public bool IsJoining { get; private set; }

    public RoomPlayer Me => Room?.Find(PlayerId);
    public bool IsHost => Room != null && Room.HostId == PlayerId;

    // ---------- 요청 ----------

    // 방을 만들고 바로 들어간다. 결과는 Joined나 Closed로 온다. title은 고른 칭호의 업적 id (없으면 빈 값).
    public void CreateRoom(DifficultyData difficulty, string nickname, string title)
    {
        Leave();
        IsJoining = true;
        StartCoroutine(RequestRoom(difficulty, nickname, title, attempt));
    }

    // 코드로 들어간다. 결과는 Joined나 Closed로 온다. 코드는 대문자와 숫자만 맞는 것으로 본다.
    public void Join(string code, string nickname, string title)
    {
        Leave();
        IsJoining = true;
        myNickname = nickname;
        myTitle = title;
        Connect("join", new { code, nickname, title });
    }

    // 앱이 꺼지기 전에 하던 게임으로 돌아간다. 결과는 Joined나 Closed로 온다. 그사이 게임이 끝났으면 대기방으로 들어간다.
    public void Resume(string code, string token, string nickname, string title)
    {
        Leave();
        IsJoining = true;
        myNickname = nickname;
        myTitle = title;
        resumeCode = code;
        Connect("rejoin", new { code, token });
    }

    private void Connect(string type, object data)
    {
        current = new Connection();
        Run(current, Message(type, data));
    }

    public void SetReady(bool ready) => Send("set_ready", new { ready });

    public void StartGame() => Send("start_game", new { });

    public void Kick(int playerId) => Send("kick", new { playerId });

    public void SetSpeed(bool fast) => Send("set_speed", new { speed = fast ? RoomGame.Fast : RoomGame.Slow });

    public void SetLife(int life) => Send("progress", new { life });

    // 영웅이나 히든 직업을 조합했다 (RoomCombined.Hero, Hidden)
    public void SendCombined(string grade, string job) => Send("combined", new { grade, job });

    // 다른 사람의 화면을 본다. 0이면 그만 본다.
    public void Watch(int playerId) => Send("watch", new { playerId });

    public void SendField(FieldInfo field) => Send("field", field);

    // 내 판이 끝났다. stage는 결과가 나온 스테이지
    public void Finish(bool cleared, int stage) => Send("finish", new { result = cleared ? RoomPlayer.Clear : RoomPlayer.Defeat, stage });

    // 지금부터 아무 조작도 하지 않으면 지는 때. 지지 않을 것 같으면 0, 0. 서버는 내가 끊긴 동안에만 쓴다.
    public void SendForecast(int stage, int leftMs) => Send("forecast", new { stage, leftMs });

    // 방에서 나간다. 만들거나 들어가는 중이면 그만둔다. 방에 없을 때 불러도 된다.
    public void Leave()
    {
        attempt++;
        Connection connection = current;
        bool joined = connection != null && connection.joined;
        Forget();
        if (connection == null)
            return;

        if (joined)
        {
            Enqueue(connection, Message("leave", new { }));
            connection.cancel.CancelAfter(TimeSpan.FromSeconds(LeaveSeconds));
        }
        else
        {
            connection.cancel.Cancel();
        }
    }

    // 방에 연결되어 있을 때만 보낸다.
    private void Send(string type, object data)
    {
        if (current != null && current.joined)
            Enqueue(current, Message(type, data));
    }

    // ---------- 재접속 ----------

    // 게임 중이면 지금 연결을 버리고 다시 연결한다. 연결이 살아 있는지 믿을 수 없을 때 부른다.
    public void Reconnect()
    {
        Connection old = current;
        if (old == null || !old.joined || !Room.IsPlaying)
            return;

        Lose();
        old.cancel.Cancel();
    }

    // 게임 중에 끊겼거나, 다시 연결하지 못했다. 잠시 뒤 Update가 다시 시도한다.
    private void Lose()
    {
        if (!IsReconnecting)
            retries = 0;
        current = null;
        FieldWanted = false;
        IsReconnecting = true;
        nextRetry = Time.realtimeSinceStartup + RetrySeconds[Mathf.Min(retries++, RetrySeconds.Length - 1)];
    }

    private void Update()
    {
        float now = Time.realtimeSinceStartup;
        if (IsReconnecting)
        {
            if (current == null && now >= nextRetry)
                Connect("rejoin", new { code = Room.Code, token = Token });
            return;
        }

        // 와이파이가 꺼지거나 데이터로 바뀌면 예전 연결은 죽지만 바로 오류가 나지 않는다.
        if (current == null || !current.joined || now < nextNetworkCheck)
            return;
        nextNetworkCheck = now + 1f;
        if (Application.internetReachability != network)
        {
            network = Application.internetReachability; // 대기 중이면 Reconnect가 아무것도 하지 않는다
            Reconnect();
        }
    }

    // 전화나 홈 버튼으로 앱이 멈추면 연결을 닫고, 돌아오면 바로 다시 연결한다.
    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            Reconnect();
        }
        else if (IsReconnecting)
        {
            retries = 0;
            nextRetry = 0f;
        }
    }

    // 테스트용: 플레이 중 Hierarchy의 RoomClient에서 컴포넌트 오른쪽 클릭. 다시 누를 때까지 끊어 둔다.
    [ContextMenu("연결 끊기 / 다시 연결")]
    private void ToggleConnection()
    {
        if (IsReconnecting)
        {
            nextRetry = 0f;
            return;
        }

        Reconnect();
        nextRetry = float.PositiveInfinity;
    }

    // ---------- 연결 ----------

    private IEnumerator RequestRoom(DifficultyData difficulty, string nickname, string title, int id)
    {
        if (!ServerConfig.IsSet)
        {
            Close(ServerError.CannotConnect);
            yield break;
        }

        // 난이도 에셋 이름(Easy, Normal, Hard)을 소문자로 바꾸면 서버의 값과 같다.
        string body = JsonConvert.SerializeObject(new { difficulty = difficulty.name.ToLowerInvariant() });
        using UnityWebRequest request = UnityWebRequest.Post(ServerConfig.RoomsUrl, body, "application/json");
        request.timeout = ConnectSeconds;
        yield return request.SendWebRequest();

        if (id != attempt)
            yield break; // 그사이 취소했다. 아무도 안 들어간 방은 서버가 1분 뒤에 지운다

        JObject reply = Parse(request.downloadHandler.text);
        if (request.result == UnityWebRequest.Result.Success && reply?["code"] != null)
            Join((string)reply["code"], nickname, title);
        else if (request.result == UnityWebRequest.Result.ConnectionError)
            Close(ServerError.CannotConnect);
        else
            Close((string)reply?.SelectToken("error.code") ?? "internal");
    }

    // 연결부터 닫힐 때까지. 방에서 나갔으면(current가 바뀌었으면) 닫힐 때까지 읽기만 한다.
    private async void Run(Connection connection, string first)
    {
        try
        {
            if (!ServerConfig.IsSet)
                throw new InvalidOperationException("서버 주소가 없습니다.");

            connection.cancel.CancelAfter(TimeSpan.FromSeconds(ConnectSeconds));
            await connection.socket.ConnectAsync(new Uri(ServerConfig.SocketUrl), connection.cancel.Token);
            Enqueue(connection, first);

            while (true)
            {
                string text = await Receive(connection);
                if (text == null)
                    break;
                if (connection == current)
                    Handle(connection, text);
            }
        }
        catch (Exception e)
        {
            // 스스로 취소한 것은 알릴 필요가 없다.
            if (connection == current && !IsReconnecting)
                Debug.LogWarning($"멀티 서버 연결이 끊겼습니다: {e.Message}");
        }

        if (connection == current)
        {
            if (Room != null && Room.IsPlaying)
                Lose();
            else
                Close(Room != null ? ServerError.Disconnected : ServerError.CannotConnect);
        }
        connection.cancel.Cancel(); // 보내던 것도 멈춘다
        connection.socket.Dispose();
    }

    // 메시지 하나를 끝까지 받는다. 서버가 닫았으면 null
    private static async Task<string> Receive(Connection connection)
    {
        byte[] buffer = new byte[4096];
        using MemoryStream message = new MemoryStream();
        while (true)
        {
            WebSocketReceiveResult part = await connection.socket.ReceiveAsync(new ArraySegment<byte>(buffer), connection.cancel.Token);
            if (part.MessageType == WebSocketMessageType.Close)
            {
                // 서버는 우리가 닫을 때까지 잠시 기다린다.
                await connection.socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", connection.cancel.Token);
                return null;
            }

            message.Write(buffer, 0, part.Count);
            if (part.EndOfMessage)
                return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
        }
    }

    // 웹소켓은 한 번에 하나만 보낼 수 있어 줄을 세운다.
    private static async void Enqueue(Connection connection, string text)
    {
        connection.outbox.Enqueue(text);
        if (connection.sending)
            return;

        connection.sending = true;
        try
        {
            while (connection.outbox.Count > 0)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(connection.outbox.Dequeue());
                await connection.socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, connection.cancel.Token);
            }
        }
        catch (Exception)
        {
            // 끊긴 것은 받는 쪽(Run)이 알아채고 처리한다.
        }
        connection.sending = false;
    }

    private static string Message(string type, object data)
    {
        return JsonConvert.SerializeObject(new { v = ProtocolVersion, type, data });
    }

    private static JObject Parse(string text)
    {
        try
        {
            return string.IsNullOrEmpty(text) ? null : JObject.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // ---------- 받은 메시지 ----------

    // 메시지 하나를 처리하다 난 오류로 연결까지 끊기지 않게 한다.
    private void Handle(Connection connection, string text)
    {
        try
        {
            JObject message = Parse(text);
            if (message?["data"] is JObject data)
                Handle(connection, (string)message["type"], data);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    private void Handle(Connection connection, string type, JObject data)
    {
        switch (type)
        {
            case "joined":
                connection.cancel.CancelAfter(Timeout.InfiniteTimeSpan); // 연결 제한 시간을 푼다
                connection.joined = true;
                network = Application.internetReachability;
                IsReconnecting = false;
                resumeCode = null;
                PlayerId = (int)data["playerId"];
                Token = (string)data["token"];
                SetRoom(data["room"].ToObject<RoomInfo>());
                IsJoining = false;
                Joined?.Invoke();
                break;
            case "room_state":
                SetRoom(data.ToObject<RoomInfo>());
                RoomChanged?.Invoke();
                break;
            case "player_left":
                PlayerLeft?.Invoke(data.ToObject<RoomLeft>());
                break;
            case "field_request":
                FieldWanted = (bool)data["on"];
                break;
            case "field":
                FieldReceived?.Invoke((int)data["playerId"], data["field"].ToObject<FieldInfo>());
                break;
            case "player_combined":
                PlayerCombined?.Invoke(data.ToObject<RoomCombined>());
                break;
            case "kicked":
                Close(ServerError.Kicked);
                break;
            case "error":
                string code = (string)data["code"];
                if (connection.joined)
                {
                    Rejected?.Invoke(code);
                }
                else if ((IsReconnecting || resumeCode != null) && code == "cannot_rejoin")
                {
                    // 그사이 게임이 끝났으면 방은 대기 중이다. 처음처럼 들어간다.
                    connection.cancel.CancelAfter(TimeSpan.FromSeconds(LeaveSeconds));
                    Connect("join", new { code = Room?.Code ?? resumeCode, nickname = myNickname, title = myTitle });
                }
                else if (IsReconnecting || resumeCode != null)
                {
                    Close(ServerError.Disconnected); // 탈락했거나 방이 없어졌다
                }
                else
                    Close(code); // 들어가지 못했다. 서버가 곧 연결을 닫는다
                break;
            // 모르는 메시지는 무시한다. 서버에 기능이 늘어도 예전 앱이 멈추지 않는다.
        }
    }

    private void SetRoom(RoomInfo room)
    {
        Room = room;
        RoomTime = Time.realtimeSinceStartup;
    }

    // 방에서 빠졌다고 화면에 알린다. 서버가 닫지 않아도 연결이 남지 않게 시간을 정해 둔다.
    private void Close(string code)
    {
        current?.cancel.CancelAfter(TimeSpan.FromSeconds(LeaveSeconds));
        Forget();
        Closed?.Invoke(code);
    }

    private void Forget()
    {
        current = null;
        Room = null;
        PlayerId = 0;
        Token = null;
        IsJoining = false;
        IsReconnecting = false;
        resumeCode = null;
        FieldWanted = false;
    }

    private void OnDestroy()
    {
        current?.cancel.Cancel();
        Forget();
        attempt++;
        if (instance == this)
            instance = null;
    }
}
