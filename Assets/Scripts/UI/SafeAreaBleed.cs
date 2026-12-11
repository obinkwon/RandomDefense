using UnityEngine;

// SafeArea 안에 있지만 화면 전체를 덮어야 하는 칸 (어둡게 가리기, 보스 등장 연출).
// 부모부터 SafeArea까지 모두 꽉 채움(앵커 0~1, 여백 0)이라는 가정에서, 안전 영역 밖 두께만큼 바깥으로 늘린다.
[RequireComponent(typeof(RectTransform))]
public class SafeAreaBleed : MonoBehaviour
{
    private RectTransform rect;
    private Vector2 lastMin = new Vector2(-1f, -1f);
    private Vector2 lastMax = new Vector2(-1f, -1f);

    private void Awake()
    {
        rect = (RectTransform)transform;
    }

    private void LateUpdate()
    {
        Vector2 min = SafeArea.InsetMin, max = SafeArea.InsetMax;
        if (min == lastMin && max == lastMax)
            return;

        lastMin = min;
        lastMax = max;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = -min;
        rect.offsetMax = max;
    }
}
