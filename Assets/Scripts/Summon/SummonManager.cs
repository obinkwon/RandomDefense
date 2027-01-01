using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 마나 결정으로 직업을 소환한다. 등급을 먼저 뽑고 그 등급 안에서 직업을 균등하게 뽑는다.
// 필드 누르기 (Design/Preview/combine-preview-portrait.html):
//   빈 칸: 고른 직업이 없으면 그 칸에 소환, 있으면 풀기.
//   직업: 하나만 고른다. 다른 직업을 누르면 선택이 옮겨 가고, 고른 직업을 다시 누르면 풀린다.
//         고른 직업 위아래의 판매·조합 버튼은 UnitActions가 띄운다.
//   직업을 0.4초 꾹 누르기: 손가락을 따라다닌다. 그동안 공격하지 않는 대기 상태.
//         빈 칸에 놓으면 이동, 다른 직업에 놓으면 자리 바꿈, 칸 밖이면 제자리. 놓는 순간 다시 공격한다.
public class SummonManager : MonoBehaviour
{
    public static SummonManager Instance { get; private set; }

    [SerializeField] private SummonRates rates;
    [SerializeField] private JobData[] jobs;
    [SerializeField] private JobUnit jobUnitPrefab;
    [SerializeField] private CombinationTable combinations;
    [Tooltip("필드 가운데의 고정 배치 칸 (기본 5×4)")]
    [SerializeField] private Transform[] slots;

    [Header("선택 표시")]
    [Tooltip("고른 직업을 감싸는 꺾쇠 (unit_select)")]
    [SerializeField] private Sprite selectSprite;
    [Tooltip("유닛 발밑 그림자에 쓰는 원 (지름 2칸)")]
    [SerializeField] private Sprite rangeFillSprite;

    // 꾹 누르기 (미리보기 HOLD_MS · HOLD_SHOW · HOLD_SLOP). 배속과 상관없이 실제 시간.
    private const float HoldTime = 0.4f;
    private const float HoldShow = 0.2f;        // 이때부터 원이 나온다. 짧은 클릭에는 안 나온다
    private const float HoldSlop = 10f / 74.7f; // 그 전에 이만큼(칸) 움직이면 꾹 누르기 취소
    private const int DragOrder = 45;           // 끌려다니는 직업: 체력바(30)·글자(40) 위

    private JobUnit[] occupants;
    // 고른 칸. 없으면 -1. 이 칸 기준으로 직업 정보·사거리 네모·판매·조합 버튼을 띄운다.
    private int selected = -1;
    private JobUnit shownUnit; // 고르지 않았지만 고른 것처럼 표시만 하는 직업
    // 선택 꺾쇠, 사거리 네모, 놓을 수 있는 칸 표시. 바뀔 때마다 지우고 다시 만든다.
    private readonly List<GameObject> marks = new List<GameObject>();
    // 소환 이펙트가 도는 동안 비워 두는 칸 (직업은 0.3초 뒤에 나온다)
    private readonly HashSet<int> summoning = new HashSet<int>();

    // 누르고 있는 동안의 상태. pressing이 false면 나머지는 뜻이 없다.
    private bool pressing;
    private int pressSlot;
    private Vector2 pressStart;
    private float pressTime;
    private JobUnit holdUnit;  // 꾹 누르는 중인 직업. 빈 칸이거나 움직여서 취소됐으면 null
    // 끌려다니는 직업 (원래 칸에는 흐린 그림이 남는다). 없으면 null
    private JobUnit dragUnit;
    private GameObject dragGhost;
    private int dragOver = -1; // 놓을 칸. 놓을 수 없는 곳이면 -1

    // 고른 직업 (없으면 null)
    public JobUnit Selected => selected >= 0 ? occupants[selected] : null;
    public bool Dragging => dragUnit != null;

    // 꾹 누르기 원을 띄울 칸의 위치와 찬 정도(0~1). 원이 나올 때가 아니면 false.
    public bool TryGetHold(out Vector3 slotCenter, out float fill)
    {
        float held = Time.unscaledTime - pressTime;
        bool show = pressing && holdUnit != null && dragUnit == null && held >= HoldShow;
        slotCenter = show ? slots[pressSlot].position : Vector3.zero;
        fill = show ? Mathf.Clamp01((held - HoldShow) / (HoldTime - HoldShow)) : 0f;
        return show;
    }

    public CombinationTable Combinations => combinations;

    // 소환과 조합으로 나오는 모든 직업. 겹치거나 null이 있을 수 있다.
    public IEnumerable<JobData> AllJobs
    {
        get
        {
            foreach (JobData job in jobs)
                yield return job;
            foreach (CombinationTable.Recipe recipe in combinations.recipes)
                yield return recipe.result;
        }
    }

    public int SummonCost => DailyTable.Pick(DailyTable.Now.summonCost, GameManager.Instance.Rules.summonCost);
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
        if (selected >= 0 && occupants[selected] == null)
            ClearSelection();

        Pointer pointer = Pointer.current;
        if (pointer == null || Camera.main == null || GameManager.Instance.CurrentState != GameState.Playing || MultiView.IsViewing || MultiGame.IsOffline)
        {
            CancelPress();
            return;
        }

        Vector2 world = Camera.main.ScreenToWorldPoint(pointer.position.ReadValue());

        // UI(조합표 창과 뒤 가림막 포함) 위를 누르면 필드는 반응하지 않는다.
        if (pointer.press.wasPressedThisFrame)
        {
            CancelPress();
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                BeginPress(world);
        }

        if (!pressing)
            return;

        if (pointer.press.wasReleasedThisFrame)
            EndPress(world);
        else if (!pointer.press.isPressed)
            CancelPress(); // 앱이 뒤로 가는 등 떼는 것을 못 받은 경우
        else
            HoldPress(world);
    }

    private void BeginPress(Vector2 world)
    {
        pressing = true;
        pressSlot = SlotAt(world);
        pressStart = world;
        pressTime = Time.unscaledTime;
        holdUnit = pressSlot >= 0 ? occupants[pressSlot] : null;
    }

    private void HoldPress(Vector2 world)
    {
        if (dragUnit != null)
        {
            MoveDrag(world);
            return;
        }

        if (holdUnit == null)
            return;

        if (Vector2.Distance(world, pressStart) > HoldSlop || occupants[pressSlot] != holdUnit)
            holdUnit = null;
        else if (Time.unscaledTime - pressTime >= HoldTime)
            BeginDrag(world);
    }

    private void EndPress(Vector2 world)
    {
        if (dragUnit != null)
        {
            MoveDrag(world);
            Drop();
            return;
        }

        pressing = false;
        holdUnit = null;
        // 누른 칸에서 떼었을 때만 누른 것으로 본다.
        if (SlotAt(world) == pressSlot)
            Tap(pressSlot);
    }

    // 누르던 것을 없던 일로 한다. 끌고 있었으면 제자리로 돌아가 다시 공격한다.
    private void CancelPress()
    {
        pressing = false;
        holdUnit = null;
        if (dragGhost != null)
            EndDrag();
    }

    // 칸 하나를 짧게 누른다 (-1: 배치 칸 밖).
    private void Tap(int slot)
    {
        if (slot >= 0 && occupants[slot] != null)
        {
            selected = selected == slot ? -1 : slot;
            RefreshMarks();
            return;
        }

        // 빈 칸이나 칸 밖: 고른 직업이 있으면 풀고, 없으면 누른 빈 칸에 소환한다.
        if (selected >= 0)
            ClearSelection();
        else if (slot >= 0)
            TrySummonAt(slot);
    }

    public void ClearSelection()
    {
        selected = -1;
        RefreshMarks();
    }

    // 고른 직업을 풀고, unit에 꺾쇠와 사거리 네모만 보인다 (지정 증강의 설명 창). null이면 지운다.
    public void ShowAsSelected(JobUnit unit)
    {
        shownUnit = unit;
        ClearSelection();
    }

    // 0.4초를 채웠다: 원래 칸에는 흐린 대기 그림을 남기고, 같은 그림이 손가락을 따라다닌다.
    private void BeginDrag(Vector2 world)
    {
        dragUnit = holdUnit;
        holdUnit = null;
        selected = -1;
        dragOver = DropSlot(world);
        dragUnit.SetHeld(true);

        dragGhost = new GameObject("DragUnit", typeof(SpriteRenderer));
        SpriteRenderer source = dragUnit.GetComponent<SpriteRenderer>();
        SpriteRenderer ghost = dragGhost.GetComponent<SpriteRenderer>();
        ghost.sprite = dragUnit.Portrait;
        ghost.flipX = source.flipX;
        ghost.sharedMaterial = source.sharedMaterial;
        ghost.sortingOrder = DragOrder;
        AddShadow(dragGhost.transform, DragOrder - 1);
        dragGhost.transform.position = (Vector3)world + FeetOffset;
        RefreshMarks();
    }

    private void MoveDrag(Vector2 world)
    {
        dragGhost.transform.position = (Vector3)world + FeetOffset;
        int over = DropSlot(world);
        if (over == dragOver)
            return;

        dragOver = over;
        RefreshMarks();
    }

    private void Drop()
    {
        int from = pressSlot;
        int to = dragOver;
        bool move = to >= 0 && to != from && occupants[from] == dragUnit;
        if (move)
            MoveOrSwap(from, to);
        pressing = false;
        EndDrag();

        // 바뀐 두 칸에 흰 테두리를 잠깐 띄운다.
        if (move)
        {
            StartCoroutine(MovedMark(slots[from].position));
            StartCoroutine(MovedMark(slots[to].position));
        }
    }

    private void EndDrag()
    {
        if (dragUnit != null)
            dragUnit.SetHeld(false);
        dragUnit = null;
        Destroy(dragGhost);
        dragGhost = null;
        dragOver = -1;
        RefreshMarks();
    }

    // 놓을 수 있는 칸: 배치 칸이면 모두, 소환 중인 칸만 빼고. 없으면 -1.
    private int DropSlot(Vector2 world)
    {
        int slot = SlotAt(world);
        return slot >= 0 && summoning.Contains(slot) ? -1 : slot;
    }

    // 빈 칸에만 점선 네모(맵 배치가 칸마다 붙인 SpriteRenderer)를 보인다.
    // 직업이 있거나, 소환 중이거나, 놓을 칸 표시가 떠 있으면 숨긴다.
    private void RefreshEmptyMarks()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null || !slots[i].TryGetComponent(out SpriteRenderer mark))
                continue;

            mark.enabled = occupants[i] == null && !summoning.Contains(i) && !Dragging;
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

    // 고른 직업에 꺾쇠와 사거리 네모. 끄는 중이면 놓을 수 있는 칸마다 점선 네모, 놓을 칸에 금색 네모와 사거리 네모.
    private void RefreshMarks()
    {
        foreach (GameObject mark in marks)
            Destroy(mark);
        marks.Clear();

        if (Dragging)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (i == dragOver)
                    marks.Add(DropMark(slots[i].position));
                else if (i != pressSlot && !summoning.Contains(i))
                    marks.Add(Outline("MoveTarget", slots[i].position, 0.42f, 0.035f, new Color(1f, 1f, 1f, 0.75f), true));
            }

            if (dragOver >= 0)
                marks.Add(RangeSquare(slots[dragOver].position, dragUnit.JobData.attackRange));
            return;
        }

        int slot = selected >= 0 ? selected : shownUnit != null ? shownUnit.SlotIndex : -1;
        if (slot < 0 || occupants[slot] == null)
            return;

        // 꺾쇠는 칸 가운데에 두고 직업(0) 뒤, 그림자(-11) 위에 그린다 (미리보기 .cp-br). 유닛과 같은 PPU 109라 늘리지 않는다.
        GameObject select = new GameObject("SelectMark", typeof(SpriteRenderer));
        select.transform.position = slots[slot].position;
        SpriteRenderer sr = select.GetComponent<SpriteRenderer>();
        sr.sprite = selectSprite;
        sr.sortingOrder = -3;
        marks.Add(select);
        marks.Add(RangeSquare(slots[slot].position, occupants[slot].JobData.attackRange));
    }

    // 놓을 칸: 칸 안쪽 4%를 띄운 금색 네모 (미리보기 .cp-ov).
    private GameObject DropMark(Vector3 center)
    {
        Color gold = new Color32(0xf2, 0xc2, 0x30, 0xff);
        GameObject root = Outline("DropTarget", center, 0.44f, 4f / 90f, gold, false);
        gold.a = 0.28f;
        Fill(root.transform, 0.92f, gold, -4);
        root.GetComponent<LineRenderer>().sortingOrder = -3;
        return root;
    }

    // 자리가 바뀐 칸: 흰 테두리가 0.5초 동안 사라진다 (미리보기 .cp-mv).
    private IEnumerator MovedMark(Vector3 center)
    {
        GameObject mark = Outline("Moved", center, 0.42f, 3f / 90f, Color.white, false);
        LineRenderer line = mark.GetComponent<LineRenderer>();
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            line.startColor = line.endColor = new Color(1f, 1f, 1f, 1f - t / 0.5f);
            yield return null;
        }

        Destroy(mark);
    }

    // 네모 테두리. half는 가운데에서 변까지(칸), width는 선 굵기(칸). dashed면 점선.
    private GameObject Outline(string markName, Vector3 center, float half, float width, Color color, bool dashed)
    {
        LineRenderer line = new GameObject(markName, typeof(LineRenderer)).GetComponent<LineRenderer>();
        line.transform.position = center;
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = width;
        line.sharedMaterial = dashed ? DashMaterial() : SpriteMaterial;
        line.textureMode = LineTextureMode.Tile;
        line.textureScale = new Vector2(4f, 1f);
        line.startColor = line.endColor = color;
        line.sortingOrder = 16;
        line.positionCount = 4;
        line.SetPositions(new[] { new Vector3(-half, -half), new Vector3(half, -half), new Vector3(half, half), new Vector3(-half, half) });
        return line.gameObject;
    }

    // 한 변이 size칸인 색 네모
    private static void Fill(Transform parent, float size, Color color, int order)
    {
        // 흰 1칸 네모를 키워 쓴다.
        if (squareSprite == null)
            squareSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        GameObject go = new GameObject("Fill", typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * size;
        SpriteRenderer fill = go.GetComponent<SpriteRenderer>();
        fill.sprite = squareSprite;
        fill.color = color;
        fill.sortingOrder = order;
    }

    // 점선: 흰·투명 두 칸짜리 텍스처를 선을 따라 반복한다 (1칸에 3번). 한 번 만들어 계속 쓴다.
    private static Material dashMaterial;
    private static Sprite squareSprite;

    // 프로젝트 렌더러에 맞는 스프라이트 기본 재질 (직업 프리팹이 쓰는 것)
    private Material SpriteMaterial => jobUnitPrefab.GetComponent<SpriteRenderer>().sharedMaterial;

    // 스프라이트 기본 재질을 복제해 점선 텍스처만 바꾼다.
    private Material DashMaterial()
    {
        if (dashMaterial != null)
            return dashMaterial;

        Texture2D dash = new Texture2D(2, 1) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        dash.SetPixels(new[] { Color.white, Color.clear });
        dash.Apply();
        return dashMaterial = new Material(SpriteMaterial) { mainTexture = dash };
    }

    // 사거리 네모: 흰 점선 테두리 + 옅은 흰 안쪽. 가운데에서 가로·세로 각각 사거리(칸)까지 (판정 JobTargeting.InRange와 같음).
    private GameObject RangeSquare(Vector3 center, float radius)
    {
        GameObject root = Outline("RangeSquare", center, radius, 0.05f, Color.white, true);
        root.GetComponent<LineRenderer>().textureScale = new Vector2(3f, 1f);
        Fill(root.transform, radius * 2f, new Color(1f, 1f, 1f, 0.02f), 15);
        return root;
    }

    public Vector3 SlotPosition(int slot)
    {
        return slots[slot].position;
    }

    // 칸 간격이 1이라 가로·세로 반 칸 안에 있으면 그 칸으로 본다. 없으면 -1.
    public int SlotAt(Vector2 world)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            Vector2 d = world - (Vector2)slots[i].position;
            if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) <= 0.5f)
                return i;
        }

        return -1;
    }

    // 누른 빈 칸에 소환한다. 마나 결정이 모자라면 안내만 띄우고 쓰지 않는다 (F-16).
    public bool TrySummonAt(int slot)
    {
        if (GameManager.Instance.CurrentState != GameState.Playing || occupants[slot] != null || summoning.Contains(slot))
            return false;

        if (ManaCrystalManager.Instance.CurrentCrystals < SummonCost)
        {
            GameMessage.Info("마나 결정이 부족합니다");
            Sfx.Play(Sfx.Deny);
            return false;
        }

        JobData job = RollJob();

        if (job == null || !ManaCrystalManager.Instance.SpendCrystals(SummonCost))
            return false;

        StartCoroutine(SummonAt(job, slot));
        return true;
    }

    // Design/Preview combine-preview-portrait.html: 차원문 4프레임을 0.15초씩, 세 번째 프레임이 나올 때 직업이 나온다.
    // 직업은 발이 칸 가운데(0)에 있고 키가 약 0.7칸이라, 차원문 중심을 0.36칸 위에 둔다. 그림 크기는 유닛과 같은 PPU 그대로다. 직업(0) 뒤, 그림자·발판(-11, -10) 위에 그린다.
    private IEnumerator SummonAt(JobData job, int slot)
    {
        summoning.Add(slot);
        Sfx.Play(Sfx.Summon);
        if (EffectToggle.On)
            EffectLibrary.Play(EffectLibrary.Instance.summonPortal, slots[slot].position + new Vector3(0f, 0.36f, 0f), -5, 1f / 0.15f);

        yield return new WaitForSeconds(0.3f);
        summoning.Remove(slot);

        // 기다리는 사이 다른 직업이 이 칸으로 옮겨 왔으면 다른 빈 칸에 놓는다. 빈 칸이 없으면 마나 결정을 돌려준다.
        int target = occupants[slot] == null ? slot : FindEmptySlot();
        if (target < 0)
        {
            ManaCrystalManager.Instance.AddCrystals(SummonCost);
            yield break;
        }

        Place(job, target);
        RunRecord.OnSummoned(job);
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

        // 발밑 그림자: 0.52×0.29칸 타원, 재료 발판(-10)보다 아래
        AddShadow(unit.transform, -11);
        RefreshOutlines();
        RunRecord.OnFieldChanged(occupants);
        return unit;
    }

    // 모르는 직업이면 null
    private JobData FindJob(string jobId)
    {
        JobData job = System.Array.Find(jobs, j => j.id == jobId);
        return job != null ? job : System.Array.Find(combinations.recipes, r => r.result != null && r.result.id == jobId)?.result;
    }

    // 멀티에서 배치한 직업을 저장한다. 소환 이펙트가 도는 중이라 아직 안 나온 직업은 비용을 돌려준다.
    public void Capture(MultiSave save)
    {
        save.crystals += summoning.Count * SummonCost;
        foreach (JobUnit unit in occupants)
        {
            if (unit != null)
                save.jobs.Add(new MultiSave.Job { slot = unit.SlotIndex, id = unit.JobData.id, harvest = unit.GetComponent<JobAttack>().HarvestPercent });
        }
    }

    public void Restore(MultiSave save)
    {
        foreach (MultiSave.Job saved in save.jobs)
        {
            JobData job = FindJob(saved.id);
            if (job != null && saved.slot >= 0 && saved.slot < slots.Length && occupants[saved.slot] == null)
                Place(job, saved.slot).GetComponent<JobAttack>().HarvestPercent = saved.harvest;
        }
    }

    // 다른 사람 화면에 그릴 직업 (MultiView). 서 있는 그림과 그림자뿐이라 공격하지 않는다.
    public void AddCopy(string jobId, int slot, Transform parent)
    {
        JobData job = FindJob(jobId);
        if (job == null || slot < 0 || slot >= slots.Length)
            return; // 모르는 직업

        SpriteRenderer sr = new GameObject("Copy_" + job.id, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.transform.position = UnitPosition(slot);
        sr.sharedMaterial = SpriteMaterial;
        sr.sprite = jobUnitPrefab.FieldSpriteOf(job);
        AddShadow(sr.transform, -11);
    }

    private void AddShadow(Transform parent, int order)
    {
        GameObject shadow = new GameObject("Shadow", typeof(SpriteRenderer));
        shadow.transform.SetParent(parent, false);
        shadow.transform.localScale = new Vector3(0.26f, 0.145f, 1f);
        SpriteRenderer sr = shadow.GetComponent<SpriteRenderer>();
        sr.sprite = rangeFillSprite;
        sr.color = new Color(0f, 0f, 0f, 0.35f);
        sr.sortingOrder = order;
    }

    // 등급 강화: 필드에 있는 그 등급 직업마다 발밑(몸 뒤)에서 등급 색 이펙트를 한 번 낸다.
    public void PlayUpgrade(JobGrade grade)
    {
        if (!EffectToggle.On)
            return;

        Sprite[] frames = EffectLibrary.Instance.UpgradeAura(grade);
        foreach (JobUnit unit in occupants)
        {
            if (unit != null && unit.JobData.grade == grade)
                EffectLibrary.Play(frames, unit.transform.position, -1);
        }
    }

    // 되팔기: 판매 가격만큼 마나 결정을 돌려받고 칸을 비운다 (F-16).
    public void Sell(JobUnit unit)
    {
        ManaCrystalManager.Instance.AddCrystals(unit.JobData.sellPrice);
        Sfx.Play(Sfx.Crystal);
        RunRecord.OnSold();
        // 시안: 판매 연기는 소환과 같은 높이(0.36칸 위)에서 피어오른다.
        if (EffectToggle.On)
            EffectLibrary.Play(EffectLibrary.Instance.sell, slots[unit.SlotIndex].position + new Vector3(0f, 0.36f, 0f));
        Remove(unit);
    }

    public void Remove(JobUnit unit)
    {
        if (unit.SlotIndex >= 0 && occupants[unit.SlotIndex] == unit)
            occupants[unit.SlotIndex] = null;

        Destroy(unit.gameObject);
        RefreshOutlines();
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

    // 고른 직업을 판다. 판매 이펙트와 떠오르는 "+가격". 고른 게 없으면 false.
    public bool SellSelected()
    {
        JobUnit unit = Selected;
        if (GameManager.Instance.CurrentState != GameState.Playing || unit == null || DailyTable.Now.noSell || AugmentManager.IsHeavy(unit))
            return false;

        ClearSelection();
        StartCoroutine(FloatUp(Text(null, unit.transform.position + new Vector3(0f, 0.8f, 0f), "+" + unit.JobData.sellPrice, 2.9f, 40)));
        Sell(unit);
        return true;
    }

    // 고른 직업에 묵직한 한 방을 준다 (UnitActions의 버튼). 이제 조합 재료가 아니므로 재료 테두리도 다시 정한다.
    public void PickHeavy()
    {
        if (Selected == null || !AugmentManager.IsPickingHeavy || GameManager.Instance.CurrentState != GameState.Playing)
            return;

        AugmentManager.Instance.SetHeavy(Selected);
        RefreshOutlines();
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

    // 고른 직업이 재료로 들어가고 지금 배치된 직업으로 만들 수 있는 조합법을 result에 담는다 (히든 포함).
    public void SelectedRecipes(List<CombinationTable.Recipe> result)
    {
        result.Clear();
        if (selected < 0)
            return;
        foreach (CombinationTable.Recipe recipe in combinations.recipes)
        {
            if (TryFindMaterials(recipe, materialSlots))
                result.Add(recipe);
        }
    }

    private readonly List<int> materialSlots = new List<int>();

    // 조합에 쓸 칸들. 고른 직업을 먼저 쓰고 나머지 재료는 앞 칸부터 찾는다. 모자라면 false.
    private bool TryFindMaterials(CombinationTable.Recipe recipe, List<int> used)
    {
        used.Clear();
        JobUnit unit = Selected;
        if (unit == null || recipe.result == null || AugmentManager.IsHeavy(unit))
            return false;

        bool selectedUsed = false;
        foreach (JobData material in recipe.materials)
        {
            if (!selectedUsed && material.id == unit.JobData.id)
            {
                selectedUsed = true;
                used.Add(selected);
                continue;
            }

            int found = -1;
            for (int i = 0; i < occupants.Length && found < 0; i++)
            {
                if (i != selected && occupants[i] != null && occupants[i].JobData.id == material.id && !used.Contains(i) && !AugmentManager.IsHeavy(occupants[i]))
                    found = i;
            }

            if (found < 0)
                return false;
            used.Add(found);
        }

        return selectedUsed;
    }

    // 고른 직업과 배치된 나머지 재료로 조합한다. 재료를 지우고 결과 직업을 고른 칸에 놓는다. 비용 없음.
    public bool Combine(CombinationTable.Recipe recipe)
    {
        if (GameManager.Instance.CurrentState != GameState.Playing || !TryFindMaterials(recipe, materialSlots))
            return false;

        int target = selected;
        foreach (int slot in materialSlots)
            Remove(occupants[slot]);

        ClearSelection();
        Place(recipe.result, target);
        CombinationTable.MarkFound(recipe.result);
        bool hidden = recipe.result.grade == JobGrade.Hidden;
        EffectLibrary lib = EffectLibrary.Instance;
        Sfx.Play(Sfx.Combine);
        if (EffectToggle.On)
            EffectLibrary.Play(hidden ? lib.combineHidden : lib.combineResonance, slots[target].position + new Vector3(0f, 0.36f, 0f));
        if (hidden)
            GameMessage.Celebrate("히든 조합 성공!", recipe.result.jobName);
        RunRecord.OnCombined(recipe.result);
        if (MultiGame.Instance != null)
            MultiGame.Instance.OnCombined(recipe.result);
        return true;
    }

    // 기본 조합(히든 제외)의 재료가 모두 배치돼 있으면 그 재료 유닛에 연두 테두리를 두른다.
    // 같은 직업이 필요한 수보다 많으면 어느 것을 써도 되므로 모두 두른다.
    // 배치된 직업이 바뀔 때마다 부른다. 히든은 알려 주지 않는다 (조합표에서도 재료가 물음표).
    private static readonly Color OutlineColor = new Color32(0xb8, 0xff, 0x3c, 0xff);

    private void RefreshOutlines()
    {
        List<JobData> field = new List<JobData>();
        foreach (JobUnit unit in occupants)
        {
            if (unit != null && !AugmentManager.IsHeavy(unit))
                field.Add(unit.JobData);
        }

        HashSet<string> ready = new HashSet<string>();
        foreach (CombinationTable.Recipe recipe in combinations.Makeable(field))
        {
            if (recipe.result == null || recipe.result.grade == JobGrade.Hidden)
                continue;

            foreach (JobData material in recipe.materials)
                ready.Add(material.id);
        }

        foreach (JobUnit unit in occupants)
        {
            if (unit != null)
                unit.SetOutline(ready.Contains(unit.JobData.id) && !AugmentManager.IsHeavy(unit) ? OutlineColor : (Color?)null);
        }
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
        Vector3 daily = DailyTable.Now.summonRates; // 오늘의 규칙이 정한 확률. 없으면 0
        for (int attempt = 0; attempt < 100; attempt++)
        {
            JobGrade grade = daily == Vector3.zero ? rates.RollGrade(Random.value) : SummonRates.RollGrade(Random.value, daily.x, daily.y, daily.z);
            List<JobData> pool = ready.FindAll(job => job.grade == grade);

            if (pool.Count > 0)
                return pool[Random.Range(0, pool.Count)];
        }

        return ready[Random.Range(0, ready.Count)];
    }
}
