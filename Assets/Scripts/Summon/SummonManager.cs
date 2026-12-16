using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 마나 결정으로 직업을 소환한다. 등급을 먼저 뽑고 그 등급 안에서 직업을 균등하게 뽑는다.
// 필드 누르기 (Design/Preview/combine-preview-portrait.html):
//   빈 칸: 고른 직업이 없으면 그 칸에 소환, 있으면 모두 풀기.
//   직업: 더 고르기 (이미 고른 직업이면 빼기). 아래 버튼 줄(GameUI)이 조합·판매·이동·취소로 바뀐다.
//   이동 중: 빈 칸이면 옮기고, 다른 직업이면 자리 바꿈, 고른 직업이면 이동 취소.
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
    [Tooltip("고른 직업을 감싸는 꺾쇠 (unit_select)")]
    [SerializeField] private Sprite selectSprite;
    [Tooltip("유닛 발밑 그림자에 쓰는 원 (지름 2칸)")]
    [SerializeField] private Sprite rangeFillSprite;

    private JobUnit[] occupants;
    // 고른 칸 (고른 순서). 마지막 칸 기준으로 직업 정보·사거리 네모를 띄운다.
    private readonly List<int> sels = new List<int>();
    private readonly List<GameObject> selectMarks = new List<GameObject>();
    private GameObject rangeSquare;
    // 이동 중일 때 옮길 수 있는 칸에 그리는 점선 네모
    private readonly List<GameObject> targetMarks = new List<GameObject>();
    // 소환 이펙트가 도는 동안 비워 두는 칸 (직업은 0.3초 뒤에 나온다)
    private readonly HashSet<int> summoning = new HashSet<int>();

    public int SelectedCount => sels.Count;
    // 마지막에 고른 직업 (없으면 null)
    public JobUnit LastSelected => sels.Count > 0 ? occupants[sels[sels.Count - 1]] : null;
    public bool Moving { get; private set; }

    // 고른 직업을 모두 팔면 돌려받는 마나 결정
    public int SellTotal
    {
        get
        {
            int total = 0;
            foreach (int slot in sels)
                total += occupants[slot].JobData.sellPrice;
            return total;
        }
    }

    public CombinationTable Combinations => combinations;

    public int SummonCost => summonCost;
    public IReadOnlyList<JobUnit> Occupants => occupants;

    private void Awake()
    {
        Instance = this;
        occupants = new JobUnit[slots.Length];
    }

    private void Update()
    {
        RefreshEmptyMarks();

        // 다른 이유로 사라진 직업은 선택에서 뺀다.
        if (sels.RemoveAll(slot => occupants[slot] == null) > 0)
        {
            Moving = Moving && sels.Count == 1;
            RefreshMarks();
        }

        Pointer pointer = Pointer.current;
        if (pointer == null || Camera.main == null || !pointer.press.wasPressedThisFrame)
            return;

        // UI(조합표 창과 뒤 가림막 포함) 위를 누르면 필드는 반응하지 않는다.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (GameManager.Instance.CurrentState != GameState.Playing)
            return;

        Vector3 world = Camera.main.ScreenToWorldPoint(pointer.position.ReadValue());
        Tap(SlotAt(world));
    }

    // 칸 하나를 누른다 (-1: 배치 칸 밖).
    private void Tap(int slot)
    {
        bool hasUnit = slot >= 0 && occupants[slot] != null;

        if (Moving)
        {
            int from = sels[sels.Count - 1];
            if (slot == from)
            {
                SetMoving(false);
                return;
            }

            if (slot >= 0 && !summoning.Contains(slot))
                MoveOrSwap(from, slot);
            ClearSelection();
            return;
        }

        if (hasUnit)
        {
            if (!sels.Remove(slot))
                sels.Add(slot);
            RefreshMarks();
            return;
        }

        // 빈 칸이나 칸 밖: 고른 직업이 있으면 모두 풀고, 없으면 누른 빈 칸에 소환한다.
        if (sels.Count > 0)
            ClearSelection();
        else if (slot >= 0)
            TrySummonAt(slot);
    }

    public void ClearSelection()
    {
        sels.Clear();
        Moving = false;
        RefreshMarks();
    }

    // 고른 직업이 하나일 때만 이동을 켤 수 있다. 다시 누르면 끈다.
    public void SetMoving(bool on)
    {
        Moving = on && sels.Count == 1;
        RefreshMarks();
    }

    // 빈 칸에만 점선 네모(맵 배치가 칸마다 붙인 SpriteRenderer)를 보인다.
    // 직업이 있거나, 소환 중이거나, 이동할 칸 표시가 떠 있으면 숨긴다.
    private void RefreshEmptyMarks()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null || !slots[i].TryGetComponent(out SpriteRenderer mark))
                continue;

            mark.enabled = occupants[i] == null && !summoning.Contains(i) && !Moving;
        }
    }

    // from 칸의 직업을 to 칸으로 옮긴다. to에 직업이 있으면 서로 자리를 바꾼다.
    private void MoveOrSwap(int from, int to)
    {
        JobUnit a = occupants[from];
        JobUnit b = occupants[to];
        occupants[to] = a;
        occupants[from] = b;
        a.MoveTo(to, UnitPosition(to));
        if (b != null)
            b.MoveTo(from, UnitPosition(from));
    }

    // 고른 직업마다 꺾쇠, 마지막에 고른 직업에 사거리 네모, 이동 중이면 옮길 수 있는 칸에 점선 네모.
    private void RefreshMarks()
    {
        foreach (GameObject mark in selectMarks)
            Destroy(mark);
        selectMarks.Clear();
        foreach (GameObject mark in targetMarks)
            Destroy(mark);
        targetMarks.Clear();
        if (rangeSquare != null)
            Destroy(rangeSquare);

        // 꺾쇠는 칸 가운데에 두고 직업(0) 뒤, 그림자(-11) 위에 그린다 (미리보기 .cp-br). 유닛과 같은 PPU 109라 늘리지 않는다.
        foreach (int slot in sels)
        {
            GameObject mark = new GameObject("SelectMark", typeof(SpriteRenderer));
            mark.transform.position = slots[slot].position;
            SpriteRenderer sr = mark.GetComponent<SpriteRenderer>();
            sr.sprite = selectSprite;
            sr.sortingOrder = -3;
            selectMarks.Add(mark);
        }

        if (sels.Count == 0)
            return;

        int last = sels[sels.Count - 1];
        rangeSquare = RangeSquare(slots[last].position, occupants[last].JobData.attackRange);

        if (!Moving)
            return;

        for (int i = 0; i < slots.Length; i++)
        {
            if (i != last)
                targetMarks.Add(TargetMark(slots[i].position));
        }
    }

    // 이동할 수 있는 칸: 칸 안쪽 8%를 띄운 흰 점선 네모 (미리보기 .cp-tg).
    private GameObject TargetMark(Vector3 center)
    {
        LineRenderer line = new GameObject("MoveTarget", typeof(LineRenderer)).GetComponent<LineRenderer>();
        line.transform.position = center;
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = 0.035f;
        line.material = dashMaterial; // 사거리 네모(RefreshMarks에서 먼저 그림)가 만들어 둔 점선 재질
        line.textureMode = LineTextureMode.Tile;
        line.textureScale = new Vector2(4f, 1f);
        line.startColor = line.endColor = new Color(1f, 1f, 1f, 0.75f);
        line.sortingOrder = 16;
        const float h = 0.42f;
        line.positionCount = 4;
        line.SetPositions(new[] { new Vector3(-h, -h), new Vector3(h, -h), new Vector3(h, h), new Vector3(-h, h) });
        return line.gameObject;
    }

    // 점선: 흰·투명 두 칸짜리 텍스처를 선을 따라 반복한다 (1칸에 3번). 한 번 만들어 계속 쓴다.
    private static Material dashMaterial;
    private static Sprite squareSprite;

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

    // 사거리 네모: 흰 점선 테두리 + 옅은 흰 안쪽. 가운데에서 가로·세로 각각 사거리(칸)까지 (판정 JobTargeting.InRange와 같음).
    private GameObject RangeSquare(Vector3 center, float radius)
    {
        GameObject root = new GameObject("RangeSquare");
        root.transform.position = center;

        // 흰 1칸 네모를 한 변 2×사거리로 키운다.
        if (squareSprite == null)
            squareSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        GameObject fillObject = new GameObject("Fill", typeof(SpriteRenderer));
        fillObject.transform.SetParent(root.transform, false);
        fillObject.transform.localScale = Vector3.one * radius * 2f;
        SpriteRenderer fill = fillObject.GetComponent<SpriteRenderer>();
        fill.sprite = squareSprite;
        fill.color = new Color(1f, 1f, 1f, 0.02f);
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

        float r = radius;
        line.positionCount = 4;
        line.SetPositions(new[] { new Vector3(-r, -r), new Vector3(r, -r), new Vector3(r, r), new Vector3(-r, r) });

        return root;
    }

    // 배치 칸 맨 위 줄의 위 끝 월드 y (칸 가운데에서 반 칸 위). 없으면 NaN. 직업 정보 창이 이 아래로 넘지 않게 쓴다 (GameUI).
    public float SlotTopY
    {
        get
        {
            float y = float.NegativeInfinity;
            foreach (Transform s in slots)
                if (s != null)
                    y = Mathf.Max(y, s.position.y);
            return float.IsNegativeInfinity(y) ? float.NaN : y + 0.5f;
        }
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

    // 누른 빈 칸에 소환한다. 마나 결정이 모자라면 안내만 띄우고 쓰지 않는다 (F-16).
    public bool TrySummonAt(int slot)
    {
        if (GameManager.Instance.CurrentState != GameState.Playing || occupants[slot] != null || summoning.Contains(slot))
            return false;

        if (ManaCrystalManager.Instance.CurrentCrystals < summonCost)
        {
            GameUI.Toast("마나 결정이 부족합니다");
            return false;
        }

        JobData job = RollJob();

        if (job == null || !ManaCrystalManager.Instance.SpendCrystals(summonCost))
            return false;

        StartCoroutine(SummonAt(job, slot));
        return true;
    }

    // Design/Preview combine-preview-portrait.html: 차원문 4프레임을 0.15초씩, 세 번째 프레임이 나올 때 직업이 나온다.
    // 직업은 발이 칸 가운데(0)에 있고 키가 약 0.7칸이라, 차원문 중심을 0.36칸 위에 둔다. 그림 크기는 유닛과 같은 PPU 그대로다. 직업(0) 뒤, 그림자·발판(-11, -10) 위에 그린다.
    private IEnumerator SummonAt(JobData job, int slot)
    {
        summoning.Add(slot);
        EffectLibrary.Play(EffectLibrary.Instance.summonPortal, slots[slot].position + new Vector3(0f, 0.36f, 0f), -5, 1f / 0.15f);

        yield return new WaitForSeconds(0.3f);
        summoning.Remove(slot);

        // 기다리는 사이 다른 직업이 이 칸으로 옮겨 왔으면 다른 빈 칸에 놓는다. 빈 칸이 없으면 마나 결정을 돌려준다.
        int target = occupants[slot] == null ? slot : FindEmptySlot();
        if (target < 0)
            ManaCrystalManager.Instance.AddCrystals(summonCost);
        else
            Place(job, target);
    }

    // 직업 발 위치: 발목(신발 가운데)이 칸 가운데에 오게 발끝을 칸 가운데보다 3px(1칸 90px 기준) 아래에 둔다.
    // 그림자도 직업에 붙어 같이 내려간다. 판매·소환·조합 이펙트는 칸 가운데 기준 그대로.
    private static readonly Vector3 FeetOffset = new Vector3(0f, -3.3f / 90f, 0f);

    private Vector3 UnitPosition(int slot)
    {
        return slots[slot].position + FeetOffset;
    }

    public JobUnit Place(JobData job, int slot)
    {
        JobUnit unit = Instantiate(jobUnitPrefab, UnitPosition(slot), Quaternion.identity);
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
        // 시안: 판매 연기는 소환과 같은 높이(0.36칸 위)에서 피어오른다.
        EffectLibrary.Play(EffectLibrary.Instance.sell, slots[unit.SlotIndex].position + new Vector3(0f, 0.36f, 0f));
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
    public bool SellSelected()
    {
        if (GameManager.Instance.CurrentState != GameState.Playing || sels.Count == 0)
            return false;

        List<JobUnit> sold = sels.ConvertAll(slot => occupants[slot]);
        ClearSelection();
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

    // 고른 직업(2개 이상)으로 조합한다. 맞는 조합법이 없으면 아무 일도 없다.
    // 재료를 지우고 결과 직업을 처음 고른 칸에 놓는다. 비용 없음.
    public bool CombineSelected()
    {
        if (GameManager.Instance.CurrentState != GameState.Playing || sels.Count < 2)
            return false;

        List<JobData> materials = sels.ConvertAll(slot => occupants[slot].JobData);
        JobData result = combinations.Find(materials);
        if (result == null)
            return false;

        int target = sels[0];
        foreach (int slot in sels)
            Remove(occupants[slot]);

        ClearSelection();
        Place(result, target);
        CombinationTable.MarkFound(result);
        EffectLibrary lib = EffectLibrary.Instance;
        EffectLibrary.Play(result.grade == JobGrade.Hidden ? lib.combineHidden : lib.combineResonance, slots[target].position + new Vector3(0f, 0.36f, 0f));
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
