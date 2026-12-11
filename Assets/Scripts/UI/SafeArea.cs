using UnityEngine;

// HUD를 화면 안전 영역(노치·펀치홀·홈 바를 뺀 곳) 안에 맞춘다. HUD 바로 아래 RectTransform에 붙인다 (HudSetup).
// 안전 영역 밖은 필드(잔디)가 그대로 보인다. 카메라도 같은 영역에 맞춘다 (CameraFit).
// 화면 전체를 덮어야 하는 어둡게 가리기 등은 SafeAreaBleed를 붙여 밖까지 늘린다.
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    // 안전 영역 밖 두께 (캔버스 단위). 왼쪽·아래 / 오른쪽·위. SafeAreaBleed가 쓴다.
    public static Vector2 InsetMin { get; private set; }
    public static Vector2 InsetMax { get; private set; }

    private RectTransform rect;
    private Canvas canvas;
    private Rect lastArea;
    private Vector2Int lastScreen;
    private float lastScale = -1f;

    private void Awake()
    {
        rect = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        Apply();
    }

    // 화면 크기·회전·캔버스 배율이 바뀔 때만 다시 맞춘다. 캔버스 배율은 CanvasScaler가 첫 프레임에 정한다.
    private void Update()
    {
        Apply();
    }

    private void Apply()
    {
        Rect area = Screen.safeArea;
        Vector2Int screen = new Vector2Int(Screen.width, Screen.height);
        float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;

        if (screen.x <= 0 || screen.y <= 0 || scale <= 0f)
            return;
        if (area == lastArea && screen == lastScreen && Mathf.Approximately(scale, lastScale))
            return;

        lastArea = area;
        lastScreen = screen;
        lastScale = scale;

        Vector2 size = screen;
        rect.anchorMin = area.min / size;
        rect.anchorMax = area.max / size;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        InsetMin = area.min / scale;
        InsetMax = (size - area.max) / scale;
    }
}
