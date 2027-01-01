using UnityEngine;
using UnityEngine.UI;

// 고른 증강 아이콘의 등급 색 바탕. 가장자리만 보여 테두리가 된다. 프리즘은 왼쪽 위에서 오른쪽 아래로 세 색이 이어진다.
[RequireComponent(typeof(CanvasRenderer))]
public class AugmentFrame : MaskableGraphic
{
    private static readonly Color32 Silver = new Color32(0xd8, 0xde, 0xe6, 0xff);
    private static readonly Color32 Gold = new Color32(0xfb, 0xd9, 0x64, 0xff);
    private static readonly Color32 Pink = new Color32(0xff, 0x86, 0xb4, 0xff);
    private static readonly Color32 Orange = new Color32(0xff, 0xbe, 0x58, 0xff);
    private static readonly Color32 Green = new Color32(0x74, 0xe4, 0xac, 0xff);

    private AugmentTable.Tier tier;

    public void SetTier(AugmentTable.Tier value)
    {
        tier = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        bool prism = tier == AugmentTable.Tier.Prism;
        Color32 plain = tier == AugmentTable.Tier.Gold ? Gold : Silver;
        Color32 middle = prism ? Orange : plain;

        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        vh.AddVert(new Vector3(r.xMin, r.yMax), prism ? Pink : plain, Vector2.zero);
        vh.AddVert(new Vector3(r.xMax, r.yMax), middle, Vector2.zero);
        vh.AddVert(new Vector3(r.xMax, r.yMin), prism ? Green : plain, Vector2.zero);
        vh.AddVert(new Vector3(r.xMin, r.yMin), middle, Vector2.zero);
        vh.AddTriangle(0, 1, 3);
        vh.AddTriangle(1, 2, 3);
    }
}
