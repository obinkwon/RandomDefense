using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 홈 화면(Title.unity)을 만든다. 다시 실행하면 덮어쓴다.
// 세로형 (기준 720×1560 = Design/Preview/title-preview.html × 1.6).
// 배경 일러스트(Art/Sprites/Title/title_bg)를 화면에 꽉 채우고, 위에 로고, 아래 어두운 땅 위에 "입장하기" 글자, 오른쪽 위에 재생 아이콘과 "스토리 다시보기" 글자.
// 그 위를 첫 실행용 오프닝 스토리 화면(Art/Sprites/Story/story_1~4, 미리보기 story-preview.html × 1.6)이 덮는다.
public static class TitleSetup
{
    private const string ScenePath = "Assets/Scenes/Title.unity";
    private const int StoryCutCount = 4;
    private const string FontPath = "Assets/Fonts/NotoSansKR-Regular SDF.asset";

    [MenuItem("RandomDefense/타이틀 씬 만들기")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        UiPrefabBuilder.Build();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RectTransform root = NewCanvas();
        AddBackground(root);

        // 로고·버튼은 안전 영역(노치·펀치홀·홈 바를 뺀 곳) 안에 둔다. 배경과 검은 화면은 화면 전체.
        // 노치가 있으면 로고는 그만큼 내려오고 버튼은 홈 바 위로 올라간다 (SafeArea).
        RectTransform safe = NewRect("SafeArea", root);
        safe.gameObject.AddComponent<SafeArea>();

        // 로고: 안전 영역 위쪽 가운데, 배경의 탑(위에서 약 280부터)을 가리지 않게 하늘 안에만
        Image logo = Pic("Title/title_logo", safe);
        RectTransform logoRect = logo.rectTransform;
        logoRect.anchorMin = logoRect.anchorMax = new Vector2(0.5f, 1f);
        logoRect.pivot = new Vector2(0.5f, 1f);
        logoRect.sizeDelta = new Vector2(290, 236);
        logoRect.anchoredPosition = new Vector2(0, -36);

        // 입장하기: 아래 어두운 땅 위 글자 (안전 영역 아래에서 글자 가운데까지 150). 누르면 메인화면으로 간다 (LobbySetup). 깜박임은 TitleScreen.
        Button enter = TextButton("Button_Enter", safe, 48, "입장하기");
        RectTransform enterRect = (RectTransform)enter.transform;
        enterRect.anchorMin = enterRect.anchorMax = new Vector2(0.5f, 0f);
        enterRect.sizeDelta = new Vector2(400, 112);
        enterRect.anchoredPosition = new Vector2(0, 150);

        // 스토리 다시보기: 안전 영역 오른쪽 위. 재생 아이콘 아래 두 줄 글자, 전체(120×120)가 누르는 곳. 설정은 메인화면에 있다.
        Button replay = TextButton("Button_ReplayStory", safe, 22, "스토리\n다시보기");
        RectTransform replayRect = (RectTransform)replay.transform;
        replayRect.sizeDelta = new Vector2(120, 120);
        Anchor(replayRect, new Vector2(1, 1), new Vector2(-13, -10));
        replay.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Bottom;
        Image play = Pic("UI/icon_play", replayRect);
        play.rectTransform.sizeDelta = new Vector2(48, 48);
        Anchor(play.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -4));

        // 오프닝 스토리 (첫 실행만 켜진다, TitleScreen). 타이틀 위·검은 판 아래.
        StoryParts story = BuildStory(root);

        // 처음엔 검은 화면에서 밝아진다 (TitleScreen)
        CanvasGroup fade = AddFade(root);

        // 배경음은 TitleScreen이 타이틀이 보일 때 튼다 (스토리 중에는 안 나옴)
        AudioSource bgm = root.gameObject.AddComponent<AudioSource>();
        bgm.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_title.ogg");
        bgm.loop = true;
        bgm.playOnAwake = false;

        TitleScreen screen = root.gameObject.AddComponent<TitleScreen>();
        SerializedObject so = new SerializedObject(screen);
        so.FindProperty("startButton").objectReferenceValue = enter;
        so.FindProperty("startBlink").objectReferenceValue = enter.gameObject.AddComponent<CanvasGroup>();
        so.FindProperty("fade").objectReferenceValue = fade;
        so.FindProperty("bgm").objectReferenceValue = bgm;
        so.FindProperty("storyPanel").objectReferenceValue = story.panel;
        so.FindProperty("storyCut").objectReferenceValue = story.cut;
        so.FindProperty("storyImage").objectReferenceValue = story.image;
        so.FindProperty("storyText").objectReferenceValue = story.text;
        so.FindProperty("storyPage").objectReferenceValue = story.page;
        so.FindProperty("skipButton").objectReferenceValue = story.skip;
        SetArray(so.FindProperty("storyCuts"), story.cuts);
        so.FindProperty("replayStoryButton").objectReferenceValue = replay;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuild(ScenePath, 0); // 게임을 켜면 홈 화면부터
        Debug.Log($"타이틀 씬을 {ScenePath}에 만들었습니다.");
    }

    // 720×1560 기준 캔버스와 어두운 카메라 배경. 메인화면(LobbySetup)도 같이 쓴다.
    internal static RectTransform NewCanvas()
    {
        Camera.main.backgroundColor = new Color(0.04f, 0.04f, 0.06f);

        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720, 1560);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return (RectTransform)canvasObject.transform;
    }

    // 배경: 비율을 지키며 화면을 꽉 채운다 (남는 쪽은 잘린다).
    private static void AddBackground(RectTransform root)
    {
        Image background = Pic("Title/title_bg", root);
        background.preserveAspect = false;
        Stretch(background.rectTransform);
        AspectRatioFitter fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (background.sprite != null)
            fitter.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;
    }

    // 일반 메시지 자리: 게임 중 메시지와 같은 GameMessage.
    internal static void AddMessage(RectTransform safe)
    {
        RectTransform message = NewRect("Message", safe);
        SerializedObject so = new SerializedObject(message.gameObject.AddComponent<GameMessage>());
        so.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 맨 위를 덮는 검은 판. 처음엔 다 가린 채로 두고 화면 스크립트가 밝힌다.
    internal static CanvasGroup AddFade(RectTransform root)
    {
        Image black = NewImage("Fade", root);
        Stretch(black.rectTransform);
        black.color = Color.black;
        CanvasGroup fade = black.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 1f;
        return fade;
    }

    internal struct SettingsParts
    {
        public GameObject window;
        public Button close;
        public Button overlay;
    }

    // 설정 창: 어두운 막 + frame_panel 640×520, 제목 "설정", 오른쪽 위 닫기, 배경음·효과음 슬라이더, 이펙트 ON/OFF.
    // 게임 중 설정 창(HudSetup.BuildSettings)과 같은 모양이고, 아래 버튼이 없어 높이만 낮다. 메인화면(LobbySetup)이 쓴다. 처음엔 꺼 둔다.
    internal static SettingsParts BuildSettings(RectTransform root)
    {
        SettingsParts parts = new SettingsParts();

        RectTransform window = NewRect("Settings", root);
        // 막은 창(Panel)과 형제로 둔다. 창의 부모에 버튼을 달면 창을 눌러도 닫혀 버린다.
        Image dim = NewImage("Dim", window);
        Stretch(dim.rectTransform);
        dim.color = new Color(10 / 255f, 8 / 255f, 6 / 255f, 0.7f);
        dim.raycastTarget = true;
        parts.overlay = dim.gameObject.AddComponent<Button>();
        parts.overlay.targetGraphic = dim;
        parts.overlay.transition = Selectable.Transition.None;

        Image panel = NewImage("Panel", window);
        panel.raycastTarget = true;
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(640, 520);
        panel.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/UI/frame_panel.png");
        panel.type = Image.Type.Tiled;
        panel.pixelsPerUnitMultiplier = 1f / 3.2f;

        TMP_Text title = NewText("Title", panelRect, 56, new Color32(0xff, 0xe2, 0xa8, 0xff));
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.pivot = new Vector2(0.5f, 1);
        titleRect.sizeDelta = new Vector2(-120, 90);
        titleRect.anchoredPosition = new Vector2(0, -60);
        title.text = "설정";
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);

        RectTransform close = Instantiate("Button_Close", panelRect);
        FitHeight(close, 77);
        Anchor(close, new Vector2(1, 1), new Vector2(-40, -40));
        parts.close = close.GetComponent<Button>();

        HudSetup.SettingRows(panelRect);

        parts.window = window.gameObject;
        window.gameObject.SetActive(false);
        return parts;
    }

    internal static RectTransform Instantiate(string prefab, RectTransform parent)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/" + prefab + ".prefab");
        return (RectTransform)((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
    }

    // corner 모서리에 붙이고, 그 모서리 기준으로 offset만큼 띄운다.
    internal static void Anchor(RectTransform rt, Vector2 corner, Vector2 offset)
    {
        rt.anchorMin = corner;
        rt.anchorMax = corner;
        rt.pivot = corner;
        rt.anchoredPosition = offset;
    }

    internal static void FitHeight(RectTransform rt, float height)
    {
        Vector2 size = rt.sizeDelta;
        rt.sizeDelta = new Vector2(size.x * height / size.y, height);
    }

    private struct StoryParts
    {
        public Button panel;
        public CanvasGroup cut;
        public Image image;
        public TMP_Text text;
        public TMP_Text page;
        public Button skip;
        public Sprite[] cuts;
    }

    // 검은 화면 가운데보다 조금 위에 정사각 컷 그림(720×720), 그 아래 내레이션,
    // 안전 영역 오른쪽 위에 건너뛰기, 아래에 쪽 번호와 안내. 화면 아무 데나 누르면 다음 컷.
    private static StoryParts BuildStory(RectTransform root)
    {
        StoryParts parts = new StoryParts();

        Image panel = NewImage("Story", root);
        Stretch(panel.rectTransform);
        panel.color = Color.black;
        panel.raycastTarget = true;
        parts.panel = panel.gameObject.AddComponent<Button>();
        parts.panel.transition = Selectable.Transition.None;
        Navigation none = new Navigation { mode = Navigation.Mode.None };
        parts.panel.navigation = none;

        RectTransform cut = NewRect("Cut", panel.rectTransform);
        parts.cut = cut.gameObject.AddComponent<CanvasGroup>();
        parts.cut.blocksRaycasts = false;

        // 컷 그림: 화면 가운데에서 90 위, 가로 꽉 채움
        parts.image = NewImage("CutImage", cut);
        RectTransform imageRect = parts.image.rectTransform;
        imageRect.anchorMin = imageRect.anchorMax = new Vector2(0.5f, 0.5f);
        imageRect.sizeDelta = new Vector2(720, 720);
        imageRect.anchoredPosition = new Vector2(0, 90);
        parts.image.preserveAspect = true;

        // 내레이션: 그림 아래 40 띄우고 위 정렬
        parts.text = NewText("Narration", cut, 34, new Color32(0xf3, 0xe6, 0xd0, 0xff));
        RectTransform textRect = parts.text.rectTransform;
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.sizeDelta = new Vector2(640, 260);
        textRect.anchoredPosition = new Vector2(0, 90 - 360 - 40);
        parts.text.alignment = TextAlignmentOptions.Top;
        parts.text.lineSpacing = 10f;

        RectTransform safe = NewRect("StorySafeArea", panel.rectTransform);
        safe.gameObject.AddComponent<SafeArea>();

        // 건너뛰기: 안전 영역 오른쪽 위. 돌 테두리 없이 글자만 (누르는 칸은 170×84).
        parts.skip = TextButton("Button_Skip", safe, 30, "건너뛰기");
        RectTransform skip = (RectTransform)parts.skip.transform;
        skip.sizeDelta = new Vector2(170, 84);
        Anchor(skip, new Vector2(1f, 1f), new Vector2(-24, -24));

        // 쪽 번호·안내: 안전 영역 아래에서 60
        parts.page = NewText("Page", safe, 24, new Color32(0xd9, 0xc7, 0xa8, 0xff));
        RectTransform pageRect = parts.page.rectTransform;
        pageRect.anchorMin = pageRect.anchorMax = new Vector2(0.5f, 0f);
        pageRect.sizeDelta = new Vector2(400, 40);
        pageRect.anchoredPosition = new Vector2(0, 60);
        parts.page.text = "1 / 4";
        TMP_Text hint = NewText("Hint", safe, 22, new Color32(0x8a, 0x80, 0x72, 0xff));
        RectTransform hintRect = hint.rectTransform;
        hintRect.anchorMin = hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.sizeDelta = new Vector2(400, 36);
        hintRect.anchoredPosition = new Vector2(0, 24);
        hint.text = "화면을 누르면 다음";

        parts.cuts = new Sprite[StoryCutCount];
        for (int i = 0; i < StoryCutCount; i++)
        {
            string path = "Assets/Art/Sprites/Story/story_" + (i + 1) + ".png";
            parts.cuts[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (parts.cuts[i] == null)
                Debug.LogWarning("그림 없음: " + path);
        }
        parts.image.sprite = parts.cuts[0];
        return parts;
    }

    // 돌 테두리 없이 글자만 있는 버튼. 글자 칸 전체가 누르는 곳이라 크기·자리는 부른 쪽이 정한다.
    private static Button TextButton(string name, RectTransform parent, float fontSize, string label)
    {
        TMP_Text text = NewText(name, parent, fontSize, new Color32(0xf3, 0xe6, 0xd0, 0xff));
        text.text = label;
        text.fontStyle = FontStyles.Bold;
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.raycastTarget = true;
        Button button = text.gameObject.AddComponent<Button>();
        button.targetGraphic = text;
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        button.colors = colors;
        return button;
    }

    internal static TMP_Text NewText(string name, RectTransform parent, float size, Color color)
    {
        TextMeshProUGUI text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    // 빌드 목록의 index번째에 둔다 (0이 게임을 켤 때 나오는 씬).
    internal static void AddToBuild(string path, int index)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        scenes.Insert(Mathf.Min(index, scenes.Count), new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // Button_Stone 프리팹을 놓고 크기·자리·글자를 바꾼다.
    internal static RectTransform StoneButton(string name, RectTransform parent, Vector2 size, Vector2 position, string label)
    {
        RectTransform button = (RectTransform)((GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Button_Stone.prefab"), parent)).transform;
        // 프리팹 연결을 풀어야 크기·글자 바꾼 값이 씬에 그대로 저장된다.
        PrefabUtility.UnpackPrefabInstance(button.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        button.name = name;
        // 안전 영역 아래 가운데 기준 (position.y = 안전 영역 아래에서 버튼 가운데까지)
        button.anchorMin = button.anchorMax = new Vector2(0.5f, 0f);
        button.pivot = new Vector2(0.5f, 0.5f);
        button.sizeDelta = size;
        button.anchoredPosition = position;
        button.GetComponentInChildren<TMP_Text>().text = label;
        return button;
    }

    internal static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // Art/Sprites 기준 경로의 그림. 크기·자리는 부른 쪽이 정한다.
    internal static Image Pic(string path, RectTransform parent)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/" + path + ".png");
        if (sprite == null)
            Debug.LogWarning("그림 없음: " + path);
        Image image = NewImage(System.IO.Path.GetFileName(path), parent);
        image.sprite = sprite;
        image.preserveAspect = true;
        return image;
    }

    internal static Image NewImage(string name, RectTransform parent)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        return image;
    }

    internal static RectTransform NewRect(string name, RectTransform parent)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Stretch(rt);
        return rt;
    }

    internal static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
