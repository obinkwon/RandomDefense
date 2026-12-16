using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 열린 씬의 Canvas에 세로형 HUD를 깐다. 기준: Design/Preview/combine-preview-portrait.html (450×975)을 1.6배 → 720×1560.
//   위쪽 한 줄: 라이프·스테이지·시간 카운터, 오른쪽 끝 < 버튼(누르면 아래로 설정·배속·일시정지). 직업을 고르면 이 자리에 직업 정보.
//   아래쪽: 조합표 버튼(왼쪽 끝)과 마나 결정·적 수 카운터(오른쪽 끝) 한 줄, 그 아래 버튼 줄(직업을 골랐을 때 조합·판매·이동·취소).
//   아래쪽 두 줄은 아래쪽 UI 자리(BottomArea, 길 아래 끝 ~ 화면 아래 끝) 안에 둔다. 세로로 긴 화면에서 남는 높이는 이 자리로 간다.
// 미리보기 px × 1.6 = 게임 px. 맵 한 칸(미리보기 90px) = 144px.
public static class HudSetup
{
    private const string PrefabDir = "Assets/Prefabs/UI/";
    private const string FontPath = "Assets/Fonts/NotoSansKR-Regular SDF.asset";
    // 기준 화면(미리보기 450×975)에서 아래쪽 UI 자리 높이: 길 아래 끝 704 + 4 = 708 → (975 - 708) × 1.6
    private const float BottomAreaHeight = 427f;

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

        // 위쪽 한 줄 (미리보기 top 6, 왼쪽 8부터 < 버튼 앞까지 366px, 칸 119×62).
        RectTransform counterGroup = NewRect("Counters", hud);
        counterGroup.sizeDelta = new Vector2(586, 100);
        Anchor(counterGroup, new Vector2(0, 1), new Vector2(13, -10));
        TMP_Text life = Counter("Counter_Barrier", counterGroup, 0, TopCounter);
        TMP_Text stage = Counter("Counter_Stage", counterGroup, 198, TopCounter);
        TMP_Text time = Counter("Counter_Time", counterGroup, 396, TopCounter);

        // 오른쪽 위: 처음엔 < 버튼 하나. 누르면 그 아래로 설정·배속·일시정지(TopMenu)가 펼쳐진다 (간격 6 × 1.6).
        RectTransform menuToggle = NewRect("Button_MenuToggle", hud);
        menuToggle.sizeDelta = new Vector2(100, 100);
        Anchor(menuToggle, new Vector2(1, 1), new Vector2(-13, -10));
        Image toggleImage = menuToggle.gameObject.AddComponent<Image>();
        toggleImage.sprite = LoadSprite("btn_empty");
        toggleImage.preserveAspect = true;
        Button toggleButton = menuToggle.gameObject.AddComponent<Button>();
        toggleButton.targetGraphic = toggleImage;
        RectTransform chevron = NewRect("Chevron", menuToggle);
        chevron.sizeDelta = new Vector2(52, 52); // btn_* 안의 아이콘(96/184)과 같은 비율
        Image chevronImage = chevron.gameObject.AddComponent<Image>();
        chevronImage.sprite = LoadSprite("symbol_lt");
        chevronImage.preserveAspect = true;
        chevronImage.raycastTarget = false;

        RectTransform topMenu = NewRect("TopMenu", hud);
        topMenu.sizeDelta = new Vector2(100, 320);
        Anchor(topMenu, new Vector2(1, 1), new Vector2(-13, -120));
        Button settings = Place("Button_Settings", topMenu, new Vector2(1, 1), Vector2.zero, 100);
        Button fast = Place("Button_Fast", topMenu, new Vector2(1, 1), new Vector2(0, -110), 100);
        Button pause = Place("Button_Pause", topMenu, new Vector2(1, 1), new Vector2(0, -220), 100);
        topMenu.gameObject.SetActive(false);

        // 아래쪽 UI 자리: 길 맨 아래 끝 4px(→ 6.4) 밑부터 화면(안전 영역) 아래 끝까지 (BottomUiArea가 매 프레임 맞춘다).
        // 기준 화면에서는 길 아래 끝이 미리보기 y 704 → 높이 (975 - 708) × 1.6 = 427. 카운터 줄은 위쪽 끝, 버튼 줄은 아래쪽 끝에 붙인다.
        RectTransform bottomArea = NewRect("BottomArea", hud);
        bottomArea.anchorMin = new Vector2(0, 0);
        bottomArea.anchorMax = new Vector2(1, 0);
        bottomArea.pivot = new Vector2(0.5f, 0);
        bottomArea.offsetMin = Vector2.zero;
        bottomArea.offsetMax = new Vector2(0, BottomAreaHeight); // 기준 화면 높이. 실행하면 BottomUiArea가 맞춘다
        BottomUiArea bottomUi = bottomArea.gameObject.AddComponent<BottomUiArea>();

        // 아래쪽 한 줄 (미리보기 높이 62): 왼쪽 끝 조합표·강화 버튼 62, 오른쪽 끝 마나 결정·적 수 150×48 (간격 6).
        // 아래쪽 UI 자리 위쪽 끝(길 아래 끝 바로 밑)에 붙인다.
        RectTransform lowerRow = NewRect("LowerRow", bottomArea);
        lowerRow.anchorMin = new Vector2(0, 1);
        lowerRow.anchorMax = new Vector2(1, 1);
        lowerRow.pivot = new Vector2(0.5f, 1);
        lowerRow.offsetMin = new Vector2(13, -100);
        lowerRow.offsetMax = new Vector2(-13, 0);
        RectTransform tableRect = NewRect("Button_CombineTable", lowerRow);
        tableRect.sizeDelta = new Vector2(100, 100);
        Anchor(tableRect, new Vector2(0, 0.5f), Vector2.zero);
        Image tableImage = tableRect.gameObject.AddComponent<Image>();
        tableImage.sprite = LoadSprite("btn_combo_table");
        tableImage.preserveAspect = true;
        Button table = tableRect.gameObject.AddComponent<Button>();
        table.targetGraphic = tableImage;
        // 강화 버튼: 조합표 버튼 바로 오른쪽, 같은 크기 (간격 6 × 1.6)
        RectTransform upgradeRect = NewRect("Button_Upgrade", lowerRow);
        upgradeRect.sizeDelta = new Vector2(100, 100);
        Anchor(upgradeRect, new Vector2(0, 0.5f), new Vector2(110, 0));
        Image upgradeImage = upgradeRect.gameObject.AddComponent<Image>();
        upgradeImage.sprite = LoadSprite("btn_upgrade");
        upgradeImage.preserveAspect = true;
        Button upgradeButton = upgradeRect.gameObject.AddComponent<Button>();
        upgradeButton.targetGraphic = upgradeImage;
        TMP_Text enemy = Counter("Counter_Monster", lowerRow, 0, LowerCounter);
        TMP_Text crystal = Counter("Counter_Crystal", lowerRow, -250, LowerCounter);

        // 버튼 줄 (미리보기 bottom 6, 높이 69, 버튼 100, 간격 6). 직업을 골랐을 때만 켠다 (GameUI). 아래쪽 UI 자리 아래쪽 끝.
        RectTransform actionBar = NewRect("ActionBar", bottomArea);
        actionBar.anchorMin = new Vector2(0f, 0f);
        actionBar.anchorMax = new Vector2(1f, 0f);
        actionBar.pivot = new Vector2(0.5f, 0f);
        actionBar.offsetMin = new Vector2(13f, 10f);
        actionBar.offsetMax = new Vector2(-13f, 120f);
        HorizontalLayoutGroup rowLayout = actionBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.spacing = 10f;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        Button combine = TextButton("Button_Combine", "조합", actionBar, 160);
        combine.gameObject.AddComponent<CanvasGroup>(); // 2개 미만이면 흐리게 (GameUI)
        Button sell = TextButton("Button_Sell", "판매", actionBar, 160);
        Button move = TextButton("Button_Move", "이동", actionBar, 160);
        Button cancel = TextButton("Button_Cancel", "취소", actionBar, 160);
        actionBar.gameObject.SetActive(false);

        // 등급별 강화 창: 아래쪽 카운터 줄 4px(→ 6.4) 밑부터 화면 아래 6px(→ 10) 위까지 (버튼 줄 위에 그린다).
        UpgradePanel upgradePanel = BuildUpgradePanel(bottomArea, upgradeRect);
        SetupUpgradeManager();

        // 안내 글자: 화면 정가운데
        RectTransform toast = NewRect("Toast", hud);
        toast.sizeDelta = new Vector2(680, 60);
        Anchor(toast, new Vector2(0.5f, 0.5f), Vector2.zero);
        TMP_Text toastText = Label(toast, "", 29);
        toastText.fontStyle = FontStyles.Bold;
        toastText.outlineWidth = 0.2f;
        toastText.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        BuildBossHpBar(hud);

        // 직업 정보: 위쪽 카운터 줄 바로 아래. < 버튼보다 나중에 만들어 위에 그린다 (보스 연출보다는 아래).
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
        RecipeTablePanel tablePanel = BuildRecipeTable(hud, out RectTransform tableDim);
        // 조합표와 뒤 어둡게 덮는 층은 아래쪽 카운터 줄 4px(→ 6.4) 위까지
        SerializedObject bottomSo = new SerializedObject(bottomUi);
        SerializedProperty above = bottomSo.FindProperty("above");
        above.arraySize = 2;
        above.GetArrayElementAtIndex(0).objectReferenceValue = tableDim;
        above.GetArrayElementAtIndex(1).objectReferenceValue = tablePanel.transform;
        bottomSo.ApplyModifiedProperties();

        // 일시정지 팻말: 조합표 위, 설정 창 아래
        Button pausePanel = BuildPause(hud);

        // 설정 창: 조합표 위, 결과 화면 아래
        SettingsPanel settingsPanel = BuildSettings(hud, settings);

        // 클리어·게임 오버 화면: 조합표보다도 위에 그린다.
        BuildResult(hud);

        so.FindProperty("crystalText").objectReferenceValue = crystal;
        so.FindProperty("lifeText").objectReferenceValue = life;
        so.FindProperty("stageText").objectReferenceValue = stage;
        so.FindProperty("timeText").objectReferenceValue = time;
        so.FindProperty("enemyText").objectReferenceValue = enemy;
        so.FindProperty("menuToggle").objectReferenceValue = toggleButton;
        so.FindProperty("menuChevron").objectReferenceValue = chevron;
        so.FindProperty("closeSprite").objectReferenceValue = LoadSprite("btn_close");
        so.FindProperty("topMenu").objectReferenceValue = topMenu.gameObject; // 칸 타입이 GameObject라 RectTransform을 넣으면 비어 버린다
        so.FindProperty("pauseButton").objectReferenceValue = pause;
        so.FindProperty("fastButton").objectReferenceValue = fast;
        so.FindProperty("tableButton").objectReferenceValue = table;
        so.FindProperty("actionBar").objectReferenceValue = actionBar.gameObject;
        so.FindProperty("combineButton").objectReferenceValue = combine;
        so.FindProperty("sellButton").objectReferenceValue = sell;
        so.FindProperty("moveButton").objectReferenceValue = move;
        so.FindProperty("cancelButton").objectReferenceValue = cancel;
        so.FindProperty("toastText").objectReferenceValue = toastText;
        so.FindProperty("tablePanel").objectReferenceValue = tablePanel;
        so.FindProperty("upgradePanel").objectReferenceValue = upgradePanel;
        so.FindProperty("upgradeButton").objectReferenceValue = upgradeButton;
        SerializedObject tableSo = new SerializedObject(tablePanel);
        tableSo.FindProperty("openButton").objectReferenceValue = tableRect;
        tableSo.ApplyModifiedProperties();
        so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
        so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        so.FindProperty("pauseSprite").objectReferenceValue = LoadSprite("btn_pause");
        so.FindProperty("playSprite").objectReferenceValue = LoadSprite("btn_play");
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
        Debug.Log("HUD 배치 완료. 설정 버튼은 아직 기능이 연결되지 않았습니다. Ctrl+S로 저장하세요.");
    }

    // 조합표 창 (세로형 미리보기 폭 434, 1.6배). 위쪽 한 줄 아래부터 아래 카운터 줄 위 4px까지 어둡게 가리고, 그 위에 창을 띄운다.
    // 창 아래 끝도 같은 곳. 아래 끝은 BottomUiArea가 길 위치에 맞춰 옮긴다 (여기 값은 기준 화면).
    // 머리줄 아래 가로 등급 탭, 그 아래 1열 카드 목록. 탭·카드는 RecipeTablePanel이 열 때 만든다.
    private static RecipeTablePanel BuildRecipeTable(RectTransform hud, out RectTransform dim)
    {
        dim = NewRect("CombineTableDim", hud);
        dim.anchorMin = Vector2.zero;
        dim.anchorMax = Vector2.one;
        dim.offsetMin = new Vector2(0, BottomAreaHeight + 6.4f);
        dim.offsetMax = new Vector2(0, -122);
        dim.gameObject.AddComponent<Image>().color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.55f);
        Button overlay = dim.gameObject.AddComponent<Button>();
        overlay.transition = Selectable.Transition.None;
        dim.gameObject.SetActive(false);

        RectTransform panel = NewRect("CombineTablePanel", hud);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 1);
        panel.offsetMin = new Vector2(13, BottomAreaHeight + 6.4f);
        panel.offsetMax = new Vector2(-13, -134);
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

    // 등급별 강화 창 (세로형 미리보기: 아래쪽 UI 자리 left 8 · right 8 · bottom 6 · 높이 137, 1.6배).
    // 테두리 frame_panel(미리보기 19px). 안쪽 여백 위 14 · 양옆 22 · 아래 21. 머리줄 51(제목 29 · 설명 18 · 닫기 54), 그 아래 6 띄워 칸 4개(간격 10).
    // 칸: 돌 테두리(button_frame) 안에 등급 이름표 · Lv와 +% · 마나 결정 아이콘과 비용. 값은 UpgradePanel이 채운다.
    private static UpgradePanel BuildUpgradePanel(RectTransform bottomArea, RectTransform openButton)
    {
        RectTransform panel = NewRect("UpgradePanel", bottomArea);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = new Vector2(13, 10);
        panel.offsetMax = new Vector2(-13, -100 - 6.4f); // 카운터 줄 높이 100 + 간격
        Tiled(panel, "frame_panel", 19f / 13f * 1.6f);

        RectTransform header = NewRect("Header", panel);
        header.anchorMin = new Vector2(0, 1);
        header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1);
        header.offsetMin = new Vector2(22, -14 - 51);
        header.offsetMax = new Vector2(-22, -14);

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

        RectTransform subRect = NewRect("Subtitle", header);
        subRect.anchorMin = Vector2.zero;
        subRect.anchorMax = Vector2.one;
        subRect.offsetMin = new Vector2(176, 0);
        subRect.offsetMax = new Vector2(-64, 0);
        TMP_Text sub = Label(subRect, "단계마다 피해량·공격속도 +10%", 18);
        sub.color = new Color32(0xc9, 0xb0, 0x8a, 0xff);
        sub.alignment = TextAlignmentOptions.MidlineLeft;
        sub.textWrappingMode = TextWrappingModes.NoWrap;
        sub.raycastTarget = false;

        Button close = Place("Button_Close", header, new Vector2(1, 0.5f), Vector2.zero, 54);

        RectTransform cellRow = NewRect("Cells", panel);
        cellRow.anchorMin = Vector2.zero;
        cellRow.anchorMax = Vector2.one;
        cellRow.offsetMin = new Vector2(22, 21);
        cellRow.offsetMax = new Vector2(-22, -14 - 51 - 6);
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

        TMP_Text title = ResultLine(panel, "Title", -70, 110, 72);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        TMP_Text message = ResultLine(panel, "Message", -192, 60, 29);
        TMP_Text stage = ResultLine(panel, "Stage", -280, 50, 32);
        stage.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);

        // 아래 버튼 두 개 (미리보기 각 165×56, 간격 20): 왼쪽 메인 화면, 오른쪽 다시 하기
        Button home = TextButton("Button_Home", "메인 화면", panel, 264, 90, 29);
        Anchor((RectTransform)home.transform, new Vector2(0.5f, 0), new Vector2(-148, 64));
        Button retry = TextButton("Button_Retry", "다시 하기", panel, 264, 90, 29);
        Anchor((RectTransform)retry.transform, new Vector2(0.5f, 0), new Vector2(148, 64));

        ResultPanel result = root.gameObject.AddComponent<ResultPanel>();
        SerializedObject so = new SerializedObject(result);
        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("messageText").objectReferenceValue = message;
        so.FindProperty("stageText").objectReferenceValue = stage;
        so.FindProperty("retryButton").objectReferenceValue = retry;
        so.FindProperty("homeButton").objectReferenceValue = home;
        so.ApplyModifiedProperties();

        window.gameObject.SetActive(false);
    }

    // 보스 체력바 (세로형 미리보기 .cp-bhp × 1.6): 왼쪽 위 8, 위에서 76, 366×21 → 13, 122, 586×34.
    // 바탕 boss_hp_back(16×7, 9분할 2px)을 그림 한 칸 = 4.8로 깔고, 안쪽(1칸 띄움)에 주황 지연 칸 위 빨간 칸을 가로 채우기로 얹는다.
    // 직업 정보 창보다 먼저 만들어 그 아래에 그린다.
    private static void BuildBossHpBar(RectTransform hud)
    {
        const float pixel = 4.8f;
        RectTransform root = NewRect("BossHpBar", hud);
        root.sizeDelta = new Vector2(586, 34);
        Anchor(root, new Vector2(0, 1), new Vector2(13, -122));

        RectTransform bar = NewRect("Bar", root);
        Stretch(bar);
        Image back = bar.gameObject.AddComponent<Image>();
        back.sprite = LoadSprite("boss_hp_back");
        back.type = Image.Type.Sliced;
        back.pixelsPerUnitMultiplier = 1f / pixel;
        back.raycastTarget = false;

        Image delay = BarFill(bar, "Delay", "boss_hp_delay", pixel);
        Image fill = BarFill(bar, "Fill", "boss_hp_fill", pixel);

        SerializedObject so = new SerializedObject(root.gameObject.AddComponent<BossHpBar>());
        so.FindProperty("bar").objectReferenceValue = bar.gameObject;
        so.FindProperty("fill").objectReferenceValue = fill;
        so.FindProperty("delay").objectReferenceValue = delay;
        so.ApplyModifiedProperties();
        bar.gameObject.SetActive(false);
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

    // 직업 정보 (세로형 미리보기: 화면 폭 450 × 176, 1.6배). 위쪽 카운터 줄 바로 아래(위에서 115), 카운터·< 버튼은 그대로 보인다.
    // 보스 체력바가 떠 있으면 GameUI가 그 아래(173)로 내린다.
    // 왼쪽 대기 그림·이름, 가운데 등급·역할·공격 타입 / 피해량·공격 속도·사거리 / 특수공격, 오른쪽 가운데 판매 가격.
    private static void BuildJobInfo(RectTransform hud, SerializedObject so)
    {
        RectTransform panel = NewRect("JobInfo", hud);
        panel.anchorMin = new Vector2(0, 1);
        panel.anchorMax = new Vector2(1, 1);
        panel.pivot = new Vector2(0.5f, 1);
        panel.offsetMin = new Vector2(0, -115 - 282);
        panel.offsetMax = new Vector2(0, -115);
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
    private const int BuffPopupRows = 4;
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

    // 일시정지 팻말. 설정 창처럼 화면 전체를 어둡게 가리고 가운데에 현판. 어디를 눌러도 이어서 진행한다 (GameUI).
    private static Button BuildPause(RectTransform hud)
    {
        RectTransform root = NewRect("Pause", hud);
        Stretch(root);
        root.gameObject.AddComponent<SafeAreaBleed>(); // 어둡게 가리기는 안전 영역 밖까지
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        Button overlay = root.gameObject.AddComponent<Button>();
        overlay.targetGraphic = dim;
        overlay.transition = Selectable.Transition.None;

        RectTransform sign = NewRect("Sign", root);
        sign.sizeDelta = new Vector2(672, 230.4f); // 세로 화면 폭에 맞춰 미리보기 420px × 1.6
        // 양 끝 보석은 그대로, 가운데만 늘린다 (세로 36칸 × 6.4)
        Image signImage = sign.gameObject.AddComponent<Image>();
        signImage.sprite = LoadSprite("boss_name_banner");
        signImage.type = Image.Type.Sliced;
        signImage.pixelsPerUnitMultiplier = 1f / 6.4f;
        TMP_Text title = Label(sign, "일시정지", 64);
        title.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        RectTransform hint = NewRect("Hint", root);
        hint.sizeDelta = new Vector2(680, 60);
        hint.anchoredPosition = new Vector2(0, -160);
        Label(hint, "화면을 누르면 이어서 진행해요", 32).color = new Color32(0xf3, 0xe6, 0xd0, 0xff);

        root.gameObject.SetActive(false);
        return overlay;
    }

    // 설정 창. 결과 화면과 같은 틀(어두운 막 + frame_panel)에 제목, 오른쪽 위 닫기, 가운데 "메인 화면으로" 버튼.
    // Settings는 켜 두고 안의 Window만 켜고 끈다. 여는 버튼은 오른쪽 위 메뉴의 Button_Settings.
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
        panel.sizeDelta = new Vector2(640, 400); // 미리보기 400×250
        Tiled(panel, "frame_panel", 3.2f);

        TMP_Text title = ResultLine(panel, "Title", -60, 90, 56);
        title.text = "설정";
        title.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        Button close = Place("Button_Close", panel, new Vector2(1, 1), new Vector2(-40, -40), 77);

        Button home = TextButton("Button_Home", "메인 화면으로", panel, 360, 90, 29);
        Anchor((RectTransform)home.transform, new Vector2(0.5f, 0), new Vector2(0, 80));

        SettingsPanel settings = root.gameObject.AddComponent<SettingsPanel>();
        SerializedObject so = new SerializedObject(settings);
        so.FindProperty("window").objectReferenceValue = window.gameObject;
        so.FindProperty("openButton").objectReferenceValue = openButton;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("overlay").objectReferenceValue = overlay;
        so.FindProperty("homeButton").objectReferenceValue = home;
        so.ApplyModifiedProperties();

        window.gameObject.SetActive(false);
        return settings;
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

    // 카운터 모양 (미리보기 값 × 1.6). right면 부모 오른쪽 가운데 기준, 아니면 왼쪽 위 기준으로 x만큼 띄운다.
    private struct CounterStyle
    {
        public Vector2 size;
        public float pad, icon, gap, font, pixel;
        public bool right;
    }

    // 위 카운터: 119×62, 왼쪽 여백 16, 아이콘 30, 간격 6, 글자 18
    private static readonly CounterStyle TopCounter = new CounterStyle
        { size = new Vector2(190, 100), pad = 26, icon = 48, gap = 10, font = 29, pixel = 3.2f };

    // 아래 카운터: 150×48, 왼쪽 여백 18, 아이콘 30, 간격 6, 글자 18. 높이가 낮아 테두리를 2.56배로 얇게 한다 (미리보기 24px).
    private static readonly CounterStyle LowerCounter = new CounterStyle
        { size = new Vector2(240, 77), pad = 29, icon = 48, gap = 10, font = 29, pixel = 2.56f, right = true };

    private static TMP_Text Counter(string prefab, RectTransform parent, float x, CounterStyle style)
    {
        RectTransform rt = Instantiate(prefab, parent);
        rt.sizeDelta = style.size;
        Anchor(rt, style.right ? new Vector2(1, 0.5f) : new Vector2(0, 1), new Vector2(x, 0));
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
