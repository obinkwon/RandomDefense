using UnityEngine;
using UnityEngine.UI;

// 메인화면 배경의 움직임. 장면은 네 개이고 고른 모드에 따라 하나만 보인다 (LobbyScreen이 Show를 부른다).
// 해 진 야영지: 흐르는 구름, 모닥불, 소환문, 깜박이는 천막 등불. 소환 제단: 횃불 2개, 소환문, 깜박이는 마나 결정과 마법진. 세 갈래 차원문: 횃불 2개, 차례로 나타났다 사라지는 차원문 3개. 달의 천문대: 차례로 켜지는 달 9개, 번갈아 밝아지는 수정 2개, 도는 소환문.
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
        [Tooltip("몇 번째 장부터 시작할지. 같은 그림 둘을 어긋나게 할 때 쓴다")]
        public int startFrame;

        public void Show(float time)
        {
            int frame = ((int)(time / frameTime) + startFrame) % (columns * rows);
            float width = 1f / columns, height = 1f / rows;
            image.uvRect = new Rect(frame % columns * width, 1f - (frame / columns + 1) * height, width, height);
        }
    }

    // 진하기만 바뀌는 그림 (불빛, 나타났다 사라지는 차원문)
    [System.Serializable]
    public class Glow
    {
        public Graphic image;
        [Tooltip("한 번 깜박이는 시간(초)")]
        public float cycleTime = 5f;
        [Tooltip("시작할 때 이미 지난 시간(초)")]
        public float startTime;
        [Tooltip("한 번 도는 동안(0~1)의 진하기. 처음과 끝이 같아야 끊기지 않는다")]
        public AnimationCurve alpha;

        public void Show(float time)
        {
            Color color = image.color;
            color.a = alpha.Evaluate(Mathf.Repeat((time + startTime) / cycleTime, 1f));
            image.color = color;
        }
    }

    // 한 장을 통째로 돌리는 그림 (큰 소환문의 소용돌이)
    [System.Serializable]
    public class Spin
    {
        public RectTransform image;
        [Tooltip("오른쪽으로 한 바퀴 도는 시간(초)")]
        public float turnTime = 12f;

        public void Show(float time)
        {
            image.localRotation = Quaternion.Euler(0f, 0f, -360f * Mathf.Repeat(time / turnTime, 1f));
        }
    }

    [System.Serializable]
    public class Scene
    {
        public RectTransform root;
        [Tooltip("배경 그림 가운데에서 소환문 가운데까지 (배경 폭에 대한 비율)")]
        public float gateOffset;
        [Tooltip("모드 변경 버튼 위쪽 끝까지, 안전 영역 위에서부터")]
        public float gateTop;
        [Tooltip("모드 변경 버튼 아래쪽 끝이 닿을 배경 그림의 세로 자리 (위에서부터, 배경 높이에 대한 비율). 화면 비율이 달라도 그림을 따라가고, gateTop보다 위로는 안 간다. 0이면 gateTop 그대로")]
        public float gateBottom;
        [Tooltip("모드 변경 버튼 너비")]
        public float gateWidth = 180f;
        [Tooltip("소환문 위에 버튼 자리가 나게 배경을 내리는 높이. 드러난 위쪽은 _top 그림이 채운다")]
        public float drop;
        public Sheet[] sheets;
        public Glow[] glows;
        public Spin[] spins;
    }

    [Tooltip("배경을 담은 칸. 화면과 같은 크기로 두고 노치 높이만큼 내린다")]
    [SerializeField] private RectTransform area;
    [Tooltip("소환문 위 모드 변경 버튼. 자리를 소환문에 맞춘다")]
    [SerializeField] private RectTransform gateButton;
    [SerializeField] private float screenMargin = 13f;
    [Tooltip("0 해 진 야영지, 1 소환 제단, 2 세 갈래 차원문, 3 달의 천문대. LobbyScreen.ModeNames와 같은 순서")]
    [SerializeField] private Scene[] scenes;

    [Header("야영지 구름")]
    [Tooltip("가로로 이어지는 구름 그림 (Wrap Mode U = Repeat)")]
    [SerializeField] private RawImage cloud;
    [Tooltip("구름이 왼쪽으로 한 바퀴 도는 시간(초)")]
    [SerializeField] private float cloudTime = 120f;

    private int current;
    private float cloudStart;
    private float time;

    private void Awake()
    {
        cloudStart = cloud.uvRect.x;
        Show(0);
    }

    public void Show(int scene)
    {
        current = scene;
        for (int i = 0; i < scenes.Length; i++)
            scenes[i].root.gameObject.SetActive(i == scene);
        Animate();
    }

    private void Update()
    {
        time += Time.unscaledDeltaTime;
        Animate();
    }

    // SafeArea가 이번 프레임 값을 정한 뒤에 맞춘다.
    private void LateUpdate()
    {
        Scene scene = scenes[current];
        Vector2 down = new Vector2(0f, -SafeArea.InsetMax.y - scene.drop);
        if (area.offsetMax != down)
            area.offsetMin = area.offsetMax = down;

        if (gateButton.sizeDelta.x != scene.gateWidth)
            gateButton.sizeDelta = new Vector2(scene.gateWidth, gateButton.sizeDelta.y);
        float limit = (((RectTransform)gateButton.parent).rect.width - gateButton.rect.width) * 0.5f - screenMargin;
        float height = scene.root.rect.height;
        float bottom = scene.drop + (area.rect.height - height) * (1f - scene.root.pivot.y) + height * scene.gateBottom;
        float top = Mathf.Max(scene.gateTop, bottom - gateButton.rect.height);
        Vector2 position = new Vector2(Mathf.Min(scene.root.rect.width * scene.gateOffset, limit), -top);
        if (gateButton.anchoredPosition != position)
            gateButton.anchoredPosition = position;
    }

    private void Animate()
    {
        Rect uv = cloud.uvRect;
        uv.x = cloudStart + Mathf.Repeat(time / cloudTime, 1f);
        cloud.uvRect = uv;

        foreach (Sheet sheet in scenes[current].sheets)
            sheet.Show(time);
        foreach (Glow glow in scenes[current].glows)
            glow.Show(time);
        foreach (Spin spin in scenes[current].spins)
            spin.Show(time);
    }
}
