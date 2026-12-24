using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 멀티 게임의 결과 화면. 싱글의 ResultPanel 대신 뜬다. 기준: gameServer/Planning/03_통신_명세서.md 2.3 "결과가 나온 뒤의 화면"
//   내 판만 끝났을 때: 클리어나 게임 오버와 다른 사람의 진행 상황. 모두 끝날 때까지 기다리거나 나간다.
//     졌으면 "관전하기"로 다른 사람의 화면을 볼 수 있고(MultiView), 보는 동안 이 창은 숨는다.
//   모두 끝났을 때: 모두의 결과. 10초 동안 누르지 않으면 대기방으로 간다.
// 이 오브젝트는 켜 둔 채 두고, 안의 window만 켜고 끈다. 창은 HudSetup이 깐다.
public class MultiPanel : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public GameObject root;
        public TMP_Text nameText;
        public TMP_Text stateText;
    }

    private const float RoomSeconds = 10f;
    private const float ButtonX = 148f; // 버튼이 두 개일 때 가운데에서 떨어진 거리 (HudSetup과 같다)

    [SerializeField] private GameObject window;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Row[] rows;
    [Tooltip("모두 끝났으면 대기방으로, 내 판만 졌으면 관전하기")]
    [SerializeField] private Button roomButton;
    [SerializeField] private TMP_Text roomLabel;
    [SerializeField] private Button homeButton;
    [SerializeField] private TMP_Text homeLabel;
    [Tooltip("다른 사람 화면 보기의 < > 버튼 그림 (MultiView가 쓴다)")]
    [SerializeField] private Sprite prevSprite;
    [SerializeField] private Sprite nextSprite;

    private static readonly Color ClearColor = new Color32(0xff, 0xe2, 0xa8, 0xff);
    private static readonly Color DefeatColor = new Color32(0xff, 0x8a, 0x7a, 0xff);

    private bool finalShown;
    private float drawnTime = -1f; // 마지막으로 그린 방 정보를 받은 때
    private float leaveAt;
    private int shownSeconds;

    // MultiView가 같은 모양의 버튼을 만들 때 본뜬다.
    public Button ButtonTemplate => homeButton;
    public Sprite PrevSprite => prevSprite;
    public Sprite NextSprite => nextSprite;

    private void Awake()
    {
        window.SetActive(false);
        roomButton.onClick.AddListener(PressRoom);
        homeButton.onClick.AddListener(() => MultiGame.Instance.Quit());
    }

    private void PressRoom()
    {
        if (finalShown)
            MultiGame.Instance.GoRoom();
        else
            MultiView.Instance.WatchFirst();
    }

    private void Update()
    {
        MultiGame multi = MultiGame.Instance;
        if (multi == null)
            return;

        if (finalShown)
            CountDown(multi);
        else if (multi.Final != null)
            ShowFinal(multi);
        else if (MultiView.IsViewing)
        {
            window.SetActive(false);
            drawnTime = -1f; // 돌아오면 다시 그린다
        }
        else if (multi.IsFinished && multi.Room != null && !multi.OthersDone && drawnTime != multi.RoomTime)
            ShowWaiting(multi);
    }

    private void ShowWaiting(MultiGame multi)
    {
        drawnTime = multi.RoomTime;
        GameManager game = GameManager.Instance;
        bool cleared = game.CurrentState == GameState.Cleared;
        titleText.text = cleared ? "클리어" : "게임 오버";
        titleText.color = cleared ? ClearColor : DefeatColor;
        messageText.text = "다른 사람을 기다리는 중";
        homeLabel.text = cleared ? "나가기" : "메인 화면으로";
        roomLabel.text = "관전하기";
        Open(multi.Room, multi.PlayerId, !cleared);
    }

    private void ShowFinal(MultiGame multi)
    {
        finalShown = true;
        leaveAt = Time.realtimeSinceStartup + RoomSeconds;
        titleText.text = "게임 결과";
        titleText.color = ClearColor;
        messageText.text = $"난이도  {StageManager.Instance.DifficultyName}";
        homeLabel.text = "메인 화면으로";
        Open(multi.Final, multi.PlayerId, true);
        CountDown(multi);
    }

    private void CountDown(MultiGame multi)
    {
        int seconds = Mathf.CeilToInt(leaveAt - Time.realtimeSinceStartup);
        if (seconds <= 0)
        {
            enabled = false; // 씬이 바뀔 때까지 다시 부르지 않는다
            multi.GoRoom();
            return;
        }

        if (seconds == shownSeconds)
            return;

        shownSeconds = seconds;
        roomLabel.text = $"대기방으로 ({seconds})";
    }

    private void Open(RoomInfo room, int myId, bool showRoomButton)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            RoomPlayer player = i < room.Players.Count ? room.Players[i] : null;
            rows[i].root.SetActive(player != null);
            if (player == null)
                continue;

            string playerName = room.NameOf(player);
            rows[i].nameText.text = player.Id == myId ? $"<color=#ffe2a8><b>{playerName}</b></color>" : playerName;
            rows[i].stateText.text = StateOf(player);
        }

        roomButton.gameObject.SetActive(showRoomButton);
        RectTransform home = (RectTransform)homeButton.transform;
        home.anchoredPosition = new Vector2(showRoomButton ? ButtonX : 0f, home.anchoredPosition.y);

        if (window.activeSelf)
            return;

        // 고른 직업이 있으면 풀어 둔다 (가린 뒤에도 유닛 옆 버튼이 남지 않게).
        if (SummonManager.Instance != null)
            SummonManager.Instance.ClearSelection();
        window.SetActive(true);
    }

    private static string StateOf(RoomPlayer player)
    {
        if (player.Result == RoomPlayer.Clear)
            return "<color=#7dff8a>클리어</color>";
        if (player.Result == RoomPlayer.Defeat)
            return $"<color=#ff8a7a>패배</color>  웨이브 {player.Stage}";
        if (!player.Connected)
            return "<color=#d9c7a8>연결 끊김</color>";
        return $"웨이브 {player.Stage}  라이프 {player.Life}";
    }
}
