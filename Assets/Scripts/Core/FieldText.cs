using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 필드 위에 잠깐 떠오르는 글씨 (풍작 +10% 등). 미리보기 combine-preview-portrait.html .cp-skt 기준:
// 이펙트(32×32) 오른쪽, 이펙트 아래에서 1/4 높이에 왼쪽 아래를 맞추고 1.2초 동안 10번에 나눠 1/3칸 떠오른 뒤 사라진다.
public class FieldText : MonoBehaviour
{
    private static readonly Color TextColor = new Color32(0x7D, 0xFF, 0x8A, 0xFF);
    private static readonly Color OutlineColor = new Color32(0x1D, 0x14, 0x0D, 0xFF);
    private const float FontSize = 2f;         // 미리보기 18px ÷ 칸 90px = 0.2칸
    private const float Rise = 30f / 90f;      // 미리보기 30px = 1/3칸
    private const float RiseTime = 1.08f;      // 1.2초의 90%까지 떠오르고 마지막 10%는 멈춰 있다
    private const float LifeTime = 1.2f;
    private const int Steps = 10;
    private const float OffsetX = (16f + 3f) / 109f; // 이펙트 반폭 + 3px
    private const float OffsetY = 8f / 109f;          // 이펙트 높이의 1/4

    // 다 뜬 글씨는 지우지 않고 꺼 두었다가 다시 쓴다.
    private static readonly Stack<FieldText> Pool = new Stack<FieldText>();

    private TextMeshPro tmp;
    private Vector3 start;
    private float age;

    // effectBottom: 함께 나오는 32×32 이펙트의 아래 가운데.
    public static void Show(string text, Vector3 effectBottom)
    {
        FieldText field = null;
        // 씬이 바뀌면 지워진 것이 남아 있을 수 있으니 건너뛴다.
        while (field == null && Pool.Count > 0)
            field = Pool.Pop();
        if (field == null)
            field = Create();

        field.tmp.text = text;
        field.start = effectBottom + new Vector3(OffsetX, OffsetY, 0f);
        field.age = 0f;
        field.transform.position = field.start;
        field.gameObject.SetActive(true);
    }

    private static FieldText Create()
    {
        EffectLibrary lib = EffectLibrary.Instance;

        GameObject go = new GameObject("FieldText", typeof(TextMeshPro), typeof(FieldText));
        TextMeshPro tmp = go.GetComponent<TextMeshPro>();
        if (lib != null && lib.fieldFont != null)
            tmp.font = lib.fieldFont;
        tmp.fontSize = FontSize;
        tmp.color = TextColor;
        tmp.alignment = TextAlignmentOptions.BottomLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.pivot = Vector2.zero;
        tmp.rectTransform.sizeDelta = new Vector2(3f, 0.5f);
        tmp.outlineColor = OutlineColor;
        tmp.outlineWidth = 0.2f;
        tmp.GetComponent<MeshRenderer>().sortingOrder = 55;

        FieldText field = go.GetComponent<FieldText>();
        field.tmp = tmp;
        return field;
    }

    private void Update()
    {
        age += Time.deltaTime;

        if (age >= LifeTime)
        {
            gameObject.SetActive(false);
            Pool.Push(this);
            return;
        }

        float step = Mathf.Min(Steps, Mathf.Floor(age / RiseTime * Steps)) / Steps;
        transform.position = start + new Vector3(0f, Rise * step, 0f);
    }
}
