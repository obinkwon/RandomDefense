using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 마나 결정으로 직업을 소환해 빈 칸에 자동 배치한다. 등급을 먼저 뽑고 그 등급 안에서 직업을 균등하게 뽑는다.
public class SummonManager : MonoBehaviour
{
    public static SummonManager Instance { get; private set; }

    [SerializeField] private int summonCost = 6;
    [SerializeField] private SummonRates rates;
    [SerializeField] private JobData[] jobs;
    [SerializeField] private JobUnit jobUnitPrefab;
    [SerializeField] private CombinationTable combinations;
    [Tooltip("필드 가운데의 고정 배치 칸 (기본 6×3)")]
    [SerializeField] private Transform[] slots;

    [Header("선택 표시")]
    [Tooltip("일반 모드에서 누른 직업을 감싸는 꺾쇠 (unit_select)")]
    [SerializeField] private Sprite selectSprite;
    [Tooltip("사거리 원 안쪽을 옅게 채우는 원 (지름 2칸)")]
    [SerializeField] private Sprite rangeFillSprite;

    [Header("판매 표시")]
    [Tooltip("판매 모드에서 고른 직업 머리 위 표시 바탕 (9칸 나눔)")]
    [SerializeField] private Sprite sellTagSprite;
    [SerializeField] private Sprite crystalSprite;

    private JobUnit[] occupants;
    // 일반 모드에서 고른 칸 (-1이면 없음)과 그 표시
    private int selected = -1;
    private GameObject selectMark;
    private GameObject rangeCircle;
    // 조합 모드에서 고른 칸과 그 칸의 발판
    private readonly List<int> picks = new List<int>();
    private readonly List<GameObject> pickMarks = new List<GameObject>();

    // 판매 모드에서 고른 칸과 그 머리 위 표시
    private readonly List<int> sellPicks = new List<int>();
    // 소환 이펙트가 도는 동안 비워 두는 칸 (직업은 0.3초 뒤에 나온다)
    private readonly HashSet<int> summoning = new HashSet<int>();
    private readonly List<GameObject> sellTags = new List<GameObject>();

    // 일반 모드에서 고른 직업 (없으면 null)
    public JobUnit SelectedUnit => selected >= 0 ? occupants[selected] : null;
    public bool CombineMode { get; private set; }
    public bool SellMode { get; private set; }
    public int PickCount => picks.Count;
    public int SellPickCount => sellPicks.Count;

    // 고른 직업을 모두 팔면 돌려받는 마나 결정
    public int SellTotal
    {
        get
        {
            int total = 0;
            foreach (int slot in sellPicks)
                total += occupants[slot].JobData.sellPrice;
            return total;
        }
    }

    public CombinationTable Combinations => combinations;

    public int SummonCost => summonCost;
    public bool HasEmptySlot => FindEmptySlot() >= 0;
    public IReadOnlyList<JobUnit> Occupants => occupants;

    private void Awake()
    {
        Instance = this;
        occupants = new JobUnit[slots.Length];
    }

    // 필드 누르기 (마우스·터치 공통). 공통 이펙트 시안 "선택·사거리·조합 모드 미리보기" 기준.
    // 일반 모드: 직업을 누르면 꺾쇠와 사거리 원으로 선택. 고른 채로 빈 칸을 누르면 이동, 다른 직업을 누르면 자리 바꿈,
    // 같은 직업을 다시 누르거나 칸 밖을 누르면 해제.
    // 조합 모드: 직업을 누르면 재료로 고른다 (개수 제한 없음, 다시 누르면 뺀다).
    private void Update()
    {
        // 조합·판매로 고른 직업이 사라지면 선택도 푼다.
        if (selected >= 0 && occupants[selected] == null)
            Select(-1);

        Pointer pointer = Pointer.current;
        if (pointer == null || Camera.main == null || !pointer.press.wasPressedThisFrame)
            return;

        // UI(조합표 창과 뒤 가림막 포함) 위를 누르면 필드는 반응하지 않는다.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (GameManager.Instance.CurrentState != GameState.Playing)
            return;

        Vector3 world = Camera.main.ScreenToWorldPoint(pointer.position.ReadValue());
        int slot = SlotAt(world);
        bool hasUnit = slot >= 0 && occupants[slot] != null;

        if (SellMode)
        {
            if (hasUnit)
                ToggleSellPick(slot);
        }
        else if (CombineMode)
        {
            if (hasUnit)
                TogglePick(slot);
        }
        else if (selected < 0 || slot < 0 || slot == selected)
        {
            Select(hasUnit && slot != selected ? slot : -1);
        }
        else
        {
            MoveOrSwap(selected, slot);
            Select(-1);
        }
    }

    // from 칸의 직업을 to 칸으로 옮긴다. to에 직업이 있으면 서로 자리를 바꾼다.
    private void MoveOrSwap(int from, int to)
    {
        JobUnit a = occupants[from];
        JobUnit b = occupants[to];
        occupants[to] = a;
        occupants[from] = b;
        a.MoveTo(to, slots[to].position);
        if (b != null)
            b.MoveTo(from, slots[from].position);
    }

    // 칸 하나를 선택한다. -1이면 선택을 푼다.
    private void Select(int slot)
    {
        selected = slot;
        if (selectMark != null) Destroy(selectMark);
        if (rangeCircle != null) Destroy(rangeCircle);
        if (slot < 0)
            return;

        Vector3 pos = slots[slot].position;

        // 꺾쇠는 머리 쪽을 감싸도록 칸 가운데보다 0.33칸 위 (DesignPreview combine-preview.html)
        selectMark = new GameObject("SelectMark", typeof(SpriteRenderer));
        selectMark.transform.position = pos + new Vector3(0f, 0.33f, 0f);
        SpriteRenderer mark = selectMark.GetComponent<SpriteRenderer>();
        mark.sprite = selectSprite;
        mark.sortingOrder = 20;

        rangeCircle = RangeCircle(pos, occupants[slot].JobData.attackRange);
    }

    // 점선: 흰·투명 두 칸짜리 텍스처를 선을 따라 반복한다 (1칸에 3번). 한 번 만들어 계속 쓴다.
    private static Material dashMaterial;

    // 스프라이트 기본 재질(프로젝트 렌더러에 맞는 것)을 복제해 점선 텍스처만 바꾼다.
    private static Material DashMaterial(Material spriteMaterial)
    {
        if (dashMaterial != null)
            return dashMaterial;

        Texture2D dash = new Texture2D(2, 1) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        dash.SetPixels(new[] { Color.white, Color.clear });
        dash.Apply();
        return dashMaterial = new Material(spriteMaterial) { mainTexture = dash };
    }

    // 사거리 원: 흰 점선 테두리 + 옅은 흰 안쪽. 반지름 = 사거리(칸).
    private GameObject RangeCircle(Vector3 center, float radius)
    {
        GameObject root = new GameObject("RangeCircle");
        root.transform.position = center;
        // 한 단 올린 시점에 맞춰 세로를 1.4배 눌러 타원으로 그린다 (판정은 원 그대로).
        root.transform.localScale = new Vector3(1f, 1f / 1.4f, 1f);

        // 안쪽 원 그림은 지름 2칸이라 반지름만큼 키운다.
        GameObject fillObject = new GameObject("Fill", typeof(SpriteRenderer));
        fillObject.transform.SetParent(root.transform, false);
        fillObject.transform.localScale = Vector3.one * radius;
        SpriteRenderer fill = fillObject.GetComponent<SpriteRenderer>();
        fill.sprite = rangeFillSprite;
        fill.color = new Color(1f, 1f, 1f, 0.08f);
        fill.sortingOrder = 15;

        LineRenderer line = new GameObject("Dash", typeof(LineRenderer)).GetComponent<LineRenderer>();
        line.transform.SetParent(root.transform, false);
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = 0.05f;
        line.material = DashMaterial(fill.sharedMaterial);
        line.textureMode = LineTextureMode.Tile;
        line.textureScale = new Vector2(3f, 1f);
        line.sortingOrder = 16;

        const int points = 64;
        line.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            float t = i * Mathf.PI * 2f / points;
            line.SetPosition(i, new Vector3(Mathf.Cos(t), Mathf.Sin(t)) * radius);
        }

        return root;
    }

    // 칸 간격이 1이라 반 칸 안에 있으면 그 칸으로 본다. 없으면 -1.
    public int SlotAt(Vector2 world)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (Vector2.Distance(world, slots[i].position) <= 0.5f)
                return i;
        }

        return -1;
    }

    public bool TrySummon()
    {
        if (GameManager.Instance.CurrentState != GameState.Playing || CombineMode || SellMode)
            return false;

        int slot = FindEmptySlot();

        // 빈 칸이 없으면 소환할 수 없고 마나 결정도 쓰지 않는다.
        if (slot < 0)
        {
            Debug.Log("빈 칸이 없습니다.");
            return false;
        }

        JobData job = RollJob();

        if (job == null || !ManaCrystalManager.Instance.SpendCrystals(summonCost))
            return false;

        StartCoroutine(SummonAt(job, slot));
        return true;
    }

    // DesignPreview combine-preview.html: 차원문 2프레임을 0.3초씩, 첫 프레임이 끝날 때 직업이 나온다.
    // 그림을 1.2칸 정사각에 맞춰 늘리고 칸 가운데보다 0.04칸 위에 둔다. 직업(0) 뒤, 그림자·발판(-11, -10) 위에 그린다.
    private IEnumerator SummonAt(JobData job, int slot)
    {
        summoning.Add(slot);
        GameObject fx = EffectLibrary.Play(EffectLibrary.Instance.summonPortal, slots[slot].position + new Vector3(0f, 0.04f, 0f), -5, 1f / 0.3f);
        if (fx != null)
        {
            Vector2 size = fx.GetComponent<SpriteRenderer>().sprite.bounds.size;
            fx.transform.localScale = new Vector3(1.2f / size.x, 1.2f / size.y, 1f);
        }

        yield return new WaitForSeconds(0.3f);
        summoning.Remove(slot);

        // 기다리는 사이 다른 직업이 이 칸으로 옮겨 왔으면 다른 빈 칸에 놓는다. 빈 칸이 없으면 마나 결정을 돌려준다.
        int target = occupants[slot] == null ? slot : FindEmptySlot();
        if (target < 0)
            ManaCrystalManager.Instance.AddCrystals(summonCost);
        else
            Place(job, target);
    }

    public JobUnit Place(JobData job, int slot)
    {
        JobUnit unit = Instantiate(jobUnitPrefab, slots[slot].position, Quaternion.identity);
        unit.Init(job, slot);
        occupants[slot] = unit;

        // 발밑 그림자: 0.4×0.29칸 타원, 재료 발판(-10)보다 아래
        GameObject shadow = new GameObject("Shadow", typeof(SpriteRenderer));
        shadow.transform.SetParent(unit.transform, false);
        shadow.transform.localScale = new Vector3(0.2f, 0.145f, 1f);
        SpriteRenderer sr = shadow.GetComponent<SpriteRenderer>();
        sr.sprite = rangeFillSprite;
        sr.color = new Color(0f, 0f, 0f, 0.35f);
        sr.sortingOrder = -11;
        return unit;
    }

    // 되팔기: 판매 가격만큼 마나 결정을 돌려받고 칸을 비운다 (F-16).
    public void Sell(JobUnit unit)
    {
        ManaCrystalManager.Instance.AddCrystals(unit.JobData.sellPrice);
        // 시안: 판매 연기는 칸 가운데보다 0.28칸 위에서 피어오른다.
        EffectLibrary.Play(EffectLibrary.Instance.sell, unit.transform.position + new Vector3(0f, 0.28f, 0f));
        Remove(unit);
    }

    public void Remove(JobUnit unit)
    {
        if (unit.SlotIndex >= 0 && occupants[unit.SlotIndex] == unit)
            occupants[unit.SlotIndex] = null;

        Destroy(unit.gameObject);
    }

    // 지금 필드로 만들 수 있는 조합법 목록.
    public List<CombinationTable.Recipe> MakeableRecipes()
    {
        List<JobData> field = new List<JobData>();
        foreach (JobUnit unit in occupants)
        {
            if (unit != null)
                field.Add(unit.JobData);
        }

        return combinations.Makeable(field);
    }

    // 판매 모드 켜기/끄기. 켤 때 선택한 직업이 있으면 그 직업을 고른 채로 시작한다 (DesignPreview combine-preview.html).
    public void SetSellMode(bool on)
    {
        int keep = on && !CombineMode ? selected : -1;
        SellMode = on && !CombineMode;
        Select(-1);
        for (int i = sellPicks.Count - 1; i >= 0; i--)
            ToggleSellPick(sellPicks[i]);
        if (keep >= 0 && occupants[keep] != null)
            ToggleSellPick(keep);
    }

    // 판매 모드에서 직업을 누르면 고르고(흐리게 + 머리 위 "+가격"), 다시 누르면 뺀다.
    private void ToggleSellPick(int slot)
    {
        JobUnit unit = occupants[slot];
        int index = sellPicks.IndexOf(slot);
        if (index >= 0)
        {
            sellPicks.RemoveAt(index);
            Destroy(sellTags[index]);
            sellTags.RemoveAt(index);
            if (unit != null)
                unit.GetComponent<SpriteRenderer>().color = Color.white;
            return;
        }

        unit.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.55f);
        sellPicks.Add(slot);
        sellTags.Add(SellTag(slots[slot].position + new Vector3(0f, 1f, 0f), unit.JobData.sellPrice));
    }

    // 금색 테두리 바탕 위에 마나 결정 아이콘과 "+가격" (1칸 = 75px 시안 크기).
    private GameObject SellTag(Vector3 position, int price)
    {
        GameObject tag = new GameObject("SellTag", typeof(SpriteRenderer));
        tag.transform.position = position;
        SpriteRenderer back = tag.GetComponent<SpriteRenderer>();
        back.sprite = sellTagSprite;
        back.drawMode = SpriteDrawMode.Sliced;
        back.size = new Vector2(0.72f, 0.32f);
        back.sortingOrder = 30;

        SpriteRenderer icon = new GameObject("Icon", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        icon.transform.SetParent(tag.transform, false);
        icon.transform.localPosition = new Vector3(-0.17f, 0f, 0f);
        icon.sprite = crystalSprite;
        icon.sortingOrder = 31;
        // 아이콘을 18px(0.24칸) 크기로 맞춘다.
        if (crystalSprite != null)
            icon.transform.localScale = Vector3.one * (0.24f / crystalSprite.bounds.size.y);

        Text(tag.transform, new Vector3(0.12f, 0f, 0f), "+" + price, 1.9f, 31);
        return tag;
    }

    // 월드에 그리는 굵은 하늘색 글자 (마나 결정 색, 어두운 테두리)
    private static TextMeshPro Text(Transform parent, Vector3 localPosition, string value, float size, int order)
    {
        TextMeshPro text = new GameObject("Text", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.transform.localPosition = localPosition;
        text.rectTransform.sizeDelta = new Vector2(1f, 0.4f);
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.624f, 0.847f, 1f); // #9fd8ff
        text.outlineWidth = 0.25f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.alignment = TextAlignmentOptions.Center;
        text.sortingOrder = order;
        return text;
    }

    // 고른 직업을 한 번에 판다. 칸마다 판매 이펙트와 떠오르는 "+가격". 고른 게 없으면 false.
    public bool SellPicked()
    {
        if (GameManager.Instance.CurrentState != GameState.Playing || sellPicks.Count == 0)
            return false;

        List<JobUnit> sold = sellPicks.ConvertAll(slot => occupants[slot]);
        // 판매 모드는 취소를 누를 때까지 유지한다. 고른 것만 비운다.
        SetSellMode(true);
        foreach (JobUnit unit in sold)
        {
            Vector3 pos = unit.transform.position;
            StartCoroutine(FloatUp(Text(null, pos + new Vector3(0f, 0.8f, 0f), "+" + unit.JobData.sellPrice, 2.9f, 40)));
            Sell(unit);
        }

        return true;
    }

    // 0.8초 동안 0.37칸 올라가며 끝 30%에서 사라진다.
    private static IEnumerator FloatUp(TextMeshPro text)
    {
        Vector3 start = text.transform.position;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = t / 0.8f;
            text.transform.position = start + new Vector3(0f, 0.37f * (1f - (1f - k) * (1f - k)), 0f);
            text.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            yield return null;
        }

        Destroy(text.gameObject);
    }

    // 조합 모드 켜기/끄기. 켜고 끌 때마다 고른 재료를 비운다.
    public void SetCombineMode(bool on)
    {
        CombineMode = on && !SellMode;
        Select(-1);
        picks.Clear();
        foreach (GameObject mark in pickMarks)
            Destroy(mark);
        pickMarks.Clear();
    }

    // 조합 모드에서 직업을 누르면 재료로 고르고, 다시 누르면 뺀다.
    private void TogglePick(int slot)
    {
        int index = picks.IndexOf(slot);
        if (index >= 0)
        {
            picks.RemoveAt(index);
            Destroy(pickMarks[index]);
            pickMarks.RemoveAt(index);
            return;
        }

        // 직업 그림 아래에 깔리도록 낮은 순서로 그린다. 시안처럼 두 프레임을 0.3초씩 번갈아.
        GameObject mark = EffectLibrary.Loop(EffectLibrary.Instance.combinePick, slots[slot].position, -10);
        mark.GetComponent<FrameAnimator>().FramesPerSecond = 1f / 0.3f;
        picks.Add(slot);
        pickMarks.Add(mark);
    }

    // 고른 재료로 조합한다. 맞는 조합법이 없으면 아무 일도 없다.
    // 재료를 지우고 결과 직업을 첫 번째로 고른 칸에 놓는다. 비용 없음.
    public bool CombinePicked()
    {
        if (GameManager.Instance.CurrentState != GameState.Playing || picks.Count < 2)
            return false;

        List<JobData> materials = picks.ConvertAll(slot => occupants[slot].JobData);
        JobData result = combinations.Find(materials);
        if (result == null)
            return false;

        int target = picks[0];
        foreach (int slot in picks)
            Remove(occupants[slot]);

        // 조합 모드는 취소를 누를 때까지 유지한다. 고른 재료만 비운다.
        SetCombineMode(true);
        Place(result, target);
        CombinationTable.MarkFound(result);
        EffectLibrary lib = EffectLibrary.Instance;
        EffectLibrary.Play(result.grade == JobGrade.Hidden ? lib.combineHidden : lib.combineResonance, slots[target].position);
        return true;
    }

    private int FindEmptySlot()
    {
        for (int i = 0; i < occupants.Length; i++)
        {
            if (occupants[i] == null && !summoning.Contains(i))
                return i;
        }

        return -1;
    }

    private JobData RollJob()
    {
        // ponytail: 이미지가 없는 직업은 아직 소환되지 않게 뺀다. 직업 이미지가 다 생기면 이 조건을 지운다.
        List<JobData> ready = new List<JobData>();
        foreach (JobData job in jobs)
        {
            if (job.idleSprite != null)
                ready.Add(job);
        }

        if (ready.Count == 0)
        {
            Debug.LogError("소환할 수 있는 직업(이미지 있음)이 없습니다.", this);
            return null;
        }

        // 뽑힌 등급에 나올 직업이 없으면 다시 뽑는다. 남은 등급끼리 확률 비율이 그대로 유지된다.
        for (int attempt = 0; attempt < 100; attempt++)
        {
            JobGrade grade = rates.RollGrade(Random.value);
            List<JobData> pool = ready.FindAll(job => job.grade == grade);

            if (pool.Count > 0)
                return pool[Random.Range(0, pool.Count)];
        }

        return ready[Random.Range(0, ready.Count)];
    }
}
