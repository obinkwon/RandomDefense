using UnityEngine;
using UnityEngine.UI;

// 메시지(GameMessage)의 반투명 바탕. 그림 없이 네모만 이어 그린다. 네모끼리 겹치지 않아 반투명이 고르게 보인다.
//   Tag: 네 귀퉁이를 계단으로 두 번 깎은 꼬리표.
//   Edge: 화면 가장자리를 세 단계로 옅어지며 두르는 테 (경고).
[RequireComponent(typeof(CanvasRenderer))]
public class MessageShape : MaskableGraphic
{
    public enum Shape { Tag, Edge }

    private const float TagStep = 6.4f; // 미리보기 4px × 1.6
    private const float EdgeStep = 8f;  // 미리보기 5px × 1.6

    // 바깥부터 안쪽 테의 진하기 (미리보기 box-shadow 세 겹을 겹친 값)
    private static readonly float[] EdgeAlphas = { 0.42f, 0.26f, 0.12f };

    private Shape shape;

    public void Set(Shape newShape, Color newColor)
    {
        shape = newShape;
        color = newColor;
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (shape == Shape.Tag)
            DrawTag(vh, r);
        else
            DrawEdge(vh, r);
    }

    private void DrawTag(VertexHelper vh, Rect r)
    {
        const float s = TagStep;
        AddQuad(vh, r.xMin + s * 2f, r.yMax - s, r.xMax - s * 2f, r.yMax, color);
        AddQuad(vh, r.xMin + s, r.yMax - s * 2f, r.xMax - s, r.yMax - s, color);
        AddQuad(vh, r.xMin, r.yMin + s * 2f, r.xMax, r.yMax - s * 2f, color);
        AddQuad(vh, r.xMin + s, r.yMin + s, r.xMax - s, r.yMin + s * 2f, color);
        AddQuad(vh, r.xMin + s * 2f, r.yMin, r.xMax - s * 2f, r.yMin + s, color);
    }

    private void DrawEdge(VertexHelper vh, Rect r)
    {
        const float s = EdgeStep;
        foreach (float alpha in EdgeAlphas)
        {
            Color c = new Color(color.r, color.g, color.b, color.a * alpha);
            AddQuad(vh, r.xMin, r.yMax - s, r.xMax, r.yMax, c);
            AddQuad(vh, r.xMin, r.yMin, r.xMax, r.yMin + s, c);
            AddQuad(vh, r.xMin, r.yMin + s, r.xMin + s, r.yMax - s, c);
            AddQuad(vh, r.xMax - s, r.yMin + s, r.xMax, r.yMax - s, c);
            r = new Rect(r.x + s, r.y + s, r.width - s * 2f, r.height - s * 2f);
        }
    }

    private static void AddQuad(VertexHelper vh, float left, float bottom, float right, float top, Color32 c)
    {
        int i = vh.currentVertCount;
        vh.AddVert(new Vector3(left, bottom), c, Vector2.zero);
        vh.AddVert(new Vector3(left, top), c, Vector2.zero);
        vh.AddVert(new Vector3(right, top), c, Vector2.zero);
        vh.AddVert(new Vector3(right, bottom), c, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i + 2, i + 3, i);
    }
}
