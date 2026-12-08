using UnityEngine;

// 세로 화면: 맵 가로 visibleWidth칸이 화면 폭에 꼭 맞게 하고, 화면 위쪽 끝을 topY에 맞춘다.
// 화면이 넓적해서 세로로 minHeight칸이 안 들어가면 세로에 맞춘다 (그때는 양옆 풀 칸이 더 보인다).
// 기준: Design/Preview/combine-preview-portrait.html (450×975, 한 칸 90px). 값은 메뉴 RandomDefense > 맵 배치가 넣는다.
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    [SerializeField] private float visibleWidth = 5f;
    [SerializeField] private float minHeight = 975f / 90f;
    [Tooltip("화면 위쪽 끝의 월드 y")]
    [SerializeField] private float topY;

    private Camera cam;
    private float lastAspect = -1f;

    public void Configure(float width, float height, float top)
    {
        visibleWidth = width;
        minHeight = height;
        topY = top;
        lastAspect = -1f;
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        LateUpdate();
    }

    // 화면 비율이 바뀔 때만 다시 맞춘다 (회전, 에디터 Game 창 크기 변경).
    private void LateUpdate()
    {
        if (cam == null || Mathf.Approximately(cam.aspect, lastAspect))
            return;

        lastAspect = cam.aspect;
        float size = Mathf.Max(visibleWidth / cam.aspect, minHeight) / 2f;
        cam.orthographic = true;
        cam.orthographicSize = size;
        transform.position = new Vector3(0f, topY - size, transform.position.z);
    }
}
