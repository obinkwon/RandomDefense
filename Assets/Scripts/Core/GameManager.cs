using UnityEngine;

// 게임 상태, 라이프, 배속·일시정지를 관리한다.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameState currentState = GameState.Ready;
    // 이름을 바꿔 씬에 남은 옛 값(10)을 쓰지 않게 했다.
    [Tooltip("시작 라이프 = 길 위 결계석 수")]
    [SerializeField] private int wardStones = 5;

    [Header("Speed (천천히 / 빨리)")]
    [SerializeField] private float slowSpeed = 1f;
    [SerializeField] private float fastSpeed = 2f;

    private int life;
    private bool isFast;

    public GameState CurrentState => currentState;
    public int Life => life;
    public int MaxLife => wardStones;
    public bool IsFast => isFast;
    public bool LostToBoss { get; private set; }

    private void Awake()
    {
        Instance = this;
        // 모바일은 정하지 않으면 30fps로 돈다.
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        StartGame();
    }

    public void StartGame()
    {
        life = wardStones;
        currentState = GameState.Playing;
        ApplyTimeScale();
    }

    // 일시정지·게임 오버·클리어 중에는 값만 바꿔 두고, 게임이 다시 돌 때 적용한다.
    public void SetFast(bool fast)
    {
        isFast = fast;
        if (currentState == GameState.Playing)
            ApplyTimeScale();
    }

    // ponytail: 멀티 미구현이라 일시정지를 항상 허용. 멀티 추가 시 싱글에서만 허용 (F-12).
    public void PauseGame()
    {
        if (currentState != GameState.Playing)
            return;

        currentState = GameState.Paused;
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if (currentState != GameState.Paused)
            return;

        currentState = GameState.Playing;
        ApplyTimeScale();
    }

    public void LoseLife()
    {
        if (currentState != GameState.Playing)
            return;

        life--;

        if (life <= 0)
            GameOver();
    }

    public void ClearGame()
    {
        currentState = GameState.Cleared;
        Time.timeScale = 0f;
        Debug.Log("클리어");
    }

    // bossEscaped: 보스 스테이지 제한 시간 안에 보스를 못 잡아서 진 경우 (결과 화면 문구가 달라진다).
    public void GameOver(bool bossEscaped = false)
    {
        LostToBoss = bossEscaped;
        currentState = GameState.GameOver;
        Time.timeScale = 0f;
        Debug.Log("게임 오버");
    }

    private void ApplyTimeScale()
    {
        Time.timeScale = isFast ? fastSpeed : slowSpeed;
    }
}
