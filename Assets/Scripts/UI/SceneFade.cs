using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 게임에서 메인화면으로 돌아가거나 다시하기를 누를 때 화면을 어둡게 한 뒤 씬을 연다. 메인화면은 검은 화면에서 스스로 밝아진다 (LobbyScreen).
// 게임 화면이 열릴 때는 GameManager가 Reveal을 불러 검은 화면에서 밝아지게 한다.
// 검은 판은 부를 때 만들고 씬과 함께 없어지므로 씬에 따로 깔 것이 없다.
public class SceneFade : MonoBehaviour
{
    private const float FadeTime = 0.25f;
    private const float RevealTime = 0.3f; // 메인화면이 밝아지는 시간과 같다

    private static SceneFade current;

    // 어두워지는 동안 게임은 멈추고 버튼은 눌리지 않는다. 이미 어두워지는 중이면 무시한다.
    public static void Load(string scene)
    {
        if (current != null)
            return;

        current = Create(Color.clear, out Image black);
        current.StartCoroutine(current.Run(black, scene));
    }

    // 검은 화면에서 밝아진다. 게임은 바로 시작하고 버튼도 눌린다.
    public static void Reveal()
    {
        SceneFade fade = Create(Color.black, out Image black);
        black.raycastTarget = false;
        fade.StartCoroutine(fade.Brighten(black));
    }

    private static SceneFade Create(Color color, out Image black)
    {
        GameObject go = new GameObject("SceneFade", typeof(Canvas), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // 모든 창 위

        black = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        black.transform.SetParent(go.transform, false);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.rectTransform.offsetMin = Vector2.zero;
        black.rectTransform.offsetMax = Vector2.zero;
        black.color = color;
        return go.AddComponent<SceneFade>();
    }

    private IEnumerator Brighten(Image black)
    {
        // 씬을 여느라 오래 걸린 첫 프레임 때문에 한 번에 밝아지지 않게 한 프레임을 0.05초까지만 센다.
        for (float time = 0f; time < RevealTime; time += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            black.color = new Color(0f, 0f, 0f, 1f - time / RevealTime);
            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator Run(Image black, string scene)
    {
        for (float time = 0f; time < FadeTime; time += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            Time.timeScale = 0f;
            black.color = new Color(0f, 0f, 0f, time / FadeTime);
            yield return null;
        }

        // 다 검어진 화면이 한 번 그려진 뒤에 씬을 연다. 여는 동안 화면이 멈춰도 검게 보인다.
        black.color = Color.black;
        yield return null;
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
