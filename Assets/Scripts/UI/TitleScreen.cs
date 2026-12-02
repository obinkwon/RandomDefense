using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 홈 화면: 검은 화면에서 밝아지며(스플래시 대신) 타이틀이 나온다.
// "게임 시작"을 누르면 그 자리에 난이도 버튼 3개가 나오고, 난이도를 고르면 InGame 씬을 연다 (F-02).
// 화면 구성은 Editor/TitleSetup.cs가 만든다 (메뉴 RandomDefense/타이틀 씬 만들기).
public class TitleScreen : MonoBehaviour
{
    [SerializeField] private Button startButton;
    [Tooltip("난이도 버튼들을 묶은 오브젝트. 처음엔 꺼 두고 게임 시작을 누르면 켠다.")]
    [SerializeField] private GameObject difficultyGroup;
    [Tooltip("난이도 버튼. difficulties와 같은 순서.")]
    [SerializeField] private Button[] difficultyButtons;
    [SerializeField] private DifficultyData[] difficulties;
    [Tooltip("맨 위를 덮는 검은 판. 처음에 1에서 0으로 사라진다.")]
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private string gameScene = "InGame";
    [SerializeField] private float fadeTime = 0.8f;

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
            difficultyButtons[i].onClick.AddListener(() => StartGame(data));
        }

        StartCoroutine(Fade(0f, null));
    }

    private void ShowDifficulties()
    {
        startButton.gameObject.SetActive(false);
        difficultyGroup.SetActive(true);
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
