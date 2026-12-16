using UnityEngine;

// 아래쪽 UI 자리: 길 맨 아래 끝부터 안전 영역 아래 끝까지. HUD(SafeArea) 바로 아래 RectTransform에 붙인다 (HudSetup).
// 맵은 화면 폭에 맞추고 위쪽에 붙으므로(CameraFit), 화면이 기준(720×1560, 미리보기 450×975)보다 세로로 길면
// 남는 높이가 길 아래에 생긴다. 그 높이를 이 자리가 가져가서 아래쪽 UI(카운터 줄·버튼 줄·강화표)가 쓴다.
// 기준 화면에서는 높이 minHeight(230)로 지금까지와 같다.
[RequireComponent(typeof(RectTransform))]
public class BottomUiArea : MonoBehaviour
{
    [Tooltip("길 위로 겹치는 높이 (캔버스 단위). 기준 화면에서 길 아래 끝은 안전 영역 아래에서 216, 카운터 줄 위쪽 끝은 230")]
    [SerializeField] private float overlap = 14f;
    [Tooltip("가장 낮은 높이 (캔버스 단위). 넓적한 화면에서 길이 더 내려와도 이만큼은 둔다")]
    [SerializeField] private float minHeight = 230f;
    [Tooltip("경로를 못 찾았을 때 쓰는 길 맨 아래 끝 월드 y (맵 12줄, 길 맨 아래가 위에서 10번째 줄)")]
    [SerializeField] private float fallbackRoadBottomY = -4f;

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

        Apply(Mathf.Max(minHeight, local.y - parent.rect.yMin + overlap));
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
