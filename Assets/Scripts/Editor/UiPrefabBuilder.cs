using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Art/Sprites/UI 스프라이트로 공통 UI 프리팹을 만든다 (Prefabs/UI). HUD 배치·타이틀 씬 만들기·메인화면 씬 만들기가 실행할 때마다 다시 만들어 덮어쓴다.
public static class UiPrefabBuilder
{
    private const string SpriteDir = "Assets/Art/Sprites/UI/";
    private const string PrefabDir = "Assets/Prefabs/UI/";
    private const string FontPath = "Assets/Fonts/NotoSansKR-Regular SDF.asset";
    private const string CounterPanel = "counter_panel";

    internal static void Build()
    {
        Directory.CreateDirectory(PrefabDir);

        // 원형 버튼: 재생·일시정지·배속·설정·닫기
        foreach (string name in new[] { "play", "pause", "fast", "normal_speed", "settings", "close" })
            Save(MakeButton("btn_" + name), "Button_" + Pascal(name));

        // 카운터: 빈 카운터 패널 + 왼쪽 아이콘 + 오른쪽 숫자
        foreach (string name in new[] { "crystal", "barrier", "stage", "time", "monster" })
            Save(MakeCounter("icon_" + name), "Counter_" + Pascal(name));

        // 돌 버튼: 아래쪽 버튼 줄. 돌 테두리(9칸 나눔) 위에 글자(조합표·조합·판매·취소) 또는 아이콘+글자(소환).
        // 기준: Design/Preview combine-preview-portrait.html 아래 버튼 (1200×675 → 1.6배). 높이 102, 글자 32.
        // 폭과 글자·아이콘 그림은 HudSetup이 깔 때 정한다.
        GameObject stone = MakeStone(new Vector2(256, 102));
        AddLabel(stone, "버튼", 32);
        Save(stone, "Button_Stone");

        // 아이콘(58) + 10 간격 + 글자를 가운데에 나란히
        GameObject stoneIcon = MakeStone(new Vector2(304, 102));
        HorizontalLayoutGroup row = stoneIcon.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = 10;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        GameObject stoneIconImage = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        stoneIconImage.transform.SetParent(stoneIcon.transform, false);
        LayoutElement iconSize = stoneIconImage.GetComponent<LayoutElement>();
        iconSize.preferredWidth = 58;
        iconSize.preferredHeight = 58;
        Image iconImage = stoneIconImage.GetComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        AddLabel(stoneIcon, "버튼", 32);
        Save(stoneIcon, "Button_StoneIcon");

        // 패널: 9-slice로 늘려 쓴다
        foreach (string name in new[] { "panel_wide", "panel_long", "panel_steel" })
        {
            GameObject go = MakeImage(name);
            Image image = go.GetComponent<Image>();
            image.type = Image.Type.Sliced;
            Save(go, "Panel_" + Pascal(name.Substring("panel_".Length)));
        }

        Save(MakeTag(), "Tag_Job");

        AssetDatabase.SaveAssets();
        Debug.Log($"UI 프리팹을 {PrefabDir}에 만들었습니다.");
    }

    private static GameObject MakeImage(string spriteName)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + spriteName + ".png");
        if (sprite == null)
            Debug.LogError($"스프라이트가 없습니다: {SpriteDir}{spriteName}.png");

        GameObject go = new GameObject(spriteName, typeof(RectTransform), typeof(Image));
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.SetNativeSize();
        return go;
    }

    // 돌 테두리 패널을 9칸으로 나눠 깐 버튼 (모서리 장식이 찌그러지지 않게).
    private static GameObject MakeStone(Vector2 size)
    {
        GameObject go = MakeImage("button_frame");
        go.GetComponent<RectTransform>().sizeDelta = size;
        Image frame = go.GetComponent<Image>();
        // 변의 돌은 늘리지 않고 반복한다. 그림 한 칸 = 3.2 (미리보기 2배 × 1.6).
        frame.type = Image.Type.Tiled;
        frame.pixelsPerUnitMultiplier = 1f / 3.2f;
        go.AddComponent<Button>().targetGraphic = frame;
        return go;
    }

    // 부모를 꽉 채우는 가운데 정렬 흰 글자
    private static void AddLabel(GameObject parent, string value, float size)
    {
        GameObject label = new GameObject("Label", typeof(RectTransform));
        label.transform.SetParent(parent.transform, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(0xf3, 0xe6, 0xd0, 0xff); // 미리보기 #f3e6d0, 어두운 그림자 대신 테두리
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }

    // 등급·역할 이름표: 글자 길이에 맞는 색 바탕. 글자와 색은 JobTag가 정한다.
    private static GameObject MakeTag()
    {
        GameObject go = new GameObject("Tag_Job", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
        Image background = go.GetComponent<Image>();
        background.raycastTarget = false;
        HorizontalLayoutGroup padding = go.GetComponent<HorizontalLayoutGroup>();
        padding.padding = new RectOffset(13, 13, 2, 2);
        padding.childControlWidth = true;
        padding.childControlHeight = true;
        padding.childForceExpandWidth = false;
        padding.childForceExpandHeight = false;
        AddLabel(go, "이름표", 21);
        TMP_Text label = go.GetComponentInChildren<TMP_Text>();
        label.color = Color.white;
        label.textWrappingMode = TextWrappingModes.NoWrap;

        SerializedObject so = new SerializedObject(go.AddComponent<JobTag>());
        so.FindProperty("background").objectReferenceValue = background;
        so.FindProperty("label").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    private static GameObject MakeButton(string spriteName)
    {
        GameObject go = MakeImage(spriteName);
        go.GetComponent<Image>().preserveAspect = true;
        go.AddComponent<Button>();
        return go;
    }

    // 패널 위에 아이콘을 얹는다. 32×32 아이콘을 anchor 영역에 맞춰 키운다 (Point 필터라 픽셀이 유지됨)
    private static void AddIcon(GameObject panel, string iconName, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject icon = MakeImage(iconName);
        icon.name = "Icon";
        icon.transform.SetParent(panel.transform, false);
        Image image = icon.GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        RectTransform rect = icon.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static GameObject MakeCounter(string iconName)
    {
        GameObject go = MakeImage(CounterPanel);
        // 미리보기 150×62 → 1.6배. 변은 늘리지 않고 반복한다.
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(240, 100);
        Image frame = go.GetComponent<Image>();
        frame.type = Image.Type.Tiled;
        frame.pixelsPerUnitMultiplier = 1f / 3.2f;

        // 왼쪽 32에서 시작하는 51×51 아이콘
        AddIcon(go, iconName, new Vector2(32f / 240f, 0.245f), new Vector2(83f / 240f, 0.755f));

        GameObject label = new GameObject("Value", typeof(RectTransform));
        label.transform.SetParent(go.transform, false);

        // 아이콘 오른쪽: 숫자 (미리보기처럼 왼쪽 맞춤)
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(93f / 240f, 0.15f);
        rect.anchorMax = new Vector2(0.92f, 0.85f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.text = "0";
        text.color = new Color32(0xf3, 0xe6, 0xd0, 0xff);
        text.fontStyle = FontStyles.Bold;
        text.enableAutoSizing = true;
        text.fontSizeMax = 26; // 미리보기 16 × 1.6
        text.alignment = TextAlignmentOptions.Left;
        return go;
    }

    private static void Save(GameObject go, string prefabName)
    {
        go.name = prefabName;
        PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + prefabName + ".prefab");
        Object.DestroyImmediate(go);
    }

    private static string Pascal(string s)
    {
        // normal_speed → NormalSpeed
        var sb = new System.Text.StringBuilder();
        foreach (string part in s.Split('_'))
            if (part.Length > 0)
                sb.Append(char.ToUpper(part[0])).Append(part.Substring(1));
        return sb.ToString();
    }
}
