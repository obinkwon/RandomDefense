using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 메인화면의 멀티 부분: 코드 입력 창, 들어가는 중 창, 대기방 (F-35, F-36). 시안: Design/Preview/multi-lobby-preview.html
// 방 만들기·코드 입력 버튼을 보이고 숨기는 것과 난이도 고르기는 LobbyScreen이 하고, 고른 난이도를 CreateRoom으로 넘긴다.
// 게임이 시작되면 GameStarted로 LobbyScreen에 알려 InGame 씬을 열고, 게임이 끝나 돌아오면 있던 방의 대기방을 바로 띄운다.
// 방 정보는 RoomClient가 들고 있고, 여기서는 바뀔 때마다 통째로 다시 그린다.
// 화면 구성은 Editor/LobbySetup.cs가 만든다.
public class MultiLobby : MonoBehaviour
{
    // 참가자 한 칸
    [System.Serializable]
    public class Seat
    {
        public CanvasGroup group;
        [Tooltip("이름과 칭호 한 줄. 자리가 모자라면 끝(칭호)부터 줄어든다")]
        public TMP_Text nameLine;
        [Tooltip("내 칸에만 보이는 '나'")]
        public GameObject meMark;
        public TMP_Text state;
        public Button kick;
        [System.NonSerialized] public RoomPlayer player; // 빈 자리면 null
    }

    private const int CodeLength = 6;
    private const float KeyboardLift = 250f; // 휴대폰 키보드에 가리지 않게 창을 올리는 높이. 닉네임 창과 같은 자리
    private const float LockedAlpha = 0.5f;
    private static readonly Color DarkFrame = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Tooltip("대기방이 떠 있는 동안 숨기는 메인화면 버튼들")]
    [SerializeField] private GameObject menu;
    [SerializeField] private DifficultyData[] difficulties;

    [Header("코드 입력 창")]
    [SerializeField] private Button codeButton;
    [SerializeField] private LobbyScreen.Window codeWindow;
    [SerializeField] private RectTransform codePanel;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private Button codeEnter;

    [Header("들어가는 중 창")]
    [SerializeField] private GameObject waitWindow;
    [SerializeField] private TMP_Text waitText;
    [SerializeField] private Button waitCancel;

    [Header("대기방")]
    [SerializeField] private GameObject room;
    [SerializeField] private TMP_Text roomDifficulty;
    [SerializeField] private TMP_Text roomCode;
    [SerializeField] private TMP_Text roomStatus;
    [SerializeField] private Button copyButton;
    [SerializeField] private Button leaveButton;
    [Tooltip("호스트는 게임 시작, 나머지는 준비")]
    [SerializeField] private Button mainButton;
    [SerializeField] private CanvasGroup mainGroup;
    [SerializeField] private TMP_Text mainLabel;
    [SerializeField] private Seat[] seats;

    private const float RetrySeconds = 2f; // 하던 게임으로 돌아가려는데 서버에 닿지 않을 때

    private RoomClient client;
    private MultiSave resume; // 앱이 꺼지기 전에 하던 판. 돌아가는 중이 아니면 null

    // 호스트가 게임을 시작했다. 방의 난이도를 넘긴다.
    public event System.Action<DifficultyData> GameStarted;

    // 화면이 검을 때 미리 만들어 둘 글자 (LobbyScreen.PrepareFont)
    public string Letters
    {
        get
        {
            StringBuilder letters = new StringBuilder("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789#/()… 난이도 : 방 코드를 친구에게 알려 주세요 준비를 기다리는 중 모두 준비했습니다 호스트가 시작하기를 완료 취소 게임 시작 빈 자리 방을 만드는 중 방에 들어가는 중 복사했습니다 님이 나갔습니다 하던 게임에 다시 돌아왔습니다");
            foreach (GameObject hidden in new[] { codeWindow.root, waitWindow, room })
                foreach (TMP_Text text in hidden.GetComponentsInChildren<TMP_Text>(true))
                    letters.Append(text.text);
            return letters.ToString();
        }
    }

    private void Start()
    {
        LobbyScreen.SetUpWindow(codeWindow);
        waitWindow.SetActive(false);
        room.SetActive(false);

        codeButton.onClick.AddListener(OpenCode);
        codeInput.onValidateInput = (text, index, letter) => CodeLetter(letter);
        codeInput.textComponent.fontStyle |= FontStyles.UpperCase;
        codeInput.onSubmit.AddListener(_ => EnterCode());
        codeEnter.onClick.AddListener(EnterCode);
        waitCancel.onClick.AddListener(CancelWait);
        copyButton.onClick.AddListener(CopyCode);
        leaveButton.onClick.AddListener(LeaveRoom);
        mainButton.onClick.AddListener(PressMain);
        foreach (Seat seat in seats)
            seat.kick.onClick.AddListener(() => Kick(seat));

        client = RoomClient.Instance;
        client.Joined += OnJoined;
        client.RoomChanged += OnRoomChanged;
        client.PlayerLeft += OnPlayerLeft;
        client.Rejected += OnRejected;
        client.Closed += OnClosed;

        if (client.Room != null)
            ShowRoom(true); // 게임이 끝나고 돌아왔다
        else if (ServerConfig.IsSet)
            TryResume();
    }

    private void OnDestroy()
    {
        // RoomClient는 씬이 바뀌어도 남으므로 꼭 뗀다. 없어진 뒤에 새로 만들지 않게 Instance는 쓰지 않는다.
        if (client is null)
            return;

        client.Joined -= OnJoined;
        client.RoomChanged -= OnRoomChanged;
        client.PlayerLeft -= OnPlayerLeft;
        client.Rejected -= OnRejected;
        client.Closed -= OnClosed;
    }

    private void Update()
    {
        // 한 번 올리면 창을 닫을 때까지 그대로 둔다. 버튼을 누르는 순간 키보드가 내려가며 창이 움직이면 눌리지 않는다.
        if (codeWindow.root.activeSelf && TouchScreenKeyboard.visible)
            codePanel.anchoredPosition = new Vector2(0f, KeyboardLift);

        // 화면이 밝아지는 중에는 게임을 열지 못하므로 열릴 때까지 알린다. LobbyScreen이 한 번만 연다.
        if (client.Room != null && client.Room.IsPlaying)
            GameStarted?.Invoke(RoomDifficulty);

        if (room.activeSelf)
            ShowKickButtons();
    }

    // ---------- 들어가기 ----------

    public void CreateRoom(DifficultyData difficulty)
    {
        ShowWait("방을 만드는 중");
        client.CreateRoom(difficulty, PlayerProfile.Nickname, MyTitle);
    }

    private static string MyTitle => Records.Title?.id ?? "";

    private void OpenCode()
    {
        codeInput.text = "";
        codePanel.anchoredPosition = Vector2.zero;
        codeWindow.root.SetActive(true);
    }

    // 영문·숫자가 아니면 받지 않는다. 여기서 대문자로 바꾸면 휴대폰 키보드에 글자를 되써서 입력이 꼬이므로, 대문자는 보이기만 하고 보낼 때 바꾼다.
    private static char CodeLetter(char letter)
    {
        return letter >= 'A' && letter <= 'Z' || letter >= 'a' && letter <= 'z' || letter >= '0' && letter <= '9' ? letter : '\0';
    }

    private void EnterCode()
    {
        if (client.IsJoining || client.Room != null)
            return;

        if (codeInput.text.Length < CodeLength)
        {
            GameMessage.Info($"방 코드 {CodeLength}자리를 모두 적어 주세요");
            return;
        }

        ShowWait("방에 들어가는 중");
        client.Join(codeInput.text.ToUpperInvariant(), PlayerProfile.Nickname, MyTitle);
    }

    private void ShowWait(string text)
    {
        waitText.text = text;
        waitWindow.SetActive(true);
    }

    // 앱이 꺼지기 전에 하던 판이 있으면 자리로 돌아간다.
    private void TryResume()
    {
        bool again = resume != null;
        resume = MultiSave.Load();
        if (resume == null)
        {
            waitWindow.SetActive(false);
            if (again)
                GameMessage.Info(ServerError.Text(ServerError.Disconnected)); // 너무 늦었다
            return;
        }

        ShowWait("하던 게임에 다시 들어가는 중");
        client.Resume(resume.code, resume.token, PlayerProfile.Nickname, MyTitle);
    }

    private IEnumerator RetryResume()
    {
        yield return new WaitForSecondsRealtime(RetrySeconds);
        if (resume != null)
            TryResume();
    }

    private void StopResume()
    {
        if (resume == null)
            return;

        resume = null;
        MultiGame.Resume = null;
        MultiSave.Delete();
    }

    private void CancelWait()
    {
        StopResume();
        client.Leave();
        waitWindow.SetActive(false);
    }

    // ---------- 서버에서 온 것 ----------

    private void OnJoined()
    {
        if (client.Room.IsPlaying)
        {
            MultiGame.Resume = resume; // 하던 판으로 돌아왔다. Update가 게임을 연다
            return;
        }

        if (resume != null)
            GameMessage.Info("게임이 끝나 대기방으로 돌아왔습니다");
        StopResume();
        waitWindow.SetActive(false);
        codeWindow.root.SetActive(false);
        ShowRoom(true);
    }

    private void OnRoomChanged()
    {
        Draw(); // 게임이 시작됐으면 Update가 연다
    }

    private void OnPlayerLeft(RoomLeft left) => GameMessage.Info(left.Message);

    private void OnRejected(string code) => GameMessage.Info(ServerError.Text(code));

    // 들어가지 못했을 때는 코드 창을 그대로 둔다. 코드를 고쳐 다시 넣을 수 있다.
    private void OnClosed(string code)
    {
        if (resume != null && code == ServerError.CannotConnect)
        {
            StartCoroutine(RetryResume());
            return;
        }

        StopResume();
        waitWindow.SetActive(false);
        ShowRoom(false);
        GameMessage.Info(ServerError.Text(code));
    }

    // ---------- 대기방 ----------

    private void ShowRoom(bool on)
    {
        menu.SetActive(!on);
        room.SetActive(on);
        if (on)
            Draw();
    }

    private DifficultyData RoomDifficulty => System.Array.Find(difficulties, d => d.name.ToLowerInvariant() == client.Room.Difficulty);

    private void Draw()
    {
        RoomInfo info = client.Room;
        DifficultyData difficulty = RoomDifficulty;
        roomDifficulty.text = $"난이도 : {(difficulty != null ? difficulty.displayName : info.Difficulty)}";
        roomCode.text = info.Code;

        for (int i = 0; i < seats.Length; i++)
            DrawSeat(seats[i], i < info.Players.Count ? info.Players[i] : null);
        ShowKickButtons();

        int guests = info.Players.Count - 1;
        int ready = ReadyCount();
        if (guests == 0)
            roomStatus.text = "방 코드를 친구에게 알려 주세요";
        else if (ready < guests)
            roomStatus.text = $"준비를 기다리는 중 ({ready}/{guests})";
        else
            roomStatus.text = client.IsHost ? "모두 준비했습니다" : "호스트가 시작하기를 기다리는 중";

        bool iAmReady = client.Me.Ready;
        mainLabel.text = client.IsHost ? "게임 시작" : iAmReady ? "준비 취소" : "준비";
        mainButton.image.color = iAmReady ? DarkFrame : Color.white;
        // 시작할 수 없을 때도 누를 수는 있다. 누르면 까닭을 알려 준다.
        mainGroup.alpha = client.IsHost && (guests == 0 || ready < guests) ? LockedAlpha : 1f;
    }

    private void DrawSeat(Seat seat, RoomPlayer player)
    {
        seat.player = player;
        seat.group.alpha = player != null ? 1f : LockedAlpha;
        bool me = player != null && player.Id == client.PlayerId;
        seat.meMark.SetActive(me);

        // 호스트에게는 오른쪽에 강퇴 버튼 자리를 비운다. 상태 글자는 버튼 왼쪽으로 옮긴다.
        RectTransform nameRect = seat.nameLine.rectTransform;
        nameRect.offsetMax = new Vector2(client.IsHost ? -257f : -150f, nameRect.offsetMax.y);
        nameRect.anchoredPosition = new Vector2(nameRect.anchoredPosition.x, me ? 16f : 0f);
        seat.state.rectTransform.anchoredPosition = new Vector2(client.IsHost ? -142f : -32f, 0f);

        if (player == null)
        {
            seat.nameLine.text = "<color=#d9c7a8>빈 자리</color>";
            seat.state.text = "";
            return;
        }

        string line = $"<b>{client.Room.NameOf(player)}</b>";
        if (me)
            line = $"<color=#ffe2a8>{line}</color>";
        string title = Records.TitleOf(player.Title);
        seat.nameLine.text = title.Length > 0 ? $"{line}  <size=20><color=#f2c230>{title}</color></size>" : line;

        if (player.Id == client.Room.HostId)
            seat.state.text = "<color=#f2c230>호스트</color>";
        else
            seat.state.text = player.Ready ? "<color=#7dff8a>준비 완료</color>" : "<color=#d9c7a8>준비 중</color>";
    }

    // 강퇴: 호스트에게만, 들어온 지 10초가 지난 사람 옆에. 남은 시간은 방 정보를 받은 때부터 직접 줄인다.
    private void ShowKickButtons()
    {
        float passedMs = (Time.realtimeSinceStartup - client.RoomTime) * 1000f;
        foreach (Seat seat in seats)
        {
            bool canKick = client.IsHost && seat.player != null && seat.player.Id != client.PlayerId && passedMs >= seat.player.KickAfterMs;
            if (seat.kick.gameObject.activeSelf != canKick)
                seat.kick.gameObject.SetActive(canKick);
        }
    }

    private int ReadyCount()
    {
        int count = 0;
        foreach (RoomPlayer player in client.Room.Players)
        {
            if (player.Id != client.Room.HostId && player.Ready)
                count++;
        }

        return count;
    }

    private void Kick(Seat seat)
    {
        if (seat.player != null)
            client.Kick(seat.player.Id);
    }

    private void CopyCode()
    {
        GUIUtility.systemCopyBuffer = client.Room.Code;
        GameMessage.Info("방 코드를 복사했습니다");
    }

    private void LeaveRoom()
    {
        client.Leave();
        ShowRoom(false);
    }

    private void PressMain()
    {
        if (!client.IsHost)
        {
            client.SetReady(!client.Me.Ready);
            return;
        }

        int guests = client.Room.Players.Count - 1;
        if (guests == 0)
            GameMessage.Info(ServerError.Text("not_enough_players"));
        else if (ReadyCount() < guests)
            GameMessage.Info(ServerError.Text("not_ready"));
        else
            client.StartGame();
    }
}
