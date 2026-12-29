using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 홈 화면: 검은 화면에서 밝아지며(스플래시 대신) 타이틀이 나온다.
// "입장하기"를 누르면 메인화면(Lobby 씬, LobbyScreen)으로 간다. 모드와 난이도는 거기서 고른다.
// 앱을 처음 켜면 타이틀 전에 오프닝 스토리 4컷을 먼저 보여 준다 (Planning/04_스토리.md, 미리보기 story-preview.html).
// 오른쪽 위 "스토리 다시보기"로 언제든 다시 볼 수 있다.
// 화면 구성은 Editor/TitleSetup.cs가 만든다 (메뉴 RandomDefense/타이틀 씬 만들기).
public class TitleScreen : MonoBehaviour
{
    // 스토리를 한 번 다 봤거나 건너뛰면 1. 지우면 다음 실행 때 다시 나온다.
    private const string StorySeenKey = "story_seen";
    private const float LeaveTime = 0.3f; // 입장하기를 누른 뒤 어두워지는 시간. 메인화면이 밝아지는 시간과 같다

    [SerializeField] private Button startButton;
    [Tooltip("은은하게 깜박이는 입장하기 글자")]
    [SerializeField] private CanvasGroup startBlink;
    [Tooltip("한 번 흐려졌다 다시 밝아지는 시간(초)")]
    [SerializeField] private float blinkTime = 2.4f;
    [Tooltip("가장 흐릴 때의 투명도")]
    [SerializeField] private float blinkAlpha = 0.45f;
    [Tooltip("맨 위를 덮는 검은 판. 처음에 1에서 0으로 사라진다.")]
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private string lobbyScene = "Lobby";
    [SerializeField] private float fadeTime = 0.8f;
    [Tooltip("홈 화면 배경음. 타이틀이 보일 때만 튼다 (스토리 중에는 멈춤)")]
    [SerializeField] private AudioSource bgm;

    [Header("오프닝 스토리 (첫 실행만)")]
    [Tooltip("스토리 화면 전체. 검은 판이고, 누르면 다음 컷으로 넘어간다.")]
    [SerializeField] private Button storyPanel;
    [Tooltip("컷 그림과 내레이션을 묶은 것. 컷이 바뀔 때 이것만 사라졌다 나타난다.")]
    [SerializeField] private CanvasGroup storyCut;
    [SerializeField] private Image storyImage;
    [SerializeField] private TMP_Text storyText;
    [Tooltip("아래쪽 '1 / 4' 표시")]
    [SerializeField] private TMP_Text storyPage;
    [SerializeField] private Button skipButton;
    [SerializeField] private Sprite[] storyCuts;
    [Tooltip("storyCuts와 같은 순서의 내레이션")]
    [SerializeField] private string[] storyLines =
    {
        "세계의 중심에는 차원의 균열을 봉인해 온 탑이 있었다.",
        "그러던 어느 날, 아주 사소한 이유로 탑이 무너졌다.",
        "봉인이 풀린 균열에서 몬스터가 쏟아졌고,\n차원 소환술사들은 차원문을 열어\n여러 세계의 직업자를 불러냈다.",
        "하지만 차원문은 불안정했다.\n누가 올지는 아무도 모른다."
    };
    [Tooltip("누르지 않으면 이 시간 뒤 다음 컷으로 넘어간다")]
    [SerializeField] private float storyCutTime = 5f;
    [SerializeField] private float storyCutFade = 0.5f;

    [Tooltip("오른쪽 위 글자 버튼")]
    [SerializeField] private Button replayStoryButton;

    private Coroutine storyRoutine;
    private bool storyTapped;
    private bool storyEnding;

    private void Awake()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private void Start()
    {
        // 검은 판이 클릭을 받아야 화면이 바뀌는 동안 뒤 버튼이 눌리지 않는다.
        fade.GetComponent<Image>().raycastTarget = true;
        startButton.onClick.AddListener(OpenLobby);

        bool showStory = storyPanel != null && storyCuts != null && storyCuts.Length > 0
            && PlayerPrefs.GetInt(StorySeenKey, 0) == 0;
        if (storyPanel != null)
            storyPanel.gameObject.SetActive(showStory);

        if (storyPanel != null)
        {
            storyPanel.onClick.AddListener(() => storyTapped = true);
            skipButton.onClick.AddListener(EndStory);
        }

        if (replayStoryButton != null)
            replayStoryButton.onClick.AddListener(ReplayStory);

        if (showStory)
        {
            storyEnding = false;
            storyRoutine = StartCoroutine(PlayStory());
        }
        else
        {
            PlayBgm();
            StartCoroutine(Fade(0f, null));
        }
    }

    private void Update()
    {
        float wave = (1f + Mathf.Cos(Time.unscaledTime / blinkTime * 2f * Mathf.PI)) * 0.5f;
        startBlink.alpha = Mathf.Lerp(blinkAlpha, 1f, wave);
    }

    // "스토리 다시 보기": 검은 화면으로 가렸다가 첫 실행 때처럼 스토리를 튼다. 끝나면 홈 화면으로 돌아온다.
    private void ReplayStory()
    {
        if (fade.blocksRaycasts || storyPanel == null || storyCuts == null || storyCuts.Length == 0)
            return;

        StartCoroutine(Fade(1f, () =>
        {
            if (bgm != null)
                bgm.Stop();
            storyPanel.gameObject.SetActive(true);
            storyEnding = false;
            storyRoutine = StartCoroutine(PlayStory());
        }));
    }

    // 검은 화면에서 첫 컷이 밝아지고, 컷마다 누르거나 storyCutTime이 지나면 다음 컷. 마지막 컷 뒤엔 타이틀로.
    private IEnumerator PlayStory()
    {
        storyCut.alpha = 0f;
        yield return Fade(0f, null);

        for (int i = 0; i < storyCuts.Length; i++)
        {
            storyImage.sprite = storyCuts[i];
            storyText.text = i < storyLines.Length ? storyLines[i] : "";
            storyPage.text = $"{i + 1} / {storyCuts.Length}";

            // 나타나는 중에 누르면 바로 다 보인다
            storyTapped = false;
            yield return FadeCut(1f, true);

            storyTapped = false;
            for (float time = 0f; time < storyCutTime && !storyTapped; time += Time.unscaledDeltaTime)
                yield return null;

            if (i < storyCuts.Length - 1)
                yield return FadeCut(0f, false);
        }

        storyRoutine = null;
        EndStory();
    }

    private IEnumerator FadeCut(float target, bool tapSkips)
    {
        float start = storyCut.alpha;
        for (float time = 0f; time < storyCutFade; time += Time.unscaledDeltaTime)
        {
            if (tapSkips && storyTapped)
                break;
            storyCut.alpha = Mathf.Lerp(start, target, time / storyCutFade);
            yield return null;
        }
        storyCut.alpha = target;
    }

    // 다 봤거나 건너뛰기: 본 것으로 저장하고 검은 화면을 거쳐 타이틀을 보여 준다.
    private void EndStory()
    {
        // 화면이 바뀌는 중(검은 판이 막는 중)이거나 이미 끝내는 중이면 무시
        if (storyEnding || fade.blocksRaycasts)
            return;
        storyEnding = true;

        if (storyRoutine != null)
            StopCoroutine(storyRoutine);
        storyRoutine = null;

        PlayerPrefs.SetInt(StorySeenKey, 1);
        PlayerPrefs.Save();

        StartCoroutine(Fade(1f, () =>
        {
            storyPanel.gameObject.SetActive(false);
            PlayBgm();
            StartCoroutine(Fade(0f, null));
        }));
    }

    // 밝아지기 시작할 때 처음부터 제 크기로 튼다. 서서히 키우면 첫 팡파르가 묻힌다.
    private void PlayBgm()
    {
        if (bgm == null)
            return;
        SetBgmVolume(1f);
        bgm.Play();
    }

    private void SetBgmVolume(float scale)
    {
        if (bgm != null)
            bgm.volume = VolumeSlider.Get(VolumeSlider.BgmKey) * scale;
    }

    private void OpenLobby()
    {
        // 키보드·패드로 누르는 것은 검은 판이 못 막는다.
        if (!fade.blocksRaycasts)
            StartCoroutine(Fade(1f, () => SceneManager.LoadScene(lobbyScene), LeaveTime));
    }

    // 검은 판을 target 알파까지 바꾸고, 끝나면 done을 부른다. 도는 동안은 버튼이 눌리지 않는다. seconds를 안 주면 fadeTime 동안.
    private IEnumerator Fade(float target, System.Action done, float seconds = 0f)
    {
        float duration = seconds > 0f ? seconds : fadeTime;
        fade.blocksRaycasts = true;
        float start = fade.alpha;
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            fade.alpha = Mathf.Lerp(start, target, time / duration);
            if (target > 0f)
                SetBgmVolume(1f - fade.alpha); // 어두워질 때만 소리도 함께 줄인다
            yield return null;
        }

        fade.alpha = target;
        if (target > 0f)
            SetBgmVolume(0f);
        fade.blocksRaycasts = target > 0f;
        done?.Invoke();
    }
}
