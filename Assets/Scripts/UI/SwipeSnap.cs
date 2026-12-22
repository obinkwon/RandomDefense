using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 가로 ScrollRect를 좌우로 밀고 손을 떼면 칸 경계에 맞춰 멈추게 한다 (난입 창). ScrollRect와 같은 오브젝트에 붙인다.
// 옆에 안 보이는 칸이 있으면 그쪽 화살표가 까딱이고, 누르면 한 칸 넘어간다.
// UI 연출이라 배속·일시정지와 상관없이 실제 시간으로 흐른다. 열릴 때마다 첫 칸부터 보인다.
[RequireComponent(typeof(ScrollRect))]
public class SwipeSnap : MonoBehaviour, IBeginDragHandler, IEndDragHandler
{
    private const float MinSwipe = 0.2f; // 칸 폭의 이만큼 넘게 밀면 다음 칸으로 넘어간다
    private const float SnapSpeed = 6f;  // 1초에 움직이는 칸 수

    private const float NudgeTime = 0.5f;   // 화살표가 까딱이는 간격(초)
    private const float NudgeOffset = 3.2f; // 바깥으로 움직이는 거리 (미리보기 2px)

    [Tooltip("전체 칸 수에서 한 화면에 보이는 칸 수를 뺀 값")]
    [SerializeField] private int hiddenCells = 1;
    [Tooltip("왼쪽·오른쪽 화살표. targetGraphic이 화살표 그림")]
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;

    private ScrollRect scroll;
    private float dragStart;
    private float target;
    private bool snapping;

    // 왼쪽으로 넘어간 칸 수 (0 = 첫 칸부터 보임)
    private float Offset
    {
        get => scroll.horizontalNormalizedPosition * hiddenCells;
        set => scroll.horizontalNormalizedPosition = value / hiddenCells;
    }

    private void Awake()
    {
        scroll = GetComponent<ScrollRect>();
        prevButton.onClick.AddListener(() => Step(-1));
        nextButton.onClick.AddListener(() => Step(1));
    }

    private void OnEnable()
    {
        snapping = false;
        scroll.content.anchoredPosition = Vector2.zero;
        UpdateArrows(0f);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        snapping = false;
        dragStart = Offset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (hiddenCells <= 0)
            return;

        float now = Offset;
        float moved = now - dragStart;
        if (moved > MinSwipe)
            target = Mathf.Ceil(now - MinSwipe);
        else if (moved < -MinSwipe)
            target = Mathf.Floor(now + MinSwipe);
        else
            target = Mathf.Round(dragStart);
        SnapTo(target);
    }

    // 화살표를 누름: 그쪽으로 한 칸
    private void Step(int direction)
    {
        SnapTo((snapping ? target : Mathf.Round(Offset)) + direction);
    }

    private void SnapTo(float cell)
    {
        target = Mathf.Clamp(cell, 0f, hiddenCells);
        snapping = true;
    }

    private void Update()
    {
        float now = Offset;
        if (snapping)
        {
            now = Mathf.MoveTowards(now, target, SnapSpeed * Time.unscaledDeltaTime);
            Offset = now;
            snapping = !Mathf.Approximately(now, target);
        }
        UpdateArrows(now);
    }

    // 그쪽에 안 보이는 칸이 반 칸 넘게 남았을 때만 화살표를 보인다.
    private void UpdateArrows(float offset)
    {
        prevButton.gameObject.SetActive(offset > 0.5f);
        nextButton.gameObject.SetActive(hiddenCells - offset > 0.5f);

        float nudge = Mathf.Repeat(Time.unscaledTime, NudgeTime * 2f) < NudgeTime ? 0f : NudgeOffset;
        prevButton.targetGraphic.rectTransform.anchoredPosition = new Vector2(-nudge, 0f);
        nextButton.targetGraphic.rectTransform.anchoredPosition = new Vector2(nudge, 0f);
    }
}
