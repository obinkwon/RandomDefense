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
public static class LobbySetup
{
    private const string ScenePath = "Assets/Scenes/Lobby.unity";
    // Assets/Data/Stages의 난이도 파일 이름. 이 순서로 놓는다.
    private static readonly string[] DifficultyNames = { "Easy", "Normal", "Hard" };

    private const float Side = 13f;    // 화면 좌우 여백
    private const float Pad = 36f;     // 액자 안쪽 여백
    private const float RowHeight = 104f, RowGap = 8f;
    private static readonly Vector2 BackgroundSize = new Vector2(1072, 2000);

    private static readonly Color TextColor = new Color32(0xf3, 0xe6, 0xd0, 0xff);
    private static readonly Color HeadColor = new Color32(0xff, 0xe2, 0xa8, 0xff);
    private static readonly Color SubColor = new Color32(0xd9, 0xc7, 0xa8, 0xff);

    [MenuItem("RandomDefense/메인화면 씬 만들기")]
    public static void Build()
    {
        DifficultyData[] difficulties = DifficultyNames
            .Select(n => AssetDatabase.LoadAssetAtPath<DifficultyData>("Assets/Data/Stages/" + n + ".asset"))
            .ToArray();
        if (difficulties.Any(d => d == null))
        {
            Debug.LogError("Assets/Data/Stages에서 난이도 데이터를 찾지 못해 메인화면 씬을 만들지 않았습니다.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        UiPrefabBuilder.Build();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RectTransform root = TitleSetup.NewCanvas();
        SerializedObject background = new SerializedObject(AddBackground(root));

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

        SerializedObject so = new SerializedObject(root.gameObject.AddComponent<LobbyScreen>());
        TitleSetup.SetArray(so.FindProperty("difficulties"), difficulties);
        so.FindProperty("difficultyOutside").objectReferenceValue = outsideButton;

        background.FindProperty("gateButton").objectReferenceValue = BuildTop(so, safe);
        background.ApplyModifiedPropertiesWithoutUndo();
        BuildStart(so, safe, difficulties);
        BuildSettings(so, safe, root);
        BuildModeWindow(so, root);
        BuildAchievementWindow(so, root);
        BuildRecordWindow(so, root);
        BuildNicknameWindow(so, root);

        // 안내 글자는 창보다 위에 떠야 해서 안전 영역을 하나 더 둔다.
        RectTransform messageArea = TitleSetup.NewRect("MessageArea", root);
        messageArea.gameObject.AddComponent<SafeArea>();
        TitleSetup.AddMessage(messageArea);
        so.FindProperty("fade").objectReferenceValue = TitleSetup.AddFade(root);
        so.ApplyModifiedPropertiesWithoutUndo();

        TMP_FontAsset font = root.GetComponentInChildren<TMP_Text>().font;
        if (!font.HasCharacter('★', false, true) || !font.HasCharacter('☆', false, true))
            Debug.LogWarning("글꼴에 별(★☆) 글자가 없어 네모로 보일 수 있습니다: " + font.name);

        EditorSceneManager.SaveScene(scene, ScenePath);
        TitleSetup.AddToBuild(ScenePath, 1); // 홈 화면 다음
        Debug.Log($"메인화면 씬을 {ScenePath}에 만들었습니다.");
    }

    // 배경: 해 진 야영지 (1072×2000, Design/LOBBY_BACKGROUND.md). 비율을 지키며 화면을 꽉 채운다 (남는 쪽은 잘린다).
    // 뒤에서부터 하늘 → 구름 → 땅(소환술사 포함) → 천막 등불 불빛 → 소환문 → 모닥불. 움직임은 LobbyBackground.
    // 노치가 있으면 LobbyBackground가 BackgroundArea를 그만큼 내린다. 드러나는 위쪽은 _top 그림(200)이 채운다.
    private static LobbyBackground AddBackground(RectTransform root)
    {
        RectTransform area = TitleSetup.NewRect("BackgroundArea", root);
        RectTransform background = TitleSetup.NewRect("Background", area);
        AspectRatioFitter fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = BackgroundSize.x / BackgroundSize.y;
        // 매 프레임 바뀌는 배경 때문에 버튼·글자까지 다시 그리지 않게 캔버스를 나눈다.
        background.gameObject.AddComponent<Canvas>();

        AddLayer("lobby_bg_night_top", background, new Rect(0, -200, BackgroundSize.x, 200));
        AddLayer("lobby_bg_night_sky", background, new Rect(Vector2.zero, BackgroundSize));
        // 구름 그림(960)은 배경보다 좁아서 가로로 이어 붙인다. 처음엔 110만큼 오른쪽.
        RawImage cloud = AddSheet("lobby_bg_night_cloud", background, new Rect(0, 36, BackgroundSize.x, 256));
        cloud.uvRect = new Rect(-110f / 960f, 0f, BackgroundSize.x / 960f, 1f);
        AddLayer("lobby_bg_night_land", background, new Rect(Vector2.zero, BackgroundSize));
        Image lantern = AddLayer("lobby_bg_night_lantern_glow", background, new Rect(60, 440, 270, 300));
        lantern.color = new Color(1f, 1f, 1f, 0.25f);
        RawImage portal = AddSheet("lobby_bg_night_portal_move", background, new Rect(716, 366, 176, 288));
        RawImage flame = AddSheet("lobby_bg_night_flame_move", background, new Rect(426, 572, 128, 128));

        LobbyBackground motion = background.gameObject.AddComponent<LobbyBackground>();
        SerializedObject so = new SerializedObject(motion);
        so.FindProperty("area").objectReferenceValue = area;
        so.FindProperty("gateOffset").floatValue = (804f - BackgroundSize.x * 0.5f) / BackgroundSize.x; // 소환문 가운데 x 804
        so.FindProperty("screenMargin").floatValue = Side;
        so.FindProperty("cloud").objectReferenceValue = cloud;
        so.FindProperty("lantern").objectReferenceValue = lantern;
        SetSheet(so.FindProperty("portal"), portal, 8, 4, 0.15f);
        SetSheet(so.FindProperty("flame"), flame, 8, 1, 0.12f);
        so.ApplyModifiedPropertiesWithoutUndo();
        return motion;
    }

    // 칸을 나눠 그린 움직임 그림. 씬에서는 첫 장이 보인다.
    private static void SetSheet(SerializedProperty sheet, RawImage image, int columns, int rows, float frameTime)
    {
        image.uvRect = new Rect(0f, 1f - 1f / rows, 1f / columns, 1f / rows);
        sheet.FindPropertyRelative("image").objectReferenceValue = image;
        sheet.FindPropertyRelative("columns").intValue = columns;
        sheet.FindPropertyRelative("rows").intValue = rows;
        sheet.FindPropertyRelative("frameTime").floatValue = frameTime;
    }

    // 그림의 일부만 보여 주는 층 (구름, 움직임 그림)
    private static RawImage AddSheet(string texture, RectTransform background, Rect area)
    {
        RawImage image = TitleSetup.NewRect(texture, background).gameObject.AddComponent<RawImage>();
        image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/Title/" + texture + ".png");
        if (image.texture == null)
            Debug.LogWarning("그림 없음: Title/" + texture);
        image.raycastTarget = false;
        Place(image.rectTransform, area);
        return image;
    }

    private static Image AddLayer(string sprite, RectTransform background, Rect area)
    {
        Image image = TitleSetup.Pic("Title/" + sprite, background);
        image.preserveAspect = false;
        Place(image.rectTransform, area);
        return image;
    }

    // area: 배경 그림 왼쪽 위 기준 픽셀 자리. 배경 크기에 대한 비율로 붙여서 화면이 달라도 같은 자리에 온다.
    private static void Place(RectTransform rt, Rect area)
    {
        rt.anchorMin = new Vector2(area.xMin / BackgroundSize.x, 1f - area.yMax / BackgroundSize.y);
        rt.anchorMax = new Vector2(area.xMax / BackgroundSize.x, 1f - area.yMin / BackgroundSize.y);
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
        text.alignment = TextAlignmentOptions.MidlineLeft;
        so.FindProperty("profileText").objectReferenceValue = text;

        TMP_Text change = TitleSetup.NewText("Change", profile.rectTransform, 19, SubColor);
        change.rectTransform.sizeDelta = new Vector2(50, 40);
        TitleSetup.Anchor(change.rectTransform, new Vector2(1, 0.5f), new Vector2(-26, 0));
        change.alignment = TextAlignmentOptions.MidlineRight;
        change.text = "변경";

        // 모드 변경: 배경의 소환문 위. 가로 자리는 LobbyBackground가 소환문에 맞춘다
        RectTransform mode = TitleSetup.StoneButton("Button_Mode", safe, new Vector2(180, 80), Vector2.zero, "모드 변경");
        mode.anchorMin = mode.anchorMax = mode.pivot = new Vector2(0.5f, 1f);
        mode.anchoredPosition = new Vector2(209, -165);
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
            string label = LobbyScreen.ModeNames[i] + (i == 0 ? "" : "\n<size=20>준비 중</size>");
            modes[i] = PanelButton("Button_Mode" + i, panel, new Vector2(306, 110),
                new Vector2(Pad + i % 2 * 316, 130 + i / 2 * 120), label, 32);
        }
        TitleSetup.SetArray(so.FindProperty("modeButtons"), modes);
    }

    // 게임 시작 (아래 가운데). 게임 시작을 누르면 같은 줄에 난이도 3개가 대신 나온다 (LobbyScreen).
    private static void BuildStart(SerializedObject so, RectTransform safe, DifficultyData[] difficulties)
    {
        RectTransform start = TitleSetup.StoneButton("Button_Start", safe, new Vector2(400, 112), new Vector2(0, 200), "게임 시작");
        start.GetComponentInChildren<TMP_Text>().fontSize = 40;
        so.FindProperty("startButton").objectReferenceValue = start.GetComponent<Button>();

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

        GameObject field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        field.name = "Input";
        field.transform.SetParent(panel, false);
        TopLine((RectTransform)field.transform, 164, 84, 60);
        field.GetComponent<Image>().color = new Color32(0x1d, 0x14, 0x0d, 0xff);

        TMP_InputField input = field.GetComponent<TMP_InputField>();
        input.fontAsset = hint.font;
        input.pointSize = 34;
        input.characterLimit = PlayerProfile.MaxLength;
        input.richText = false;
        input.customCaretColor = true;
        input.caretColor = HeadColor;
        input.caretWidth = 3;
        input.textComponent.color = TextColor;
        input.textComponent.alignment = TextAlignmentOptions.Center;
        TMP_Text placeholder = input.placeholder.GetComponent<TMP_Text>();
        placeholder.text = "닉네임";
        placeholder.color = new Color32(0x8a, 0x80, 0x72, 0xff);
        placeholder.fontStyle = FontStyles.Normal;
        placeholder.alignment = TextAlignmentOptions.Center;
        so.FindProperty("nicknameInput").objectReferenceValue = input;

        RectTransform save = TitleSetup.StoneButton("Button_Save", panel, new Vector2(260, 90), new Vector2(0, 85), "저장");
        so.FindProperty("nicknameSave").objectReferenceValue = save.GetComponent<Button>();
    }

    // 어두운 막(누르면 닫힘) + 가운데 액자 + 제목 + 오른쪽 위 닫기. 돌려주는 것은 액자.
    private static RectTransform BuildWindow(SerializedObject so, string field, RectTransform root, string title, Vector2 size)
    {
        RectTransform window = TitleSetup.NewRect(field, root);
        // 막은 액자와 형제로 둔다. 액자의 부모에 버튼을 달면 창을 눌러도 닫혀 버린다.
        Image dim = TitleSetup.NewImage("Dim", window);
        TitleSetup.Stretch(dim.rectTransform);
        dim.color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        dim.raycastTarget = true;
        Button overlay = dim.gameObject.AddComponent<Button>();
        overlay.targetGraphic = dim;
        overlay.transition = Selectable.Transition.None;

        RectTransform panel = Frame("Panel", window, 3.2f).rectTransform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = size;

        TMP_Text text = TitleSetup.NewText("Title", panel, 44, HeadColor);
        TopLine(text.rectTransform, 40, 70, 120);
        text.text = title;
        text.fontStyle = FontStyles.Bold;
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        RectTransform close = TitleSetup.Instantiate("Button_Close", panel);
        TitleSetup.FitHeight(close, 77);
        TitleSetup.Anchor(close, new Vector2(1, 1), new Vector2(-36, -36));

        SerializedProperty property = so.FindProperty(field);
        property.FindPropertyRelative("root").objectReferenceValue = window.gameObject;
        property.FindPropertyRelative("overlay").objectReferenceValue = overlay;
        property.FindPropertyRelative("close").objectReferenceValue = close.GetComponent<Button>();
        window.gameObject.SetActive(false);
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
