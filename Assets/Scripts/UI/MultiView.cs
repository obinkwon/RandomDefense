using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 멀티 게임에서 다른 사람의 화면 보기. 기준: gameServer/Planning/03_통신_명세서.md 2.4
//   화면 양 끝의 < > 로 내 화면 → 다른 사람들(들어온 순서) → 내 화면을 돈다. 볼 사람이 없으면 숨긴다.
//   보는 동안에도 내 게임은 계속된다. 내 필드는 카메라에서만 빼고, 맵 위에 그 사람의 직업과 적을 따로 그린다.
//   필드 정보는 1초마다 온다. 그사이 적은 이동 속도만큼 길을 따라 움직인다. 공격과 이펙트는 보이지 않는다.
//   진 뒤에는 MultiPanel의 "관전하기"로 들어온다. 내 화면 차례에는 MultiPanel의 기다리는 창이 나온다.
// MultiGame이 붙이고, 버튼은 여기서 만든다.
public class MultiView : MonoBehaviour
{
    public static MultiView Instance { get; private set; }

    // 맵과 다른 사람의 필드를 두는 레이어 (TransparentFX). 내 직업·적·이펙트는 0번에 있다.
    private const int ViewLayer = 1;
    private const float StaleSeconds = 2.5f; // 이만큼 새 정보가 없으면 적을 멈춘다 (연결 끊김)
    private const float TitleTop = 122f;     // 보스 체력바 자리. 보는 동안 내 보스 체력바는 숨는다

    private MultiGame multi;
    private RoomClient client;
    private int target; // 보고 있는 사람. 내 화면이면 0
    private bool wasFinished;
    private FieldInfo field;
    private float fieldTime;
    private bool bossAlive;

    private Transform root; // 다른 사람의 직업과 적
    private Transform jobRoot;
    private string shownJobs;
    // 만든 적은 지우지 않고 돌려 쓴다. 앞에서부터 used마리가 보인다.
    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly List<float> distances = new List<float>();
    private int used;

    private GameObject left, right, back, title;
    private TMP_Text backLabel, titleText;

    // 보고 있는 사람의 번호. 내 화면이면 0
    public static int Target => Instance != null ? Instance.target : 0;
    public static bool IsViewing => Target != 0;
    // 내 화면이면 null
    public static RoomPlayer TargetPlayer => IsViewing ? Instance.multi.Room?.Find(Target) : null;

    // 보고 있는 사람의 값. IsViewing일 때만 쓴다. 필드가 아직 안 왔으면 0
    public static int Crystals => Instance.field?.Crystals ?? 0;
    public static int EnemyCount => Instance.field?.EnemyCount ?? 0;
    public static bool BossAlive => Instance.bossAlive;
    // 내 판이 끝나면 StageManager가 멈추므로 서버의 값을 바로 쓴다.
    public static float StageLeft => Instance.multi.StageLeft;
    public static float Progress => Mathf.Clamp01(1f - StageLeft / StageManager.Instance.Table.SecondsOf(Mathf.Max(1, Instance.multi.Stage)));

    private void Awake()
    {
        Instance = this;
        multi = MultiGame.Instance;
        client = RoomClient.Instance;
        client.FieldReceived += OnField;
        client.Joined += OnJoined;

        root = new GameObject("OtherField").transform;
        jobRoot = new GameObject("Jobs").transform;
        jobRoot.SetParent(root, false);
        // 맵(타일, 탑, 결계석, 균열)은 누구의 화면이든 그대로 보인다.
        SetLayer(FindFirstObjectByType<FieldStatus>().transform.root);
        BuildButtons(FindFirstObjectByType<MultiPanel>());
    }

    private void OnDestroy()
    {
        client.FieldReceived -= OnField;
        client.Joined -= OnJoined;
        Instance = null;
    }

    // 기다리는 창의 "관전하기": 플레이 중인 사람 가운데 먼저 들어온 사람부터
    public void WatchFirst() => Turn(1);

    private void Update()
    {
        List<int> order = Order();

        // 보던 사람이 끝났거나 나갔다: 진 사람은 다음 사람을 이어서 보고, 플레이 중이면 내 화면으로 돌아온다.
        if (target != 0 && !order.Contains(target))
            Show(multi.IsFinished && order.Count > 1 ? order[1] : 0);
        // 보는 사이 내 판이 끝났으면 내 결과부터 보여 준다.
        if (multi.IsFinished && !wasFinished)
            Show(0);
        wasFinished = multi.IsFinished;

        bool arrows = order.Count > 1 && (IsViewing || !multi.IsFinished);
        left.SetActive(arrows);
        right.SetActive(arrows);
        back.SetActive(IsViewing);
        title.SetActive(IsViewing);
        if (!IsViewing)
            return;

        backLabel.text = multi.IsFinished ? "돌아가기" : "내 화면으로";
        ShowTitle();
        MoveEnemies();
    }

    // 도는 차례: 내 화면(0), 플레이 중인 다른 사람들(들어온 순서). 게임이 끝났으면 내 화면뿐이다.
    private List<int> Order()
    {
        List<int> order = new List<int> { 0 };
        if (multi.Final != null || multi.Room == null)
            return order;

        foreach (RoomPlayer player in multi.Room.Players)
        {
            if (player.Id != multi.PlayerId && string.IsNullOrEmpty(player.Result))
                order.Add(player.Id);
        }
        return order;
    }

    private void Turn(int step)
    {
        List<int> order = Order();
        int next = order.IndexOf(target) + step; // 보던 사람이 방금 끝났으면 -1 + step
        Show(order[(next + order.Count) % order.Count]);
    }

    // id의 화면을 보인다. 0이면 내 화면
    private void Show(int id)
    {
        if (id == target)
            return;

        if (target == 0)
        {
            SummonManager.Instance.ClearSelection();
            GameUI.ClosePanels();
        }
        target = id;
        client.Watch(id);

        // 앞에 보던 필드를 지우고 새 필드를 기다린다.
        field = null;
        bossAlive = false;
        DrawJobs(null);
        HideEnemies(0);
        Camera.main.cullingMask = id != 0 ? 1 << ViewLayer : ~0;
    }

    // 재접속하면 서버는 누구를 보고 있었는지 모른다.
    private void OnJoined()
    {
        if (target != 0 && Order().Contains(target))
            client.Watch(target);
    }

    // ---------- 필드 ----------

    private void OnField(int playerId, FieldInfo info)
    {
        if (playerId != target || info == null)
            return; // 사람을 바꾼 뒤 늦게 온 필드

        field = info;
        fieldTime = Time.realtimeSinceStartup;
        DrawJobs(info);
        DrawEnemies(info);
    }

    // 직업은 바뀌었을 때만 다시 만든다.
    private void DrawJobs(FieldInfo info)
    {
        string jobs = info?.Jobs == null ? "" : string.Join("|", info.Jobs);
        if (jobs == shownJobs)
            return;

        shownJobs = jobs;
        foreach (Transform old in jobRoot)
            Destroy(old.gameObject);
        if (info?.Jobs == null)
            return;

        foreach (Newtonsoft.Json.Linq.JArray job in info.Jobs)
            SummonManager.Instance.AddCopy((string)job[1], (int)job[0], jobRoot);
        SetLayer(jobRoot);
    }

    private void DrawEnemies(FieldInfo info)
    {
        used = 0;
        bossAlive = false;
        distances.Clear();
        IntrusionTable intrusion = Intrusion;
        foreach (FieldEnemies group in info.Enemies)
        {
            EnemyData data = FindEnemy(group.Id);
            if (data == null)
                continue; // 모르는 적

            bossAlive |= data.isBoss;
            bool intruder = group.Intruder && intrusion != null;
            foreach (float[] at in group.At)
            {
                if (used >= FieldInfo.MaxEnemies)
                    break;
                if (used == enemies.Count)
                    enemies.Add(EnemySpawner.Instance.NewCopy(root));

                Enemy enemy = enemies[used++];
                enemy.gameObject.SetActive(true);
                enemy.ShowCopy(data, at[1], intruder, intruder ? intrusion.bodyScale : 1f, intruder ? intrusion.bodyTint : Color.white);
                enemy.MoveCopy(at[0]);
                SetLayer(enemy.transform);
                distances.Add(at[0]);
            }
        }
        HideEnemies(used);
    }

    private void HideEnemies(int from)
    {
        used = from;
        for (int i = from; i < enemies.Count; i++)
            enemies[i].gameObject.SetActive(false);
    }

    private void MoveEnemies()
    {
        RoomGame game = multi.Room?.Game;
        if (game == null || Time.realtimeSinceStartup - fieldTime > StaleSeconds)
            return;

        // 내 판이 끝나면 게임 시간이 멈추므로 실제 시간에 배속을 곱한다.
        GameRules rules = GameManager.Instance.Rules;
        float speed = game.Speed == RoomGame.Fast ? rules.fastSpeed : rules.slowSpeed;
        float step = Time.unscaledDeltaTime * speed * StageManager.Instance.SpeedMultiplier;
        for (int i = 0; i < used; i++)
        {
            distances[i] += enemies[i].Data.moveSpeed * step;
            enemies[i].MoveCopy(distances[i]);
        }
    }

    private static IntrusionTable Intrusion => IntrusionManager.Instance != null ? IntrusionManager.Instance.Table : null;

    // 모르는 적이면 null
    public static EnemyData FindEnemy(string id)
    {
        IntrusionTable intrusion = Intrusion;
        foreach (StageTable.Band band in StageManager.Instance.Table.bands)
        {
            foreach (EnemyData data in new[] { band.enemy, band.boss, band.boss != null ? band.boss.splitEnemy : null })
            {
                if (data != null && data.id == id)
                    return data;
            }
        }

        return intrusion == null ? null : System.Array.Find(intrusion.levels, level => level.enemy != null && level.enemy.id == id)?.enemy;
    }

    private static void SetLayer(Transform parent)
    {
        foreach (Transform part in parent.GetComponentsInChildren<Transform>(true))
            part.gameObject.layer = ViewLayer;
    }

    // ---------- 버튼 ----------

    private void ShowTitle()
    {
        RoomPlayer player = TargetPlayer;
        if (player == null)
            return;

        string state = !player.Connected ? "재접속을 기다리는 중" : field == null ? "불러오는 중" : "";
        string text = $"{multi.Room.NameOf(player)} 님 화면{(state.Length > 0 ? " · " + state : "")}";
        if (titleText.text == text)
            return;

        titleText.text = text;
        ((RectTransform)title.transform).sizeDelta = new Vector2(titleText.GetPreferredValues(text).x + 64f, 58f);
    }

    // 둥근 < > 버튼과, 결과 창의 돌 버튼을 본뜬 돌아가기 버튼을 HUD에 만든다. 메시지 위, 조합표·설정·결과 창 아래에 그린다.
    private void BuildButtons(MultiPanel panel)
    {
        RectTransform view = new GameObject("MultiView", typeof(RectTransform)).GetComponent<RectTransform>();
        view.SetParent(panel.transform.parent, false);
        view.anchorMin = Vector2.zero;
        view.anchorMax = Vector2.one;
        view.offsetMin = view.offsetMax = Vector2.zero;
        view.SetSiblingIndex(BossIntro.Instance.transform.GetSiblingIndex());

        left = NewArrow(panel.PrevSprite, view, new Vector2(0f, 0.5f), new Vector2(6f, 0f), () => Turn(-1));
        right = NewArrow(panel.NextSprite, view, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), () => Turn(1));
        back = NewButton(panel.ButtonTemplate, view, "", 32f, new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(300f, 96f), () => Show(0));
        backLabel = back.GetComponentInChildren<TMP_Text>();

        // 누구의 화면인지: 일반 메시지와 같은 꼬리표
        MessageShape tag = new GameObject("Title", typeof(RectTransform)).AddComponent<MessageShape>();
        tag.Set(MessageShape.Shape.Tag, new Color32(0x1d, 0x14, 0x0d, 0xb3));
        title = tag.gameObject;
        Place(tag.rectTransform, view, new Vector2(0.5f, 1f), new Vector2(0f, -TitleTop), new Vector2(300f, 58f));
        titleText = Instantiate(backLabel, title.transform);
        titleText.rectTransform.anchorMin = Vector2.zero;
        titleText.rectTransform.anchorMax = Vector2.one;
        titleText.rectTransform.offsetMin = titleText.rectTransform.offsetMax = Vector2.zero;
        titleText.fontSize = 27f;
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.raycastTarget = false;
    }

    private static GameObject NewArrow(Sprite sprite, RectTransform parent, Vector2 anchor, Vector2 position, UnityEngine.Events.UnityAction press)
    {
        Image image = new GameObject("Button_Arrow", typeof(RectTransform)).AddComponent<Image>();
        image.sprite = sprite;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(press);
        Place(image.rectTransform, parent, anchor, position, new Vector2(84f, 84f));
        return image.gameObject;
    }

    public static GameObject NewButton(Button template, RectTransform parent, string label, float fontSize, Vector2 anchor, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction press)
    {
        Button button = Instantiate(template, parent);
        button.name = "Button_View";
        button.gameObject.SetActive(true);
        button.onClick.AddListener(press);
        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        text.text = label;
        text.fontSize = fontSize;
        Place((RectTransform)button.transform, parent, anchor, position, size);
        return button.gameObject;
    }

    // anchor는 붙는 곳이면서 기준점이다.
    public static void Place(RectTransform rect, RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
