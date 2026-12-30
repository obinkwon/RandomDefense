using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 메인화면 (Lobby 씬): 홈 화면(타이틀)과 게임 사이 (F-01, F-02).
// "게임 시작"을 누르면 그 자리에 난이도 버튼 3개가 한 줄로 나오고, 난이도를 누르면 로딩 화면(LoadingScreen)을 거쳐 InGame 씬을 연다. 모드는 소환문 위 "모드 변경"으로 연다.
// 멀티를 고르면 배경이 소환 제단으로 바뀌고, 게임 시작 자리에 방 만들기와 코드 입력이 나온다. 그 뒤와 대기방은 MultiLobby가 맡는다.
// 증강(Planning/09_증강_모드_명세서.md)은 배경이 세 갈래 차원문으로 바뀐다. 규칙을 아직 만들지 않아서 모드는 고를 수 있지만 게임 시작은 막아 둔다.
// 무한 방어(F-63)는 자리를 증강에 내주어 지금은 고를 수 없다. 난이도는 체력 배율만 바꾸고, 난이도 버튼에도 웨이브 수 대신 체력 배율이 나온다.
// 오늘의 차원문(F-64)은 배경이 천문대로 바뀌고, 게임 시작 위에 오늘의 규칙과 기록이 나온다. 난이도 없이 바로 시작한다.
// 닉네임 변경은 창으로 뜬다. 업적·기록·친구 추가는 아직 막아 두어서 누르면 준비 중 안내만 뜬다.
// 화면 구성은 Editor/LobbySetup.cs가 만든다 (메뉴 RandomDefense/메인화면 씬 만들기). 내용은 Records와 PlayerProfile에서 읽는다.
public class LobbyScreen : MonoBehaviour
{
    // 어두운 막(누르면 닫힘)과 닫기 버튼이 있는 창
    [System.Serializable]
    public class Window
    {
        public GameObject root;
        public Button overlay;
        public Button close;
    }

    public static readonly string[] ModeNames = { "싱글", "멀티", "증강", "오늘의 차원문" };
    public const int Single = 0, Multi = 1, Augment = 2, Daily = 3;
    private const int Endless = -1; // 모드 창에 자리가 없다. 다시 넣으면 ModeNames의 순서로 바꾼다

    [Header("위쪽")]
    [Tooltip("닉네임과 칭호. 누르면 닉네임 변경 창")]
    [SerializeField] private Button profileButton;
    [SerializeField] private TMP_Text profileText;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Window settingsWindow;

    [Header("모드 창 (ModeNames와 같은 순서)")]
    [Tooltip("고른 모드에 따라 장면을 바꾼다")]
    [SerializeField] private LobbyBackground background;
    [Tooltip("소환문 위 버튼")]
    [SerializeField] private Button modeButton;
    [Tooltip("고른 모드 이름. 게임 시작 버튼 위")]
    [SerializeField] private TMP_Text modeName;
    [SerializeField] private Window modeWindow;
    [SerializeField] private Button[] modeButtons;

    [Header("게임 시작과 난이도 (두 배열은 같은 순서)")]
    [SerializeField] private Button startButton;
    [Tooltip("난이도 버튼들을 묶은 오브젝트. 처음엔 꺼 두고 게임 시작을 누르면 켠다")]
    [SerializeField] private GameObject difficultyGroup;
    [Tooltip("다른 버튼들 뒤에 깔린 투명한 판. 난이도가 나와 있을 때 빈 곳을 누르면 게임 시작으로 돌아간다")]
    [SerializeField] private Button difficultyOutside;
    [SerializeField] private DifficultyData[] difficulties;
    [SerializeField] private Button[] difficultyButtons;
    [Tooltip("오늘의 차원문의 규칙 목록 (Assets/Data/Rules/DailyTable.asset)")]
    [SerializeField] private DailyTable dailyTable;

    [Header("멀티")]
    [SerializeField] private MultiLobby multi;
    [Tooltip("게임 시작 자리에 나오는 방 만들기·코드 입력을 묶은 오브젝트")]
    [SerializeField] private GameObject multiGroup;
    [SerializeField] private Button createRoomButton;

    [Header("왼쪽 메뉴")]
    [SerializeField] private Button achievementMenu;
    [SerializeField] private Button recordMenu;
    [SerializeField] private Button friendMenu;

    [Header("업적 창 (Records.Achievements와 같은 순서)")]
    [SerializeField] private Window achievementWindow;
    [SerializeField] private Button[] achievementButtons;
    [SerializeField] private TMP_Text[] achievementTexts;
    [SerializeField] private TMP_Text[] rewardTexts;

    [Header("기록 창 (난이도와 같은 순서)")]
    [SerializeField] private Window recordWindow;
    [SerializeField] private TMP_Text recordSummary;
    [SerializeField] private TMP_Text[] recordTexts;

    [Header("닉네임 창")]
    [SerializeField] private Window nicknameWindow;
    [SerializeField] private TMP_InputField nicknameInput;
    [SerializeField] private Button nicknameSave;

    [Tooltip("게임으로 넘어갈 때 뜨는 화면. 처음엔 꺼 둔다")]
    [SerializeField] private LoadingScreen loading;
    [Tooltip("맨 위를 덮는 검은 판")]
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private float fadeTime = 0.3f;
    [SerializeField] private string gameScene = "InGame";

    private static int mode; // 게임을 하고 돌아와도 고른 모드가 남는다
    private int shownDay;    // 오늘의 차원문에서 화면에 보여 준 규칙의 날

    private const float LockedAlpha = 0.5f;
    private static readonly Color PickedLabel = new Color32(0xff, 0xe2, 0xa8, 0xff);
    private static readonly Color NormalLabel = new Color32(0xf3, 0xe6, 0xd0, 0xff);
    private static readonly Color NormalFrame = new Color(0.55f, 0.55f, 0.55f, 1f); // 고르지 않은 버튼은 어둡게

    private void Awake()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        multi.GameStarted += StartMulti;
    }

    private void Start()
    {
        // 검은 판이 클릭을 받아야 화면이 바뀌는 동안 뒤 버튼이 눌리지 않는다.
        fade.GetComponent<Image>().raycastTarget = true;

        startButton.onClick.AddListener(() =>
        {
            if (mode == Augment)
                GameMessage.Info("증강 모드는 준비 중입니다");
            else if (mode == Daily)
                StartDaily();
            else
                ShowDifficulties(true);
        });
        createRoomButton.onClick.AddListener(() => ShowDifficulties(true));
        // 난이도 버튼 바깥(빈 곳이나 다른 버튼)을 누르면 게임 시작으로 돌아간다.
        foreach (Button outside in new[] { difficultyOutside, modeButton, profileButton, settingsButton, achievementMenu, recordMenu, friendMenu })
            outside.onClick.AddListener(() => ShowDifficulties(false));
        modeButton.onClick.AddListener(() => modeWindow.root.SetActive(true));
        profileButton.onClick.AddListener(OpenNickname);
        settingsButton.onClick.AddListener(() => settingsWindow.root.SetActive(true));
        nicknameSave.onClick.AddListener(SaveNickname);
        // 업적·기록 창은 만들어져 있지만 아직 열지 않는다. 열 때는 SetNotReady 대신
        // achievementMenu.onClick.AddListener(() => achievementWindow.root.SetActive(true)) 처럼 잇는다 (기록도 같음).
        SetNotReady(achievementMenu, "업적은 준비 중입니다");
        SetNotReady(recordMenu, "기록은 준비 중입니다");
        SetNotReady(friendMenu, "친구 추가는 준비 중입니다");
        SetUpWindow(settingsWindow);
        SetUpWindow(modeWindow);
        SetUpWindow(achievementWindow);
        SetUpWindow(recordWindow);
        SetUpWindow(nicknameWindow);

        for (int i = 0; i < modeButtons.Length; i++)
        {
            int picked = i;
            // 출시 빌드에 서버 주소가 없으면 멀티는 막아 둔다.
            if (i != Multi || ServerConfig.IsSet)
            {
                modeButtons[i].GetComponentInChildren<TMP_Text>(true).text = ModeNames[i]; // "준비 중"을 뗀다
                modeButtons[i].onClick.AddListener(() => PickMode(picked));
                continue;
            }

            modeButtons[i].onClick.AddListener(() => GameMessage.Info($"{ModeNames[picked]} 모드는 준비 중입니다"));
            SetLocked(modeButtons[i]);
        }
        PickMode(mode);

        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            DifficultyData data = difficulties[i];
            difficultyButtons[i].onClick.AddListener(() => StartGame(data));
            if (!data.isReady)
                SetLocked(difficultyButtons[i]);
        }

        for (int i = 0; i < achievementButtons.Length; i++)
        {
            Records.Achievement achievement = Records.Achievements[i];
            achievementButtons[i].onClick.AddListener(() => PickTitle(achievement));
            if (!Records.IsUnlocked(achievement.id))
                SetLocked(achievementButtons[i]);
        }

        ShowRecords();
        ShowTitles();
        PrepareFont();
        StartCoroutine(Fade(0f, MultiGame.ShowNotice));
    }

    // 글꼴은 처음 보는 글자를 그때그때 만들어서, 창을 처음 열거나 안내가 처음 뜰 때 멈칫한다.
    // 화면이 아직 검을 때 꺼져 있는 창·난이도 버튼과 안내에 쓰는 글자를 미리 만들어 둔다.
    private void PrepareFont()
    {
        StringBuilder letters = new StringBuilder("업적은 기록은 친구 추가는 모드는 준비 중입니다 난이도는 아직 미완성입니다 한글·영문·숫자 0123456789~자로 적어 주세요 닉네임을 바꿨습니다 최고 웨이브 기록 없음 체력 배 ·.");
        foreach (GameObject hidden in new[] { modeWindow.root, settingsWindow.root, nicknameWindow.root, difficultyGroup })
            foreach (TMP_Text text in hidden.GetComponentsInChildren<TMP_Text>(true))
                letters.Append(text.text);
        letters.Append("오늘의 차원문 규칙이 바뀌었습니다 오늘 클리어 /");
        if (dailyTable != null) // 예전에 만든 씬에는 없다 (메인화면 씬을 다시 만들면 생긴다)
            foreach (DailyTable.Rule rule in dailyTable.rules)
                letters.Append(rule.name).Append(rule.good).Append(rule.bad);
        letters.Append(multi.Letters);
        letters.Append(loading.Letters);
        modeName.font.TryAddCharacters(letters.ToString());
    }

    // 고른 모드를 버튼과 배경에 보여 주고 창을 닫는다. 이름은 게임 시작 버튼 위에 나온다. 배경 장면은 모드와 같은 순서다 (싱글 야영지, 멀티 소환 제단, 증강 세 갈래 차원문, 오늘의 차원문 천문대).
    private void PickMode(int picked)
    {
        mode = picked;
        for (int i = 0; i < modeButtons.Length; i++)
            SetPicked(modeButtons[i], i == mode);
        if (!startButton.TryGetComponent(out CanvasGroup startGroup))
            startGroup = startButton.gameObject.AddComponent<CanvasGroup>();
        startGroup.alpha = mode == Augment ? LockedAlpha : 1f;
        modeName.text = mode == Single || mode == Multi || mode == Augment ? $"{ModeNames[mode]} 모드" : ModeNames[mode];
        if (mode == Endless)
            modeName.text += $"\n<size=24><color=#f3e6d0>{EndlessBestLine()}</color></size>";
        if (mode == Daily)
        {
            shownDay = DailyTable.Today;
            DailyTable.Rule rule = dailyTable.RuleOf(shownDay);
            modeName.text = $"{rule.Title}\n<size=24>{rule.Describe("\n")}\n<color=#f3e6d0>{DailyBestLine()}</color></size>";
        }
        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            DifficultyData data = difficulties[i];
            string detail = mode == Endless ? $"체력 {data.hpMultiplier:0.#}배" : $"{data.maxStage} 웨이브";
            difficultyButtons[i].GetComponentInChildren<TMP_Text>(true).text = $"{data.displayName}\n<size=20><color=#d9c7a8>{detail}</color></size>";
        }
        background.Show(mode);
        background.GetComponent<BgmPlayer>().Play(mode);
        modeWindow.root.SetActive(false);
        ShowDifficulties(false);
    }

    // 무한 방어의 난이도별 최고 웨이브. 해 본 난이도만 (예: "최고 웨이브  쉬움 57 · 보통 43")
    private string EndlessBestLine()
    {
        StringBuilder line = new StringBuilder();
        foreach (DifficultyData data in difficulties)
        {
            int best = Records.BestStage(data, true);
            if (best > 0)
                line.Append(line.Length == 0 ? "최고 웨이브  " : " · ").Append($"{data.displayName} {best}");
        }

        return line.Length > 0 ? line.ToString() : "기록 없음";
    }

    private string DailyBestLine()
    {
        if (Records.DailyCleared(shownDay))
            return "오늘 클리어";

        int best = Records.DailyBest(shownDay);
        return best > 0 ? $"최고 웨이브 {best} / {dailyTable.difficulty.maxStage}" : "오늘 기록 없음";
    }

    // 난이도 3개를 보이거나, 원래 버튼(싱글은 게임 시작, 멀티는 방 만들기·코드 입력)으로 돌아간다.
    private void ShowDifficulties(bool on)
    {
        startButton.gameObject.SetActive(!on && mode != Multi);
        multiGroup.SetActive(!on && mode == Multi);
        difficultyGroup.SetActive(on);
        difficultyOutside.gameObject.SetActive(on);
    }

    // MultiLobby의 창도 같이 쓴다.
    public static void SetUpWindow(Window window)
    {
        window.root.SetActive(false);
        window.overlay.onClick.AddListener(() => window.root.SetActive(false));
        window.close.onClick.AddListener(() => window.root.SetActive(false));
    }

    // 흐리게 보이고, 누르면 안내만 뜬다.
    private static void SetNotReady(Button button, string message)
    {
        button.onClick.AddListener(() => GameMessage.Info(message));
        SetLocked(button);
    }

    private static void SetLocked(Button button)
    {
        button.gameObject.AddComponent<CanvasGroup>().alpha = LockedAlpha;
    }

    private static void SetPicked(Button button, bool on)
    {
        button.image.color = on ? Color.white : NormalFrame;
        button.GetComponentInChildren<TMP_Text>(true).color = on ? PickedLabel : NormalLabel;
    }

    private static string BestLine(DifficultyData data)
    {
        int best = Records.BestStage(data);
        return best > 0 ? $"최고 웨이브 {best} / {data.maxStage}" : $"기록 없음 · {data.maxStage} 웨이브";
    }

    private void ShowRecords()
    {
        int total = 0;
        for (int i = 0; i < recordTexts.Length; i++)
        {
            DifficultyData data = difficulties[i];
            int stars = Records.Stars(data);
            total += Records.StarCount(stars);

            StringBuilder text = new StringBuilder();
            text.Append($"<size=34><b><color=#ffe2a8>{data.displayName}</color></b></size>   <color=#d9c7a8>{BestLine(data)}</color>");
            for (int s = 0; s < Records.StarNames.Length; s++)
                text.Append($"\n{Records.StarMark(stars, s)} {Records.StarNames[s]}");
            recordTexts[i].text = text.ToString();
        }

        recordSummary.text = $"별  <color=#f2c230>{total}</color> / {recordTexts.Length * Records.StarNames.Length}     누적 처치  <color=#f2c230>{Records.Kills:N0}</color>";
    }

    // 칭호가 보이는 곳: 위쪽 닉네임 칸과 업적 창
    private void ShowTitles()
    {
        Records.Achievement current = Records.Title;
        string title = current != null ? current.title : "칭호 없음";
        profileText.text = $"<size=30><b>{PlayerProfile.Nickname}</b></size>\n<color=#f2c230>{title}</color>";

        for (int i = 0; i < achievementButtons.Length; i++)
        {
            Records.Achievement achievement = Records.Achievements[i];
            bool unlocked = Records.IsUnlocked(achievement.id);

            string description = achievement.description;
            if (achievement.id == Records.TotalKills && !unlocked)
                description += $" ({Records.Kills:N0})";
            achievementTexts[i].text = $"<size=26><b>{achievement.name}</b></size>\n<color=#d9c7a8>{description}</color>";

            string state = !unlocked ? "미달성" : achievement == current ? "<color=#f2c230>사용 중</color>" : "눌러서 사용";
            rewardTexts[i].text = $"<size=24><color=#ffe2a8>{achievement.title}</color></size>\n{state}";
        }
    }

    // 달성한 업적을 누르면 그 칭호를 쓰고, 쓰는 중인 것을 다시 누르면 뗀다.
    private void PickTitle(Records.Achievement achievement)
    {
        if (!Records.IsUnlocked(achievement.id))
        {
            GameMessage.Info("아직 달성하지 못한 업적입니다");
            return;
        }

        Records.SetTitle(Records.Title == achievement ? null : achievement);
        ShowTitles();
    }

    private void OpenNickname()
    {
        nicknameInput.text = PlayerProfile.Nickname;
        nicknameWindow.root.SetActive(true);
    }

    private void SaveNickname()
    {
        if (!PlayerProfile.TrySetNickname(nicknameInput.text))
        {
            GameMessage.Info($"한글·영문·숫자 {PlayerProfile.MinLength}~{PlayerProfile.MaxLength}자로 적어 주세요");
            return;
        }

        nicknameWindow.root.SetActive(false);
        ShowTitles();
        GameMessage.Info("닉네임을 바꿨습니다");
    }

    private void StartGame(DifficultyData data)
    {
        // 화면이 바뀌는 중에는 무시한다.
        if (fade.blocksRaycasts)
            return;

        if (!data.isReady)
        {
            GameMessage.Info($"{data.displayName} 난이도는 아직 미완성입니다");
            return;
        }

        if (mode == Multi)
        {
            ShowDifficulties(false);
            multi.CreateRoom(data);
            return;
        }

        DifficultyData.Selected = data;
        DifficultyData.EndlessSelected = mode == Endless;
        DailyTable.End();
        Leave(true);
    }

    // 화면을 켜 둔 채 자정이 지났으면 시작하지 않고 새 규칙부터 보여 준다.
    private void StartDaily()
    {
        if (fade.blocksRaycasts)
            return;

        if (shownDay != DailyTable.Today)
        {
            PickMode(Daily);
            GameMessage.Info("오늘의 규칙이 바뀌었습니다");
            return;
        }

        DifficultyData.Selected = dailyTable.difficulty;
        DifficultyData.EndlessSelected = false;
        dailyTable.Begin(shownDay);
        Leave(true);
    }

    // 방 정보가 올 때마다 불릴 수 있다. 씬은 한 번만 연다 (Leave).
    private void StartMulti(DifficultyData data)
    {
        DifficultyData.Selected = data;
        DifficultyData.EndlessSelected = false;
        DailyTable.End();
        MultiGame.Open();
        Leave(false);
    }

    // 로딩 화면을 띄우고 게임으로 간다. keep: 로딩 화면을 읽을 만큼 띄워 둘지
    private void Leave(bool keep)
    {
        // 키보드·패드로 누르는 것은 검은 판이 못 막는다.
        if (fade.blocksRaycasts)
            return;

        fade.blocksRaycasts = true; // 투명한 채로 맨 위에서 버튼을 막는다
        loading.Open(gameScene, keep);
    }

    // 검은 판을 target 알파까지 바꾸고, 끝나면 done을 부른다. 도는 동안은 버튼이 눌리지 않는다.
    private IEnumerator Fade(float target, System.Action done)
    {
        fade.blocksRaycasts = true;
        float start = fade.alpha;
        // 씬을 여느라 오래 걸린 첫 프레임 때문에 한 번에 밝아지지 않게 한 프레임을 0.05초까지만 센다.
        for (float time = 0f; time < fadeTime; time += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            fade.alpha = Mathf.Lerp(start, target, time / fadeTime);
            yield return null;
        }

        fade.alpha = target;
        fade.blocksRaycasts = target > 0f;
        done?.Invoke();
    }
}
