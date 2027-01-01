using UnityEngine;

// 게임 상태, 라이프, 배속·일시정지를 관리한다.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameState currentState = GameState.Ready;
    [Tooltip("공통 규칙 수치 (Assets/Data/Rules/GameRules.asset)")]
    [SerializeField] private GameRules rules;

    private int life;
    private bool isFast;

    public GameRules Rules => rules;
    public GameState CurrentState => currentState;
    public int Life => life;
    public int MaxLife => DailyTable.Pick(DailyTable.Now.wardStones, rules.wardStones);
    public bool IsFast => isFast;
    public bool LostToBoss { get; private set; }

    // 모바일은 정하지 않으면 30fps로 돈다. 홈 화면·메인화면도 60으로 돌게 앱을 켤 때 한 번 정한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void SetFrameRate()
    {
        Application.targetFrameRate = 60;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        SceneFade.Reveal();
        StartGame();
        BgmPlayer bgm = FindFirstObjectByType<BgmPlayer>();
        if (bgm != null)
            bgm.Play(0);
        if (MultiGame.IsOn)
            gameObject.AddComponent<MultiGame>();
        if (AugmentManager.IsOn)
            gameObject.AddComponent<AugmentManager>();
    }

    public void StartGame()
    {
        life = MaxLife;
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

    // 일시정지는 싱글에서만 된다 (F-12).
    public void PauseGame()
    {
        if (currentState != GameState.Playing || MultiGame.IsOn)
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

    // 멀티에서 저장한 값으로 되돌린다.
    public void RestoreLife(int saved) => life = saved;

    public void LoseLife()
    {
        if (currentState != GameState.Playing)
            return;

        life--;
        Sfx.Play(Sfx.StoneBreak);
        RunRecord.OnStoneLost();

        if (life <= 0)
            GameOver();
    }

    public void ClearGame()
    {
        currentState = GameState.Cleared;
        Time.timeScale = 0f;
        RunRecord.OnClear();
        Debug.Log("클리어");
    }

    // bossEscaped: 보스 스테이지 제한 시간 안에 보스를 못 잡아서 진 경우 (결과 화면 문구가 달라진다).
    public void GameOver(bool bossEscaped = false)
    {
        LostToBoss = bossEscaped;
        currentState = GameState.GameOver;
        Time.timeScale = 0f;
        RunRecord.Save();
        Debug.Log("게임 오버");
    }

    private void ApplyTimeScale()
    {
        Time.timeScale = isFast ? rules.fastSpeed : rules.slowSpeed;
    }
}
