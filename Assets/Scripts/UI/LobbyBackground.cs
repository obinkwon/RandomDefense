using UnityEngine;
using UnityEngine.UI;

// 메인화면 배경(해 진 야영지)의 움직임: 흐르는 구름, 타오르는 모닥불, 소용돌이치는 소환문, 깜박이는 천막 등불 불빛.
// 노치가 있으면 배경도 안전 영역 위쪽 끝까지 내려서, 안전 영역 안의 버튼과 배경 그림의 자리가 늘 맞게 한다.
// 자리는 Editor/LobbySetup.cs가 깐다. 숫자의 기준은 Design/LOBBY_BACKGROUND.md (미리보기 lobby-preview.html).
public class LobbyBackground : MonoBehaviour
{
    // 한 장에 칸을 나눠 그린 움직임 그림. 왼쪽 위부터 오른쪽으로, 다음 줄로.
    [System.Serializable]
    public class Sheet
    {
        public RawImage image;
        public int columns = 1;
        public int rows = 1;
        [Tooltip("한 장을 보여 주는 시간(초)")]
        public float frameTime = 0.1f;

        public void Show(float time)
        {
            int frame = (int)(time / frameTime) % (columns * rows);
            float width = 1f / columns, height = 1f / rows;
            image.uvRect = new Rect(frame % columns * width, 1f - (frame / columns + 1) * height, width, height);
        }
    }

    [Header("안전 영역 맞춤")]
    [Tooltip("배경을 담은 칸. 화면과 같은 크기로 두고 노치 높이만큼 내린다")]
    [SerializeField] private RectTransform area;
    [Tooltip("소환문 위 모드 변경 버튼. 가로 자리를 소환문에 맞춘다")]
    [SerializeField] private RectTransform gateButton;
    [Tooltip("배경 그림 가운데에서 소환문 가운데까지 (배경 폭에 대한 비율)")]
    [SerializeField] private float gateOffset = 0.25f;
    [SerializeField] private float screenMargin = 13f;

    [Header("구름, 모닥불, 소환문")]
    [Tooltip("가로로 이어지는 구름 그림 (Wrap Mode U = Repeat)")]
    [SerializeField] private RawImage cloud;
    [Tooltip("구름이 왼쪽으로 한 바퀴 도는 시간(초)")]
    [SerializeField] private float cloudTime = 120f;
    [SerializeField] private Sheet flame;
    [SerializeField] private Sheet portal;

    [Header("천막 등불 불빛")]
    [SerializeField] private Image lantern;
    [SerializeField] private float lanternTime = 5f;
    [Tooltip("한 번 도는 동안(0~1)의 진하기. 처음과 끝이 같아야 끊기지 않는다")]
    [SerializeField] private AnimationCurve lanternAlpha = new AnimationCurve(
        new Keyframe(0f, 0.25f, 0f, 0f), new Keyframe(0.18f, 0.6f, 0f, 0f), new Keyframe(0.3f, 0.4f, 0f, 0f),
        new Keyframe(0.52f, 0.75f, 0f, 0f), new Keyframe(0.66f, 0.45f, 0f, 0f), new Keyframe(0.8f, 0.65f, 0f, 0f),
        new Keyframe(1f, 0.25f, 0f, 0f));

    private float cloudStart;
    private float time;

    private void Awake()
    {
        cloudStart = cloud.uvRect.x;
        Show();
    }

    private void Update()
    {
        time += Time.unscaledDeltaTime;
        Show();
    }

    // SafeArea가 이번 프레임 값을 정한 뒤에 맞춘다.
    private void LateUpdate()
    {
        Vector2 down = new Vector2(0f, -SafeArea.InsetMax.y);
        if (area.offsetMax != down)
            area.offsetMin = area.offsetMax = down;

        float limit = (((RectTransform)gateButton.parent).rect.width - gateButton.rect.width) * 0.5f - screenMargin;
        Vector2 position = gateButton.anchoredPosition;
        float x = Mathf.Min(((RectTransform)transform).rect.width * gateOffset, limit);
        if (!Mathf.Approximately(position.x, x))
            gateButton.anchoredPosition = new Vector2(x, position.y);
    }

    private void Show()
    {
        Rect uv = cloud.uvRect;
        uv.x = cloudStart + Mathf.Repeat(time / cloudTime, 1f);
        cloud.uvRect = uv;

        flame.Show(time);
        portal.Show(time);

        Color color = lantern.color;
        color.a = lanternAlpha.Evaluate(Mathf.Repeat(time / lanternTime, 1f));
        lantern.color = color;
    }
}
