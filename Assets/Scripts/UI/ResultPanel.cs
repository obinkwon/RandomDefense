using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 클리어·게임 오버 화면 (F-10). 게임이 끝나면 화면을 어둡게 가리고 결과 창을 띄운다.
// 문구는 Planning/04_스토리.md 기준. 난이도는 늘, 웨이브 진척도 바는 실패했을 때만 보인다.
// 무한 방어(F-63)는 난이도 앞에 모드 이름을 붙이고, 진척도 바 대신 도달 웨이브를 글자로 보여 준다.
// 오늘의 차원문(F-64)은 난이도 자리에 규칙 이름을, 최고 기록에 그날의 기록을 보여 준다.
// 버튼은 "다시하기"(같은 난이도로 씬 다시 불러오기)와 "메인 화면으로"(Lobby 씬).
// 멀티에서는 이 창 대신 MultiPanel이 뜬다.
// 이 오브젝트는 켜 둔 채 두고, 안의 window만 켜고 끈다. 창은 HudSetup이 깐다.
public class ResultPanel : MonoBehaviour
{
    [SerializeField] private GameObject window;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private GameObject waveBar;
    [SerializeField] private Image waveFill;
    [SerializeField] private TMP_Text stageText;
    [Tooltip("졌을 때만 최고 기록 한 줄")]
    [SerializeField] private TMP_Text recordText;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button homeButton;
    [SerializeField] private string homeScene = "Lobby";

    private static readonly Color ClearColor = new Color32(0xff, 0xe2, 0xa8, 0xff);
    private static readonly Color DefeatColor = new Color32(0xff, 0x8a, 0x7a, 0xff);

    private bool shown;

    private void Awake()
    {
        window.SetActive(false);
        retryButton.onClick.AddListener(Retry);
        if (homeButton != null)
            homeButton.onClick.AddListener(GoHome);
    }

    private void Update()
    {
        if (shown || GameManager.Instance == null || MultiGame.IsOn)
            return;

        GameState state = GameManager.Instance.CurrentState;
        if (state == GameState.Cleared)
            Show(true);
        else if (state == GameState.GameOver)
            Show(false);
    }

    private void Show(bool cleared)
    {
        shown = true;

        // 고른 직업이 있으면 풀어 둔다 (가린 뒤에도 유닛 옆 버튼이 남지 않게).
        if (SummonManager.Instance != null)
            SummonManager.Instance.ClearSelection();

        titleText.text = cleared ? "클리어" : "게임 오버";
        titleText.color = cleared ? ClearColor : DefeatColor;
        messageText.text = cleared
            ? "이번 방어선은 지켜냈다"
            : GameManager.Instance.LostToBoss
                ? "보스를 막지 못해 방어선이 뚫렸다"
                : "방어 결계가 무너져 방어선이 뚫렸다";

        StageManager stage = StageManager.Instance;
        difficultyText.text = DailyTable.IsOn ? DailyTable.Now.Title : stage.IsEndless ? $"무한 방어 · {stage.DifficultyName}" : $"난이도  {stage.DifficultyName}";
        waveBar.SetActive(!cleared && !stage.IsEndless);
        stageText.text = $"도달 웨이브  {stage.CurrentStage} / {stage.MaxStage}";
        // 바는 넘긴 웨이브만큼만 채운다 (마지막 웨이브에서 져도 가득 차지 않게).
        waveFill.fillAmount = Mathf.Max(0, stage.CurrentStage - 1) / (float)stage.MaxStage;

        // 예전에 깐 창에는 이 줄이 없다 (HUD 배치를 다시 하면 생긴다).
        if (recordText != null)
            recordText.text = cleared ? "" : BestLine();

        // 무한 방어는 전체 웨이브가 없어, 비어 있는 진척도 바 자리까지 위로 두 줄을 쓴다.
        if (recordText != null && stage.IsEndless)
        {
            recordText.alignment = TextAlignmentOptions.Bottom;
            recordText.text = $"<size=34><color=#f3e6d0>도달 웨이브  {stage.CurrentStage}</color></size>\n{recordText.text}";
        }

        window.SetActive(true);
    }

    private static string BestLine()
    {
        return RunRecord.IsNewBest ? "<color=#f2c230>새 최고 기록!</color>" : $"{(DailyTable.IsOn ? "오늘의 " : "")}최고 기록  웨이브 {RunRecord.Best}";
    }

    // 같은 씬을 처음부터 다시 불러온다. 끝날 때 멈춘 시간은 GameManager.StartGame이 다시 돌린다.
    // 오늘의 차원문은 누른 때의 날짜로 규칙을 다시 정한다.
    private static void Retry()
    {
        DailyTable.BeginAgain();
        SceneFade.Load(SceneManager.GetActiveScene().name);
    }

    // 메인화면(LobbyScreen)으로 돌아간다. 난이도는 거기서 다시 고른다.
    private void GoHome() => SceneFade.Load(homeScene);
}
