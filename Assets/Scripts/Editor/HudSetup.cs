using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 열린 씬의 Canvas에 HUD를 깐다. 위쪽 가운데: 카운터 / 오른쪽 위: < 버튼(누르면 일시정지·배속·설정) / 아래쪽 한 줄: 소환·조합·조합표.
// 1920×1080 기준, 맵 한 칸 = 120px이라 위아래 한 줄 안에 들어가게 높이를 맞춘다.
public static class HudSetup
{
    private const string PrefabDir = "Assets/Prefabs/UI/";
    private const string FontPath = "Assets/Fonts/NotoSansKR-Regular SDF.asset";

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

        // 화면 크기와 상관없이 1920×1080 기준으로 맞춘다.
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        Undo.RecordObject(scaler, "HUD 배치");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 예전 임시 버튼과 이전 HUD 제거
        foreach (string old in new[] { "SummonButton", "HUD" })
        {
            Transform t = canvas.transform.Find(old);
            if (t != null)
                Undo.DestroyObjectImmediate(t.gameObject);
        }

        RectTransform hud = NewRect("HUD", canvas.transform);
        Stretch(hud);

        // 위쪽 한 줄: 카운터를 화면 가운데 한 줄(CounterRow)에 모은다 (DesignPreview combine-preview.html, 간격 24px × 1.6).
        // 오른쪽 위 버튼을 펼쳐 겹치게 되면 GameUI가 이 줄을 왼쪽으로 민다.
        RectTransform counterRow = NewRect("CounterRow", hud);
        Anchor(counterRow, new Vector2(0.5f, 1), new Vector2(0, -10));
        // 카운터는 한 묶음으로 두어, 직업을 고르면 통째로 숨기고 그 자리에 직업 정보를 띄운다.
        RectTransform counterGroup = NewRect("Counters", counterRow);
        Stretch(counterGroup);
        RectTransform[] counters =
        {
            Counter("Counter_Crystal", counterGroup),
            Counter("Counter_Barrier", counterGroup),
            Counter("Counter_Wave", counterGroup),
            Counter("Counter_Time", counterGroup),
            Counter("Counter_Monster", counterGroup),
        };
        const float counterGap = 38f;
        float rowWidth = counterGap * (counters.Length - 1);
        foreach (RectTransform c in counters)
            rowWidth += c.sizeDelta.x;
        counterRow.sizeDelta = new Vector2(rowWidth, 100);
        float x = 0f;
        foreach (RectTransform c in counters)
        {
            Anchor(c, new Vector2(0, 1), new Vector2(x, 0));
            x += c.sizeDelta.x + counterGap;
        }
        TMP_Text crystal = counters[0].GetComponentInChildren<TMP_Text>();
        TMP_Text life = counters[1].GetComponentInChildren<TMP_Text>();
        TMP_Text stage = counters[2].GetComponentInChildren<TMP_Text>();
        TMP_Text time = counters[3].GetComponentInChildren<TMP_Text>();
        TMP_Text enemy = counters[4].GetComponentInChildren<TMP_Text>();

        // 처음 "0"일 때부터 작게: 적 수 칸에 "100/100"이 들어가는 자동 크기를 다섯 칸에 고정해 씬에 저장한다.
        // (게임 시작 때 GameUI가 실제 한도로 한 번 더 맞춘다)
        enemy.text = "100/100";
        enemy.ForceMeshUpdate();
        float counterSize = enemy.fontSize;
        foreach (TMP_Text counter in new[] { crystal, life, stage, time, enemy })
        {
            counter.enableAutoSizing = false;
            counter.fontSize = counterSize;
            counter.text = "0";
        }

        // 오른쪽 위: 처음엔 < 버튼 하나. 누르면 그 왼쪽에 설정·배속·일시정지(TopMenu)가 펼쳐진다 (오른쪽부터).
        RectTransform menuToggle = NewRect("Button_MenuToggle", hud);
        menuToggle.sizeDelta = new Vector2(100, 100);
        Anchor(menuToggle, new Vector2(1, 1), new Vector2(-20, -10));
        Image toggleImage = menuToggle.gameObject.AddComponent<Image>();
        toggleImage.sprite = LoadSprite("btn_empty");
        toggleImage.preserveAspect = true;
        Button toggleButton = menuToggle.gameObject.AddComponent<Button>();
        toggleButton.targetGraphic = toggleImage;
        RectTransform chevron = NewRect("Chevron", menuToggle);
        chevron.sizeDelta = new Vector2(36, 48);
        Image chevronImage = chevron.gameObject.AddComponent<Image>();
        chevronImage.sprite = LoadSprite("symbol_lt");
        chevronImage.preserveAspect = true;
        chevronImage.raycastTarget = false;

        RectTransform topMenu = NewRect("TopMenu", hud);
        topMenu.sizeDelta = new Vector2(320, 100);
        Anchor(topMenu, new Vector2(1, 1), new Vector2(-130, -10));
        Button settings = Place("Button_Settings", topMenu, new Vector2(1, 1), Vector2.zero, 100);
        Button fast = Place("Button_Fast", topMenu, new Vector2(1, 1), new Vector2(-110, 0), 100);
        Button pause = Place("Button_Pause", topMenu, new Vector2(1, 1), new Vector2(-220, 0), 100);
        topMenu.gameObject.SetActive(false);

        // 아래쪽 한 줄: 조합표 · 소환 · 조합 · 판매 · 취소. 기준: DesignPreview combine-preview.html (1200×675 → 1.6배).
        // 가운데 정렬, 아래에서 6, 높이 107, 간격 51. 폭은 LayoutElement로 정하고 조합·판매 모드에서 GameUI가 넓힌다.
        RectTransform bottomRow = NewRect("BottomRow", hud);
        bottomRow.anchorMin = new Vector2(0f, 0f);
        bottomRow.anchorMax = new Vector2(1f, 0f);
        bottomRow.pivot = new Vector2(0.5f, 0f);
        bottomRow.offsetMin = new Vector2(58f, 6f);
        bottomRow.offsetMax = new Vector2(-58f, 113f);
        HorizontalLayoutGroup rowLayout = bottomRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.spacing = 51f;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        Button table = TextButton("Button_CombineTable", "조합표", bottomRow, 256);
        Button summon = SummonButton(bottomRow);
        Button combine = TextButton("Button_Combine", "조합", bottomRow, 256);
        Button sell = TextButton("Button_Sell", "판매", bottomRow, 240);
        // 취소는 늘 보인다. 조합·판매 모드가 아닐 때는 흐리게 막혀 있다 (GameUI).
        Button cancel = TextButton("Button_Cancel", "취소", bottomRow, 192);

        // 안내 글자: 맵(화면) 정가운데
        RectTransform toast = NewRect("Toast", hud);
        toast.sizeDelta = new Vector2(900, 60);
        Anchor(toast, new Vector2(0.5f, 0.5f), Vector2.zero);
        TMP_Text toastText = Label(toast, "", 32);
        toastText.fontStyle = FontStyles.Bold;
        toastText.outlineWidth = 0.2f;
        toastText.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        // 보스 등장 연출: 화면 전체, 누르기를 막지 않는다. 자식은 BossIntro가 처음 재생할 때 만든다.
        RectTransform bossIntro = NewRect("BossIntro", hud);
        Stretch(bossIntro);
        SerializedObject bossSo = new SerializedObject(bossIntro.gameObject.AddComponent<BossIntro>());
        bossSo.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        bossSo.FindProperty("bannerSprite").objectReferenceValue = LoadSprite("boss_name_banner");
        bossSo.ApplyModifiedProperties();

        // 다른 HUD 위에 그려지도록 마지막에 만든다.
        RecipeTablePanel tablePanel = BuildRecipeTable(hud);

        // 일시정지 팻말: 조합표 위, 설정 창 아래
        Button pausePanel = BuildPause(hud);

        // 설정 창: 조합표 위, 결과 화면 아래
        SettingsPanel settingsPanel = BuildSettings(hud, settings);

        // 클리어·게임 오버 화면: 조합표보다도 위에 그린다.
        BuildResult(hud);

        SerializedObject so = new SerializedObject(gameUI);
        so.FindProperty("crystalText").objectReferenceValue = crystal;
        so.FindProperty("lifeText").objectReferenceValue = life;
        so.FindProperty("stageText").objectReferenceValue = stage;
        so.FindProperty("timeText").objectReferenceValue = time;
        so.FindProperty("enemyText").objectReferenceValue = enemy;
        so.FindProperty("summonButton").objectReferenceValue = summon;
        so.FindProperty("counterRow").objectReferenceValue = counterRow;
        so.FindProperty("counterGroup").objectReferenceValue = counterGroup.gameObject;
        BuildJobInfo(counterRow, so);
        so.FindProperty("menuToggle").objectReferenceValue = toggleButton;
        so.FindProperty("menuChevron").objectReferenceValue = chevron;
        so.FindProperty("closeSprite").objectReferenceValue = LoadSprite("btn_close");
        so.FindProperty("topMenu").objectReferenceValue = topMenu.gameObject; // 칸 타입이 GameObject라 RectTransform을 넣으면 비어 버린다
        so.FindProperty("pauseButton").objectReferenceValue = pause;
        so.FindProperty("fastButton").objectReferenceValue = fast;
        so.FindProperty("combineButton").objectReferenceValue = combine;
        so.FindProperty("sellButton").objectReferenceValue = sell;
        so.FindProperty("cancelButton").objectReferenceValue = cancel;
        so.FindProperty("toastText").objectReferenceValue = toastText;
        so.FindProperty("tableButton").objectReferenceValue = table;
        so.FindProperty("tablePanel").objectReferenceValue = tablePanel;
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
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Effects/unit_select.png");
            summonSo.FindProperty("rangeFillSprite").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Effects/range_fill.png");
            summonSo.FindProperty("sellTagSprite").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Effects/sell_tag.png");
            summonSo.FindProperty("crystalSprite").objectReferenceValue = LoadSprite("icon_crystal");
            summonSo.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("HUD 배치 완료. 설정 버튼은 아직 기능이 연결되지 않았습니다. Ctrl+S로 저장하세요.");
    }

    // 조합표 창 (공통 에셋 시안 "조합표 팝업"을 1.6배: 1200×675 → 1920×1080).
    // 위쪽 정보 칸과 아래쪽 버튼 줄 사이를 어둡게 가리고, 그 위에 창을 띄운다. 탭·카드는 RecipeTablePanel이 열 때 만든다.
    private static RecipeTablePanel BuildRecipeTable(RectTransform hud)
    {
        RectTransform dim = NewRect("CombineTableDim", hud);
        dim.anchorMin = Vector2.zero;
        dim.anchorMax = Vector2.one;
        dim.offsetMin = new Vector2(0, 154);
        dim.offsetMax = new Vector2(0, -122);
        dim.gameObject.AddComponent<Image>().color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.55f);
        Button overlay = dim.gameObject.AddComponent<Button>();
        overlay.transition = Selectable.Transition.None;
        dim.gameObject.SetActive(false);

        RectTransform panel = NewRect("CombineTablePanel", hud);
        panel.anchorMin = new Vector2(0, 1);
        panel.anchorMax = new Vector2(1, 1);
        panel.pivot = new Vector2(0.5f, 1);
        panel.offsetMin = new Vector2(58, -134 - 779);
        panel.offsetMax = new Vector2(-58, -134);
        Sliced(panel, "frame_panel", 1.5f);

        // 머리줄: 제목, 재료 거르기 칩, 닫기
        RectTransform header = NewRect("Header", panel);
        header.anchorMin = new Vector2(0, 1);
        header.anchorMax = new Vector2(1, 1);
        header.pivot = new Vector2(0.5f, 1);
        header.offsetMin = new Vector2(54, -42 - 77);
        header.offsetMax = new Vector2(-54, -42);

        RectTransform titleRect = NewRect("Title", header);
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = new Vector2(0, 1);
        titleRect.pivot = new Vector2(0, 0.5f);
        titleRect.sizeDelta = new Vector2(140, 0);
        TMP_Text titleText = Label(titleRect, "조합표", 35);
        titleText.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        titleText.fontStyle = FontStyles.Bold;

        RectTransform chip = NewRect("FilterChip", header);
        chip.anchorMin = new Vector2(0, 0.5f);
        chip.anchorMax = new Vector2(0, 0.5f);
        chip.pivot = new Vector2(0, 0.5f);
        chip.sizeDelta = new Vector2(320, 70);
        chip.anchoredPosition = new Vector2(160, 0);
        Image chipImage = Sliced(chip, "frame_card", 3f);
        Button chipButton = chip.gameObject.AddComponent<Button>();
        chipButton.targetGraphic = chipImage;
        Label(chip, "재료:", 22);
        chip.gameObject.SetActive(false);

        Button close = Place("Button_Close", header, new Vector2(1, 0.5f), Vector2.zero, 77);

        // 왼쪽 세로 등급 탭
        RectTransform tabs = NewRect("Tabs", panel);
        tabs.anchorMin = Vector2.zero;
        tabs.anchorMax = new Vector2(0, 1);
        tabs.pivot = new Vector2(0, 0.5f);
        tabs.offsetMin = new Vector2(54, 54);
        tabs.offsetMax = new Vector2(54 + 192, -132);
        VerticalLayoutGroup tabLayout = tabs.gameObject.AddComponent<VerticalLayoutGroup>();
        tabLayout.spacing = 13;
        tabLayout.childControlWidth = true;
        tabLayout.childControlHeight = false;
        tabLayout.childForceExpandWidth = true;
        tabLayout.childForceExpandHeight = false;

        // 오른쪽 2열 카드 목록. 보이는 영역(Viewport) 안에서 위아래로 스크롤된다.
        RectTransform viewport = NewRect("Viewport", panel);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(54 + 192 + 16, 54);
        viewport.offsetMax = new Vector2(-54, -132);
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
        grid.constraintCount = 2;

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
        so.FindProperty("cardFrame").objectReferenceValue = LoadSprite("frame_card");
        so.FindProperty("lessThan").objectReferenceValue = LoadSprite("symbol_lt");
        so.FindProperty("plus").objectReferenceValue = LoadSprite("symbol_plus");
        so.FindProperty("question").objectReferenceValue = LoadSprite("symbol_question");
        so.ApplyModifiedProperties();

        panel.gameObject.SetActive(false);
        return table;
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

        RectTransform panel = NewRect("Panel", window);
        panel.sizeDelta = new Vector2(900, 560);
        Sliced(panel, "frame_panel", 1.5f);

        TMP_Text title = ResultLine(panel, "Title", -70, 110, 72);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        TMP_Text message = ResultLine(panel, "Message", -200, 60, 40);
        TMP_Text stage = ResultLine(panel, "Stage", -280, 50, 32);
        stage.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);

        // 아래 버튼 두 개 (각 300, 간격 40): 왼쪽 메인 화면, 오른쪽 다시 하기
        Button home = TextButton("Button_Home", "메인 화면", panel, 300);
        Anchor((RectTransform)home.transform, new Vector2(0.5f, 0), new Vector2(-170, 70));
        Button retry = TextButton("Button_Retry", "다시 하기", panel, 300);
        Anchor((RectTransform)retry.transform, new Vector2(0.5f, 0), new Vector2(170, 70));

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

    // 직업 정보 (combine-preview.html "C 상단 카운터 자리", 1.6배). 카운터 줄과 같은 폭으로, 줄을 따라 움직인다.
    private static void BuildJobInfo(RectTransform counterRow, SerializedObject so)
    {
        RectTransform panel = NewRect("JobInfo", counterRow);
        panel.anchorMin = new Vector2(0, 1);
        panel.anchorMax = new Vector2(1, 1);
        panel.pivot = new Vector2(0.5f, 1);
        panel.sizeDelta = new Vector2(0, 122);
        panel.anchoredPosition = new Vector2(0, 7);
        // 카운터와 같은 패널. 모서리도 카운터와 같은 크기로 그린다 (원본 높이 207을 100으로 줄인 비율).
        Sliced(panel, "counter_panel", 2.07f);

        RectTransform portraitRect = InfoLine(panel, "Portrait", 38, 0, 83, 83);
        Image portrait = portraitRect.gameObject.AddComponent<Image>();
        portrait.preserveAspect = true;

        // 이름과 등급 꼬리표는 글자 길이만큼 이어 붙인다.
        RectTransform nameLine = InfoLine(panel, "NameLine", 159, 21, 400, 42);
        HorizontalLayoutGroup row = nameLine.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleLeft;
        row.spacing = 13;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        TMP_Text name = InfoText(nameLine, 32);
        name.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        RectTransform tagRect = NewRect("GradeTag", nameLine);
        Image tag = tagRect.gameObject.AddComponent<Image>();
        HorizontalLayoutGroup tagPadding = tagRect.gameObject.AddComponent<HorizontalLayoutGroup>();
        tagPadding.padding = new RectOffset(13, 13, 2, 2);
        tagPadding.childControlWidth = true;
        tagPadding.childControlHeight = true;
        tagPadding.childForceExpandWidth = false;
        tagPadding.childForceExpandHeight = false;
        TMP_Text grade = InfoText(tagRect, 21);
        grade.color = Color.white;

        TMP_Text role = InfoText(InfoLine(panel, "Role", 159, -21, 400, 34), 22);
        TMP_Text damage = InfoText(InfoLine(panel, "Damage", 440, 21, 340, 34), 22);
        TMP_Text speed = InfoText(InfoLine(panel, "Speed", 440, -21, 340, 34), 22);

        // 판매 가격: 글자 아래에 마나 결정 아이콘과 개수
        InfoText(InfoLine(panel, "PriceLabel", 800, 21, 200, 34), 22).text = "판매 가격";
        Image priceIcon = InfoLine(panel, "PriceIcon", 800, -21, 32, 32).gameObject.AddComponent<Image>();
        priceIcon.sprite = LoadSprite("icon_crystal");
        priceIcon.preserveAspect = true;
        TMP_Text price = InfoText(InfoLine(panel, "Price", 840, -21, 160, 34), 22);

        so.FindProperty("infoPanel").objectReferenceValue = panel.gameObject;
        so.FindProperty("infoPortrait").objectReferenceValue = portrait;
        so.FindProperty("infoName").objectReferenceValue = name;
        so.FindProperty("infoGradeTag").objectReferenceValue = tag;
        so.FindProperty("infoGrade").objectReferenceValue = grade;
        so.FindProperty("infoRole").objectReferenceValue = role;
        so.FindProperty("infoDamage").objectReferenceValue = damage;
        so.FindProperty("infoSpeed").objectReferenceValue = speed;
        so.FindProperty("infoPrice").objectReferenceValue = price;
        panel.gameObject.SetActive(false);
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
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        Button overlay = root.gameObject.AddComponent<Button>();
        overlay.targetGraphic = dim;
        overlay.transition = Selectable.Transition.None;

        RectTransform sign = NewRect("Sign", root);
        sign.sizeDelta = new Vector2(832, 224);
        sign.gameObject.AddComponent<Image>().sprite = LoadSprite("boss_name_banner");
        TMP_Text title = Label(sign, "일시정지", 64);
        title.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        RectTransform hint = NewRect("Hint", root);
        hint.sizeDelta = new Vector2(900, 60);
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
        Image dim = dimRect.gameObject.AddComponent<Image>();
        dim.color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        Button overlay = dimRect.gameObject.AddComponent<Button>();
        overlay.targetGraphic = dim;
        overlay.transition = Selectable.Transition.None;

        RectTransform panel = NewRect("Panel", window);
        panel.sizeDelta = new Vector2(700, 400);
        Sliced(panel, "frame_panel", 1.5f);

        TMP_Text title = ResultLine(panel, "Title", -60, 90, 56);
        title.text = "설정";
        title.color = new Color32(0xff, 0xe2, 0xa8, 0xff);
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        Button close = Place("Button_Close", panel, new Vector2(1, 1), new Vector2(-40, -40), 77);

        Button home = TextButton("Button_Home", "메인 화면으로", panel, 360);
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

    // 9칸 나눔 액자를 부모 크기에 맞춰 깐다. multiplier가 클수록 모서리가 작게 그려진다.
    private static Image Sliced(RectTransform rt, string sprite, float multiplier)
    {
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = LoadSprite(sprite);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = multiplier;
        return image;
    }

    private static RectTransform Counter(string prefab, RectTransform parent)
    {
        RectTransform rt = Instantiate(prefab, parent);
        FitHeight(rt, 100);
        return rt;
    }

    private static Button Place(string prefab, RectTransform parent, Vector2 corner, Vector2 offset, float height)
    {
        RectTransform rt = Instantiate(prefab, parent);
        FitHeight(rt, height);
        Anchor(rt, corner, offset);
        return rt.GetComponent<Button>();
    }

    // 소환 버튼: Button_StoneIcon 프리팹(돌 테두리 + 아이콘 + 글자)에 차원문 아이콘과 "소환". 304×102.
    private static Button SummonButton(RectTransform parent)
    {
        RectTransform rt = Instantiate("Button_StoneIcon", parent);
        rt.name = "Button_Summon";
        rt.Find("Icon").GetComponent<Image>().sprite = LoadSprite("icon_summon");
        rt.GetComponentInChildren<TMP_Text>().text = "소환";
        Size(rt, 304f);
        return rt.GetComponent<Button>();
    }

    // 글자 버튼: Button_Stone 프리팹(돌 테두리 + 글자). 이름·글자·폭만 바꿔 깐다. 높이 102.
    private static Button TextButton(string name, string label, RectTransform parent, float width)
    {
        RectTransform rt = Instantiate("Button_Stone", parent);
        rt.name = name;
        rt.GetComponentInChildren<TMP_Text>().text = label;
        Size(rt, width);
        return rt.GetComponent<Button>();
    }

    // 버튼 줄(HorizontalLayoutGroup) 안에서 쓸 폭·높이
    private static void Size(RectTransform rt, float width)
    {
        rt.sizeDelta = new Vector2(width, 102f);
        LayoutElement size = rt.gameObject.AddComponent<LayoutElement>();
        size.preferredWidth = width;
        size.preferredHeight = 102f;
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
