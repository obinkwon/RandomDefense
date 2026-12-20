using UnityEngine;
using UnityEngine.UI;

// 맨 아래 버튼 이름이 잘 보이게 까는 어두운 막. 위 끝은 투명, 아래로 갈수록 color까지 진해진다 (HudSetup).
// 안전 영역 밖(홈 바 쪽)과 양옆은 화면 끝까지 같은 진하기로 채운다.
[RequireComponent(typeof(CanvasRenderer))]
public class BottomShade : MaskableGraphic
{
    private Vector2 lastMin;
    private Vector2 lastMax;

    private void LateUpdate()
    {
        if (SafeArea.InsetMin == lastMin && SafeArea.InsetMax == lastMax)
            return;

        lastMin = SafeArea.InsetMin;
        lastMax = SafeArea.InsetMax;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float left = r.xMin - lastMin.x;
        float right = r.xMax + lastMax.x;
        Color32 clear = new Color(color.r, color.g, color.b, 0f);

        AddRow(vh, left, right, r.yMax, clear);
        AddRow(vh, left, right, r.yMin, color);
        AddRow(vh, left, right, r.yMin - lastMin.y, color);

        for (int i = 0; i < 4; i += 2)
        {
            vh.AddTriangle(i, i + 1, i + 3);
            vh.AddTriangle(i + 3, i + 2, i);
        }
    }

    private static void AddRow(VertexHelper vh, float left, float right, float y, Color32 c)
    {
        vh.AddVert(new Vector3(left, y), c, Vector2.zero);
        vh.AddVert(new Vector3(right, y), c, Vector2.zero);
    }
}
