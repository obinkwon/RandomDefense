using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 홈 화면: 검은 화면에서 밝아지며(스플래시 대신) 타이틀이 나온다.
// "게임 시작"을 누르면 그 자리에 난이도 버튼 3개가 나오고, 난이도를 고르면 InGame 씬을 연다 (F-02).
// 아직 미완성인 난이도(DifficultyData.isReady 꺼짐)는 버튼이 흐리고, 누르면 안내 글자만 뜬다.
// 앱을 처음 켜면 타이틀 전에 오프닝 스토리 4컷을 먼저 보여 준다 (Planning/04_스토리.md, 미리보기 story-preview.html).
// 오른쪽 위 설정 버튼 → 설정 창의 "스토리 다시 보기"로 언제든 다시 볼 수 있다.
// 화면 구성은 Editor/TitleSetup.cs가 만든다 (메뉴 RandomDefense/타이틀 씬 만들기).
public class TitleScreen : MonoBehaviour
{
    // 스토리를 한 번 다 봤거나 건너뛰면 1. 지우면 다음 실행 때 다시 나온다.
    private const string StorySeenKey = "story_seen";

    [SerializeField] private Button startButton;
    [Tooltip("난이도 버튼들을 묶은 오브젝트. 처음엔 꺼 두고 게임 시작을 누르면 켠다.")]
    [SerializeField] private GameObject difficultyGroup;
    [Tooltip("난이도 버튼. difficulties와 같은 순서.")]
    [SerializeField] private Button[] difficultyButtons;
    [SerializeField] private DifficultyData[] difficulties;
    [Tooltip("미완성 난이도를 눌렀을 때 잠깐 뜨는 안내 글자")]
    [SerializeField] private TMP_Text toastText;
    [Tooltip("맨 위를 덮는 검은 판. 처음에 1에서 0으로 사라진다.")]
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private string gameScene = "InGame";
    [SerializeField] private float fadeTime = 0.8f;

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

    [Header("설정 창 (오른쪽 위 톱니)")]
    [SerializeField] private Button settingsButton;
    [SerializeField] private GameObject settingsWindow;
    [SerializeField] private Button settingsClose;
    [Tooltip("창 뒤를 어둡게 가리는 막. 누르면 창이 닫힌다.")]
    [SerializeField] private Button settingsOverlay;
    [SerializeField] private Button replayStoryButton;

    private const float LockedAlpha = 0.5f;
    private const float ToastTime = 2f;

    private Coroutine toastRoutine;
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
        difficultyGroup.SetActive(false);
        startButton.onClick.AddListener(ShowDifficulties);

        for (int i = 0; i < difficultyButtons.Length && i < difficulties.Length; i++)
        {
            DifficultyData data = difficulties[i];
            if (data.isReady)
            {
                difficultyButtons[i].onClick.AddListener(() => StartGame(data));
                continue;
            }

            // interactable을 끄면 눌러도 안내를 띄울 수 없어서, 흐리게만 하고 클릭은 받는다.
            difficultyButtons[i].gameObject.AddComponent<CanvasGroup>().alpha = LockedAlpha;
            difficultyButtons[i].onClick.AddListener(() => ShowToast($"{data.displayName} 난이도는 아직 미완성입니다"));
        }

        if (toastText != null)
            toastText.gameObject.SetActive(false);

        bool showStory = storyPanel != null && storyCuts != null && storyCuts.Length > 0
            && PlayerPrefs.GetInt(StorySeenKey, 0) == 0;
        if (storyPanel != null)
            storyPanel.gameObject.SetActive(showStory);

        if (storyPanel != null)
        {
            storyPanel.onClick.AddListener(() => storyTapped = true);
            skipButton.onClick.AddListener(EndStory);
        }

        if (settingsWindow != null)
        {
            settingsWindow.SetActive(false);
            settingsButton.onClick.AddListener(() => settingsWindow.SetActive(true));
            settingsClose.onClick.AddListener(() => settingsWindow.SetActive(false));
            settingsOverlay.onClick.AddListener(() => settingsWindow.SetActive(false));
            replayStoryButton.onClick.AddListener(ReplayStory);
        }

        if (showStory)
        {
            storyEnding = false;
            storyRoutine = StartCoroutine(PlayStory());
        }
        else
        {
            StartCoroutine(Fade(0f, null));
        }
    }

    // 설정 창의 "스토리 다시 보기": 검은 화면으로 가렸다가 첫 실행 때처럼 스토리를 튼다. 끝나면 홈 화면으로 돌아온다.
    private void ReplayStory()
    {
        if (fade.blocksRaycasts || storyPanel == null || storyCuts == null || storyCuts.Length == 0)
            return;

        StartCoroutine(Fade(1f, () =>
        {
            settingsWindow.SetActive(false);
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
            StartCoroutine(Fade(0f, null));
        }));
    }

    private void ShowDifficulties()
    {
        startButton.gameObject.SetActive(false);
        difficultyGroup.SetActive(true);
    }

    private void ShowToast(string message)
    {
        if (toastText == null || fade.blocksRaycasts)
            return;

        if (toastRoutine != null)
            StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(PlayToast(message));
    }

    private IEnumerator PlayToast(string message)
    {
        toastText.text = message;
        toastText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(ToastTime);
        toastText.gameObject.SetActive(false);
        toastRoutine = null;
    }

    private void StartGame(DifficultyData data)
    {
        // 키보드·패드로 누르는 것은 검은 판이 못 막는다.
        if (fade.blocksRaycasts)
            return;

        DifficultyData.Selected = data;
        StartCoroutine(Fade(1f, () => SceneManager.LoadScene(gameScene)));
    }

    // 검은 판을 target 알파까지 바꾸고, 끝나면 done을 부른다. 도는 동안은 버튼이 눌리지 않는다.
    private IEnumerator Fade(float target, System.Action done)
    {
        fade.blocksRaycasts = true;
        float start = fade.alpha;
        for (float time = 0f; time < fadeTime; time += Time.unscaledDeltaTime)
        {
            fade.alpha = Mathf.Lerp(start, target, time / fadeTime);
            yield return null;
        }

        fade.alpha = target;
        fade.blocksRaycasts = target > 0f;
        done?.Invoke();
    }
}
