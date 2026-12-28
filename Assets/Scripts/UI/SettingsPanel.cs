using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 설정 창. 맨 아래 버튼 줄의 설정 버튼으로 연다. 창은 HudSetup이 깐다.
// 배경음·효과음 음량(VolumeSlider), 이펙트 ON/OFF(EffectToggle), "메인 화면으로"(게임을 그만두고 Lobby 씬으로) 버튼이 있다.
// 싱글에서는 열려 있는 동안 게임을 멈추고, 닫으면 원래대로 돌린다. 멀티에서는 멈추지 않는다. 이미 일시정지 중이었으면 닫아도 멈춘 채로 둔다.
public class SettingsPanel : MonoBehaviour
{
    [SerializeField] private GameObject window;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;
    [Tooltip("창 뒤를 어둡게 가리는 막. 누르면 창이 닫힌다.")]
    [SerializeField] private Button overlay;
    [SerializeField] private Button homeButton;
    [Tooltip("오늘의 차원문의 규칙 (이펙트 줄과 아래 버튼 사이). 다른 모드에서는 비어 있다")]
    [SerializeField] private TMP_Text dailyText;
    [SerializeField] private string homeScene = "Lobby";

    private const float DailyHeight = 120f; // 규칙 세 줄이 들어가게 창을 이만큼 높인다

    private bool pausedByPanel;

    public bool IsOpen => window.activeSelf;

    private void Awake()
    {
        window.SetActive(false);
        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        overlay.onClick.AddListener(Close);
        homeButton.onClick.AddListener(GoHome);

        // 예전에 깐 창에는 이 글자가 없다 (HUD 배치를 다시 하면 생긴다).
        if (DailyTable.IsOn && dailyText != null)
        {
            dailyText.text = $"{DailyTable.Now.Title}\n{DailyTable.Now.Describe("\n")}";
            ((RectTransform)dailyText.transform.parent.parent).sizeDelta += new Vector2(0f, DailyHeight);
        }
    }

    // 전화나 홈 버튼으로 앱이 멈추면 싱글에서는 이 창을 열어 둔다. 돌아와서 창을 닫으면 이어진다 (F-59).
    // 멀티는 MultiGame과 RoomClient가 따로 처리한다. 이미 열려 있으면 다시 열지 않는다 (다시 열면 닫아도 멈춘 채로 남는다).
    private void OnApplicationPause(bool paused)
    {
        if (paused && !IsOpen && !MultiGame.IsOn)
            Open();
    }

    public void Open()
    {
        GameManager game = GameManager.Instance;
        if (game == null || (game.CurrentState != GameState.Playing && game.CurrentState != GameState.Paused))
            return;

        pausedByPanel = game.CurrentState == GameState.Playing;
        if (pausedByPanel)
            game.PauseGame();

        window.SetActive(true);
    }

    public void Close()
    {
        window.SetActive(false);

        if (pausedByPanel && GameManager.Instance != null)
            GameManager.Instance.ResumeGame();
        pausedByPanel = false;
    }

    // 하던 게임을 그만두고 메인화면으로 간다. 도달한 웨이브와 처치 수는 기록에 남는다. 멀티에서는 방에서도 나간다.
    private void GoHome()
    {
        if (MultiGame.Instance != null)
        {
            MultiGame.Instance.Quit();
            return;
        }

        RunRecord.Save();
        SceneFade.Load(homeScene);
    }
}
