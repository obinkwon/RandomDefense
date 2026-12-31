using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메인화면(Lobby.unity)을 만든다. 다시 실행하면 덮어쓴다. 홈 화면(타이틀)과 게임 사이 (LobbyScreen).
// 세로형 (기준 720×1560 = Design/Preview/lobby-preview.html × 1.6). 그리는 도구는 TitleSetup과 같이 쓴다.
// 위: 닉네임·칭호 칸, 설정(톱니), 소환문 위에 모드 변경. 왼쪽 천막 아래에 둥근 메뉴 3개, 아래 가운데에 게임 시작.
// 그 위에 설정 창(TitleSetup.BuildSettings), 모드 창, 업적 창, 기록 창, 닉네임 창 (처음엔 꺼 둔다).
// 멀티(MultiLobby)의 버튼 2개, 대기방, 코드 입력 창, 들어가는 중 창도 만든다 (Design/Preview/multi-lobby-preview.html, 게임 크기 그대로).
// 맨 위에는 게임으로 넘어갈 때의 로딩 화면(LoadingScreen)을 꺼 둔 채로 둔다.
public static class LobbySetup
{
    private const string ScenePath = "Assets/Scenes/Lobby.unity";
    // Assets/Data/Stages의 난이도 파일 이름. 이 순서로 놓는다.
    private static readonly string[] DifficultyNames = { "Easy", "Normal", "Hard" };

    private const float Side = 13f;    // 화면 좌우 여백
    private const float Pad = 36f;     // 액자 안쪽 여백
    private const float RowHeight = 104f, RowGap = 8f;
    private static readonly Vector2 CampSize = new Vector2(1072, 2000), AltarSize = new Vector2(944, 1900), GatesSize = new Vector2(944, 2000), ObservatorySize = new Vector2(923, 2000);

    private static readonly Color TextColor = new Color32(0xf3, 0xe6, 0xd0, 0xff);
    private static readonly Color HeadColor = new Color32(0xff, 0xe2, 0xa8, 0xff);
    private static readonly Color SubColor = new Color32(0xd9, 0xc7, 0xa8, 0xff);

    [MenuItem("RandomDefense/메인화면 씬 만들기")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        UiPrefabBuilder.Build();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // NewScene이 안 쓰는 에셋을 내리므로, 그 뒤에 읽어야 씬에 빈 참조로 저장되지 않는다.
        DifficultyData[] difficulties = DifficultyNames
            .Select(n => AssetDatabase.LoadAssetAtPath<DifficultyData>("Assets/Data/Stages/" + n + ".asset"))
            .ToArray();
        if (difficulties.Any(d => d == null))
        {
            Debug.LogError("Assets/Data/Stages에서 난이도 데이터를 찾지 못해 메인화면 씬을 만들지 않았습니다.");
            return;
        }
        DailyTable dailyTable = AssetDatabase.LoadAssetAtPath<DailyTable>("Assets/Data/Rules/DailyTable.asset");
        if (dailyTable == null || dailyTable.difficulty == null || dailyTable.rules.Length == 0)
        {
            Debug.LogError("Assets/Data/Rules/DailyTable.asset(오늘의 차원문 규칙)이 없거나 비어 있어 메인화면 씬을 만들지 않았습니다.");
            return;
        }

        RectTransform root = TitleSetup.NewCanvas();
        LobbyBackground motion = AddBackground(root);
        SerializedObject background = new SerializedObject(motion);

        // 배경 위, 다른 버튼들 뒤에 까는 투명한 판 (LobbyScreen이 난이도가 나와 있을 때만 켠다)
        Image outside = TitleSetup.NewImage("DifficultyOutside", root);
        TitleSetup.Stretch(outside.rectTransform);
        outside.color = Color.clear;
        outside.raycastTarget = true;
        Button outsideButton = outside.gameObject.AddComponent<Button>();
        outsideButton.transition = Selectable.Transition.None;
        outsideButton.navigation = new Navigation { mode = Navigation.Mode.None };

        RectTransform safe = TitleSetup.NewRect("SafeArea", root);
        safe.gameObject.AddComponent<SafeArea>();
        RectTransform menu = TitleSetup.NewRect("Menu", safe); // 대기방이 뜨면 통째로 숨긴다

        SerializedObject so = new SerializedObject(root.gameObject.AddComponent<LobbyScreen>());
        TitleSetup.SetArray(so.FindProperty("difficulties"), difficulties);
        so.FindProperty("dailyTable").objectReferenceValue = dailyTable;
        so.FindProperty("difficultyOutside").objectReferenceValue = outsideButton;
        so.FindProperty("background").objectReferenceValue = motion;

        background.FindProperty("gateButton").objectReferenceValue = BuildTop(so, menu);
        background.ApplyModifiedPropertiesWithoutUndo();
        BuildStart(so, menu, difficulties);
        BuildSideMenu(so, menu);
        BuildSettings(so, menu, root);
        BuildModeWindow(so, root);
        BuildAchievementWindow(so, root);
        BuildRecordWindow(so, root);
        BuildNicknameWindow(so, root);
        BuildMulti(so, menu, safe, root, difficulties);

        // 안내 글자는 창보다 위에 떠야 해서 안전 영역을 하나 더 둔다.
        RectTransform messageArea = TitleSetup.NewRect("MessageArea", root);
        messageArea.gameObject.AddComponent<SafeArea>();
        TitleSetup.AddMessage(messageArea);
        so.FindProperty("loading").objectReferenceValue = BuildLoading(root);
        so.FindProperty("fade").objectReferenceValue = TitleSetup.AddFade(root);
        so.ApplyModifiedPropertiesWithoutUndo();

        TMP_FontAsset font = root.GetComponentInChildren<TMP_Text>().font;
        if (!font.HasCharacter('★', false, true) || !font.HasCharacter('☆', false, true))
            Debug.LogWarning("글꼴에 별(★☆) 글자가 없어 네모로 보일 수 있습니다: " + font.name);
        if (!font.HasCharacter('→', false, true))
            Debug.LogWarning("글꼴에 화살표(→) 글자가 없어 오늘의 차원문 규칙에 네모로 보일 수 있습니다: " + font.name);

        EditorSceneManager.SaveScene(scene, ScenePath);
        TitleSetup.AddToBuild(ScenePath, 1); // 홈 화면 다음
        Debug.Log($"메인화면 씬을 {ScenePath}에 만들었습니다.");
    }

    // 배경 네 장면을 겹쳐 두고 LobbyBackground가 하나만 켠다 (Design/LOBBY_BACKGROUND.md). 비율을 지키며 화면을 꽉 채운다 (남는 쪽은 잘린다).
    // 노치가 있으면 LobbyBackground가 BackgroundArea를 그만큼 내린다. 드러나는 위쪽은 _top 그림이 채운다.
    private static LobbyBackground AddBackground(RectTransform root)
    {
        RectTransform area = TitleSetup.NewRect("BackgroundArea", root);
        LobbyBackground motion = area.gameObject.AddComponent<LobbyBackground>();
        SerializedObject so = new SerializedObject(motion);
        so.FindProperty("area").objectReferenceValue = area;
        so.FindProperty("screenMargin").floatValue = Side;
        SerializedProperty scenes = so.FindProperty("scenes");
        scenes.arraySize = 4;
        AddCamp(so, scenes.GetArrayElementAtIndex(0), area);
        AddAltar(scenes.GetArrayElementAtIndex(1), area);
        AddGates(scenes.GetArrayElementAtIndex(2), area);
        AddObservatory(scenes.GetArrayElementAtIndex(3), area);
        so.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject bgm = new SerializedObject(area.gameObject.AddComponent<BgmPlayer>());
        SerializedProperty songs = bgm.FindProperty("songs");
        songs.arraySize = LobbyScreen.ModeNames.Length;
        songs.GetArrayElementAtIndex(LobbyScreen.Single).FindPropertyRelative("loop").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_lobby_single.ogg");
        SerializedProperty multi = songs.GetArrayElementAtIndex(LobbyScreen.Multi);
        multi.FindPropertyRelative("intro").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_lobby_multi_intro.ogg");
        multi.FindPropertyRelative("loop").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_lobby_multi.ogg");
        SerializedProperty augment = songs.GetArrayElementAtIndex(LobbyScreen.Augment);
        augment.FindPropertyRelative("intro").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_lobby_augment_intro.ogg");
        augment.FindPropertyRelative("loop").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_lobby_augment.ogg");
        songs.GetArrayElementAtIndex(LobbyScreen.Daily).FindPropertyRelative("loop").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_lobby_daily.ogg");
        bgm.ApplyModifiedPropertiesWithoutUndo();
        return motion;
    }

    // 해 진 야영지. 뒤에서부터 하늘 → 구름 → 땅(소환술사 포함) → 천막 등불 불빛 → 소환문 → 모닥불.
    private static void AddCamp(SerializedObject so, SerializedProperty scene, RectTransform area)
    {
        RectTransform camp = AddScene("Camp", scene, area, CampSize, 804, 181, 0);
        AddLayer("lobby_bg_night_top", camp, new Rect(0, -200, CampSize.x, 200), CampSize);
        AddLayer("lobby_bg_night_sky", camp, new Rect(Vector2.zero, CampSize), CampSize);
        // 구름 그림(960)은 배경보다 좁아서 가로로 이어 붙인다. 처음엔 110만큼 오른쪽.
        RawImage cloud = AddSheet("lobby_bg_night_cloud", camp, new Rect(0, 36, CampSize.x, 256), CampSize);
        cloud.uvRect = new Rect(-110f / 960f, 0f, CampSize.x / 960f, 1f);
        so.FindProperty("cloud").objectReferenceValue = cloud;
        AddLayer("lobby_bg_night_land", camp, new Rect(Vector2.zero, CampSize), CampSize);

        SerializedProperty glows = scene.FindPropertyRelative("glows");
        glows.arraySize = 1;
        SetGlow(glows.GetArrayElementAtIndex(0), AddLayer("lobby_bg_night_lantern_glow", camp, new Rect(60, 440, 270, 300), CampSize), 5f, 0f,
            Curve(0f, 0.25f, 0.18f, 0.6f, 0.3f, 0.4f, 0.52f, 0.75f, 0.66f, 0.45f, 0.8f, 0.65f, 1f, 0.25f));

        SerializedProperty sheets = scene.FindPropertyRelative("sheets");
        sheets.arraySize = 2;
        SetSheet(sheets.GetArrayElementAtIndex(0), AddSheet("lobby_bg_night_portal_move", camp, new Rect(716, 366, 176, 288), CampSize), 8, 4, 0.15f, 0);
        SetSheet(sheets.GetArrayElementAtIndex(1), AddSheet("lobby_bg_night_flame_move", camp, new Rect(426, 572, 128, 128), CampSize), 8, 1, 0.12f, 0);
    }

    // 소환 제단 (멀티 모드). 뒤에서부터 방(소환술사 포함) → 마나 결정·마법진 불빛 → 소환문 → 횃불.
    // 소환문이 화면 가운데 높이 있어서, 배경을 84 내리고 버튼을 129에 두어 돌 아치를 가리지 않게 한다.
    private static void AddAltar(SerializedProperty scene, RectTransform area)
    {
        RectTransform altar = AddScene("Altar", scene, area, AltarSize, 470, 129, 84);
        AddLayer("lobby_bg_altar_top", altar, new Rect(0, -240, AltarSize.x, 240), AltarSize);
        AddLayer("lobby_bg_altar_land", altar, new Rect(Vector2.zero, AltarSize), AltarSize);

        SerializedProperty glows = scene.FindPropertyRelative("glows");
        glows.arraySize = 2;
        SetGlow(glows.GetArrayElementAtIndex(0), AddLayer("lobby_bg_altar_crystal_glow", altar, new Rect(0, 460, 944, 260), AltarSize), 4f, 0f,
            Curve(0f, 0.05f, 0.5f, 0.8f, 1f, 0.05f));
        SetGlow(glows.GetArrayElementAtIndex(1), AddLayer("lobby_bg_altar_circle_glow", altar, new Rect(170, 630, 590, 180), AltarSize), 5f, 2f,
            Curve(0f, 0.05f, 0.5f, 0.8f, 1f, 0.05f));

        SerializedProperty sheets = scene.FindPropertyRelative("sheets");
        sheets.arraySize = 3;
        SetSheet(sheets.GetArrayElementAtIndex(0), AddSheet("lobby_bg_altar_portal_move", altar, new Rect(382, 250, 176, 288), AltarSize), 8, 4, 0.15f, 0);
        SetSheet(sheets.GetArrayElementAtIndex(1), AddSheet("lobby_bg_altar_torch_move", altar, new Rect(95, 169, 96, 96), AltarSize), 8, 1, 0.12f, 0);
        SetSheet(sheets.GetArrayElementAtIndex(2), AddSheet("lobby_bg_altar_torch_move", altar, new Rect(753, 169, 96, 96), AltarSize), 8, 1, 0.12f, 3);
        altar.gameObject.SetActive(false);
    }

    // 세 갈래 차원문 (증강 모드 배경. 규칙은 아직 없어 게임 시작이 막혀 있다). 뒤에서부터 성벽 마당(소환술사 포함) → 차원문 3개 → 횃불.
    // 배경을 40 내린다. 버튼은 소환술사 머리 바로 위, 화면 가운데.
    private static void AddGates(SerializedProperty scene, RectTransform area)
    {
        RectTransform gates = AddScene("Gates", scene, area, GatesSize, 472, 129, 40, 180, 530);
        gates.pivot = new Vector2(0.5f, 1f); // 9:16처럼 짧은 화면에서 위쪽이 잘려 차원문이 화면 끝에 붙지 않게, 넘치는 높이는 아래쪽만 자른다
        AddLayer("lobby_bg_gates_top", gates, new Rect(0, -200, GatesSize.x, 200), GatesSize);
        AddLayer("lobby_bg_gates_land", gates, new Rect(Vector2.zero, GatesSize), GatesSize);

        // 12초 동안 왼쪽 → 가운데 → 오른쪽 순서로 서서히 나타나고, 같은 순서로 서서히 사라진다. 소용돌이는 그동안에도 돈다.
        Rect[] spots = { new Rect(138, 232, 176, 256), new Rect(376, 128, 192, 280), new Rect(632, 232, 176, 256) };
        SerializedProperty sheets = scene.FindPropertyRelative("sheets");
        sheets.arraySize = spots.Length + 2;
        SerializedProperty glows = scene.FindPropertyRelative("glows");
        glows.arraySize = spots.Length;
        for (int i = 0; i < spots.Length; i++)
        {
            RawImage portal = AddSheet($"lobby_bg_gates_portal_{i + 1}_move", gates, spots[i], GatesSize);
            SetSheet(sheets.GetArrayElementAtIndex(i), portal, 8, 4, 0.15f, 0);
            float on = 0.02f + 0.1f * i;
            SetGlow(glows.GetArrayElementAtIndex(i), portal, 12f, 0f, Curve(0f, 0f, on, 0f, on + 0.12f, 1f, on + 0.64f, 1f, on + 0.76f, 0f, 1f, 0f));
        }

        SetSheet(sheets.GetArrayElementAtIndex(3), AddSheet("lobby_bg_altar_torch_move", gates, new Rect(14, 115, 96, 96), GatesSize), 8, 1, 0.12f, 0);
        SetSheet(sheets.GetArrayElementAtIndex(4), AddSheet("lobby_bg_altar_torch_move", gates, new Rect(834, 115, 96, 96), GatesSize), 8, 1, 0.12f, 3);
        gates.gameObject.SetActive(false);
    }
    // 달의 천문대 (오늘의 차원문 모드). 뒤에서부터 천문대(소환술사 포함, 달과 수정은 빛을 낮춰 둠) → 소용돌이 → 수정 불빛 → 달빛.
    // 배경을 40 내린다. 버튼은 소환술사 머리 바로 위, 화면 가운데.
    private static void AddObservatory(SerializedProperty scene, RectTransform area)
    {
        RectTransform observatory = AddScene("Observatory", scene, area, ObservatorySize, 461.5f, 129, 40, 180, 699);
        observatory.pivot = new Vector2(0.5f, 0.85f); // 9:16처럼 짧은 화면에서 달 고리가 닉네임 칸에 가리지 않게, 넘치는 높이는 위 15%, 아래 85%로 나눠 자른다
        AddLayer("lobby_bg_observatory_top", observatory, new Rect(0, -210, ObservatorySize.x, 210), ObservatorySize);
        AddLayer("lobby_bg_observatory_land", observatory, new Rect(Vector2.zero, ObservatorySize), ObservatorySize);

        // 문이 세로로 조금 길어서, 둥근 그림을 돌린 다음 바깥 칸에서 세로로 늘린다.
        RectTransform gate = TitleSetup.NewRect("Gate", observatory);
        Place(gate, new Rect(289, 334, 344, 344), ObservatorySize);
        gate.localScale = new Vector3(1f, 180f / 172f, 1f);
        Image swirl = TitleSetup.Pic("Title/lobby_bg_observatory_portal_spin", gate);
        TitleSetup.Stretch(swirl.rectTransform);
        SerializedProperty spins = scene.FindPropertyRelative("spins");
        spins.arraySize = 1;
        spins.GetArrayElementAtIndex(0).FindPropertyRelative("image").objectReferenceValue = swirl.rectTransform;
        spins.GetArrayElementAtIndex(0).FindPropertyRelative("turnTime").floatValue = 12f;

        SerializedProperty glows = scene.FindPropertyRelative("glows");
        glows.arraySize = 2 + MoonSpots.Length;
        AnimationCurve gem = Curve(0f, 0.25f, 0.5f, 1f, 1f, 0.25f);
        SetGlow(glows.GetArrayElementAtIndex(0), AddLayer("lobby_bg_observatory_gold_glow", observatory, new Rect(112, 500, 120, 170), ObservatorySize), 5f, 0f, gem);
        SetGlow(glows.GetArrayElementAtIndex(1), AddLayer("lobby_bg_observatory_red_glow", observatory, new Rect(686, 500, 120, 170), ObservatorySize), 5f, 2.5f, gem);

        // 달은 왼쪽 아래부터 시계 방향으로 하나씩 켜지고, 74~88%에 함께 꺼진다.
        for (int i = 0; i < MoonSpots.Length; i++)
        {
            float on = 0.02f + 0.06f * i;
            Image moon = AddLayer($"lobby_bg_observatory_moon_{i + 1}_glow", observatory, new Rect(MoonSpots[i], new Vector2(110, 110)), ObservatorySize);
            SetGlow(glows.GetArrayElementAtIndex(2 + i), moon, 10f, 0f, Curve(0f, 0f, on, 0f, on + 0.07f, 1f, 0.74f, 1f, 0.88f, 0f, 1f, 0f));
        }

        observatory.gameObject.SetActive(false);
    }

    // 달빛 그림(110×110)의 왼쪽 위 자리
    private static readonly Vector2[] MoonSpots =
    {
        new Vector2(222, 596), new Vector2(179, 489), new Vector2(190, 366), new Vector2(257, 267), new Vector2(406, 212),
        new Vector2(555, 266), new Vector2(620, 366), new Vector2(632, 488), new Vector2(588, 596)
    };

    // gateX: 배경 그림에서 버튼 가운데의 가로 자리. gateBottom: 버튼 아래쪽 끝의 세로 자리(그림 픽셀). gateTop·drop·gateWidth는 LobbyBackground.Scene 설명 참고.
    private static RectTransform AddScene(string name, SerializedProperty scene, RectTransform area, Vector2 size, float gateX, float gateTop, float drop, float gateWidth = 180, float gateBottom = 0)
    {
        RectTransform background = TitleSetup.NewRect(name, area);
        AspectRatioFitter fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = size.x / size.y;
        // 매 프레임 바뀌는 배경 때문에 버튼·글자까지 다시 그리지 않게 캔버스를 나눈다.
        background.gameObject.AddComponent<Canvas>();

        scene.FindPropertyRelative("root").objectReferenceValue = background;
        scene.FindPropertyRelative("gateOffset").floatValue = (gateX - size.x * 0.5f) / size.x;
        scene.FindPropertyRelative("gateTop").floatValue = gateTop;
        scene.FindPropertyRelative("gateBottom").floatValue = gateBottom / size.y;
        scene.FindPropertyRelative("drop").floatValue = drop;
        scene.FindPropertyRelative("gateWidth").floatValue = gateWidth;
        return background;
    }

    // 시간, 값을 번갈아 적은 곡선. 점마다 기울기 0이라 부드럽게 오르내린다.
    private static AnimationCurve Curve(params float[] points)
    {
        Keyframe[] keys = new Keyframe[points.Length / 2];
        for (int i = 0; i < keys.Length; i++)
            keys[i] = new Keyframe(points[i * 2], points[i * 2 + 1], 0f, 0f);
        return new AnimationCurve(keys);
    }

    private static void SetGlow(SerializedProperty glow, Graphic image, float cycleTime, float startTime, AnimationCurve alpha)
    {
        image.color = new Color(1f, 1f, 1f, alpha.Evaluate(0f));
        glow.FindPropertyRelative("image").objectReferenceValue = image;
        glow.FindPropertyRelative("cycleTime").floatValue = cycleTime;
        glow.FindPropertyRelative("startTime").floatValue = startTime;
        glow.FindPropertyRelative("alpha").animationCurveValue = alpha;
    }

    // 칸을 나눠 그린 움직임 그림. 씬에서는 첫 장이 보인다.
    private static void SetSheet(SerializedProperty sheet, RawImage image, int columns, int rows, float frameTime, int startFrame)
    {
        image.uvRect = new Rect(0f, 1f - 1f / rows, 1f / columns, 1f / rows);
        sheet.FindPropertyRelative("image").objectReferenceValue = image;
        sheet.FindPropertyRelative("columns").intValue = columns;
        sheet.FindPropertyRelative("rows").intValue = rows;
        sheet.FindPropertyRelative("frameTime").floatValue = frameTime;
        sheet.FindPropertyRelative("startFrame").intValue = startFrame;
    }

    // 그림의 일부만 보여 주는 층 (구름, 움직임 그림)
    private static RawImage AddSheet(string texture, RectTransform background, Rect area, Vector2 size)
    {
        RawImage image = TitleSetup.NewRect(texture, background).gameObject.AddComponent<RawImage>();
        image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/Title/" + texture + ".png");
        if (image.texture == null)
            Debug.LogWarning("그림 없음: Title/" + texture);
        image.raycastTarget = false;
        Place(image.rectTransform, area, size);
        return image;
    }

    private static Image AddLayer(string sprite, RectTransform background, Rect area, Vector2 size)
    {
        Image image = TitleSetup.Pic("Title/" + sprite, background);
        image.preserveAspect = false;
        Place(image.rectTransform, area, size);
        return image;
    }

    // area: 배경 그림(크기 size) 왼쪽 위 기준 픽셀 자리. 배경 크기에 대한 비율로 붙여서 화면이 달라도 같은 자리에 온다.
    private static void Place(RectTransform rt, Rect area, Vector2 size)
    {
        rt.anchorMin = new Vector2(area.xMin / size.x, 1f - area.yMax / size.y);
        rt.anchorMax = new Vector2(area.xMax / size.x, 1f - area.yMin / size.y);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // 왼쪽 위 닉네임·칭호 칸 (누르면 닉네임 변경), 소환문 위 모드 변경
    // 돌려주는 것은 모드 변경 버튼.
    private static RectTransform BuildTop(SerializedObject so, RectTransform safe)
    {
        Image profile = Frame("Button_Profile", safe, 1.6f);
        profile.rectTransform.sizeDelta = new Vector2(360, 100);
        TitleSetup.Anchor(profile.rectTransform, new Vector2(0, 1), new Vector2(Side, -Side));
        Button button = profile.gameObject.AddComponent<Button>();
        button.targetGraphic = profile;
        so.FindProperty("profileButton").objectReferenceValue = button;

        TMP_Text text = TitleSetup.NewText("Text", profile.rectTransform, 19, TextColor);
        Inset(text.rectTransform, 26, 76);
        // 두 줄의 글자 크기가 달라 TMP가 6만큼 높게 그려서, 내려서 세로 가운데에 맞춘다 (게임 화면 캡처로 잰 값)
        text.rectTransform.anchoredPosition += new Vector2(0, -6);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        so.FindProperty("profileText").objectReferenceValue = text;

        TMP_Text change = TitleSetup.NewText("Change", profile.rectTransform, 19, SubColor);
        change.rectTransform.sizeDelta = new Vector2(50, 40);
        TitleSetup.Anchor(change.rectTransform, new Vector2(1, 0.5f), new Vector2(-26, 0));
        change.alignment = TextAlignmentOptions.MidlineRight;
        change.text = "변경";

        // 모드 변경: 배경의 소환문 위. 자리는 LobbyBackground가 배경의 소환문에 맞춘다
        RectTransform mode = TitleSetup.StoneButton("Button_Mode", safe, new Vector2(180, 64), Vector2.zero, "모드 변경");
        mode.anchorMin = mode.anchorMax = mode.pivot = new Vector2(0.5f, 1f);
        mode.anchoredPosition = new Vector2(209, -181);
        // 낮은 버튼이라 테두리를 한 칸 2.4로 줄인다 (3.2면 위아래 테두리 합이 버튼보다 크다)
        mode.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / 2.4f;
        mode.GetComponentInChildren<TMP_Text>().fontSize = 24;
        so.FindProperty("modeButton").objectReferenceValue = mode.GetComponent<Button>();
        return mode;
    }

    // 오른쪽 위 톱니와 설정 창. 창은 TitleSetup.BuildSettings가 만든다.
    private static void BuildSettings(SerializedObject so, RectTransform safe, RectTransform root)
    {
        RectTransform button = TitleSetup.Instantiate("Button_Settings", safe);
        TitleSetup.FitHeight(button, 100);
        TitleSetup.Anchor(button, new Vector2(1, 1), new Vector2(-Side, -10));
        so.FindProperty("settingsButton").objectReferenceValue = button.GetComponent<Button>();

        TitleSetup.SettingsParts settings = TitleSetup.BuildSettings(root);
        SerializedProperty window = so.FindProperty("settingsWindow");
        window.FindPropertyRelative("root").objectReferenceValue = settings.window;
        window.FindPropertyRelative("overlay").objectReferenceValue = settings.overlay;
        window.FindPropertyRelative("close").objectReferenceValue = settings.close;
    }

    // 모드 4개를 2×2로. 액자 안쪽 폭 622.
    private static void BuildModeWindow(SerializedObject so, RectTransform root)
    {
        RectTransform panel = BuildWindow(so, "modeWindow", root, "모드 변경", new Vector2(694, 400));
        Button[] modes = new Button[LobbyScreen.ModeNames.Length];
        for (int i = 0; i < modes.Length; i++)
        {
            string label = LobbyScreen.ModeNames[i] + (i == LobbyScreen.Multi ? "\n<size=20>준비 중</size>" : "");
            modes[i] = PanelButton("Button_Mode" + i, panel, new Vector2(306, 110),
                new Vector2(Pad + i % 2 * 316, 130 + i / 2 * 120), label, 32);
        }
        TitleSetup.SetArray(so.FindProperty("modeButtons"), modes);
    }

    // 게임 시작 (아래 가운데)과 그 위 모드 이름. 게임 시작을 누르면 같은 줄에 난이도 3개가 대신 나온다 (LobbyScreen).
    private static void BuildStart(SerializedObject so, RectTransform safe, DifficultyData[] difficulties)
    {
        RectTransform start = TitleSetup.StoneButton("Button_Start", safe, new Vector2(400, 112), new Vector2(0, 200), "게임 시작");
        start.GetComponentInChildren<TMP_Text>().fontSize = 40;
        so.FindProperty("startButton").objectReferenceValue = start.GetComponent<Button>();

        // 고른 모드 이름: 게임 시작 버튼 위. 난이도가 나와 있을 때도 보인다.
        // 오늘의 차원문은 밑에 좋은 점·나쁜 점·오늘의 기록 세 줄이 더 붙어서, 아래쪽에 맞춰 위로 늘어나게 한다.
        TMP_Text modeName = TitleSetup.NewText("ModeName", safe, 34, new Color32(0xf2, 0xc2, 0x30, 0xff));
        modeName.rectTransform.sizeDelta = new Vector2(600, 170);
        TitleSetup.Anchor(modeName.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 265));
        modeName.alignment = TextAlignmentOptions.Bottom;
        modeName.fontStyle = FontStyles.Bold;
        modeName.textWrappingMode = TextWrappingModes.NoWrap;
        modeName.outlineWidth = 0.2f;
        modeName.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        so.FindProperty("modeName").objectReferenceValue = modeName;

        RectTransform group = TitleSetup.NewRect("DifficultyButtons", safe);
        Button[] buttons = new Button[difficulties.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            RectTransform button = TitleSetup.StoneButton("Button_" + DifficultyNames[i], group, new Vector2(210, 112), new Vector2((i - 1) * 225, 200),
                $"{difficulties[i].displayName}\n<size=20><color=#d9c7a8>{difficulties[i].maxStage} 웨이브</color></size>");
            button.GetComponentInChildren<TMP_Text>().lineSpacing = -20f;
            buttons[i] = button.GetComponent<Button>();
        }
        group.gameObject.SetActive(false);
        so.FindProperty("difficultyGroup").objectReferenceValue = group.gameObject;
        TitleSetup.SetArray(so.FindProperty("difficultyButtons"), buttons);
    }

    // 왼쪽 세로 메뉴: 둥근 버튼 100(아이콘 48), 간격 50, 버튼 밑에 이름 22.
    // 안전 영역 세로 가운데를 기준으로 두어, 긴 화면에서도 천막 아래 풀밭에 온다.
    private static void BuildSideMenu(SerializedObject so, RectTransform safe)
    {
        string[] labels = { "업적", "기록", "친구 추가" };
        string[] icons = { "icon_achievement", "icon_record", "icon_friend" };
        string[] fields = { "achievementMenu", "recordMenu", "friendMenu" };
        for (int i = 0; i < labels.Length; i++)
        {
            Image ring = TitleSetup.Pic("UI/btn_empty", safe);
            ring.name = "Button_" + fields[i];
            ring.raycastTarget = true;
            RectTransform rt = ring.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(100, 100);
            rt.anchoredPosition = new Vector2(70, 65 - i * 150);
            Button button = ring.gameObject.AddComponent<Button>();
            button.targetGraphic = ring;
            so.FindProperty(fields[i]).objectReferenceValue = button;

            Image icon = TitleSetup.Pic("UI/" + icons[i], rt);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            icon.rectTransform.sizeDelta = new Vector2(48, 48);

            // 이름: 게임 중 맨 아래 둥근 버튼(HudSetup.RowButton)과 같은 모양
            TMP_Text label = TitleSetup.NewText("Name", rt, 22, new Color32(0xff, 0xf4, 0xdc, 0xff));
            RectTransform nameRect = label.rectTransform;
            nameRect.anchorMin = nameRect.anchorMax = new Vector2(0.5f, 0f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.sizeDelta = new Vector2(130, 30);
            nameRect.anchoredPosition = new Vector2(0, -2);
            label.text = labels[i];
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
            label.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.45f);
            label.outlineWidth = 0.36f;
        }
    }

    private static void BuildAchievementWindow(SerializedObject so, RectTransform root)
    {
        RectTransform panel = BuildWindow(so, "achievementWindow", root, "업적과 칭호", new Vector2(694, 1200));
        RectTransform list = BuildList(panel);

        int count = Records.Achievements.Length;
        Button[] buttons = new Button[count];
        TMP_Text[] texts = new TMP_Text[count];
        TMP_Text[] rewards = new TMP_Text[count];
        for (int i = 0; i < count; i++)
        {
            Image row = Frame("Achievement_" + Records.Achievements[i].id, list, 1.6f);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;
            buttons[i] = row.gameObject.AddComponent<Button>();
            buttons[i].targetGraphic = row;

            texts[i] = TitleSetup.NewText("Text", row.rectTransform, 20, TextColor);
            Inset(texts[i].rectTransform, 24, 214);
            texts[i].alignment = TextAlignmentOptions.MidlineLeft;

            rewards[i] = TitleSetup.NewText("Reward", row.rectTransform, 18, TextColor);
            RectTransform reward = rewards[i].rectTransform;
            reward.anchorMin = new Vector2(1, 0);
            reward.anchorMax = Vector2.one;
            reward.pivot = new Vector2(1, 0.5f);
            reward.sizeDelta = new Vector2(190, 0);
            reward.anchoredPosition = new Vector2(-24, 0);
            rewards[i].alignment = TextAlignmentOptions.MidlineRight;
        }

        TitleSetup.SetArray(so.FindProperty("achievementButtons"), buttons);
        TitleSetup.SetArray(so.FindProperty("achievementTexts"), texts);
        TitleSetup.SetArray(so.FindProperty("rewardTexts"), rewards);
    }

    private static void BuildRecordWindow(SerializedObject so, RectTransform root)
    {
        RectTransform panel = BuildWindow(so, "recordWindow", root, "기록", new Vector2(694, 820));

        TMP_Text summary = TitleSetup.NewText("Summary", panel, 26, TextColor);
        TopLine(summary.rectTransform, 128, 44, Pad);
        so.FindProperty("recordSummary").objectReferenceValue = summary;

        TMP_Text[] texts = new TMP_Text[DifficultyNames.Length];
        for (int i = 0; i < texts.Length; i++)
        {
            RectTransform card = Frame("Record_" + DifficultyNames[i], panel, 1.6f).rectTransform;
            TopLine(card, 184 + i * 200, 190, Pad);
            texts[i] = TitleSetup.NewText("Text", card, 24, TextColor);
            Inset(texts[i].rectTransform, 28, 28);
            texts[i].alignment = TextAlignmentOptions.MidlineLeft;
        }
        TitleSetup.SetArray(so.FindProperty("recordTexts"), texts);
    }

    // 휴대폰 키보드에 가리지 않게 가운데보다 위에 둔다.
    private static void BuildNicknameWindow(SerializedObject so, RectTransform root)
    {
        RectTransform panel = BuildWindow(so, "nicknameWindow", root, "닉네임 변경", new Vector2(640, 410));
        panel.anchoredPosition = new Vector2(0, 250);

        TMP_Text hint = TitleSetup.NewText("Hint", panel, 22, SubColor);
        TopLine(hint.rectTransform, 116, 36, Pad);
        hint.text = $"한글·영문·숫자 {PlayerProfile.MinLength}~{PlayerProfile.MaxLength}자";

        so.FindProperty("nicknameInput").objectReferenceValue = BuildInput(panel, 34, PlayerProfile.MaxLength, "닉네임");

        RectTransform save = TitleSetup.StoneButton("Button_Save", panel, new Vector2(260, 90), new Vector2(0, 85), "저장");
        so.FindProperty("nicknameSave").objectReferenceValue = save.GetComponent<Button>();
    }

    // 창 가운데 위쪽의 한 줄 입력 칸 (위에서 164, 520×84)
    private static TMP_InputField BuildInput(RectTransform panel, float fontSize, int limit, string hint)
    {
        GameObject field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        field.name = "Input";
        field.transform.SetParent(panel, false);
        TopLine((RectTransform)field.transform, 164, 84, 60);
        field.GetComponent<Image>().color = new Color32(0x1d, 0x14, 0x0d, 0xff);

        TMP_InputField input = field.GetComponent<TMP_InputField>();
        input.fontAsset = panel.GetComponentInChildren<TMP_Text>(true).font;
        input.pointSize = fontSize;
        input.characterLimit = limit;
        input.richText = false;
        input.customCaretColor = true;
        input.caretColor = HeadColor;
        input.caretWidth = 3;
        input.textComponent.color = TextColor;
        input.textComponent.alignment = TextAlignmentOptions.Center;
        TMP_Text placeholder = input.placeholder.GetComponent<TMP_Text>();
        placeholder.text = hint;
        placeholder.color = new Color32(0x8a, 0x80, 0x72, 0xff);
        placeholder.fontStyle = FontStyles.Normal;
        placeholder.alignment = TextAlignmentOptions.Center;
        return input;
    }

    // 멀티: 게임 시작 자리의 버튼 2개, 대기방, 코드 입력 창, 들어가는 중 창
    private static void BuildMulti(SerializedObject lobby, RectTransform menu, RectTransform safe, RectTransform root, DifficultyData[] difficulties)
    {
        MultiLobby multi = root.gameObject.AddComponent<MultiLobby>();
        SerializedObject so = new SerializedObject(multi);
        lobby.FindProperty("multi").objectReferenceValue = multi;
        so.FindProperty("menu").objectReferenceValue = menu.gameObject;
        TitleSetup.SetArray(so.FindProperty("difficulties"), difficulties);

        RectTransform group = TitleSetup.NewRect("MultiButtons", menu);
        lobby.FindProperty("multiGroup").objectReferenceValue = group.gameObject;
        lobby.FindProperty("createRoomButton").objectReferenceValue = RowButton("Button_CreateRoom", group, 322, -169, "방 만들기", 38);
        so.FindProperty("codeButton").objectReferenceValue = RowButton("Button_Code", group, 322, 169, "코드 입력", 38);
        group.gameObject.SetActive(false);

        BuildRoom(so, safe);
        BuildCodeWindow(so, root);
        BuildWaitWindow(so, root); // 코드 입력 창 위에 뜬다
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 게임 시작 버튼과 같은 줄의 돌 버튼 (높이 112). x는 화면 가운데에서 버튼 가운데까지.
    private static Button RowButton(string name, RectTransform parent, float width, float x, string label, float fontSize)
    {
        RectTransform button = TitleSetup.StoneButton(name, parent, new Vector2(width, 112), new Vector2(x, 200), label);
        button.GetComponentInChildren<TMP_Text>().fontSize = fontSize;
        return button.GetComponent<Button>();
    }

    // 대기방: 위에 난이도·방 코드·지금 상태와 복사, 아래에 참가자 4칸, 맨 아래 나가기와 게임 시작(준비).
    private static void BuildRoom(SerializedObject so, RectTransform safe)
    {
        RectTransform room = TitleSetup.NewRect("Room", safe);
        so.FindProperty("room").objectReferenceValue = room.gameObject;

        RectTransform box = Frame("CodeBox", room, 3.2f).rectTransform;
        box.sizeDelta = new Vector2(694, 222);
        TitleSetup.Anchor(box, new Vector2(0.5f, 1), new Vector2(0, -Side));

        TMP_Text difficulty = BoxLine("Difficulty", box, 26, 36, 24, TextColor);
        so.FindProperty("roomDifficulty").objectReferenceValue = difficulty;
        TMP_Text code = BoxLine("Code", box, 62, 88, 72, HeadColor);
        code.characterSpacing = 11; // 글자 사이 8
        Outlined(code);
        so.FindProperty("roomCode").objectReferenceValue = code;
        TMP_Text status = BoxLine("Status", box, 152, 40, 26, TextColor);
        status.fontStyle = FontStyles.Bold;
        so.FindProperty("roomStatus").objectReferenceValue = status;

        RectTransform copy = LowButton("Button_Copy", box, new Vector2(140, 80), "복사", 28);
        TitleSetup.Anchor(copy, new Vector2(1, 1), new Vector2(-Pad, -64));
        so.FindProperty("copyButton").objectReferenceValue = copy.GetComponent<Button>();

        // 참가자 4칸 (694×118, 간격 8). 맨 아래 칸이 버튼 줄 위 14에 온다.
        const int count = 4;
        SerializedProperty seats = so.FindProperty("seats");
        seats.arraySize = count;
        for (int i = 0; i < count; i++)
            BuildSeat(seats.GetArrayElementAtIndex(i), room, "Seat" + (i + 1), 270 + (count - 1 - i) * 126);

        so.FindProperty("leaveButton").objectReferenceValue = RowButton("Button_Leave", room, 210, -225, "나가기", 34);
        Button main = RowButton("Button_Main", room, 435, 112.5f, "준비", 40);
        so.FindProperty("mainButton").objectReferenceValue = main;
        so.FindProperty("mainGroup").objectReferenceValue = main.gameObject.AddComponent<CanvasGroup>();
        so.FindProperty("mainLabel").objectReferenceValue = main.GetComponentInChildren<TMP_Text>();
        room.gameObject.SetActive(false);
    }

    // 대기방 위쪽 칸의 왼쪽 정렬 한 줄
    private static TMP_Text BoxLine(string name, RectTransform box, float top, float height, float fontSize, Color color)
    {
        TMP_Text text = TitleSetup.NewText(name, box, fontSize, color);
        TopLine(text.rectTransform, top, height, Pad);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    // 이름·상태의 오른쪽 자리는 호스트인지에 따라 MultiLobby가 바꾼다. 내 칸은 이름을 올리고 밑에 "나"를 보인다.
    private static void BuildSeat(SerializedProperty seat, RectTransform room, string name, float bottom)
    {
        RectTransform card = Frame(name, room, 1.6f).rectTransform;
        card.sizeDelta = new Vector2(694, 118);
        TitleSetup.Anchor(card, new Vector2(0.5f, 0), new Vector2(0, bottom));
        seat.FindPropertyRelative("group").objectReferenceValue = card.gameObject.AddComponent<CanvasGroup>();

        TMP_Text line = TitleSetup.NewText("Name", card, 28, TextColor);
        RectTransform lineRect = line.rectTransform;
        lineRect.anchorMin = new Vector2(0, 0.5f);
        lineRect.anchorMax = new Vector2(1, 0.5f);
        lineRect.pivot = new Vector2(0, 0.5f);
        // 글꼴 줄 높이(28 × 1.45 = 40.5)보다 낮으면 Ellipsis가 글자를 통째로 지운다
        lineRect.offsetMin = new Vector2(28, -24);
        lineRect.offsetMax = new Vector2(-150, 24);
        line.alignment = TextAlignmentOptions.MidlineLeft;
        line.textWrappingMode = TextWrappingModes.NoWrap;
        line.overflowMode = TextOverflowModes.Ellipsis;
        seat.FindPropertyRelative("nameLine").objectReferenceValue = line;

        TMP_Text me = TitleSetup.NewText("Me", card, 22, SubColor);
        me.rectTransform.sizeDelta = new Vector2(60, 30);
        TitleSetup.Anchor(me.rectTransform, new Vector2(0, 0.5f), new Vector2(28, -20));
        me.alignment = TextAlignmentOptions.MidlineLeft;
        me.text = "나";
        seat.FindPropertyRelative("meMark").objectReferenceValue = me.gameObject;

        TMP_Text state = TitleSetup.NewText("State", card, 24, TextColor);
        state.rectTransform.sizeDelta = new Vector2(115, 40);
        TitleSetup.Anchor(state.rectTransform, new Vector2(1, 0.5f), new Vector2(-32, 0));
        state.alignment = TextAlignmentOptions.MidlineRight;
        state.fontStyle = FontStyles.Bold;
        state.textWrappingMode = TextWrappingModes.NoWrap;
        seat.FindPropertyRelative("state").objectReferenceValue = state;

        RectTransform kick = LowButton("Button_Kick", card, new Vector2(100, 80), "강퇴", 26);
        TitleSetup.Anchor(kick, new Vector2(1, 0.5f), new Vector2(-26, 0));
        seat.FindPropertyRelative("kick").objectReferenceValue = kick.GetComponent<Button>();
    }

    // 높이가 낮은 돌 버튼: 모드 변경처럼 테두리를 한 칸 2.4로 줄인다.
    private static RectTransform LowButton(string name, RectTransform parent, Vector2 size, string label, float fontSize)
    {
        RectTransform button = TitleSetup.StoneButton(name, parent, size, Vector2.zero, label);
        button.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / 2.4f;
        button.GetComponentInChildren<TMP_Text>().fontSize = fontSize;
        return button;
    }

    // 화면 가운데에 두고, 휴대폰 키보드가 올라오면 MultiLobby가 위로 올린다.
    private static void BuildCodeWindow(SerializedObject so, RectTransform root)
    {
        RectTransform panel = BuildWindow(so, "codeWindow", root, "코드 입력", new Vector2(640, 410));
        so.FindProperty("codePanel").objectReferenceValue = panel;

        TMP_Text hint = TitleSetup.NewText("Hint", panel, 22, SubColor);
        TopLine(hint.rectTransform, 116, 36, Pad);
        hint.text = "친구에게 받은 방 코드 6자리";

        TMP_InputField input = BuildInput(panel, 44, 6, "");
        input.keyboardType = TouchScreenKeyboardType.ASCIICapable;
        input.textComponent.fontStyle = FontStyles.Bold;
        input.textComponent.characterSpacing = 18; // 글자 사이 8
        so.FindProperty("codeInput").objectReferenceValue = input;

        RectTransform enter = TitleSetup.StoneButton("Button_Enter", panel, new Vector2(260, 90), new Vector2(0, 85), "들어가기");
        so.FindProperty("codeEnter").objectReferenceValue = enter.GetComponent<Button>();
    }

    // 서버를 기다리는 동안 뒤를 막는다. 막을 눌러도 닫히지 않고 취소로만 그만둔다.
    private static void BuildWaitWindow(SerializedObject so, RectTransform root)
    {
        RectTransform panel = BuildPanel("waitWindow", root, new Vector2(520, 270), out _);
        so.FindProperty("waitWindow").objectReferenceValue = panel.parent.gameObject;

        TMP_Text text = TitleSetup.NewText("Text", panel, 32, TextColor);
        TopLine(text.rectTransform, 64, 48, Pad);
        text.fontStyle = FontStyles.Bold;
        so.FindProperty("waitText").objectReferenceValue = text;

        RectTransform cancel = TitleSetup.StoneButton("Button_Cancel", panel, new Vector2(260, 90), new Vector2(0, 89), "취소");
        so.FindProperty("waitCancel").objectReferenceValue = cancel.GetComponent<Button>();
        panel.parent.gameObject.SetActive(false);
    }

    // 로딩 화면: 검은 화면 가운데에 은은한 빛(716×500)과 움직이는 장면(480×320, 그림의 2.5배), 그 아래 문구. 메인화면 전체를 덮는다.
    private static LoadingScreen BuildLoading(RectTransform root)
    {
        Image black = TitleSetup.NewImage("Loading", root);
        TitleSetup.Stretch(black.rectTransform);
        black.color = new Color32(0x0a, 0x0a, 0x0f, 0xff); // 빛 그림의 가장자리 색
        CanvasGroup group = black.gameObject.AddComponent<CanvasGroup>();

        Image glow = TitleSetup.Pic("Title/loading_glow", black.rectTransform);
        Center(glow.rectTransform, new Vector2(716, 500), 90);

        RawImage act = TitleSetup.NewRect("Act", black.rectTransform).gameObject.AddComponent<RawImage>();
        act.raycastTarget = false;
        Center(act.rectTransform, new Vector2(480, 320), 94);

        TMP_Text label = TitleSetup.NewText("Text", black.rectTransform, 30, new Color32(0xf5, 0xe6, 0xc8, 0xff));
        Center(label.rectTransform, new Vector2(700, 50), -150);
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;

        LoadingScreen loading = black.gameObject.AddComponent<LoadingScreen>();
        SerializedObject so = new SerializedObject(loading);
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("label").objectReferenceValue = label;
        SetSheet(so.FindProperty("sheet"), act, 8, 1, 0.12f, 0);

        SerializedProperty acts = so.FindProperty("acts");
        acts.arraySize = 4;
        SetAct(acts.GetArrayElementAtIndex(0), "loading_chef", "요리사에게 계란후라이 부탁하는 중", 0.12f);
        SetAct(acts.GetArrayElementAtIndex(1), "loading_beekeeper", "양봉가 몰래 꿀 찍어 먹는 중", 0.15f);
        SetAct(acts.GetArrayElementAtIndex(2), "loading_miner", "광부에게 마나석 캐 달라고 시키는 중", 0.12f);
        SetAct(acts.GetArrayElementAtIndex(3), "loading_entomologist", "곤충학자랑 반딧불이 구경하는 중", 0.2f);
        so.ApplyModifiedPropertiesWithoutUndo();
        black.gameObject.SetActive(false);
        return loading;
    }

    private static void SetAct(SerializedProperty act, string texture, string text, float frameTime)
    {
        Texture2D image = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/Title/" + texture + ".png");
        if (image == null)
            Debug.LogWarning("그림 없음: Title/" + texture);
        act.FindPropertyRelative("texture").objectReferenceValue = image;
        act.FindPropertyRelative("text").stringValue = text;
        act.FindPropertyRelative("frameTime").floatValue = frameTime;
    }

    // 화면 가운데에서 y만큼 위에 둔다.
    private static void Center(RectTransform rt, Vector2 size, float y)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = new Vector2(0, y);
    }

    // 어두운 막(누르면 닫힘) + 가운데 액자 + 제목 + 오른쪽 위 닫기. 돌려주는 것은 액자.
    private static RectTransform BuildWindow(SerializedObject so, string field, RectTransform root, string title, Vector2 size)
    {
        RectTransform panel = BuildPanel(field, root, size, out Image dim);
        Button overlay = dim.gameObject.AddComponent<Button>();
        overlay.targetGraphic = dim;
        overlay.transition = Selectable.Transition.None;

        TMP_Text text = TitleSetup.NewText("Title", panel, 44, HeadColor);
        TopLine(text.rectTransform, 40, 70, 120);
        text.text = title;
        Outlined(text);

        RectTransform close = TitleSetup.Instantiate("Button_Close", panel);
        TitleSetup.FitHeight(close, 77);
        TitleSetup.Anchor(close, new Vector2(1, 1), new Vector2(-36, -36));

        SerializedProperty property = so.FindProperty(field);
        property.FindPropertyRelative("root").objectReferenceValue = panel.parent.gameObject;
        property.FindPropertyRelative("overlay").objectReferenceValue = overlay;
        property.FindPropertyRelative("close").objectReferenceValue = close.GetComponent<Button>();
        panel.parent.gameObject.SetActive(false);
        return panel;
    }

    // 굵은 글씨에 짙은 갈색 외곽선
    private static void Outlined(TMP_Text text)
    {
        text.fontStyle = FontStyles.Bold;
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
    }

    // 어두운 막과 가운데 액자만 있는 창. 돌려주는 것은 액자이고, 부모가 창 전체다.
    // 켜진 채로 돌려준다. 꺼진 글자에는 외곽선을 넣을 수 없어서, 다 만든 뒤에 부른 쪽이 끈다.
    private static RectTransform BuildPanel(string name, RectTransform root, Vector2 size, out Image dim)
    {
        RectTransform window = TitleSetup.NewRect(name, root);
        // 막은 액자와 형제로 둔다. 액자의 부모에 버튼을 달면 창을 눌러도 닫혀 버린다.
        dim = TitleSetup.NewImage("Dim", window);
        TitleSetup.Stretch(dim.rectTransform);
        dim.color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        dim.raycastTarget = true;

        RectTransform panel = Frame("Panel", window, 3.2f).rectTransform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = size;
        return panel;
    }

    // 업적 목록: 창 제목 아래 남은 높이 전부. 보이는 영역 안에서 위아래로 스크롤된다.
    private static RectTransform BuildList(RectTransform panel)
    {
        RectTransform viewport = TitleSetup.NewRect("Viewport", panel);
        viewport.offsetMin = new Vector2(Pad, Pad);
        viewport.offsetMax = new Vector2(-Pad, -130);
        viewport.gameObject.AddComponent<RectMask2D>();
        // 빈 곳을 끌어도 스크롤되게 투명 이미지를 깐다.
        viewport.gameObject.AddComponent<Image>().color = Color.clear;

        RectTransform list = TitleSetup.NewRect("List", viewport);
        list.anchorMin = new Vector2(0, 1);
        list.anchorMax = Vector2.one;
        list.pivot = new Vector2(0.5f, 1);
        list.sizeDelta = Vector2.zero;
        list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        VerticalLayoutGroup layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = RowGap;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = list;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30;
        return list;
    }

    // 액자 왼쪽 위에서 position만큼 떨어진 돌 버튼 (y는 아래로)
    private static Button PanelButton(string name, RectTransform panel, Vector2 size, Vector2 position, string label, float fontSize)
    {
        RectTransform button = TitleSetup.StoneButton(name, panel, size, Vector2.zero, label);
        TitleSetup.Anchor(button, new Vector2(0, 1), new Vector2(position.x, -position.y));
        button.GetComponentInChildren<TMP_Text>().fontSize = fontSize;
        return button.GetComponent<Button>();
    }

    // 9칸 나눔 액자. pixel은 그림 한 칸이 화면에서 차지하는 크기.
    private static Image Frame(string name, RectTransform parent, float pixel)
    {
        Image image = TitleSetup.NewImage(name, parent);
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/UI/frame_panel.png");
        image.type = Image.Type.Tiled;
        image.pixelsPerUnitMultiplier = 1f / pixel;
        image.raycastTarget = true;
        return image;
    }

    // 부모 위에서 top만큼 내려온 가로로 꽉 찬 줄 (좌우 side 띄움)
    private static void TopLine(RectTransform rt, float top, float height, float side)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 1);
        rt.sizeDelta = new Vector2(-side * 2f, height);
        rt.anchoredPosition = new Vector2(0, -top);
    }

    // 부모를 채우되 왼쪽·오른쪽을 비운다.
    private static void Inset(RectTransform rt, float left, float right)
    {
        TitleSetup.Stretch(rt);
        rt.offsetMin = new Vector2(left, 0);
        rt.offsetMax = new Vector2(-right, 0);
    }
}
