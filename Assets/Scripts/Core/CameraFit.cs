using UnityEngine;

// 세로 화면: 맵 가로 visibleWidth칸이 화면 폭에 꼭 맞게 하고, 화면 위쪽 끝을 topY에 맞춘다.
// 화면이 넓적해서 세로로 minHeight칸이 안 들어가면 세로에 맞춘다 (그때는 양옆 풀 칸이 더 보인다).
// 화면 대신 안전 영역(노치·펀치홀·홈 바를 뺀 곳)에 맞춘다. 안전 영역 밖에는 맵 둘레 잔디가 보인다 (MapSetup이 깐다).
// 기준: Design/Preview/combine-preview-portrait.html (450×975, 한 칸 74.7px = 90 × 0.83). 값은 메뉴 RandomDefense > 맵 배치가 넣는다.
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    [SerializeField] private float visibleWidth = 450f / 74.7f;
    [SerializeField] private float minHeight = 975f / 74.7f;
    [Tooltip("안전 영역 위쪽 끝의 월드 y")]
    [SerializeField] private float topY;

    private Camera cam;
    private Rect lastArea;
    private Vector2Int lastScreen;

    public void Configure(float width, float height, float top)
    {
        visibleWidth = width;
        minHeight = height;
        topY = top;
        lastScreen = Vector2Int.zero;
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        LateUpdate();
    }

    // 화면 크기나 안전 영역이 바뀔 때만 다시 맞춘다 (회전, 에디터 Game 창 크기 변경).
    private void LateUpdate()
    {
        Vector2Int screen = new Vector2Int(Screen.width, Screen.height);
        Rect area = Screen.safeArea;
        if (cam == null || screen.x <= 0 || screen.y <= 0 || area.width <= 0f || area.height <= 0f)
            return;
        if (screen == lastScreen && area == lastArea)
            return;

        lastScreen = screen;
        lastArea = area;

        // 화면 1px = 몇 칸인지: 안전 영역 폭에 visibleWidth칸, 높이가 모자라면 안전 영역 높이에 minHeight칸.
        float unitsPerPixel = Mathf.Max(visibleWidth / area.width, minHeight / area.height);
        float size = screen.y * unitsPerPixel / 2f;
        cam.orthographic = true;
        cam.orthographicSize = size;

        // 안전 영역 가로 가운데 = 맵 가운데(x 0), 안전 영역 위쪽 끝 = topY.
        float x = (screen.x / 2f - area.center.x) * unitsPerPixel;
        float screenTop = topY + (screen.y - area.yMax) * unitsPerPixel;
        transform.position = new Vector3(x, screenTop - size, transform.position.z);
    }
}
