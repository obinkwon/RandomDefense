using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 고른 직업 옆 버튼과 꾹 누르기 원 (세로형 미리보기 combine-preview-portrait.html).
//   위: 판매 버튼(가격). 아래: 이 직업이 재료로 들어가고 지금 만들 수 있는 조합마다 결과 얼굴 버튼.
//   버튼은 화면 좌우 밖으로 나가지 않게 안쪽으로 민다. 메뉴 RandomDefense > HUD 배치 가 만든다.
public class UnitActions : MonoBehaviour
{
    [SerializeField] private Button sellButton;
    [SerializeField] private TMP_Text sellPrice;
    [Tooltip("조합 버튼이 들어가는 자리 (버튼은 코드로 만든다)")]
    [SerializeField] private RectTransform combineRoot;
    [Tooltip("꾹 누르기 원: 어두운 빈 원. 자식 holdFill이 12시부터 시계 방향으로 찬다")]
    [SerializeField] private RectTransform holdRing;
    [SerializeField] private Image holdFill;
    [SerializeField] private RecipeTablePanel tablePanel;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite cardFrame;

    // 미리보기 px × 1.6
    private const float SideMargin = 13f;
    private const float SellTop = 179f;        // 칸 가운데에서 판매 버튼 위 끝까지
    private const float CombineTop = 77f;      // 칸 가운데에서 조합 버튼 위 끝까지 (아래로)
    private const float CombineWidth = 122f, CombineHeight = 118f, CombineStep = 128f;
    private const float RingCells = 128f / 109f; // 원 지름 (칸)
    private const float RingHeight = 0.36f;      // 칸 가운데에서 원 가운데까지 (칸)

    private readonly List<CombinationTable.Recipe> recipes = new List<CombinationTable.Recipe>();
    private readonly List<CombinationTable.Recipe> shown = new List<CombinationTable.Recipe>();
    private RectTransform rect;
    private Canvas canvas;
    private int shownPrice = -1;

    private void Awake()
    {
        rect = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        sellButton.onClick.AddListener(() => SummonManager.Instance.SellSelected());
    }

    private void LateUpdate()
    {
        SummonManager summon = SummonManager.Instance;
        if (summon == null || Camera.main == null)
            return;

        UpdateRing(summon);

        JobUnit unit = summon.Selected;
        bool show = unit != null && !tablePanel.IsOpen && GameManager.Instance.CurrentState == GameState.Playing;
        sellButton.gameObject.SetActive(show);
        combineRoot.gameObject.SetActive(show);
        if (!show)
            return;

        if (unit.JobData.sellPrice != shownPrice)
        {
            shownPrice = unit.JobData.sellPrice;
            sellPrice.text = shownPrice.ToString();
        }

        summon.SelectedRecipes(recipes);
        if (!Same(recipes, shown))
            BuildCombineButtons();

        Vector2 slot = ToLocal(summon.SlotPosition(unit.SlotIndex));
        Put((RectTransform)sellButton.transform, slot.x, slot.y + SellTop);
        Put(combineRoot, slot.x, slot.y - CombineTop);
    }

    private void UpdateRing(SummonManager summon)
    {
        bool show = summon.TryGetHold(out Vector3 center, out float fill);
        holdRing.gameObject.SetActive(show);
        if (!show)
            return;

        float cell = ToLocal(center + Vector3.right).x - ToLocal(center).x;
        holdRing.sizeDelta = Vector2.one * (cell * RingCells);
        holdRing.anchoredPosition = ToLocal(center + new Vector3(0f, RingHeight, 0f)) - rect.rect.center;
        holdFill.fillAmount = fill;
    }

    // 월드 위치 → 이 RectTransform 안의 좌표
    private Vector2 ToLocal(Vector3 world)
    {
        Canvas root = canvas.rootCanvas;
        Camera uiCam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        Vector2 screen = Camera.main.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, uiCam, out Vector2 local);
        return local;
    }

    // 위 끝 가운데를 (x, top)에 둔다. 화면 좌우 SideMargin 안으로 민다. 앵커는 부모 가운데, 기준점은 위 가운데.
    private void Put(RectTransform target, float x, float top)
    {
        Rect area = rect.rect;
        float half = target.rect.width / 2f;
        float min = area.xMin + SideMargin + half;
        float max = area.xMax - SideMargin - half;
        x = min > max ? area.center.x : Mathf.Clamp(x, min, max);
        target.anchoredPosition = new Vector2(x, top) - area.center;
    }

    private static bool Same(List<CombinationTable.Recipe> a, List<CombinationTable.Recipe> b)
    {
        if (a.Count != b.Count)
            return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
                return false;
        }

        return true;
    }

    private void BuildCombineButtons()
    {
        shown.Clear();
        shown.AddRange(recipes);
        for (int i = combineRoot.childCount - 1; i >= 0; i--)
            Destroy(combineRoot.GetChild(i).gameObject);

        combineRoot.sizeDelta = new Vector2(Mathf.Max(0f, shown.Count * CombineStep - (CombineStep - CombineWidth)), CombineHeight);
        for (int i = 0; i < shown.Count; i++)
        {
            CombinationTable.Recipe recipe = shown[i];
            GameObject go = new GameObject("Combine_" + recipe.result.id, typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(combineRoot, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(CombineWidth, CombineHeight);
            rt.anchoredPosition = new Vector2(i * CombineStep, 0f);

            Image frame = go.GetComponent<Image>();
            frame.sprite = cardFrame;
            frame.type = Image.Type.Tiled;
            frame.pixelsPerUnitMultiplier = 1f / 1.6f;
            Button button = go.GetComponent<Button>();
            button.targetGraphic = frame;
            button.onClick.AddListener(() => SummonManager.Instance.Combine(recipe));

            RectTransform face = RecipeTablePanel.FaceBox(rt, recipe.result, 64f, font, null);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0.5f, 1f);
            face.anchoredPosition = new Vector2(0f, -15f);
            foreach (Graphic graphic in face.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;

            GameObject nameGo = new GameObject("Name", typeof(RectTransform));
            RectTransform nameRect = (RectTransform)nameGo.transform;
            nameRect.SetParent(rt, false);
            nameRect.anchorMin = Vector2.zero;
            nameRect.anchorMax = new Vector2(1f, 0f);
            nameRect.pivot = new Vector2(0.5f, 0f);
            nameRect.offsetMin = new Vector2(4f, 13f);
            nameRect.offsetMax = new Vector2(-4f, 37f);
            TMP_Text text = RecipeTablePanel.Text(nameRect, recipe.result.jobName, 18f, font);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
        }
    }
}
