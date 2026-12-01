using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 홈 화면(Title.unity)을 만든다. 다시 실행하면 덮어쓴다.
// 그림은 Planning/04_스토리.md 오프닝 장면에서 골랐다: 무너진 균열의 탑과 균열에서 나오는 몬스터(오른쪽),
// 봉인석을 들고 도망치는 고블린, 소환진 위의 직업자(왼쪽). 모두 이미 있는 스프라이트만 쓴다.
public static class TitleSetup
{
    private const string ScenePath = "Assets/Scenes/Title.unity";
    private const string FontPath = "Assets/Fonts/NotoSansKR-Regular SDF.asset";
    private const float Cell = 160f;

    [MenuItem("RandomDefense/타이틀 씬 만들기")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        UiPrefabBuilder.Build();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera.main.backgroundColor = new Color(0.08f, 0.07f, 0.06f);

        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform root = (RectTransform)canvasObject.transform;

        // 바닥: 풀 타일 3종을 화면 넘치게 깐다 (어느 비율이든 가장자리가 비지 않게 가로 14칸 × 세로 9칸).
        RectTransform ground = NewRect("Ground", root);
        string[] grass = { "grass_1", "grass_2", "grass_3" };
        Random.State saved = Random.state;
        Random.InitState(7);
        for (int y = -4; y <= 4; y++)
        for (int x = -7; x <= 6; x++)
        {
            Image tile = Pic("Maps/Tiles/" + grass[Random.Range(0, 3)], ground, new Vector2((x + 0.5f) * Cell, y * Cell), 0f);
            tile.rectTransform.sizeDelta = new Vector2(Cell, Cell);
        }
        Random.state = saved;

        // 타일 그림은 풀 배경이 들어 있어서 풀 칸에 딱 맞게 올린다 (칸 가운데 x = ±80+160n, y = 160n).
        // 길: 왼쪽 소환진에서 오른쪽 균열까지
        for (int x = -400; x <= 400; x += 160)
            Tile("path_vertical", ground, new Vector2(x, -320), 1).rectTransform.localEulerAngles = new Vector3(0, 0, 90);
        Tile("tree", ground, new Vector2(-880, 320), 1);
        Tile("bush", ground, new Vector2(-880, -160), 1);
        Tile("dead_tree", ground, new Vector2(880, 320), 1);
        Tile("rubble_1", ground, new Vector2(240, -160), 1);
        Tile("rubble_2", ground, new Vector2(880, -160), 1);

        // 오른쪽: 무너진 탑, 균열(2×2칸), 쏟아지는 몬스터
        Tile("rift", ground, new Vector2(640, -320), 2);
        Pic("Maps/Objects/tower", ground, new Vector2(560, 80), 2.2f);
        Pic("Enemy/goblin_chief_idle", ground, new Vector2(860, -300), 1.4f);
        Pic("Enemy/slime_king_idle", ground, new Vector2(740, -430), 1.6f);
        Pic("Enemy/slime_idle", ground, new Vector2(480, -450), 1.4f);
        Pic("Enemy/goblin_idle", ground, new Vector2(360, -300), 1.4f);

        // 탑을 무너뜨린 범인: 봉인석을 들고 도망치는 고블린
        Pic("Enemy/goblin_idle", ground, new Vector2(120, -60), 1.2f).rectTransform.localScale = new Vector3(-1, 1, 1);
        Pic("UI/icon_crystal", ground, new Vector2(130, 20), 0f).rectTransform.sizeDelta = new Vector2(56, 56);

        // 왼쪽: 소환진(2×2칸) 위의 직업자
        Tile("summon_circle", ground, new Vector2(-640, -320), 2);
        Pic("Units/swordsman_idle", ground, new Vector2(-700, -280), 1.6f);
        Pic("Units/archer_idle", ground, new Vector2(-580, -280), 1.6f).rectTransform.localScale = new Vector3(-1, 1, 1);

        // 글자가 잘 보이게 위쪽을 살짝 어둡게
        Image shade = NewImage("Shade", root);
        Stretch(shade.rectTransform);
        shade.color = new Color(0.05f, 0.03f, 0.02f, 0.3f);

        // 제목 현판
        Image banner = Pic("UI/boss_name_banner", root, new Vector2(0, 300), 0f);
        banner.rectTransform.sizeDelta = new Vector2(1040, 280);
        TMP_Text title = Text("Title", banner.rectTransform, "랜덤 직업 디펜스", 84, new Color(1f, 0.886f, 0.659f));
        Stretch(title.rectTransform);
        TMP_Text sub = Text("Subtitle", root, "오늘도 몬스터가 몰려온다. 차원문을 열 시간이다.", 36, new Color(0.953f, 0.902f, 0.816f));
        sub.rectTransform.sizeDelta = new Vector2(1400, 60);
        sub.rectTransform.anchoredPosition = new Vector2(0, 130);

        // 시작 버튼
        RectTransform start = (RectTransform)((GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Button_Stone.prefab"), root)).transform;
        // 프리팹 연결을 풀어야 크기·글자 바꾼 값이 씬에 그대로 저장된다.
        PrefabUtility.UnpackPrefabInstance(start.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        start.name = "Button_Start";
        start.sizeDelta = new Vector2(400, 112);
        start.anchoredPosition = new Vector2(0, -60);
        start.GetComponentInChildren<TMP_Text>().text = "게임 시작";

        // 처음엔 검은 화면에서 밝아진다 (TitleScreen)
        Image black = NewImage("Fade", root);
        Stretch(black.rectTransform);
        black.color = Color.black;
        CanvasGroup fade = black.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 1f;

        TitleScreen screen = canvasObject.AddComponent<TitleScreen>();
        SerializedObject so = new SerializedObject(screen);
        so.FindProperty("startButton").objectReferenceValue = start.GetComponent<Button>();
        so.FindProperty("fade").objectReferenceValue = fade;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildFirst(ScenePath);
        Debug.Log($"타이틀 씬을 {ScenePath}에 만들었습니다.");
    }

    // 빌드 목록 맨 앞에 둔다 (게임을 켜면 홈 화면부터).
    private static void AddToBuildFirst(string path)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // Art/Sprites 기준 경로의 그림을 원래 크기 × scale로 둔다. scale 0이면 크기는 부른 쪽이 정한다.
    private static Image Pic(string path, RectTransform parent, Vector2 position, float scale)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/" + path + ".png");
        if (sprite == null)
            Debug.LogWarning("그림 없음: " + path);
        Image image = NewImage(System.IO.Path.GetFileName(path), parent);
        image.sprite = sprite;
        image.preserveAspect = true;
        if (sprite != null && scale > 0f)
            image.rectTransform.sizeDelta = sprite.rect.size * scale;
        image.rectTransform.anchoredPosition = position;
        return image;
    }

    // Maps/Tiles 그림을 cells × cells 칸 크기로 둔다.
    private static Image Tile(string name, RectTransform parent, Vector2 center, int cells)
    {
        Image image = Pic("Maps/Tiles/" + name, parent, center, 0f);
        image.rectTransform.sizeDelta = new Vector2(Cell, Cell) * cells;
        return image;
    }

    private static TMP_Text Text(string name, RectTransform parent, string value, float size, Color color)
    {
        TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private static Image NewImage(string name, RectTransform parent)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform NewRect(string name, RectTransform parent)
    {
        RectTransform rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Stretch(rt);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
