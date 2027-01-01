using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 열린 씬의 Canvas에 세로형 HUD를 깐다. 기준: Design/Preview/combine-preview-portrait.html (450×975)을 1.6배 → 720×1560.
//   위쪽 두 줄: 시간 바, 몬스터 바. 직업을 고르면 이 자리에 직업 정보. 웨이브와 결계석(라이프)은 맵에 있다 (맵 배치, FieldStatus).
//   고른 직업 옆: 위에 판매, 아래에 조합 버튼 (UnitActions).
//   맨 아래: 마나 결정, 그 밑에 조합표·강화·난입·배속·설정 버튼 줄. 강화·난입 창은 길 아래 끝과 버튼 줄 사이(BottomArea)를 채운다.
// 미리보기 px × 1.6 = 게임 px. 맵 한 칸(미리보기 90px) = 144px.
public static class HudSetup
{
    private const string PrefabDir = "Assets/Prefabs/UI/";
    private const string FontPath = "Assets/Fonts/NotoSansKR-Regular SDF.asset";
    // 기준 화면(미리보기 450×975)에서 아래쪽 UI 자리 높이: 길 아래 끝 704 + 4 = 708 → (975 - 708) × 1.6
    private const float BottomAreaHeight = 427f;
    // 맨 아래 버튼 줄(이름 포함) 위 끝. 마나 결정·강화 창·조합표의 아래 끝 (미리보기 bottom 94)
    private const float RowTop = 150f;

    [MenuItem("RandomDefense/HUD 배치")]
    private static void Build()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        GameUI gameUI = Object.FindFirstObjectByType<GameUI>();

        if (canvas == null || gameUI == null)
        {
            Debug.LogError("InGame 씬을 연 상태에서 실행하세요.");
            return;
        }

        // 프리팹 모양이 바뀌어도 따로 메뉴를 돌리지 않게 매번 새로 만든다.
        UiPrefabBuilder.Build();

        // 세로 화면. 기준 크기가 화면 안에 다 들어가게 맞춘다 (더 긴 화면은 위아래, 더 넓은 화면은 양옆이 남는다).
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        Undo.RecordObject(scaler, "HUD 배치");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720, 1560);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // 예전 임시 버튼과 이전 HUD 제거
        foreach (string old in new[] { "SummonButton", "HUD" })
        {
            Transform t = canvas.transform.Find(old);
            if (t != null)
                Undo.DestroyObjectImmediate(t.gameObject);
        }

        RectTransform hud = NewRect("HUD", canvas.transform);
        Stretch(hud);
        // 노치·펀치홀·홈 바를 피해 안전 영역 안에 둔다. 밖은 필드 잔디가 보인다 (CameraFit · 맵 배치).
        hud.gameObject.AddComponent<SafeArea>();

        // 배경음. GameManager가 게임을 시작할 때 튼다.
        SerializedObject bgm = new SerializedObject(hud.gameObject.AddComponent<BgmPlayer>());
        SerializedProperty songs = bgm.FindProperty("songs");
        songs.arraySize = 1;
        songs.GetArrayElementAtIndex(0).FindPropertyRelative("intro").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_game_intro.ogg");
        songs.GetArrayElementAtIndex(0).FindPropertyRelative("loop").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_game.ogg");
        bgm.ApplyModifiedPropertiesWithoutUndo();

        // 위쪽 두 줄 (미리보기 top 6, 좌우 8 → 10, 13): 시간 바와 몬스터 바. 직업 정보를 띄우면 숨긴다 (GameUI).
        RectTransform topBars = NewRect("TopBars", hud);
        topBars.anchorMin = new Vector2(0, 1);
        topBars.anchorMax = new Vector2(1, 1);
        topBars.pivot = new Vector2(0.5f, 1);
        topBars.offsetMin = new Vector2(13, -10 - 102);
        topBars.offsetMax = new Vector2(-13, -10);
        (Image timeFill, TMP_Text time) = BuildGauge(topBars, "TimeBar", "icon_time", "gauge_fill_time", 0);
        (Image enemyFill, TMP_Text enemy) = BuildGauge(topBars, "MonsterBar", "icon_monster", "gauge_fill_monster", -59);

        // 아래쪽 UI 자리: 길 맨 아래 끝 4px(→ 6.4) 밑부터 화면(안전 영역) 아래 끝까지 (BottomUiArea가 매 프레임 맞춘다).
        RectTransform bottomArea = NewRect("BottomArea", hud);
        bottomArea.anchorMin = new Vector2(0, 0);
        bottomArea.anchorMax = new Vector2(1, 0);
        bottomArea.pivot = new Vector2(0.5f, 0);
        bottomArea.offsetMin = Vector2.zero;
        bottomArea.offsetMax = new Vector2(0, BottomAreaHeight); // 기준 화면 높이. 실행하면 BottomUiArea가 맞춘다
        bottomArea.gameObject.AddComponent<BottomUiArea>();

        // 버튼 이름이 잔디에 묻히지 않게 버튼 줄 뒤를 아래로 갈수록 어둡게 (미리보기 높이 94).
        RectTransform shade = NewRect("BottomShade", bottomArea);
        shade.anchorMin = new Vector2(0, 0);
        shade.anchorMax = new Vector2(1, 0);
        shade.pivot = new Vector2(0.5f, 0);
        shade.offsetMin = Vector2.zero;
        shade.offsetMax = new Vector2(0, RowTop);
        BottomShade shadeGraphic = shade.gameObject.AddComponent<BottomShade>();
        shadeGraphic.color = new Color32(10, 8, 6, 217);
        shadeGraphic.raycastTarget = false;

        // 맨 아래 버튼 줄 (미리보기 bottom 26, 62×62, 간격 12): 조합표·강화·난입·배속·설정, 버튼 밑에 이름.
        RectTransform buttonRow = NewRect("ButtonRow", bottomArea);
        buttonRow.sizeDelta = new Vector2(5 * 100 + 4 * 19, 100);
        Anchor(buttonRow, new Vector2(0.5f, 0), new Vector2(0, 42));
        Button table = RowButton(buttonRow, 0, "Button_CombineTable", "btn_combo_table", "조합표");
        Button upgradeButton = RowButton(buttonRow, 1, "Button_Upgrade", "btn_upgrade", "강화");
        Button intrusionButton = RowButton(buttonRow, 2, "Button_Intrusion", "btn_intrusion", "난입");
        Button fast = RowButton(buttonRow, 3, "Button_Fast", "btn_fast", "배속");
        Button settings = RowButton(buttonRow, 4, "Button_Settings", "btn_settings", "설정");
        // 난입 버튼 가운데 남은 대기 초 (GameUI가 채운다)
        RectTransform cooldownRect = NewRect("Cooldown", intrusionButton.transform);
        Stretch(cooldownRect);
        TMP_Text intrusionCooldown = Label(cooldownRect, "", 36);
        intrusionCooldown.raycastTarget = false;
        Outlined(intrusionCooldown, new Color32(0xff, 0xf4, 0xdc, 0xff));

        // 마나 결정: 버튼 줄 위 가운데 (아래에서 94 → 150). 강화 창을 열면 그 위로 올라간다 (GameUI).
        TMP_Text crystal = Counter("Counter_Crystal", bottomArea, 0, CrystalCounter);
        RectTransform crystalRect = (RectTransform)crystal.transform.parent;
        Anchor(crystalRect, new Vector2(0.5f, 0), new Vector2(0, RowTop));

        // 고른 증강 줄: 마나 결정에 붙어 함께 움직인다.
        AugmentList augmentList = BuildAugmentList(crystalRect);

        // 등급별 강화 창: 길 바로 밑부터 버튼 줄 위까지.
        UpgradePanel upgradePanel = BuildUpgradePanel(bottomArea, (RectTransform)upgradeButton.transform);
        SetupUpgradeManager();

        // 난입 창: 강화 창과 같은 자리.
        IntrusionPanel intrusionPanel = BuildIntrusionPanel(bottomArea, (RectTransform)intrusionButton.transform);
        SetupIntrusionManager();

        // 고른 직업 옆 버튼: 정보 창·조합표보다 먼저 만들어 그 아래에 그린다.
        UnitActions unitActions = BuildUnitActions(hud);

        BuildBossHpBar(hud);

        // 일반·경고·축하 메시지: 보스 체력바 위, 직업 정보의 설명 팝업(특수공격·버프·디버프)과 조합표 아래. 자식은 GameMessage가 실행할 때 만든다.
        // 보스 체력바 바로 다음에 둔다: 보스 특수공격 설명 창이 열리면 BossHpBar가 이것과 순서를 바꿔 위로 올라온다.
        RectTransform message = NewRect("Message", hud);
        Stretch(message);
        SerializedObject messageSo = new SerializedObject(message.gameObject.AddComponent<GameMessage>());
        messageSo.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        messageSo.ApplyModifiedProperties();

        // 직업 정보: 화면 맨 위. 시간·몬스터 바 자리를 대신한다 (보스 연출보다는 아래).
        SerializedObject so = new SerializedObject(gameUI);
        BuildJobInfo(hud, so);

        // 보스 등장 연출: 화면 전체, 누르기를 막지 않는다. 자식은 BossIntro가 처음 재생할 때 만든다.
        RectTransform bossIntro = NewRect("BossIntro", hud);
        Stretch(bossIntro);
        bossIntro.gameObject.AddComponent<SafeAreaBleed>(); // 화면 전체 연출
        SerializedObject bossSo = new SerializedObject(bossIntro.gameObject.AddComponent<BossIntro>());
        bossSo.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        bossSo.FindProperty("bannerSprite").objectReferenceValue = LoadSprite("boss_name_banner");
        bossSo.ApplyModifiedProperties();

        // 다른 HUD 위에 그려지도록 마지막에 만든다.
        RecipeTablePanel tablePanel = BuildRecipeTable(hud);
        SerializedObject actionsSo = new SerializedObject(unitActions);
        actionsSo.FindProperty("tablePanel").objectReferenceValue = tablePanel;
        actionsSo.ApplyModifiedProperties();

        // 증강 카드 창: 조합표 위, 설정 창 아래
        BuildAugmentPanel(hud, augmentList);

        // 설정 창: 조합표 위, 결과 화면 아래
        BuildSettings(hud, settings);

        // 클리어·게임 오버 화면: 조합표보다도 위에 그린다.
        BuildResult(hud);
        BuildMultiResult(hud);

        so.FindProperty("crystalText").objectReferenceValue = crystal;
        so.FindProperty("augmentList").objectReferenceValue = augmentList;
        so.FindProperty("crystalCounter").objectReferenceValue = crystalRect;
        so.FindProperty("topBars").objectReferenceValue = topBars.gameObject;
        so.FindProperty("timeText").objectReferenceValue = time;
        so.FindProperty("timeFill").objectReferenceValue = timeFill;
        so.FindProperty("enemyText").objectReferenceValue = enemy;
        so.FindProperty("enemyFill").objectReferenceValue = enemyFill;
        so.FindProperty("timeFillSprite").objectReferenceValue = LoadSprite("gauge_fill_time");
        so.FindProperty("enemyFillSprite").objectReferenceValue = LoadSprite("gauge_fill_monster");
        so.FindProperty("dangerFillSprite").objectReferenceValue = LoadSprite("gauge_fill_danger");
        so.FindProperty("fastButton").objectReferenceValue = fast;
        so.FindProperty("tableButton").objectReferenceValue = table;
        so.FindProperty("tablePanel").objectReferenceValue = tablePanel;
        so.FindProperty("upgradePanel").objectReferenceValue = upgradePanel;
        so.FindProperty("upgradeButton").objectReferenceValue = upgradeButton;
        so.FindProperty("intrusionPanel").objectReferenceValue = intrusionPanel;
        so.FindProperty("intrusionButton").objectReferenceValue = intrusionButton;
        so.FindProperty("intrusionCooldown").objectReferenceValue = intrusionCooldown;
        SerializedObject tableSo = new SerializedObject(tablePanel);
        tableSo.FindProperty("openButton").objectReferenceValue = table.transform;
        tableSo.ApplyModifiedProperties();
        so.FindProperty("fastSprite").objectReferenceValue = LoadSprite("btn_fast");
        so.FindProperty("normalSprite").objectReferenceValue = LoadSprite("btn_normal_speed");
        so.ApplyModifiedProperties();

        // 조합표와 선택 표시 그림 연결 (씬 파일을 직접 고치면 열린 씬 저장 때 덮어써진다)
        SummonManager summonManager = Object.FindFirstObjectByType<SummonManager>();
        string[] tables = AssetDatabase.FindAssets("t:CombinationTable");
        if (summonManager == null || tables.Length == 0)
        {
            Debug.LogError("SummonManager 또는 CombinationTable 에셋을 찾지 못했습니다.");
        }
        else
        {
            SerializedObject summonSo = new SerializedObject(summonManager);
            summonSo.FindProperty("combinations").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<CombinationTable>(AssetDatabase.GUIDToAssetPath(tables[0]));
            summonSo.FindProperty("selectSprite").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/UI/unit_select.png");
            summonSo.FindProperty("rangeFillSprite").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Effects/range_fill.png");
            summonSo.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("HUD 배치 완료. Ctrl+S로 저장하세요.");
    }

    // 조합표 창 (세로형 미리보기 폭 434, 1.6배). 위쪽 바 아래부터 맨 아래 버튼 줄 위까지 어둡게 가리고, 그 위에 창을 띄운다.
    // 머리줄 아래 가로 등급 탭, 그 아래 1열 카드 목록. 탭·카드는 RecipeTablePanel이 열 때 만든다.
    private static RecipeTablePanel BuildRecipeTable(RectTransform hud)
    {
        RectTransform dim = NewRect("CombineTableDim", hud);
        dim.anchorMin = Vector2.zero;
        dim.anchorMax = Vector2.one;
        dim.offsetMin = new Vector2(0, RowTop);
        dim.offsetMax = new Vector2(0, -112);
        dim.gameObject.AddComponent<Image>().color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.55f);
        Button overlay = dim.gameObject.AddComponent<Button>();
        overlay.transition = Selectable.Transition.None;
        dim.gameObject.SetActive(false);

        RectTransform panel = NewRect("CombineTablePanel", hud);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 1);
        panel.offsetMin = new Vector2(13, RowTop);
        panel.offsetMax = new Vector2(-13, -118);
        Tiled(panel, "frame_panel", 3.2f);

        // 머리줄: 제목, 재료 거르기 칩, 닫기 (안쪽 여백 위 35, 양옆 38, 높이 77)
        RectTransform header = NewRect("Header", panel);
        header.anchorMin = new Vector2(0, 1);
        header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1);
        header.offsetMin = new Vector2(38, -35 - 77);
        header.offsetMax = new Vector2(-38, -35);

        RectTransform titleRect = NewRect("Title", header);
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = new Vector2(0, 1);
        titleRect.pivot = new Vector2(0, 0.5f);
        titleRect.sizeDelta = new Vector2(120, 0);
        TMP_Text titleText = Label(titleRect, "조합표", 35);
        titleText.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        titleText.fontStyle = FontStyles.Bold;

        RectTransform chip = NewRect("FilterChip", header);
        chip.anchorMin = new Vector2(0, 0.5f);
        chip.anchorMax = new Vector2(0, 0.5f);
        chip.pivot = new Vector2(0, 0.5f);
        chip.sizeDelta = new Vector2(300, 70);
        chip.anchoredPosition = new Vector2(140, 0);
        Image chipImage = Tiled(chip, "frame_panel", 1.6f);
        Button chipButton = chip.gameObject.AddComponent<Button>();
        chipButton.targetGraphic = chipImage;
        TMP_Text chipText = Label(chip, "재료:", 22);
        chipText.rectTransform.offsetMax = new Vector2(-34, 0); // 오른쪽은 X 아이콘 자리
        // 누르면 필터 해제: 글자 대신 X 아이콘 (미리보기 icon_close 14px × 1.6)
        RectTransform chipClose = NewRect("Close", chip);
        chipClose.anchorMin = chipClose.anchorMax = new Vector2(1, 0.5f);
        chipClose.pivot = new Vector2(1, 0.5f);
        chipClose.sizeDelta = new Vector2(22, 22);
        chipClose.anchoredPosition = new Vector2(-20, 0);
        Image chipCloseImage = chipClose.gameObject.AddComponent<Image>();
        chipCloseImage.sprite = LoadSprite("icon_close");
        chipCloseImage.raycastTarget = false;
        chip.gameObject.SetActive(false);

        Button close = Place("Button_Close", header, new Vector2(1, 0.5f), Vector2.zero, 77);

        // 가로 등급 탭 한 줄 (높이 52, 간격 6 × 1.6), 머리줄 아래 13
        RectTransform tabs = NewRect("Tabs", panel);
        tabs.anchorMin = new Vector2(0, 1);
        tabs.anchorMax = new Vector2(1, 1);
        tabs.pivot = new Vector2(0.5f, 1);
        tabs.offsetMin = new Vector2(38, -125 - 83);
        tabs.offsetMax = new Vector2(-38, -125);
        HorizontalLayoutGroup tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabLayout.spacing = 10;
        tabLayout.childControlWidth = true;
        tabLayout.childControlHeight = true;
        tabLayout.childForceExpandWidth = true;
        tabLayout.childForceExpandHeight = true;

        // 1열 카드 목록. 보이는 영역(Viewport) 안에서 위아래로 스크롤된다.
        RectTransform viewport = NewRect("Viewport", panel);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(38, 45);
        viewport.offsetMax = new Vector2(-38, -125 - 83 - 16);
        viewport.gameObject.AddComponent<RectMask2D>();
        // 빈 곳을 끌어도 스크롤되게 투명 이미지를 깐다.
        viewport.gameObject.AddComponent<Image>().color = Color.clear;

        RectTransform list = NewRect("List", viewport);
        list.anchorMin = new Vector2(0, 1);
        list.anchorMax = Vector2.one;
        list.pivot = new Vector2(0.5f, 1);
        list.sizeDelta = Vector2.zero;
        list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        GridLayoutGroup grid = list.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(600, 147);
        grid.spacing = new Vector2(13, 13);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 1;

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = list;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30;

        RectTransform empty = NewRect("Empty", viewport);
        empty.anchorMin = new Vector2(0, 1);
        empty.anchorMax = Vector2.one;
        empty.pivot = new Vector2(0.5f, 1);
        empty.sizeDelta = new Vector2(0, 120);
        TMP_Text emptyText = Label(empty, "조건에 맞는 조합이 없어요", 22);

        RecipeTablePanel table = panel.gameObject.AddComponent<RecipeTablePanel>();
        SerializedObject so = new SerializedObject(table);
        so.FindProperty("tabs").objectReferenceValue = tabs;
        so.FindProperty("list").objectReferenceValue = grid;
        so.FindProperty("emptyText").objectReferenceValue = emptyText;
        so.FindProperty("filterChip").objectReferenceValue = chipButton;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("overlay").objectReferenceValue = overlay;
        so.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        so.FindProperty("cardFrame").objectReferenceValue = LoadSprite("frame_panel");
        so.FindProperty("tabFrame").objectReferenceValue = LoadSprite("button_frame");
        so.FindProperty("lessThan").objectReferenceValue = LoadSprite("symbol_lt");
        so.FindProperty("plus").objectReferenceValue = LoadSprite("symbol_plus");
        so.FindProperty("question").objectReferenceValue = LoadSprite("symbol_question");
        so.ApplyModifiedProperties();

        panel.gameObject.SetActive(false);
        return table;
    }

    // 등급별 강화 창 (세로형 미리보기: 길 바로 밑 ~ bottom 94, 좌우 8, 1.6배).
    // 테두리 frame_panel(미리보기 19px). 안쪽 여백 위 26 · 양옆 28 · 아래 21 (닫기 버튼과 테두리 사이를 조합표처럼 띄움). 머리줄 54(제목 29 · 닫기 54), 그 아래 8 띄워 칸 4개(간격 10).
    // 칸: 돌 테두리(button_frame) 안에 등급 이름표 · Lv와 +% · 마나 결정 아이콘과 비용. 값은 UpgradePanel이 채운다.
    private static UpgradePanel BuildUpgradePanel(RectTransform bottomArea, RectTransform openButton)
    {
        RectTransform panel = NewRect("UpgradePanel", bottomArea);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = new Vector2(13, RowTop);
        panel.offsetMax = new Vector2(-13, 0);
        Tiled(panel, "frame_panel", 19f / 13f * 1.6f);

        RectTransform header = NewRect("Header", panel);
        header.anchorMin = new Vector2(0, 1);
        header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1);
        header.offsetMin = new Vector2(28, -26 - 54);
        header.offsetMax = new Vector2(-28, -26);

        RectTransform titleRect = NewRect("Title", header);
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = new Vector2(0, 1);
        titleRect.pivot = new Vector2(0, 0.5f);
        titleRect.sizeDelta = new Vector2(160, 0);
        TMP_Text title = Label(titleRect, "등급별 강화", 29);
        title.raycastTarget = false;
        title.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.textWrappingMode = TextWrappingModes.NoWrap;

        Button close = Place("Button_Close", header, new Vector2(1, 0.5f), Vector2.zero, 54);

        RectTransform cellRow = NewRect("Cells", panel);
        cellRow.anchorMin = Vector2.zero;
        cellRow.anchorMax = Vector2.one;
        cellRow.offsetMin = new Vector2(28, 21);
        cellRow.offsetMax = new Vector2(-28, -26 - 54 - 8);
        HorizontalLayoutGroup rowLayout = cellRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 10;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = true;

        string[] names = { "Normal", "Advanced", "Rare", "Hero" };
        Button[] cells = new Button[names.Length];
        JobTag[] tags = new JobTag[names.Length];
        TMP_Text[] levels = new TMP_Text[names.Length];
        TMP_Text[] costs = new TMP_Text[names.Length];
        GameObject[] icons = new GameObject[names.Length];
        CanvasGroup[] groups = new CanvasGroup[names.Length];
        Image[] flashes = new Image[names.Length];
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        for (int i = 0; i < names.Length; i++)
        {
            RectTransform cell = NewRect("Cell_" + names[i], cellRow);
            Image frame = Tiled(cell, "button_frame", 1.6f);
            cells[i] = cell.gameObject.AddComponent<Button>();
            cells[i].targetGraphic = frame;
            groups[i] = cell.gameObject.AddComponent<CanvasGroup>();

            // 강화 효과 막: 테두리 안쪽(10)을 등급 색으로 번쩍인다. 평소에는 투명 (UpgradePanel)
            RectTransform flash = NewRect("Flash", cell);
            Stretch(flash);
            flash.offsetMin = new Vector2(10, 10);
            flash.offsetMax = new Vector2(-10, -10);
            flashes[i] = flash.gameObject.AddComponent<Image>();
            flashes[i].color = Color.clear;
            flashes[i].raycastTarget = false;

            RectTransform content = NewRect("Content", cell);
            Stretch(content);
            VerticalLayoutGroup column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.MiddleCenter;
            column.spacing = 2;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;

            RectTransform tag = Instantiate("Tag_Job", content);
            tag.GetComponentInChildren<TMP_Text>().fontSize = 21;
            tag.GetComponentInChildren<TMP_Text>().raycastTarget = false;
            tag.GetComponent<Image>().raycastTarget = false;
            tags[i] = tag.GetComponent<JobTag>();

            levels[i] = CellText(content, "Level", font, 56); // 두 줄: Lv / +% (UpgradePanel)
            levels[i].lineSpacing = -10;
            levels[i].text = "Lv 0\n<color=#7DFF8A>+0%</color>";

            RectTransform costRow = NewRect("Cost", content);
            HorizontalLayoutGroup costLayout = costRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            costLayout.childAlignment = TextAnchor.MiddleCenter;
            costLayout.spacing = 5;
            costLayout.childControlWidth = true;
            costLayout.childControlHeight = true;
            costLayout.childForceExpandWidth = false;
            costLayout.childForceExpandHeight = false;
            LayoutElement costHeight = costRow.gameObject.AddComponent<LayoutElement>();
            costHeight.preferredHeight = 29;

            RectTransform icon = NewRect("Icon", costRow);
            Image iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.sprite = LoadSprite("icon_crystal");
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            LayoutElement iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.preferredWidth = iconSize.preferredHeight = 24;
            icons[i] = icon.gameObject;

            costs[i] = CellText(costRow, "Value", font, 29);
            costs[i].text = "0";
        }

        UpgradePanel upgrade = panel.gameObject.AddComponent<UpgradePanel>();
        SerializedObject so = new SerializedObject(upgrade);
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("openButton").objectReferenceValue = openButton;
        SetArray(so.FindProperty("cells"), cells);
        SetArray(so.FindProperty("gradeTags"), tags);
        SetArray(so.FindProperty("levelTexts"), levels);
        SetArray(so.FindProperty("costTexts"), costs);
        SetArray(so.FindProperty("costIcons"), icons);
        SetArray(so.FindProperty("cellGroups"), groups);
        SetArray(so.FindProperty("flashes"), flashes);
        so.ApplyModifiedProperties();

        panel.gameObject.SetActive(false);
        return upgrade;
    }

    // 난입 창 (Planning/06_난입_명세서.md). 자리·테두리·머리줄은 강화 창과 같다.
    // 문 5개(간격 8) 중 3개가 한 화면에 보이고, 좌우로 밀어 나머지를 본다 (SwipeSnap). 문마다: 단계 · 붉은 차원문 위 몬스터 · 이름 · 체력 · 보상. 값은 IntrusionPanel이 채운다.
    private static IntrusionPanel BuildIntrusionPanel(RectTransform bottomArea, RectTransform openButton)
    {
        const int count = 5;
        const int shown = 3; // 한 화면에 보이는 칸
        const float gap = 8f;
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        RectTransform panel = NewRect("IntrusionPanel", bottomArea);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = new Vector2(13, RowTop);
        panel.offsetMax = new Vector2(-13, 0);
        Tiled(panel, "frame_panel", 19f / 13f * 1.6f);

        RectTransform header = NewRect("Header", panel);
        header.anchorMin = new Vector2(0, 1);
        header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1);
        header.offsetMin = new Vector2(28, -26 - 54);
        header.offsetMax = new Vector2(-28, -26);

        RectTransform titleRect = NewRect("Title", header);
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = new Vector2(0, 1);
        titleRect.pivot = new Vector2(0, 0.5f);
        titleRect.sizeDelta = new Vector2(64, 0);
        TMP_Text title = Label(titleRect, "난입", 29);
        title.raycastTarget = false;
        title.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.textWrappingMode = TextWrappingModes.NoWrap;

        Button close = Place("Button_Close", header, new Vector2(1, 0.5f), Vector2.zero, 54);

        // 미는 영역: 칸과 양옆 화살표 자리. 빈 곳이나 화살표에서 끌어도 밀리게 투명 이미지를 깐다.
        const float arrowWidth = 51f; // 창 여백에 22 걸치고 칸 쪽으로 29. 칸과 겹치지 않는다
        RectTransform swipe = NewRect("Swipe", panel);
        swipe.anchorMin = Vector2.zero;
        swipe.anchorMax = Vector2.one;
        swipe.offsetMin = new Vector2(28 - 22, 21);
        swipe.offsetMax = new Vector2(-28 + 22, -26 - 54 - 8);
        swipe.gameObject.AddComponent<Image>().color = Color.clear;

        // 칸이 보이는 영역
        RectTransform viewport = NewRect("Viewport", swipe);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(arrowWidth, 0);
        viewport.offsetMax = new Vector2(-arrowWidth, 0);
        viewport.gameObject.AddComponent<RectMask2D>();

        // 칸 폭 = (보이는 폭 - 간격 2개) / 3. 화면 폭이 달라도 세 칸이 딱 맞게 줄 전체 폭을 비율로 잡는다.
        RectTransform cellRow = NewRect("Doors", viewport);
        cellRow.anchorMin = Vector2.zero;
        cellRow.anchorMax = new Vector2((float)count / shown, 1);
        cellRow.pivot = new Vector2(0, 0.5f);
        cellRow.sizeDelta = new Vector2(gap * count / shown - gap, 0);
        cellRow.anchoredPosition = Vector2.zero;
        HorizontalLayoutGroup rowLayout = cellRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = gap;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = true;

        ScrollRect scroll = swipe.gameObject.AddComponent<ScrollRect>();
        scroll.content = cellRow;
        scroll.viewport = viewport;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;        // 손을 떼면 SwipeSnap이 칸에 맞춘다
        scroll.scrollSensitivity = 0;
        SerializedObject snapSo = new SerializedObject(swipe.gameObject.AddComponent<SwipeSnap>());
        snapSo.FindProperty("hiddenCells").intValue = count - shown;
        snapSo.FindProperty("prevButton").objectReferenceValue = SwipeArrow(swipe, "Button_Prev", false, arrowWidth);
        snapSo.FindProperty("nextButton").objectReferenceValue = SwipeArrow(swipe, "Button_Next", true, arrowWidth);
        snapSo.ApplyModifiedProperties();

        Button[] cells = new Button[count];
        CanvasGroup[] groups = new CanvasGroup[count];
        Image[] portraits = new Image[count];
        TMP_Text[] names = new TMP_Text[count];
        TMP_Text[] hps = new TMP_Text[count];
        TMP_Text[] rewards = new TMP_Text[count];
        Sprite door = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Effects/fx_intrusion_portal_4.png");

        for (int i = 0; i < count; i++)
        {
            RectTransform cell = NewRect("Door_" + (i + 1), cellRow);
            Image frame = Tiled(cell, "button_frame", 1.6f);
            // 글자 길이와 상관없이 칸 폭을 똑같이 (세로 묶음은 Content에 따로 있다)
            LayoutElement cellSize = cell.gameObject.AddComponent<LayoutElement>();
            cellSize.minWidth = cellSize.preferredWidth = 0;
            cellSize.flexibleWidth = 1;
            cells[i] = cell.gameObject.AddComponent<Button>();
            cells[i].targetGraphic = frame;
            ColorBlock colors = cells[i].colors;
            colors.disabledColor = Color.white; // 못 누를 때는 칸 전체를 흐리게 한다 (IntrusionPanel)
            cells[i].colors = colors;
            groups[i] = cell.gameObject.AddComponent<CanvasGroup>();

            RectTransform content = NewRect("Content", cell);
            Stretch(content);
            VerticalLayoutGroup column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.MiddleCenter;
            column.spacing = 1;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;

            TMP_Text level = CellText(content, "Level", font, 21);
            level.fontSize = 18;
            level.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
            level.text = $"{i + 1}단계";

            RectTransform doorRect = NewRect("Portal", content);
            LayoutElement doorSize = doorRect.gameObject.AddComponent<LayoutElement>();
            doorSize.preferredWidth = 70;
            doorSize.preferredHeight = 56;
            Image doorImage = Centered(doorRect, "Door", 70);
            doorImage.sprite = door;
            portraits[i] = Centered(doorRect, "Monster", 44);

            names[i] = CellText(content, "Name", font, 20);
            names[i].fontSize = 17;
            hps[i] = CellText(content, "Hp", font, 19);
            hps[i].fontSize = 16;

            RectTransform rewardRow = NewRect("Reward", content);
            HorizontalLayoutGroup rewardLayout = rewardRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rewardLayout.childAlignment = TextAnchor.MiddleCenter;
            rewardLayout.spacing = 4;
            rewardLayout.childControlWidth = true;
            rewardLayout.childControlHeight = true;
            rewardLayout.childForceExpandWidth = false;
            rewardLayout.childForceExpandHeight = false;
            LayoutElement rewardHeight = rewardRow.gameObject.AddComponent<LayoutElement>();
            rewardHeight.preferredHeight = 23;

            RectTransform icon = NewRect("Icon", rewardRow);
            Image iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.sprite = LoadSprite("icon_crystal");
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            LayoutElement iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.preferredWidth = iconSize.preferredHeight = 20;

            rewards[i] = CellText(rewardRow, "Value", font, 23);
            rewards[i].fontSize = 19;
        }

        IntrusionPanel intrusion = panel.gameObject.AddComponent<IntrusionPanel>();
        SerializedObject so = new SerializedObject(intrusion);
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("openButton").objectReferenceValue = openButton;
        SetArray(so.FindProperty("cells"), cells);
        SetArray(so.FindProperty("cellGroups"), groups);
        SetArray(so.FindProperty("portraits"), portraits);
        SetArray(so.FindProperty("nameTexts"), names);
        SetArray(so.FindProperty("hpTexts"), hps);
        SetArray(so.FindProperty("rewardTexts"), rewards);
        so.ApplyModifiedProperties();

        panel.gameObject.SetActive(false);
        return intrusion;
    }

    // 난입 창 양옆 화살표. 조합표 화살표 그림을 쓰고 오른쪽은 뒤집는다. 누르는 범위는 칸 높이 전체.
    private static Button SwipeArrow(RectTransform parent, string name, bool right, float width)
    {
        float side = right ? 1f : 0f;
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = new Vector2(side, 0);
        rt.anchorMax = new Vector2(side, 1);
        rt.pivot = new Vector2(side, 0.5f);
        rt.sizeDelta = new Vector2(width, 0);
        rt.anchoredPosition = Vector2.zero;
        rt.gameObject.AddComponent<Image>().color = Color.clear;

        Image arrow = Centered(rt, "Arrow", 51);
        arrow.sprite = LoadSprite("symbol_lt");
        if (right)
            arrow.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = arrow;
        return button;
    }

    // 난입 규칙(IntrusionManager)을 마나 결정 관리자 옆에 붙이고 수치 에셋을 연결한다.
    private static void SetupIntrusionManager()
    {
        ManaCrystalManager mana = Object.FindFirstObjectByType<ManaCrystalManager>();
        IntrusionTable table = AssetDatabase.LoadAssetAtPath<IntrusionTable>("Assets/Data/Intrusions/IntrusionTable.asset");
        if (mana == null || table == null)
        {
            Debug.LogError("ManaCrystalManager 또는 IntrusionTable 에셋을 찾지 못해 난입을 연결하지 못했습니다.");
            return;
        }

        IntrusionManager manager = mana.GetComponent<IntrusionManager>();
        if (manager == null)
            manager = Undo.AddComponent<IntrusionManager>(mana.gameObject);
        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("table").objectReferenceValue = table;
        so.ApplyModifiedProperties();
    }

    // 강화 칸 글자 (미리보기 13px × 1.6). 레이아웃 안에서 글자 폭만큼, 높이는 height.
    private static TMP_Text CellText(RectTransform parent, string name, TMP_FontAsset font, float height)
    {
        RectTransform rt = NewRect(name, parent);
        TextMeshProUGUI text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = 21;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        LayoutElement size = rt.gameObject.AddComponent<LayoutElement>();
        size.preferredHeight = height;
        return text;
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // 강화 단계를 들고 있는 UpgradeManager를 마나 결정 관리자 옆에 붙이고, 수치 에셋(없으면 만듦)을 연결한다.
    private static void SetupUpgradeManager()
    {
        const string assetPath = "Assets/Data/Upgrades/UpgradeTable.asset";
        ManaCrystalManager mana = Object.FindFirstObjectByType<ManaCrystalManager>();
        if (mana == null)
        {
            Debug.LogError("ManaCrystalManager를 찾지 못해 UpgradeManager를 붙이지 못했습니다.");
            return;
        }

        UpgradeTable table = AssetDatabase.LoadAssetAtPath<UpgradeTable>(assetPath);
        if (table == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data/Upgrades"))
                AssetDatabase.CreateFolder("Assets/Data", "Upgrades");
            table = ScriptableObject.CreateInstance<UpgradeTable>();
            AssetDatabase.CreateAsset(table, assetPath);
            AssetDatabase.SaveAssets();
        }

        UpgradeManager manager = mana.GetComponent<UpgradeManager>();
        if (manager == null)
            manager = Undo.AddComponent<UpgradeManager>(mana.gameObject);
        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("table").objectReferenceValue = table;
        so.ApplyModifiedProperties();
    }

    // 증강 카드 창. 미리보기 augment-preview.html은 게임 좌표(720×1560) 그대로라 1.6을 곱하지 않는다.
    // 화면 가운데에 720×1560 칸을 두고 그 안에 왼쪽 위 기준으로 놓는다. AugmentPanel은 켜 두고 안의 Window만 켜고 끈다.
    private static void BuildAugmentPanel(RectTransform hud, AugmentList list)
    {
        Vector2 screen = new Vector2(720, 1560);
        RectTransform root = NewRect("Augment", hud);
        Stretch(root);
        RectTransform window = NewRect("Window", root);
        Stretch(window);

        RectTransform dimRect = NewRect("Dim", window);
        Stretch(dimRect);
        dimRect.gameObject.AddComponent<SafeAreaBleed>(); // 어둡게 가리기는 안전 영역 밖까지
        Image dim = dimRect.gameObject.AddComponent<Image>();
        dim.color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.72f);

        RectTransform content = NewRect("Content", window);
        content.sizeDelta = screen;

        TMP_Text title = AugmentText(content, "Title", 0, 248, 720, 56, 44);
        title.text = "증강 고르기";

        AugmentPanel panel = root.gameObject.AddComponent<AugmentPanel>();
        SerializedObject so = new SerializedObject(panel);
        SerializedProperty cards = so.FindProperty("cards");
        cards.arraySize = 3;
        for (int i = 0; i < 3; i++)
            BuildAugmentCard(content, i, cards.GetArrayElementAtIndex(i));

        Button reroll = AugmentButton(content, "Button_Reroll", "다시 뽑기", 36, 1080);
        Button hide = AugmentButton(content, "Button_Field", "필드 보기", 368, 1080);

        // 창을 내린 동안에만 보인다. 고른 증강 줄과 겹치지 않는 높이.
        RectTransform fieldView = NewRect("FieldView", window);
        fieldView.sizeDelta = screen;
        Button show = AugmentButton(fieldView, "Button_Show", "증강 고르기", 202, 1130);

        so.FindProperty("table").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AugmentTable>("Assets/Data/Augments/AugmentTable.asset");
        so.FindProperty("list").objectReferenceValue = list;
        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("dim").objectReferenceValue = dim;
        so.FindProperty("content").objectReferenceValue = content;
        so.FindProperty("rerollButton").objectReferenceValue = reroll;
        so.FindProperty("rerollText").objectReferenceValue = reroll.GetComponentInChildren<TMP_Text>();
        so.FindProperty("hideButton").objectReferenceValue = hide;
        so.FindProperty("showButton").objectReferenceValue = show;
        // 순서는 AugmentTable.Tier, AugmentTable.Kind와 같다
        SetArray(so.FindProperty("gateSprites"), System.Array.ConvertAll(new[] { "silver", "gold", "prism" }, tier => (Object)LoadSprite("augment_gate_" + tier)));
        SetArray(so.FindProperty("kindSprites"), System.Array.ConvertAll(new[] { "attack", "economy", "defense", "summon", "control", "gamble" }, kind => (Object)LoadSprite("icon_augment_" + kind)));
        so.ApplyModifiedProperties();

        window.gameObject.SetActive(false);
    }

    // 고른 증강 줄: 마나 결정과 같은 높이의 칸 77 × 최대 5개, 간격 4. 마나 결정 위 10에 고른 수만큼 가운데로 모은다. 설명 창은 줄 위 10, 폭 694.
    private static AugmentList BuildAugmentList(RectTransform crystal)
    {
        const float size = 77f;
        RectTransform row = NewRect("Augments", crystal);
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 1);
        row.pivot = new Vector2(0.5f, 0);
        row.sizeDelta = new Vector2(0, size);
        row.anchoredPosition = new Vector2(0, 10);
        LayoutRow(row, 4, TextAnchor.MiddleCenter);
        row.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        AugmentList list = row.gameObject.AddComponent<AugmentList>();
        SerializedObject so = new SerializedObject(list);
        SerializedProperty slots = so.FindProperty("slots");
        slots.arraySize = 5;
        for (int i = 0; i < 5; i++)
        {
            RectTransform cell = NewRect("Augment_" + (i + 1), row);
            Size(cell, size, size);
            SerializedProperty slot = slots.GetArrayElementAtIndex(i);
            Image outline = NewRect("Outline", cell).gameObject.AddComponent<Image>();
            outline.rectTransform.sizeDelta = new Vector2(size + 8, size + 8);
            outline.color = new Color32(0xff, 0xf4, 0xdc, 0xff);
            outline.raycastTarget = false;
            slot.FindPropertyRelative("outline").objectReferenceValue = outline.gameObject;
            AugmentFrame frame = BuildAugmentIcon(cell, size, slot);
            frame.raycastTarget = true;
            Button button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.None;
            slot.FindPropertyRelative("button").objectReferenceValue = button;
            cell.gameObject.SetActive(false); // 고른 만큼만 AugmentList가 켠다
        }

        RectTransform info = NewRect("AugmentInfo", crystal);
        info.anchorMin = info.anchorMax = new Vector2(0.5f, 1);
        info.pivot = new Vector2(0.5f, 0);
        info.sizeDelta = new Vector2(694, 0);
        info.anchoredPosition = new Vector2(0, 10 + size + 10);
        Tiled(info, "frame_panel", 1.6f);
        LayoutRow(info, 18, TextAnchor.UpperLeft).padding = new RectOffset(32, 32, 30, 30);
        info.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform icon = NewRect("Slot", info);
        Size(icon, size, size);
        icon.GetComponent<LayoutElement>().minWidth = size;
        BuildAugmentIcon(icon, size, so.FindProperty("infoSlot"));

        RectTransform texts = NewRect("Texts", info);
        texts.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        VerticalLayoutGroup column = texts.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 4;
        column.childControlWidth = column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;

        TMP_Text name = AugmentInfoText(texts, "Name", 26);
        TMP_Text effect = AugmentInfoText(texts, "Effect", 20);
        effect.fontStyle = FontStyles.Normal;
        effect.textWrappingMode = TextWrappingModes.Normal;

        RectTransform target = NewRect("Target", texts);
        LayoutRow(target, 10, TextAnchor.MiddleLeft);
        TMP_Text targetLabel = AugmentInfoText(target, "Label", 20);
        targetLabel.color = new Color32(0xd9, 0xc7, 0xa8, 0xff);
        RectTransform face = NewRect("Face", target);
        Size(face, 48, 48);
        TMP_Text targetName = AugmentInfoText(target, "JobName", 20);
        targetName.color = new Color32(0xff, 0xe2, 0xa8, 0xff);

        so.FindProperty("info").objectReferenceValue = info;
        so.FindProperty("infoName").objectReferenceValue = name;
        so.FindProperty("infoEffect").objectReferenceValue = effect;
        so.FindProperty("targetRow").objectReferenceValue = target.gameObject;
        so.FindProperty("targetLabel").objectReferenceValue = targetLabel;
        so.FindProperty("targetFace").objectReferenceValue = face;
        so.FindProperty("targetName").objectReferenceValue = targetName;
        so.ApplyModifiedProperties();
        info.gameObject.SetActive(false);
        return list;
    }

    // 등급 색 바탕 위에 어두운 바탕과 아이콘(32의 2배)
    private static AugmentFrame BuildAugmentIcon(RectTransform cell, float size, SerializedProperty slot)
    {
        AugmentFrame frame = NewRect("Frame", cell).gameObject.AddComponent<AugmentFrame>();
        frame.rectTransform.sizeDelta = new Vector2(size, size);
        frame.raycastTarget = false;
        Image back = NewRect("Back", cell).gameObject.AddComponent<Image>();
        back.rectTransform.sizeDelta = new Vector2(64, 64);
        back.color = new Color32(0x2a, 0x1a, 0x10, 0xff);
        back.raycastTarget = false;
        Image icon = NewRect("Icon", cell).gameObject.AddComponent<Image>();
        icon.rectTransform.sizeDelta = new Vector2(64, 64);
        icon.raycastTarget = false;
        slot.FindPropertyRelative("frame").objectReferenceValue = frame;
        slot.FindPropertyRelative("icon").objectReferenceValue = icon;
        return frame;
    }

    private static HorizontalLayoutGroup LayoutRow(RectTransform rt, float spacing, TextAnchor align)
    {
        HorizontalLayoutGroup row = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = spacing;
        row.childAlignment = align;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        return row;
    }

    // 레이아웃이 크기를 정하는 왼쪽 정렬 글
    private static TMP_Text AugmentInfoText(RectTransform parent, string name, float size)
    {
        TMP_Text text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Left;
        Outlined(text, new Color32(0xf3, 0xe6, 0xd0, 0xff));
        return text;
    }

    // 카드 224×640: 위에 차원문 틀(112×160의 2배), 밑에 글 칸 224×312. 카드 사이 12.
    private static void BuildAugmentCard(RectTransform content, int index, SerializedProperty card)
    {
        RectTransform slot = At(NewRect("Slot_" + (index + 1), content), 12 + 236 * index, 392, 224, 640);
        RectTransform rect = NewRect("Card", slot); // AugmentPanel이 이 칸을 위아래로 움직인다
        Stretch(rect);
        rect.gameObject.AddComponent<Image>().color = Color.clear; // 틀의 투명한 곳도 눌리게
        Button button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;

        // 소용돌이 → 아이콘(32의 3배) → 틀
        RawImage swirl = At(NewRect("Swirl", rect), 40, 45, 144, 224).gameObject.AddComponent<RawImage>();
        swirl.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/UI/augment_swirl.png");
        swirl.raycastTarget = false;
        Image icon = At(NewRect("Icon", rect), 64, 109, 96, 96).gameObject.AddComponent<Image>();
        icon.raycastTarget = false;
        Image gate = At(NewRect("Gate", rect), 0, 0, 224, 320).gameObject.AddComponent<Image>();
        gate.raycastTarget = false;

        RectTransform frame = At(NewRect("Text", rect), 0, 328, 224, 312);
        Tiled(frame, "frame_panel", 1.6f).raycastTarget = false;
        TMP_Text nameText = AugmentText(frame, "Name", 8, 26, 208, 34, 26);
        TMP_Text kindText = AugmentText(frame, "Kind", 16, 64, 192, 26, 18);
        kindText.color = new Color32(0xd9, 0xc7, 0xa8, 0xff);
        kindText.fontStyle = FontStyles.Normal;
        TMP_Text effectText = AugmentText(frame, "Effect", 16, 98, 192, 194, 20);
        effectText.fontStyle = FontStyles.Normal;
        effectText.alignment = TextAlignmentOptions.Top;
        effectText.textWrappingMode = TextWrappingModes.Normal;
        effectText.enableAutoSizing = true; // 가장 긴 글이 칸을 넘으면 조금 줄인다
        effectText.fontSizeMin = 17;
        effectText.fontSizeMax = 20;

        card.FindPropertyRelative("button").objectReferenceValue = button;
        card.FindPropertyRelative("group").objectReferenceValue = rect.gameObject.AddComponent<CanvasGroup>();
        card.FindPropertyRelative("swirl.image").objectReferenceValue = swirl;
        card.FindPropertyRelative("swirl.columns").intValue = 8;
        card.FindPropertyRelative("swirl.rows").intValue = 4;
        card.FindPropertyRelative("swirl.frameTime").floatValue = 0.15f;
        card.FindPropertyRelative("icon").objectReferenceValue = icon;
        card.FindPropertyRelative("gate").objectReferenceValue = gate;
        card.FindPropertyRelative("nameText").objectReferenceValue = nameText;
        card.FindPropertyRelative("kindText").objectReferenceValue = kindText;
        card.FindPropertyRelative("effectText").objectReferenceValue = effectText;
    }

    private static TMP_Text AugmentText(RectTransform parent, string name, float x, float top, float width, float height, float size)
    {
        TMP_Text text = Label(At(NewRect(name, parent), x, top, width, height), "", size);
        Outlined(text, new Color32(0xf3, 0xe6, 0xd0, 0xff));
        return text;
    }

    // 돌 버튼 316×96. 카드 글 칸처럼 테두리를 1.6배로 얇게.
    private static Button AugmentButton(RectTransform parent, string name, string label, float x, float top)
    {
        Button button = TextButton(name, label, parent, 316, 96);
        At((RectTransform)button.transform, x, top, 316, 96);
        button.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / 1.6f;
        ColorBlock colors = button.colors;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);
        button.colors = colors;
        return button;
    }

    // 부모의 왼쪽 위에서 x, top만큼 떨어진 자리
    private static RectTransform At(RectTransform rt, float x, float top, float width, float height)
    {
        Anchor(rt, new Vector2(0, 1), new Vector2(x, -top));
        rt.sizeDelta = new Vector2(width, height);
        return rt;
    }

    // 고르는 웨이브를 기다리지 않고 카드 창을 열어 보는 메뉴. 증강 모드로 게임을 하는 중에만 된다.
    [MenuItem("RandomDefense/증강 카드 창 열기 (게임 실행 중)")]
    private static void OpenAugmentPanel()
    {
        AugmentPanel panel = Object.FindFirstObjectByType<AugmentPanel>();
        if (panel == null)
            Debug.LogError("InGame 씬에 증강 카드 창이 없습니다. HUD 배치를 실행하고 씬을 저장하세요.");
        else
            panel.Open();
    }

    [MenuItem("RandomDefense/증강 카드 창 열기 (게임 실행 중)", true)]
    private static bool CanOpenAugmentPanel() => Application.isPlaying && AugmentManager.Instance != null;

    // 클리어·게임 오버 화면 (F-10). 화면 전체를 어둡게 가리고(뒤 버튼·필드는 눌리지 않음) 가운데에 결과 창.
    // 제목·문구는 ResultPanel이 띄울 때 정한다. Result는 켜 두고 안의 Window만 켜고 끈다.
    private static void BuildResult(RectTransform hud)
    {
        RectTransform root = NewRect("Result", hud);
        Stretch(root);

        RectTransform window = NewRect("Window", root);
        Stretch(window);
        window.gameObject.AddComponent<Image>().color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        window.gameObject.AddComponent<SafeAreaBleed>(); // 어둡게 가리기는 안전 영역 밖까지

        RectTransform panel = NewRect("Panel", window);
        panel.sizeDelta = new Vector2(672, 528); // 미리보기 420×330
        Tiled(panel, "frame_panel", 3.2f);

        TMP_Text title = ResultLine(panel, "Title", -54, 100, 72);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        TMP_Text difficulty = ResultLine(panel, "Difficulty", -158, 46, 32);
        difficulty.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);
        TMP_Text message = ResultLine(panel, "Message", -212, 50, 29);

        // 웨이브 진척도 바 (실패했을 때만): 위쪽 시간 바와 같은 모양, 폭 480
        RectTransform wave = NewRect("Wave", panel);
        wave.sizeDelta = new Vector2(480, 43);
        Anchor(wave, new Vector2(0.5f, 1), new Vector2(0, -288));
        (Image waveFill, TMP_Text stage) = BuildGauge(wave, "WaveBar", "icon_stage", "gauge_fill_time", 0);

        // 진척도 바와 버튼 사이 한 줄: 졌을 때만 최고 기록
        TMP_Text record = ResultLine(panel, "Record", -330, 44, 26);
        record.color = new Color32(0xd9, 0xc7, 0xa8, 0xff);

        // 아래 버튼 두 개 (미리보기 각 165×56, 간격 20): 왼쪽 다시하기, 오른쪽 메인 화면으로
        Button retry = TextButton("Button_Retry", "다시하기", panel, 264, 90, 29);
        Anchor((RectTransform)retry.transform, new Vector2(0.5f, 0), new Vector2(-148, 64));
        Button home = TextButton("Button_Home", "메인 화면으로", panel, 264, 90, 29);
        Anchor((RectTransform)home.transform, new Vector2(0.5f, 0), new Vector2(148, 64));

        ResultPanel result = root.gameObject.AddComponent<ResultPanel>();
        SerializedObject so = new SerializedObject(result);
        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("messageText").objectReferenceValue = message;
        so.FindProperty("difficultyText").objectReferenceValue = difficulty;
        so.FindProperty("waveBar").objectReferenceValue = wave.gameObject;
        so.FindProperty("waveFill").objectReferenceValue = waveFill;
        so.FindProperty("stageText").objectReferenceValue = stage;
        so.FindProperty("recordText").objectReferenceValue = record;
        so.FindProperty("retryButton").objectReferenceValue = retry;
        so.FindProperty("homeButton").objectReferenceValue = home;
        so.ApplyModifiedProperties();

        window.gameObject.SetActive(false);
    }

    // 멀티 결과 화면. 결과 창과 같은 틀(어두운 막 + frame_panel)에 제목, 안내 한 줄, 참가자 4줄(이름과 상태), 버튼.
    // 글자와 버튼 자리는 MultiPanel이 정한다. MultiResult는 켜 두고 안의 Window만 켜고 끈다.
    private static void BuildMultiResult(RectTransform hud)
    {
        const int seats = 4;
        RectTransform root = NewRect("MultiResult", hud);
        Stretch(root);

        RectTransform window = NewRect("Window", root);
        Stretch(window);
        window.gameObject.AddComponent<Image>().color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        window.gameObject.AddComponent<SafeAreaBleed>(); // 어둡게 가리기는 안전 영역 밖까지

        RectTransform panel = NewRect("Panel", window);
        panel.sizeDelta = new Vector2(672, 688);
        Tiled(panel, "frame_panel", 3.2f);

        TMP_Text title = ResultLine(panel, "Title", -54, 100, 72);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        TMP_Text message = ResultLine(panel, "Message", -164, 46, 29);
        message.color = new Color32(0xd9, 0xc7, 0xa8, 0xff);

        MultiPanel multi = root.gameObject.AddComponent<MultiPanel>();
        SerializedObject so = new SerializedObject(multi);
        SerializedProperty rows = so.FindProperty("rows");
        rows.arraySize = seats;
        for (int i = 0; i < seats; i++)
        {
            // 한 줄 552×64: 왼쪽 이름, 오른쪽 상태
            TMP_Text playerName = ResultLine(panel, "Player" + (i + 1), -232 - i * 68, 64, 28);
            playerName.alignment = TextAlignmentOptions.Left;
            RectTransform row = (RectTransform)playerName.transform.parent;
            TMP_Text state = Label(row, "", 26);
            state.alignment = TextAlignmentOptions.Right;
            playerName.color = state.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);

            SerializedProperty item = rows.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("root").objectReferenceValue = row.gameObject;
            item.FindPropertyRelative("nameText").objectReferenceValue = playerName;
            item.FindPropertyRelative("stateText").objectReferenceValue = state;
        }

        Button room = TextButton("Button_Room", "대기방으로", panel, 264, 90, 29);
        Anchor((RectTransform)room.transform, new Vector2(0.5f, 0), new Vector2(-148, 64));
        Button home = TextButton("Button_Home", "메인 화면으로", panel, 264, 90, 29);
        Anchor((RectTransform)home.transform, new Vector2(0.5f, 0), new Vector2(148, 64));

        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("messageText").objectReferenceValue = message;
        so.FindProperty("roomButton").objectReferenceValue = room;
        so.FindProperty("roomLabel").objectReferenceValue = room.GetComponentInChildren<TMP_Text>();
        so.FindProperty("homeButton").objectReferenceValue = home;
        so.FindProperty("prevSprite").objectReferenceValue = LoadSprite("btn_view_prev");
        so.FindProperty("nextSprite").objectReferenceValue = LoadSprite("btn_view_next");
        so.FindProperty("homeLabel").objectReferenceValue = home.GetComponentInChildren<TMP_Text>();
        so.ApplyModifiedProperties();

        window.gameObject.SetActive(false);
    }

    // 보스 체력바 (세로형 미리보기 .cp-bhp × 1.6): 좌우 13, 위에서 122, 694×90. 직업 정보가 뜨면 GameUI가 그 아래로 내린다.
    // 왼쪽 83 둥근 틀(btn_empty) 안 지름 61 원에 보스 대기 그림. 바는 64부터 오른쪽 끝까지, 위에서 10, 높이 34.
    // 바탕 boss_hp_back(16×7, 9분할 2px)을 그림 한 칸 = 4.8로 깔고, 안쪽(1칸 띄움)에 주황 지연 칸 위 빨간 칸을 가로 채우기로 얹는다.
    // 바 밑 (90, 46)에 특수공격 아이콘 42 둥근 버튼, 누르면 (64, 96)에 이름·설명 창 480 폭.
    // 직업 정보 창보다 먼저 만들어 그 아래에 그린다.
    private static void BuildBossHpBar(RectTransform hud)
    {
        const float pixel = 4.8f;
        RectTransform root = NewRect("BossHpBar", hud);
        root.anchorMin = new Vector2(0, 1);
        root.anchorMax = new Vector2(1, 1);
        root.pivot = new Vector2(0.5f, 1);
        root.offsetMin = new Vector2(13, -122 - 90);
        root.offsetMax = new Vector2(-13, -122);

        RectTransform group = NewRect("Group", root);
        Stretch(group);

        RectTransform bar = NewRect("Bar", group);
        bar.anchorMin = new Vector2(0, 1);
        bar.anchorMax = new Vector2(1, 1);
        bar.pivot = new Vector2(0.5f, 1);
        bar.offsetMin = new Vector2(64, -10 - 34);
        bar.offsetMax = new Vector2(0, -10);
        Image back = bar.gameObject.AddComponent<Image>();
        back.sprite = LoadSprite("boss_hp_back");
        back.type = Image.Type.Sliced;
        back.pixelsPerUnitMultiplier = 1f / pixel;
        back.raycastTarget = false;

        Image delay = BarFill(bar, "Delay", "boss_hp_delay", pixel);
        Image fill = BarFill(bar, "Fill", "boss_hp_fill", pixel);

        // 얼굴: 틀과 같은 원 그림을 마스크로 써서 둥글게 자르고, 대기 그림을 조금 내려 머리가 보이게 한다.
        RectTransform frame = NewRect("Portrait", group);
        frame.sizeDelta = new Vector2(83, 83);
        Anchor(frame, new Vector2(0, 1), Vector2.zero);
        Image frameImage = frame.gameObject.AddComponent<Image>();
        frameImage.sprite = LoadSprite("btn_empty");
        frameImage.raycastTarget = false;
        Image maskImage = Centered(frame, "Mask", 61);
        maskImage.sprite = LoadSprite("btn_empty");
        maskImage.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image portrait = Centered((RectTransform)maskImage.transform, "Image", 70);
        portrait.rectTransform.anchoredPosition = new Vector2(0, -6);

        RectTransform skill = NewRect("Gimmick", group);
        skill.sizeDelta = new Vector2(42, 42);
        Anchor(skill, new Vector2(0, 1), new Vector2(90, -46));
        Image skillImage = skill.gameObject.AddComponent<Image>();
        skillImage.sprite = LoadSprite("btn_empty");
        Button skillButton = skill.gameObject.AddComponent<Button>();
        skillButton.targetGraphic = skillImage;
        Image skillIcon = Centered(skill, "Icon", 29);

        RectTransform tip = PopupFrame(group, "GimmickTip");
        tip.anchorMin = tip.anchorMax = tip.pivot = new Vector2(0, 1);
        tip.anchoredPosition = new Vector2(64, -96);
        tip.gameObject.AddComponent<Button>().targetGraphic = tip.GetComponent<Image>();
        TMP_Text tipName = InfoText(tip, 26);
        tipName.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        TMP_Text tipText = InfoText(tip, 24);
        tipText.textWrappingMode = TextWrappingModes.Normal;
        tipText.lineSpacing = 10;

        SerializedObject so = new SerializedObject(root.gameObject.AddComponent<BossHpBar>());
        so.FindProperty("group").objectReferenceValue = group.gameObject;
        so.FindProperty("bar").objectReferenceValue = bar.gameObject;
        so.FindProperty("fill").objectReferenceValue = fill;
        so.FindProperty("delay").objectReferenceValue = delay;
        so.FindProperty("portrait").objectReferenceValue = portrait;
        so.FindProperty("gimmickButton").objectReferenceValue = skillButton;
        so.FindProperty("gimmickIcon").objectReferenceValue = skillIcon;
        so.FindProperty("gimmickTip").objectReferenceValue = tip.gameObject;
        so.FindProperty("gimmickName").objectReferenceValue = tipName;
        so.FindProperty("gimmickText").objectReferenceValue = tipText;
        so.ApplyModifiedProperties();
        tip.gameObject.SetActive(false);
        group.gameObject.SetActive(false);
    }

    // 위쪽 바 한 줄 (미리보기 .hd-row × 1.6): 왼쪽 둥근 아이콘 59, 바는 46부터 오른쪽 끝까지 높이 43.
    // 바탕 gauge_back(16×9, 9분할 2px)을 그림 한 칸 = 4.8로 깔고, 1칸 안쪽에서 왼쪽부터 채운다.
    private static (Image fill, TMP_Text text) BuildGauge(RectTransform parent, string name, string icon, string fillSprite, float y)
    {
        const float pixel = 4.8f;
        RectTransform row = NewRect(name, parent);
        row.anchorMin = new Vector2(0, 1);
        row.anchorMax = new Vector2(1, 1);
        row.pivot = new Vector2(0.5f, 1);
        row.offsetMin = new Vector2(0, y - 43);
        row.offsetMax = new Vector2(0, y);

        RectTransform bar = NewRect("Bar", row);
        Stretch(bar);
        bar.offsetMin = new Vector2(46, 0);
        Image back = bar.gameObject.AddComponent<Image>();
        back.sprite = LoadSprite("gauge_back");
        back.type = Image.Type.Sliced;
        back.pixelsPerUnitMultiplier = 1f / pixel;
        back.raycastTarget = false;
        Image fill = BarFill(bar, "Fill", fillSprite, pixel);

        RectTransform textRect = NewRect("Value", bar);
        Stretch(textRect);
        textRect.offsetMin = new Vector2(10, 0);
        TMP_Text text = Label(textRect, "", 26);
        Outlined(text, new Color32(0xff, 0xf3, 0xd6, 0xff));

        RectTransform ring = NewRect("Icon", row);
        ring.sizeDelta = new Vector2(59, 59);
        Anchor(ring, new Vector2(0, 1), new Vector2(0, 8));
        Image ringImage = ring.gameObject.AddComponent<Image>();
        ringImage.sprite = LoadSprite("btn_empty");
        ringImage.raycastTarget = false;
        Centered(ring, "Image", 42).sprite = LoadSprite(icon);
        return (fill, text);
    }

    // 맨 아래 버튼 줄의 둥근 버튼 하나와 그 밑 이름
    private static Button RowButton(RectTransform row, int index, string name, string sprite, string label)
    {
        RectTransform rt = NewRect(name, row);
        rt.sizeDelta = new Vector2(100, 100);
        Anchor(rt, new Vector2(0, 0.5f), new Vector2(index * 119, 0));
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = LoadSprite(sprite);
        image.preserveAspect = true;
        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        RectTransform nameRect = NewRect("Name", rt);
        nameRect.anchorMin = nameRect.anchorMax = new Vector2(0.5f, 0);
        nameRect.pivot = new Vector2(0.5f, 1);
        nameRect.sizeDelta = new Vector2(119, 30);
        nameRect.anchoredPosition = new Vector2(0, -2);
        TMP_Text nameText = Label(nameRect, label, 22);
        Outlined(nameText, new Color32(0xff, 0xf4, 0xdc, 0xff));
        // 미리보기의 진짜 굵은 글씨(700)와 두꺼운 외곽선에 맞춘다. TMP 외곽선은 절반이 글자를 파먹어서 글자도 같이 굵힌다.
        // 굵기 0.1875(굵게) + 0.45 + 외곽선 0.36 ≈ 1이 이 폰트 여백(9)으로 낼 수 있는 한계다.
        nameText.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.45f);
        nameText.outlineWidth = 0.36f;
        return button;
    }

    private static void Outlined(TMP_Text text, Color32 color)
    {
        text.color = color;
        text.fontStyle = FontStyles.Bold;
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    // 고른 직업 옆 판매·조합 버튼과 꾹 누르기 원. 자리는 UnitActions가 매 프레임 맞춘다.
    private static UnitActions BuildUnitActions(RectTransform hud)
    {
        RectTransform root = NewRect("UnitActions", hud);
        Stretch(root);

        // 꾹 누르기 원
        Image ring = Centered(root, "HoldRing", 140);
        ring.sprite = LoadSprite("hold_ring_back");
        ring.raycastTarget = false;
        RectTransform fillRect = NewRect("Fill", ring.transform);
        Stretch(fillRect);
        Image fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = LoadSprite("hold_ring_fill");
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.raycastTarget = false;
        ring.gameObject.SetActive(false);

        // 판매 버튼 112×48 → 179×77: 판매 + 마나 결정 아이콘 + 가격
        RectTransform sell = NewRect("Button_Sell", root);
        sell.sizeDelta = new Vector2(179, 77);
        sell.pivot = new Vector2(0.5f, 1);
        Image sellFrame = Tiled(sell, "button_frame", 19f / 13f * 1.6f);
        Button sellButton = sell.gameObject.AddComponent<Button>();
        sellButton.targetGraphic = sellFrame;
        RectTransform content = NewRect("Content", sell);
        Stretch(content);
        HorizontalLayoutGroup layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 6;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        Outlined(Label(content, "판매", 26), new Color32(0xf3, 0xe6, 0xd0, 0xff));
        RectTransform iconRect = NewRect("Icon", content);
        Size(iconRect, 35, 35);
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = LoadSprite("icon_crystal");
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        TMP_Text price = Label(content, "0", 26);
        Outlined(price, new Color32(0xf3, 0xe6, 0xd0, 0xff));
        sell.gameObject.SetActive(false);

        RectTransform combine = NewRect("CombineButtons", root);
        combine.pivot = new Vector2(0.5f, 1);
        combine.gameObject.SetActive(false);

        UnitActions actions = root.gameObject.AddComponent<UnitActions>();
        SerializedObject so = new SerializedObject(actions);
        so.FindProperty("sellButton").objectReferenceValue = sellButton;
        so.FindProperty("sellPrice").objectReferenceValue = price;
        so.FindProperty("combineRoot").objectReferenceValue = combine;
        so.FindProperty("holdRing").objectReferenceValue = ring.rectTransform;
        so.FindProperty("holdFill").objectReferenceValue = fill;
        so.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        so.FindProperty("cardFrame").objectReferenceValue = LoadSprite("frame_panel");
        so.ApplyModifiedProperties();
        return actions;
    }

    private static Image BarFill(RectTransform bar, string name, string sprite, float inset)
    {
        RectTransform rt = NewRect(name, bar);
        Stretch(rt);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = LoadSprite(sprite);
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.raycastTarget = false;
        return image;
    }

    // 직업 정보 (세로형 미리보기: 폭 434(좌우 여백 8) × 176, 1.6배). 화면 맨 위(위에서 10), 시간·몬스터 바 자리. GameUI가 0.83배로 줄인다.
    // 왼쪽 대기 그림·이름, 가운데 등급·역할·공격 타입 / 피해량·공격 속도·사거리 / 특수공격, 오른쪽 가운데 판매 가격.
    private static void BuildJobInfo(RectTransform hud, SerializedObject so)
    {
        RectTransform panel = NewRect("JobInfo", hud);
        panel.anchorMin = new Vector2(0, 1);
        panel.anchorMax = new Vector2(1, 1);
        panel.pivot = new Vector2(0.5f, 1);
        panel.offsetMin = new Vector2(13, -10 - 282); // 실행하면 GameUI가 맞춘다
        panel.offsetMax = new Vector2(-13, -10);
        Tiled(panel, "counter_panel", 3.2f);

        // 안쪽 칸은 테두리 안쪽(위 14 · 아래 12) 사이 가운데에 왼쪽 묶음과 가운데 묶음(높이 126 → 202)을 둔다.
        // y는 창 가운데 기준 (미리보기 창 위끝에서 c px → (88 - c) × 1.6).

        // 왼쪽 (폭 88 → 141): 대기 그림 칸 88×96 → 141×154, 아래 이름(높이 28 → 45).
        // 그림은 모든 직업 같은 배율(미리보기 256 그림을 138px → 게임 그림 1px = 1.725), 발을 칸 아래에 맞춘다.
        // 가장 높은 그림(농부 모자)이 칸 위끝에 닿는다. 크기·가로 위치는 GameUI가 그림에 맞춘다.
        RectTransform portraitRect = InfoLine(panel, "Portrait", 32, 22, 141, 154);
        portraitRect.gameObject.AddComponent<RectMask2D>();
        RectTransform spriteRect = NewRect("Sprite", portraitRect);
        spriteRect.anchorMin = spriteRect.anchorMax = spriteRect.pivot = new Vector2(0.5f, 0f);
        spriteRect.anchoredPosition = new Vector2(0, -7); // 게임 그림은 발 아래 빈 줄 4개 (× 1.725)
        Image portrait = spriteRect.gameObject.AddComponent<Image>();
        portrait.raycastTarget = false;
        // 이름: 기본 20 → 32, 칸보다 길면 줄여서 한 줄 (최소 10 → 16)
        TMP_Text name = InfoText(InfoLine(panel, "Name", 32, -80, 141, 45), 32);
        name.alignment = TextAlignmentOptions.Center;
        name.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        name.enableAutoSizing = true;
        name.fontSizeMin = 16;
        name.fontSizeMax = 32;

        // 가운데 (x 122 → 195, 폭 292 → 467): 이름표 24 / 18 / 수치 24 / 20 / 특수공격 40.
        // 이름표: 칸 자리 고정 등급 50 · 역할 92 · 공격 타입 50 (→ 80 · 147 · 80), 높이 24 → 38, 글자 16 → 26, 사이 6 → 10.
        RectTransform tagLine = InfoLine(panel, "TagLine", 195, 80, 400, 38);
        HorizontalLayoutGroup tagRow = tagLine.gameObject.AddComponent<HorizontalLayoutGroup>();
        tagRow.childAlignment = TextAnchor.MiddleLeft;
        tagRow.spacing = 10;
        tagRow.childControlWidth = true;
        tagRow.childControlHeight = true;
        tagRow.childForceExpandWidth = false;
        tagRow.childForceExpandHeight = false;
        JobTag gradeTag = FixedTag(tagLine, 80);
        JobTag roleTag = FixedTag(tagLine, 147);
        JobTag attackTypeTag = FixedTag(tagLine, 80);

        // 수치: 세 칸 같은 폭 (오른쪽 끝까지). 이름표(#6b5640, 12 → 19) + 10 + 숫자(15 → 24).
        // 늘거나 준 값(+ 초록, - 빨강, 12 → 19)은 숫자 바로 아래에 겹쳐 쓴다.
        // 세 칸은 x 195부터 창 오른쪽 안쪽(-32)까지 같은 폭으로 나눈다.
        RectTransform stats = NewRect("Stats", panel);
        stats.anchorMin = new Vector2(0, 0.5f);
        stats.anchorMax = new Vector2(1, 0.5f);
        stats.pivot = new Vector2(0.5f, 0.5f);
        stats.offsetMin = new Vector2(195, 13 - 19);
        stats.offsetMax = new Vector2(-32, 13 + 19);
        HorizontalLayoutGroup statRow = stats.gameObject.AddComponent<HorizontalLayoutGroup>();
        statRow.childControlWidth = true;
        statRow.childControlHeight = true;
        statRow.childForceExpandWidth = true;
        statRow.childForceExpandHeight = true;
        StatCell damage = BuildStatCell(stats, "Damage", "피해량");
        StatCell speed = BuildStatCell(stats, "Speed", "공격속도");
        StatCell range = BuildStatCell(stats, "Range", "사거리");

        // 특수공격 칸: 왼쪽 정렬 네모(40 → 64)에 스킬 아이콘(32 → 51), 아이콘이 없으면 이름 첫 글자(20 → 32).
        // 누르면 창 아래에 자세한 설명. 특수공격이 없으면 그 자리는 비워 둔다.
        RectTransform skillRect = InfoLine(panel, "SkillSlot", 195, -70, 64, 64);
        skillRect.gameObject.AddComponent<Image>().color = new Color32(0x1d, 0x14, 0x0d, 0xff);
        Button skillButton = skillRect.gameObject.AddComponent<Button>();
        skillButton.transition = Selectable.Transition.None;
        Inset(skillRect, "Rim", 5, new Color32(0xe0, 0xa8, 0x4a, 0xff));
        Inset(skillRect, "Fill", 10, new Color32(0x6b, 0x3f, 0x1f, 0xff));
        Image skillIcon = Centered(skillRect, "Icon", 51);
        TMP_Text skillLetter = InfoText(skillRect, 32);
        skillLetter.alignment = TextAlignmentOptions.Center;
        skillLetter.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        skillLetter.raycastTarget = false;

        // 받은 버프▲ 칸 · 디버프▼ 칸: 오른쪽 정렬, 64×64 (테두리 5 #1d140d, 안쪽 선 3 #8a5a2b, 바탕 #2c1a0e), 글자 20 → 32.
        // 자리는 고정: 디버프 칸이 오른쪽 끝(-32), 버프 칸은 그 왼쪽(사이 10). 받은 게 없으면 비워 둔다.
        // 누르면 받은 것 전체 목록 (버프는 값 초록 #7dff8a, 디버프는 값 빨강 #ff8a8a).
        Button buffButton = BuffSlot(panel, "BuffSlot", -32 - 64 - 10, "▲", new Color32(0x7d, 0xff, 0x8a, 0xff));
        Button debuffButton = BuffSlot(panel, "DebuffSlot", -32, "▼", new Color32(0xff, 0x6b, 0x5a, 0xff));

        SkillPopup popup = BuildSkillPopup(panel);
        var buffPopup = BuildBuffPopup(panel, "BuffPopup", new Color32(0x7d, 0xff, 0x8a, 0xff));
        var debuffPopup = BuildBuffPopup(panel, "DebuffPopup", new Color32(0xff, 0x8a, 0x8a, 0xff));

        // 판매 가격: 이름표 줄 오른쪽 끝(가운데 묶음 오른쪽 끝), 이름표와 세로 가운데. 마나 결정 아이콘(30 → 48)과 개수(22 → 35).
        RectTransform priceRect = NewRect("Price", panel);
        priceRect.anchorMin = priceRect.anchorMax = priceRect.pivot = new Vector2(1, 0.5f);
        priceRect.sizeDelta = new Vector2(56, 50); // 세 자리까지
        priceRect.anchoredPosition = new Vector2(-32, 80);
        TMP_Text price = InfoText(priceRect, 35);
        RectTransform iconRect = NewRect("PriceIcon", panel);
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(1, 0.5f);
        iconRect.sizeDelta = new Vector2(48, 48);
        iconRect.anchoredPosition = new Vector2(-32 - 56 - 8, 80);
        Image priceIcon = iconRect.gameObject.AddComponent<Image>();
        priceIcon.sprite = LoadSprite("icon_crystal");
        priceIcon.preserveAspect = true;

        so.FindProperty("infoPanel").objectReferenceValue = panel.gameObject;
        so.FindProperty("infoPortrait").objectReferenceValue = portrait;
        so.FindProperty("infoName").objectReferenceValue = name;
        so.FindProperty("gradeTag").objectReferenceValue = gradeTag;
        so.FindProperty("roleTag").objectReferenceValue = roleTag;
        so.FindProperty("attackTypeTag").objectReferenceValue = attackTypeTag;
        so.FindProperty("statDamage").objectReferenceValue = damage.value;
        so.FindProperty("statSpeed").objectReferenceValue = speed.value;
        so.FindProperty("statRange").objectReferenceValue = range.value;
        so.FindProperty("deltaDamage").objectReferenceValue = damage.delta;
        so.FindProperty("deltaSpeed").objectReferenceValue = speed.delta;
        so.FindProperty("deltaRange").objectReferenceValue = range.delta;
        so.FindProperty("infoSkillButton").objectReferenceValue = skillButton;
        so.FindProperty("infoSkillIcon").objectReferenceValue = skillIcon;
        so.FindProperty("infoSkillLetter").objectReferenceValue = skillLetter;
        so.FindProperty("skillPopup").objectReferenceValue = popup.root;
        so.FindProperty("skillPopupIcon").objectReferenceValue = popup.icon;
        so.FindProperty("skillPopupName").objectReferenceValue = popup.name;
        so.FindProperty("skillPopupDesc").objectReferenceValue = popup.description;
        so.FindProperty("skillPopupValue").objectReferenceValue = popup.value;
        so.FindProperty("infoBuffButton").objectReferenceValue = buffButton;
        so.FindProperty("buffPopup").objectReferenceValue = buffPopup.root;
        SetTextArray(so.FindProperty("buffPopupNames"), buffPopup.names);
        SetTextArray(so.FindProperty("buffPopupValues"), buffPopup.values);
        so.FindProperty("infoDebuffButton").objectReferenceValue = debuffButton;
        so.FindProperty("debuffPopup").objectReferenceValue = debuffPopup.root;
        SetTextArray(so.FindProperty("debuffPopupNames"), debuffPopup.names);
        SetTextArray(so.FindProperty("debuffPopupValues"), debuffPopup.values);
        so.FindProperty("infoPrice").objectReferenceValue = price;
        panel.gameObject.SetActive(false);
    }

    // 폭이 고정된 등급·역할·공격 타입 이름표 (글자 가운데)
    private static JobTag FixedTag(RectTransform line, float width)
    {
        JobTag tag = Tag(line);
        LayoutElement size = tag.gameObject.AddComponent<LayoutElement>();
        size.minWidth = size.preferredWidth = width;
        size.minHeight = size.preferredHeight = 38;
        tag.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.Center;
        return tag;
    }

    private struct StatCell
    {
        public TMP_Text value, delta;
    }

    // 수치 칸 하나: 이름표(#6b5640, 높이 22 → 35, 글자 12 → 19) + 10 + 숫자(15 → 24). 늘거나 준 값은 숫자 바로 아래(위끝에서 1 → 2 띄움).
    private static StatCell BuildStatCell(RectTransform stats, string name, string label)
    {
        RectTransform cell = NewRect(name, stats);
        LayoutElement equal = cell.gameObject.AddComponent<LayoutElement>(); // 글자 길이와 상관없이 같은 폭
        equal.minWidth = equal.preferredWidth = 0;
        equal.flexibleWidth = 1;
        HorizontalLayoutGroup row = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleLeft;
        row.spacing = 10;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        RectTransform tag = Instantiate("Tag_Job", cell);
        Object.DestroyImmediate(tag.GetComponent<JobTag>()); // 글자를 GameUI가 바꾸지 않는다
        tag.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 2, 2);
        tag.GetComponent<Image>().color = new Color32(0x6b, 0x56, 0x40, 0xff);
        TMP_Text tagLabel = tag.GetComponentInChildren<TMP_Text>();
        tagLabel.text = label;
        tagLabel.fontSize = 19;
        LayoutElement tagHeight = tag.gameObject.AddComponent<LayoutElement>();
        tagHeight.minHeight = tagHeight.preferredHeight = 35;

        TMP_Text value = InfoText(cell, 24);
        TMP_Text delta = InfoText(value.rectTransform, 19);
        RectTransform deltaRect = delta.rectTransform;
        deltaRect.anchorMin = deltaRect.anchorMax = Vector2.zero;
        deltaRect.pivot = new Vector2(0, 1);
        deltaRect.sizeDelta = new Vector2(120, 24);
        deltaRect.anchoredPosition = new Vector2(0, -2);
        delta.raycastTarget = false;
        return new StatCell { value = value, delta = delta };
    }

    private struct SkillPopup
    {
        public GameObject root;
        public Image icon;
        public TMP_Text name, description, value;
    }

    // 특수공격 자세히 (미리보기 300 폭, 1.6배 = 480). 정보 창 오른쪽 아래에서 13 아래, 오른쪽 13 안쪽.
    // 테두리 3(#1d140d) + 안쪽 선 2(#8a5a2b) + 바탕 #2c1a0e, 여백 위아래 12 · 좌우 14.
    // 머리줄(아이콘 32, 이름 20 금색, "특수공격" 이름표) / 설명 15 / 값 16 초록. 높이는 글 길이에 맞춘다.
    private static SkillPopup BuildSkillPopup(RectTransform panel)
    {
        RectTransform root = PopupFrame(panel, "SkillPopup");

        RectTransform header = NewRect("Header", root);
        HorizontalLayoutGroup row = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleLeft;
        row.spacing = 13;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        RectTransform iconRect = NewRect("Icon", header);
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        LayoutElement iconSize = iconRect.gameObject.AddComponent<LayoutElement>();
        iconSize.preferredWidth = iconSize.preferredHeight = 51;

        TMP_Text name = InfoText(header, 32);
        name.color = new Color32(0xff, 0xe2, 0xa8, 0xff);

        RectTransform tag = Instantiate("Tag_Job", header);
        TMP_Text tagLabel = tag.GetComponentInChildren<TMP_Text>();
        tagLabel.text = "특수공격";
        tagLabel.fontSize = 26;
        Image tagBack = tag.GetComponent<Image>();
        if (tagBack != null)
            tagBack.color = RecipeTablePanel.GradeColor(JobGrade.Normal);
        Object.DestroyImmediate(tag.GetComponent<JobTag>()); // 글자를 GameUI가 바꾸지 않는다

        TMP_Text description = InfoText(root, 24);
        description.textWrappingMode = TextWrappingModes.Normal;
        description.lineSpacing = 10;
        TMP_Text value = InfoText(root, 26);
        value.color = new Color32(0x7d, 0xff, 0x8a, 0xff);

        root.gameObject.SetActive(false);
        return new SkillPopup { root = root.gameObject, icon = icon, name = name, description = description, value = value };
    }

    private static void SetTextArray(SerializedProperty property, TMP_Text[] texts)
    {
        property.arraySize = texts.Length;
        for (int i = 0; i < texts.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = texts[i];
    }

    // 받은 버프▲ · 디버프▼ 칸 (64×64, 오른쪽 정렬, 특수공격 칸과 같은 줄). 글자 20 → 32.
    private static Button BuffSlot(RectTransform panel, string name, float x, string glyph, Color32 glyphColor)
    {
        RectTransform rect = NewRect(name, panel);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0.5f);
        rect.sizeDelta = new Vector2(64, 64);
        rect.anchoredPosition = new Vector2(x, -70);
        rect.gameObject.AddComponent<Image>().color = new Color32(0x1d, 0x14, 0x0d, 0xff);
        Button button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        Inset(rect, "Rim", 5, new Color32(0x8a, 0x5a, 0x2b, 0xff));
        Inset(rect, "Fill", 8, new Color32(0x2c, 0x1a, 0x0e, 0xff));
        TMP_Text text = InfoText(rect, 32);
        text.text = glyph;
        text.alignment = TextAlignmentOptions.Center;
        text.color = glyphColor;
        text.raycastTarget = false;
        return button;
    }

    // 받은 버프·디버프 자세히: 특수공격 자세히와 같은 창. 한 줄에 이름(17 → 27, 금색) 왼쪽 · 값(13 → 21) 오른쪽, 받은 것 전부.
    // 값 색은 버프 초록, 디버프 빨강. 줄마다 따로 칸: 값은 제 길이만큼, 이름은 남은 폭을 쓴다 (GameUI).
    private const int BuffPopupRows = 7; // 받은 버프 3 + 증강 4 (오늘의 규칙은 증강과 겹치지 않음)
    private static (GameObject root, TMP_Text[] names, TMP_Text[] values) BuildBuffPopup(RectTransform panel, string popupName, Color32 valueColor)
    {
        RectTransform root = PopupFrame(panel, popupName);
        var names = new TMP_Text[BuffPopupRows];
        var values = new TMP_Text[BuffPopupRows];
        for (int i = 0; i < BuffPopupRows; i++)
        {
            RectTransform rowRect = NewRect("Row" + i, root);
            HorizontalLayoutGroup row = rowRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 16;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            TMP_Text name = InfoText(rowRect, 27);
            name.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
            name.textWrappingMode = TextWrappingModes.Normal;   // 이름이 길면 값 칸을 덮지 않고 줄바꿈
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TMP_Text value = InfoText(rowRect, 21);
            value.color = valueColor;
            value.alignment = TextAlignmentOptions.Right;
            value.gameObject.AddComponent<LayoutElement>().minWidth = 170;   // "공격속도 +100%"가 들어가는 폭

            names[i] = name;
            values[i] = value;
            rowRect.gameObject.SetActive(false);
        }

        root.gameObject.SetActive(false);
        return (root.gameObject, names, values);
    }

    // 자세히 창 틀 (미리보기 300 폭, 1.6배 = 480). 정보 창 오른쪽 아래에서 13 아래, 오른쪽 13 안쪽.
    // 테두리 3(#1d140d) + 안쪽 선 2(#8a5a2b) + 바탕 #2c1a0e, 여백 위아래 12 · 좌우 14, 줄 사이 6. 높이는 글 길이에 맞춘다.
    private static RectTransform PopupFrame(RectTransform panel, string name)
    {
        RectTransform root = NewRect(name, panel);
        root.anchorMin = root.anchorMax = new Vector2(1, 0);
        root.pivot = new Vector2(1, 1);
        root.anchoredPosition = new Vector2(-13, -13);
        root.sizeDelta = new Vector2(480, 200);
        root.gameObject.AddComponent<Image>().color = new Color32(0x1d, 0x14, 0x0d, 0xff);
        IgnoreLayout(Inset(root, "Rim", 5, new Color32(0x8a, 0x5a, 0x2b, 0xff)));
        IgnoreLayout(Inset(root, "Fill", 8, new Color32(0x2c, 0x1a, 0x0e, 0xff)));

        VerticalLayoutGroup column = root.gameObject.AddComponent<VerticalLayoutGroup>();
        column.padding = new RectOffset(5 + 22, 5 + 22, 5 + 19, 5 + 19);
        column.spacing = 10;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        root.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return root;
    }

    // 부모를 꽉 채우고 사방 inset만큼 들인 색 네모 (테두리 겹쳐 그리기용)
    private static RectTransform Inset(RectTransform parent, string name, float inset, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rt;
    }

    private static void IgnoreLayout(RectTransform rt)
    {
        rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
    }

    // 부모 가운데 size×size 그림
    private static Image Centered(RectTransform parent, string name, float size)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        Image image = rt.gameObject.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // 등급·역할 이름표 (글자 16 × 1.6)
    private static JobTag Tag(RectTransform line)
    {
        RectTransform tag = Instantiate("Tag_Job", line);
        tag.GetComponentInChildren<TMP_Text>().fontSize = 26;
        return tag.GetComponent<JobTag>();
    }


    // 정보 창 왼쪽 가운데에서 (x, y)만큼 띄운 칸
    private static RectTransform InfoLine(RectTransform panel, string name, float x, float y, float width, float height)
    {
        RectTransform rt = NewRect(name, panel);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
        rt.pivot = new Vector2(0, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, y);
        return rt;
    }

    private static TMP_Text InfoText(RectTransform parent, float size)
    {
        TMP_Text text = Label(parent, "", size);
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.alignment = TextAlignmentOptions.Left;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    // 설정 창. 결과 화면과 같은 틀(어두운 막 + frame_panel)에 제목, 오른쪽 위 닫기, 배경음·효과음 슬라이더, 이펙트 ON/OFF, 아래 "메인 화면으로" 버튼.
    // Settings는 켜 두고 안의 Window만 켜고 끈다. 여는 버튼은 맨 아래 버튼 줄의 Button_Settings.
    private static SettingsPanel BuildSettings(RectTransform hud, Button openButton)
    {
        RectTransform root = NewRect("Settings", hud);
        Stretch(root);

        RectTransform window = NewRect("Window", root);
        Stretch(window);
        // 막은 창(Panel)과 형제로 둔다. 창의 부모에 버튼을 달면 창을 눌러도 닫혀 버린다.
        RectTransform dimRect = NewRect("Dim", window);
        Stretch(dimRect);
        dimRect.gameObject.AddComponent<SafeAreaBleed>(); // 어둡게 가리기는 안전 영역 밖까지
        Image dim = dimRect.gameObject.AddComponent<Image>();
        dim.color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        Button overlay = dimRect.gameObject.AddComponent<Button>();
        overlay.targetGraphic = dim;
        overlay.transition = Selectable.Transition.None;

        RectTransform panel = NewRect("Panel", window);
        panel.sizeDelta = new Vector2(640, 656); // 미리보기 400×410
        Tiled(panel, "frame_panel", 3.2f);

        TMP_Text title = ResultLine(panel, "Title", -60, 90, 56);
        title.text = "설정";
        title.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        Button close = Place("Button_Close", panel, new Vector2(1, 1), new Vector2(-40, -40), 77);

        SettingRows(panel);

        // 오늘의 차원문의 규칙 세 줄. 그 모드에서만 SettingsPanel이 채우고 창을 120 높인다.
        TMP_Text daily = ResultLine(panel, "Daily", -450, 120, 26);
        daily.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);

        Button home = TextButton("Button_Home", "메인 화면으로", panel, 360, 90, 29);
        Anchor((RectTransform)home.transform, new Vector2(0.5f, 0), new Vector2(0, 80));

        SettingsPanel settings = root.gameObject.AddComponent<SettingsPanel>();
        SerializedObject so = new SerializedObject(settings);
        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("openButton").objectReferenceValue = openButton;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("overlay").objectReferenceValue = overlay;
        so.FindProperty("homeButton").objectReferenceValue = home;
        so.FindProperty("dailyText").objectReferenceValue = daily;
        so.ApplyModifiedProperties();

        window.gameObject.SetActive(false);
        return settings;
    }

    // 설정 창의 배경음·효과음·이펙트 줄. 메인화면 설정 창(TitleSetup.BuildSettings)도 같이 쓴다.
    internal static void SettingRows(RectTransform panel)
    {
        VolumeRow(panel, "Volume_Bgm", "icon_bgm", "배경음", VolumeSlider.BgmKey, -185);
        VolumeRow(panel, "Volume_Sfx", "icon_sfx", "효과음", VolumeSlider.SfxKey, -280);
        EffectRow(panel, -375);
    }

    // 줄 하나(520×64)의 왼쪽: 아이콘 64(누르면 끄기·켜기)와 이름
    private static RectTransform SettingRow(RectTransform panel, string name, string icon, string label, float top, out Button iconButton)
    {
        RectTransform row = NewRect(name, panel);
        row.sizeDelta = new Vector2(520, 64);
        Anchor(row, new Vector2(0.5f, 1), new Vector2(0, top));

        RectTransform iconRect = InfoLine(row, "Icon", 0, 0, 64, 64);
        Image iconImage = iconRect.gameObject.AddComponent<Image>();
        iconImage.sprite = LoadSprite(icon);
        iconButton = iconRect.gameObject.AddComponent<Button>();
        iconButton.targetGraphic = iconImage;
        iconButton.navigation = new Navigation { mode = Navigation.Mode.None };
        InfoText(InfoLine(row, "Name", 80, 0, 110, 64), 32).text = label;
        return row;
    }

    // 이펙트 ON/OFF 한 줄: 스위치 112(음량 막대와 같은 그림)와 그 오른쪽 글자. 글자까지 눌러도 바뀐다.
    private static void EffectRow(RectTransform panel, float top)
    {
        const float pixel = 3.2f, knobSize = 14 * pixel;
        RectTransform row = SettingRow(panel, "Effect", "icon_effect", "이펙트", top, out Button iconButton);

        RectTransform rect = InfoLine(row, "Switch", 204, 0, 220, 64);
        rect.gameObject.AddComponent<Image>().color = Color.clear;
        Button switchButton = rect.gameObject.AddComponent<Button>();
        switchButton.transition = Selectable.Transition.None;
        switchButton.navigation = new Navigation { mode = Navigation.Mode.None };

        RectTransform bar = InfoLine(rect, "Bar", 0, 0, 112, 9 * pixel);
        Image back = bar.gameObject.AddComponent<Image>();
        back.sprite = LoadSprite("gauge_back");
        back.type = Image.Type.Sliced;
        back.pixelsPerUnitMultiplier = 1f / pixel;
        back.raycastTarget = false;

        RectTransform fill = NewRect("Fill", bar);
        Stretch(fill);
        fill.offsetMin = new Vector2(pixel, pixel);
        fill.offsetMax = new Vector2(-knobSize / 2, -pixel);
        Image fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.sprite = LoadSprite("gauge_fill_volume");
        fillImage.raycastTarget = false;

        RectTransform knob = NewRect("Knob", bar);
        knob.sizeDelta = new Vector2(knobSize, knobSize);
        knob.anchorMin = knob.anchorMax = knob.pivot = new Vector2(1, 0.5f);
        knob.anchoredPosition = Vector2.zero;
        Image knobImage = knob.gameObject.AddComponent<Image>();
        knobImage.sprite = LoadSprite("slider_knob");
        knobImage.raycastTarget = false;

        TMP_Text stateText = InfoText(InfoLine(rect, "State", 128, 0, 92, 64), 32);
        stateText.raycastTarget = false;
        stateText.text = "ON";

        SerializedObject so = new SerializedObject(rect.gameObject.AddComponent<EffectToggle>());
        so.FindProperty("iconButton").objectReferenceValue = iconButton;
        so.FindProperty("switchButton").objectReferenceValue = switchButton;
        so.FindProperty("icon").objectReferenceValue = iconButton.image;
        so.FindProperty("fill").objectReferenceValue = fill.gameObject;
        so.FindProperty("knob").objectReferenceValue = knob;
        so.FindProperty("stateText").objectReferenceValue = stateText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 음량 한 줄 (520×64): 아이콘 64(누르면 끄기·켜기), 이름, 슬라이더 316. 그림 한 칸 = 3.2 (바 16×9, 손잡이 14×14). 손잡이 위에 숫자.
    private static void VolumeRow(RectTransform panel, string name, string icon, string label, string key, float top)
    {
        const float pixel = 3.2f, knobSize = 14 * pixel;
        RectTransform row = SettingRow(panel, name, icon, label, top, out Button iconButton);

        // 줄 높이 전체를 누르고 끌 수 있게 투명한 판을 깐다
        RectTransform rect = InfoLine(row, "Slider", 204, 0, 316, 64);
        rect.gameObject.AddComponent<Image>().color = Color.clear;

        RectTransform bar = InfoLine(rect, "Bar", 0, 0, 316, 9 * pixel);
        Image back = bar.gameObject.AddComponent<Image>();
        back.sprite = LoadSprite("gauge_back");
        back.type = Image.Type.Sliced;
        back.pixelsPerUnitMultiplier = 1f / pixel;
        back.raycastTarget = false;

        // 채움은 손잡이 뒤에서 끝난다
        RectTransform fillArea = NewRect("FillArea", bar);
        Stretch(fillArea);
        fillArea.offsetMin = new Vector2(pixel, pixel);
        fillArea.offsetMax = new Vector2(-knobSize / 2, -pixel);
        RectTransform fill = NewRect("Fill", fillArea);
        Stretch(fill);
        Image fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.sprite = LoadSprite("gauge_fill_volume");
        fillImage.raycastTarget = false;

        RectTransform knobArea = InfoLine(rect, "KnobArea", knobSize / 2, 0, 316 - knobSize, knobSize);
        RectTransform knob = NewRect("Knob", knobArea);
        knob.sizeDelta = new Vector2(knobSize, 0); // 높이는 Slider가 KnobArea에 맞춘다
        Image knobImage = knob.gameObject.AddComponent<Image>();
        knobImage.sprite = LoadSprite("slider_knob");

        // 숫자는 손잡이의 자식이라 같이 움직인다
        RectTransform number = NewRect("Value", knob);
        number.anchorMin = number.anchorMax = new Vector2(0.5f, 1);
        number.pivot = new Vector2(0.5f, 0);
        number.sizeDelta = new Vector2(80, 28);
        number.anchoredPosition = new Vector2(0, 1);
        TMP_Text valueText = InfoText(number, 24);
        valueText.alignment = TextAlignmentOptions.Center;
        valueText.raycastTarget = false;
        valueText.text = "100";

        Slider slider = rect.gameObject.AddComponent<Slider>();
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.targetGraphic = knobImage;
        slider.fillRect = fill;
        slider.handleRect = knob;
        slider.value = 1f;

        SerializedObject so = new SerializedObject(rect.gameObject.AddComponent<VolumeSlider>());
        so.FindProperty("key").stringValue = key;
        so.FindProperty("slider").objectReferenceValue = slider;
        so.FindProperty("iconButton").objectReferenceValue = iconButton;
        so.FindProperty("icon").objectReferenceValue = iconButton.image;
        so.FindProperty("valueText").objectReferenceValue = valueText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 결과 창 위에서부터 top만큼 내려온 곳에 가로로 꽉 찬 한 줄 글자
    private static TMP_Text ResultLine(RectTransform panel, string name, float top, float height, float size)
    {
        RectTransform rt = NewRect(name, panel);
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.sizeDelta = new Vector2(-120, height);
        rt.anchoredPosition = new Vector2(0, top);
        return Label(rt, "", size);
    }

    // 9칸 나눔 액자를 부모 크기에 맞춰 깐다. 변은 늘리지 않고 반복한다. pixel은 그림 한 칸이 화면에서 차지하는 크기 (미리보기 2배 × 1.6 = 3.2).
    private static Image Tiled(RectTransform rt, string sprite, float pixel)
    {
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = LoadSprite(sprite);
        image.type = Image.Type.Tiled;
        image.pixelsPerUnitMultiplier = 1f / pixel;
        return image;
    }

    // 카운터 모양 (미리보기 값 × 1.6). 왼쪽 위 기준으로 x만큼 띄운다.
    private struct CounterStyle
    {
        public Vector2 size;
        public float pad, icon, gap, font, pixel;
    }

    // 마나 결정: 150×48, 왼쪽 여백 18, 아이콘 30, 간격 6, 글자 18. 높이가 낮아 테두리를 2.56배로 얇게 한다 (미리보기 24px).
    private static readonly CounterStyle CrystalCounter = new CounterStyle
        { size = new Vector2(240, 77), pad = 29, icon = 48, gap = 10, font = 29, pixel = 2.56f };

    private static TMP_Text Counter(string prefab, RectTransform parent, float x, CounterStyle style)
    {
        RectTransform rt = Instantiate(prefab, parent);
        rt.sizeDelta = style.size;
        Anchor(rt, new Vector2(0, 1), new Vector2(x, 0));
        rt.GetComponent<Image>().pixelsPerUnitMultiplier = 1f / style.pixel;

        RectTransform icon = (RectTransform)rt.Find("Icon");
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0, 0.5f);
        icon.sizeDelta = new Vector2(style.icon, style.icon);
        icon.anchoredPosition = new Vector2(style.pad, 0);

        RectTransform value = (RectTransform)rt.Find("Value");
        value.anchorMin = Vector2.zero;
        value.anchorMax = Vector2.one;
        value.offsetMin = new Vector2(style.pad + style.icon + style.gap, 0);
        value.offsetMax = new Vector2(-style.pad / 2f, 0);
        TMP_Text text = value.GetComponent<TMP_Text>();
        text.enableAutoSizing = false;
        text.fontSize = style.font;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.text = "0";
        return text;
    }

    private static Button Place(string prefab, RectTransform parent, Vector2 corner, Vector2 offset, float height)
    {
        RectTransform rt = Instantiate(prefab, parent);
        FitHeight(rt, height);
        Anchor(rt, corner, offset);
        return rt.GetComponent<Button>();
    }

    // 글자 버튼: Button_Stone 프리팹(돌 테두리 + 글자). 이름·글자·폭만 바꿔 깐다. 높이 110.
    private static Button TextButton(string name, string label, RectTransform parent, float width, float height = 110f, float font = 26f)
    {
        RectTransform rt = Instantiate("Button_Stone", parent);
        rt.name = name;
        TMP_Text text = rt.GetComponentInChildren<TMP_Text>();
        text.text = label;
        text.fontSize = font; // 버튼 줄: 미리보기 16 × 1.6
        Size(rt, width, height);
        return rt.GetComponent<Button>();
    }

    // 버튼 줄(HorizontalLayoutGroup) 안에서 쓸 폭·높이 (미리보기 69 × 1.6 = 110)
    private static void Size(RectTransform rt, float width, float height)
    {
        rt.sizeDelta = new Vector2(width, height);
        LayoutElement size = rt.gameObject.AddComponent<LayoutElement>();
        size.preferredWidth = width;
        size.preferredHeight = height;
    }

    // 부모를 꽉 채우는 가운데 정렬 글자
    private static TMP_Text Label(RectTransform parent, string label, float size)
    {
        RectTransform textRect = NewRect("Label", parent);
        Stretch(textRect);
        TextMeshProUGUI text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.text = label;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        return text;
    }

    private static RectTransform Instantiate(string prefab, RectTransform parent)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + prefab + ".prefab");
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        Undo.RegisterCreatedObjectUndo(go, "HUD 배치");
        return (RectTransform)go.transform;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, "HUD 배치");
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // corner 모서리에 붙이고, 그 모서리 기준으로 offset만큼 띄운다.
    private static void Anchor(RectTransform rt, Vector2 corner, Vector2 offset)
    {
        rt.anchorMin = corner;
        rt.anchorMax = corner;
        rt.pivot = corner;
        rt.anchoredPosition = offset;
    }

    private static void FitHeight(RectTransform rt, float height)
    {
        Vector2 size = rt.sizeDelta;
        rt.sizeDelta = new Vector2(size.x * height / size.y, height);
    }

    private static Sprite LoadSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/UI/" + name + ".png");
    }
}
