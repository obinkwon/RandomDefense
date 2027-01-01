using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 고른 직업 옆 버튼과 꾹 누르기 원 (세로형 미리보기 combine-preview-portrait.html).
//   위: 판매 버튼(가격). 아래: 이 직업이 재료로 들어가고 지금 만들 수 있는 조합마다 결과 얼굴 버튼.
//         도박사를 고르면 같은 줄 맨 앞에 도박 버튼 (판매 버튼과 같은 모양. 올인: 마나 결정을 걸고 0~3배, JobAttack.Gamble).
//         증강 "묵직한 한 방"을 받을 직업을 아직 안 정했으면 그다음에 "묵직한 한 방" 버튼. 누르면 이 직업으로 정해진다.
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
    private const float GambleGap = 6f;        // 도박 버튼과 조합 버튼 사이
    private const float RingCells = 128f / 109f; // 원 지름 (칸)
    private const float RingHeight = 0.36f;      // 칸 가운데에서 원 가운데까지 (칸)

    private readonly List<CombinationTable.Recipe> recipes = new List<CombinationTable.Recipe>();
    private readonly List<CombinationTable.Recipe> shown = new List<CombinationTable.Recipe>();
    private RectTransform rect;
    private Canvas canvas;
    private int shownPrice = -1;
    private JobAttack gambler;        // 고른 도박사. 도박사가 아니면 null
    private CanvasGroup gambleGroup;  // 도박 버튼. 없으면 null
    private bool pickingHeavy;        // "묵직한 한 방" 버튼을 띄웠는지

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
        sellButton.gameObject.SetActive(show && !DailyTable.Now.noSell && !AugmentManager.IsHeavy(unit));
        combineRoot.gameObject.SetActive(show);
        if (!show)
            return;

        if (unit.JobData.sellPrice != shownPrice)
        {
            shownPrice = unit.JobData.sellPrice;
            sellPrice.text = shownPrice.ToString();
        }

        summon.SelectedRecipes(recipes);
        // 팔아서 사라진 도박사도 "없음"과 다르게 보도록 참조로 비교한다.
        JobAttack attack = unit.TryGetComponent(out JobAttack found) && found.CanGamble ? found : null;
        if (!ReferenceEquals(attack, gambler) || pickingHeavy != AugmentManager.IsPickingHeavy || !Same(recipes, shown))
        {
            gambler = attack;
            pickingHeavy = AugmentManager.IsPickingHeavy;
            BuildCombineButtons();
        }

        // 마나 결정이 모자라면 흐리게 (눌러도 안내만 나온다)
        if (gambleGroup != null && gambler != null)
            gambleGroup.alpha = ManaCrystalManager.Instance.CurrentCrystals >= gambler.GambleBet ? 1f : 0.5f;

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

        float left = 0f; // 다음 버튼의 왼쪽 끝
        gambleGroup = null;
        if (gambler != null)
        {
            Button button = BuildSideButton("Button_Gamble", "도박", ref left);
            TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true); // 앞: 이름, 뒤: 가격
            texts[texts.Length - 1].text = gambler.GambleBet.ToString();
            button.onClick.AddListener(() => gambler.Gamble());
            gambleGroup = button.gameObject.AddComponent<CanvasGroup>();
        }

        if (pickingHeavy)
        {
            Button button = BuildSideButton("Button_Heavy", "묵직한 한 방", ref left);
            Transform content = button.GetComponentInChildren<TMP_Text>(true).transform.parent;
            for (int i = 1; i < content.childCount; i++)
                content.GetChild(i).gameObject.SetActive(false); // 마나 결정 아이콘과 가격
            button.onClick.AddListener(() => SummonManager.Instance.PickHeavy());
        }

        float width = Mathf.Max(0f, left + (shown.Count > 0 ? shown.Count * CombineStep - (CombineStep - CombineWidth) : -GambleGap));
        combineRoot.sizeDelta = new Vector2(width, CombineHeight);
        for (int i = 0; i < shown.Count; i++)
        {
            CombinationTable.Recipe recipe = shown[i];
            GameObject go = new GameObject("Combine_" + recipe.result.id, typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(combineRoot, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(CombineWidth, CombineHeight);
            rt.anchoredPosition = new Vector2(left + i * CombineStep, 0f);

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

    // 도박·묵직한 한 방 버튼: 판매 버튼을 그대로 베껴 글자만 바꾼다 (코드로 붙인 판매 동작은 복사되지 않는다). left는 다음 버튼 자리로 옮긴다.
    private Button BuildSideButton(string name, string label, ref float left)
    {
        Button button = Instantiate(sellButton, combineRoot, false);
        button.name = name;
        button.gameObject.SetActive(true);
        RectTransform rt = (RectTransform)button.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(left, 0f);
        left += rt.sizeDelta.x + GambleGap;
        button.GetComponentInChildren<TMP_Text>(true).text = label;
        return button;
    }
}
