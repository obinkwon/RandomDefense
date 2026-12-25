using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 메인화면에서 게임으로 넘어갈 때의 로딩 화면. 소환술사가 직업과 함께 있는 장면 중 하나가 움직이고, 아래에 그 문구가 나온다.
// 뒤에서 씬을 읽는 동안 떠 있고, 새 씬이 열리면 메인화면과 함께 없어진다.
// 화면 구성은 Editor/LobbySetup.cs가 만든다 (미리보기 loading-preview.html). 처음엔 꺼 둔다.
public class LoadingScreen : MonoBehaviour
{
    [System.Serializable]
    public class Act
    {
        [Tooltip("8장을 가로로 이은 움직임 그림")]
        public Texture texture;
        [Tooltip("끝의 점 3개는 코드가 붙인다")]
        public string text;
        [Tooltip("한 장을 보여 주는 시간(초)")]
        public float frameTime = 0.12f;
    }

    private const int Dots = 3;
    private const float DotTime = 0.3f;

    [SerializeField] private CanvasGroup group;
    [SerializeField] private LobbyBackground.Sheet sheet;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Act[] acts;
    [SerializeField] private float fadeTime = 0.3f;
    [Tooltip("다 나타난 뒤 적어도 이만큼은 보여 준다(초). 씬을 빨리 읽어도 문구를 읽을 수 있게")]
    [SerializeField] private float minTime = 1.5f;

    private static int last = -1; // 같은 장면이 잇달아 나오지 않게 한다

    private float time;

    // 화면이 검을 때 미리 만들어 둘 글자 (LobbyScreen.PrepareFont)
    public string Letters
    {
        get
        {
            StringBuilder letters = new StringBuilder(".");
            foreach (Act act in acts)
                letters.Append(act.text);
            return letters.ToString();
        }
    }

    // 장면 하나를 골라 띄우고 scene을 연다. keep이 false면 minTime을 기다리지 않는다 (멀티는 서버 시간이 이미 흐른다).
    public void Open(string scene, bool keep)
    {
        int picked = last < 0 ? Random.Range(0, acts.Length) : (last + Random.Range(1, acts.Length)) % acts.Length;
        last = picked;

        Act act = acts[picked];
        sheet.image.texture = act.texture;
        sheet.frameTime = act.frameTime;
        label.text = act.text + new string('.', Dots);
        time = 0f;
        Animate();
        group.alpha = 0f;
        gameObject.SetActive(true);
        StartCoroutine(Load(scene, keep));
    }

    private void Update()
    {
        time += Time.unscaledDeltaTime;
        Animate();
    }

    private void Animate()
    {
        sheet.Show(time);
        // 점은 하나씩 나타난다. 안 보여도 자리는 차지해서 글자가 흔들리지 않는다.
        label.maxVisibleCharacters = label.text.Length - Dots + (int)(time / DotTime) % (Dots + 1);
    }

    private IEnumerator Load(string scene, bool keep)
    {
        for (float t = 0f; t < fadeTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            group.alpha = t / fadeTime;
            yield return null;
        }
        group.alpha = 1f;

        // 다 덮은 뒤에 읽기 시작해야 나타나는 동안 끊기지 않는다.
        AsyncOperation load = SceneManager.LoadSceneAsync(scene);
        if (!keep)
            yield break;

        load.allowSceneActivation = false;
        yield return new WaitForSecondsRealtime(minTime);
        load.allowSceneActivation = true;
    }
}
