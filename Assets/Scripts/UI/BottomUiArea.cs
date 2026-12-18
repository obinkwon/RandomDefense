using UnityEngine;

// 아래쪽 UI 자리: 길 맨 아래 끝 바로 밑(gap)부터 안전 영역 아래 끝까지. HUD(SafeArea) 바로 아래 RectTransform에 붙인다 (HudSetup).
// 맵은 화면 폭에 맞추고 위쪽에 붙으므로(CameraFit) 길 아래 끝의 화면 위치는 화면 비율마다 다르다. 매 프레임 월드 좌표로 재서 맞춘다.
// 강화 창이 이 자리 위쪽을, 마나 결정과 버튼 줄이 아래쪽 끝을 쓴다.
[RequireComponent(typeof(RectTransform))]
public class BottomUiArea : MonoBehaviour
{
    [Tooltip("길 아래 끝과 이 자리 위쪽 끝 사이 (캔버스 단위, 미리보기 4px × 1.6)")]
    [SerializeField] private float gap = 6.4f;
    [Tooltip("가장 낮은 높이 (캔버스 단위). 넓적한 화면에서 길이 더 내려와도 이만큼은 둔다")]
    [SerializeField] private float minHeight = 400f;
    [Tooltip("경로를 못 찾았을 때 쓰는 길 맨 아래 끝 월드 y (맵 14줄, 길 맨 아래가 위에서 9번째 줄)")]
    [SerializeField] private float fallbackRoadBottomY = -2f;

    private RectTransform rect;
    private Canvas canvas;
    private float lastHeight = -1f;

    public float Height => rect != null ? rect.rect.height : minHeight;

    private void Awake()
    {
        rect = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        Apply(minHeight);
    }

    // 카메라(CameraFit)와 안전 영역(SafeArea)이 바뀌면 길 위치도 바뀌므로 매 프레임 재고, 달라졌을 때만 고친다.
    private void LateUpdate()
    {
        Camera cam = Camera.main;
        RectTransform parent = rect.parent as RectTransform;
        if (cam == null || parent == null || canvas == null)
            return;

        float roadY = EnemySpawner.Instance != null ? EnemySpawner.Instance.PathBottomY : float.NaN;
        if (float.IsNaN(roadY))
            roadY = fallbackRoadBottomY;

        Vector3 screen = cam.WorldToScreenPoint(new Vector3(0f, roadY, 0f));
        Camera uiCam = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCam, out Vector2 local))
            return;

        Apply(Mathf.Max(minHeight, local.y - parent.rect.yMin - gap));
    }

    private void Apply(float height)
    {
        if (Mathf.Abs(height - lastHeight) < 0.5f)
            return;

        lastHeight = height;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = new Vector2(0f, height);
    }
}
