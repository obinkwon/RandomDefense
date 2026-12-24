using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 멀티 게임 중 연결이 끊긴 동안 화면을 덮는 "재접속 중". 기준: gameServer/Planning/03_통신_명세서.md 2.3 "재접속"
// 게임은 뒤에서 계속되고 조작만 막는다. 기다리기 싫으면 메인화면으로 나갈 수 있다.
// MultiGame이 붙이고, 화면은 여기서 만든다.
public class ReconnectPanel : MonoBehaviour
{
    private GameObject window;

    private void Awake()
    {
        MultiPanel panel = FindFirstObjectByType<MultiPanel>();

        // 설정·결과 창까지 모두 덮는다.
        window = new GameObject("Reconnect", typeof(RectTransform));
        RectTransform rect = (RectTransform)window.transform;
        rect.SetParent(panel.transform.parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.SetAsLastSibling();
        window.AddComponent<Image>().color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        window.AddComponent<SafeAreaBleed>(); // 어둡게 가리기는 안전 영역 밖까지

        Vector2 center = new Vector2(0.5f, 0.5f);
        GameObject home = MultiView.NewButton(panel.ButtonTemplate, rect, "메인 화면으로", 32f, center, new Vector2(0f, -90f), new Vector2(300f, 96f), () => MultiGame.Instance.Quit());
        TMP_Text text = Instantiate(home.GetComponentInChildren<TMP_Text>(), rect);
        text.text = "연결이 끊겼습니다\n재접속 중";
        text.fontSize = 40f;
        text.raycastTarget = false;
        MultiView.Place(text.rectTransform, rect, center, new Vector2(0f, 50f), new Vector2(640f, 130f));
        window.SetActive(false);
    }

    private void Update() => window.SetActive(MultiGame.IsOffline);
}
