using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 클리어·게임 오버 화면 (F-10). 게임이 끝나면 화면을 어둡게 가리고 결과 창을 띄운다.
// 문구는 Planning/04_스토리.md 기준. 버튼은 "메인 화면"(Title 씬)과 "다시 하기"(같은 난이도로 씬 다시 불러오기).
// 이 오브젝트는 켜 둔 채 두고, 안의 window만 켜고 끈다. 창은 HudSetup이 깐다.
public class ResultPanel : MonoBehaviour
{
    [SerializeField] private GameObject window;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button homeButton;
    [SerializeField] private string homeScene = "Title";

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
        if (shown || GameManager.Instance == null)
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

        // 조합·판매 모드 중이었으면 풀어 둔다 (가린 뒤에도 버튼이 깜빡이지 않게).
        if (SummonManager.Instance != null)
        {
            SummonManager.Instance.SetCombineMode(false);
            SummonManager.Instance.SetSellMode(false);
        }

        titleText.text = cleared ? "클리어" : "게임 오버";
        titleText.color = cleared ? ClearColor : DefeatColor;
        messageText.text = cleared
            ? "이번 방어선은 지켜냈다"
            : GameManager.Instance.LostToBoss
                ? "보스를 막지 못해 방어선이 뚫렸다"
                : "방어 결계가 무너져 방어선이 뚫렸다";

        StageManager stage = StageManager.Instance;
        stageText.text = stage != null ? $"도달 스테이지  {stage.CurrentStage} / {stage.MaxStage}" : "";

        window.SetActive(true);
    }

    // 같은 씬을 처음부터 다시 불러온다. 끝날 때 멈춘 시간은 GameManager.StartGame이 다시 돌린다.
    private static void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // 홈 화면으로 돌아간다. 난이도는 홈 화면에서 다시 고른다.
    private void GoHome()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(homeScene);
    }
}
