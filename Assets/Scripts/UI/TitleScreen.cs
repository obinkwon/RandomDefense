using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 홈 화면: 검은 화면에서 밝아지며(스플래시 대신) 타이틀이 나오고, 시작 버튼으로 InGame 씬을 연다.
// 화면 구성은 Editor/TitleSetup.cs가 만든다 (메뉴 RandomDefense/타이틀 씬 만들기).
public class TitleScreen : MonoBehaviour
{
    [SerializeField] private Button startButton;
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
        startButton.onClick.AddListener(() => StartCoroutine(Fade(1f, () => SceneManager.LoadScene(gameScene))));
        StartCoroutine(Fade(0f, null));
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
