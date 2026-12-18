using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// MapLayout(글자 배열)으로 열린 씬에 Tilemap 맵, 직업 배치 칸(S), 적 순환 경로(R부터)를 깐다.
// 맵 가운데가 원점, 1칸 = 1유닛. 카메라는 세로 화면 기준으로 가운데 6칸(길 고리) 폭에 맞춘다 (CameraFit).
public static class MapSetup
{
    private const string TileDir = "Assets/Data/Maps/Tiles/";
    // 맵 둘레에 더 까는 잔디 칸 수. 거의 정사각 화면(폴더블)에서 양옆으로 약 2칸, 노치·홈 바로 위아래 1칸 안쪽이 더 보인다.
    private const int GrassMargin = 4;

    [MenuItem("RandomDefense/맵 배치")]
    private static void Build()
    {
        SummonManager summon = Object.FindFirstObjectByType<SummonManager>();
        EnemySpawner spawner = Object.FindFirstObjectByType<EnemySpawner>();
        MapLayout layout = FindLayout();

        if (summon == null || spawner == null || layout == null)
        {
            Debug.LogError("InGame 씬을 열고, Data/Maps에 MapLayout 에셋이 있는지 확인하세요.");
            return;
        }

        string[] lines = layout.Lines();
        int height = lines.Length;
        int width = 0;
        foreach (string line in lines)
            width = Mathf.Max(width, line.Length);

        RemoveOld();

        // 맵: Grid + Tilemap. 그리드 왼쪽 아래를 (-w/2, -h/2)에 둬서 맵 가운데가 원점.
        GameObject map = new GameObject("Map", typeof(Grid));
        Undo.RegisterCreatedObjectUndo(map, "맵 배치");
        map.transform.position = new Vector3(-width / 2f, -height / 2f, 0f);

        GameObject ground = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
        ground.transform.SetParent(map.transform, false);
        Tilemap tilemap = ground.GetComponent<Tilemap>();
        TilemapRenderer groundRenderer = ground.GetComponent<TilemapRenderer>();
        groundRenderer.sortingOrder = -100;
        // 나무(1칸 × 1.5칸)는 윗칸까지 솟는다. 위 줄부터 그려서 아래 줄 나무가 윗칸 위에 덮이게 한다.
        groundRenderer.sortOrder = TilemapRenderer.SortOrder.TopLeft;

        // 나무·덤불은 배경이 투명이라 잔디 위 층에 따로 깐다
        GameObject decorObj = new GameObject("Decor", typeof(Tilemap), typeof(TilemapRenderer));
        decorObj.transform.SetParent(map.transform, false);
        Tilemap decorMap = decorObj.GetComponent<Tilemap>();
        TilemapRenderer decorRenderer = decorObj.GetComponent<TilemapRenderer>();
        decorRenderer.sortingOrder = -99;
        decorRenderer.sortOrder = TilemapRenderer.SortOrder.TopLeft;

        Dictionary<string, Sprite> decor = new Dictionary<string, Sprite>();
        foreach (MapLayout.Decor d in layout.decor)
            decor[d.symbol] = d.sprite;

        List<Transform> slots = new List<Transform>();
        Transform slotRoot = NewRoot("Slots");

        for (int row = 0; row < height; row++)
        {
            for (int col = 0; col < width; col++)
            {
                char c = col < lines[row].Length ? lines[row][col] : '.';
                Vector3Int cell = new Vector3Int(col, height - 1 - row, 0);
                float angle = 0f;
                Sprite sprite;

                if (c == '=')
                    sprite = PathSprite(layout, lines, col, row, out angle);
                else if (c == 'R' && layout.tower != null)
                    sprite = PathSprite(layout, lines, col, row, out angle); // 탑이 있으면 균열은 따로 EnemyRift로 얹는다
                else if (c == 'R')
                    sprite = layout.spawn;
                else if (c == '#' || c == 'S')
                    sprite = layout.platform;
                else if (c == 'o')
                    sprite = layout.grass[0]; // 풀밭 위 배치 칸 (세로형, 발판 없음)
                else if (decor.TryGetValue(c.ToString(), out Sprite d))
                {
                    decorMap.SetTile(cell, TileFor(d));
                    sprite = layout.grass[Mathf.Abs(col * 73856093 ^ row * 19349663) % layout.grass.Length];
                }
                else
                    sprite = layout.grass[Mathf.Abs(col * 73856093 ^ row * 19349663) % layout.grass.Length];

                tilemap.SetTile(cell, TileFor(sprite));
                if (angle != 0f)
                    tilemap.SetTransformMatrix(cell, Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle)));

                // 직업을 놓을 수 없는 발판(#)은 어둡게 해서 배치 칸(S)과 구분
                if (c == '#')
                    tilemap.SetColor(cell, new Color(0.55f, 0.55f, 0.55f));

                if (c == 'S' || c == 'o')
                {
                    Transform slot = NewPoint($"Slot_{slots.Count + 1:00}", slotRoot, CellCenter(col, row, width, height));
                    slots.Add(slot);

                    // 빈 칸 표시: 얇은 점선 네모, 반쯤 투명. 바닥 위, 탑·유닛 아래.
                    if (layout.slotMark != null)
                    {
                        SpriteRenderer mark = slot.gameObject.AddComponent<SpriteRenderer>();
                        mark.sprite = layout.slotMark;
                        mark.color = new Color(1f, 1f, 1f, 0.55f);
                        mark.sortingOrder = -80;
                    }
                }

                // 한 단 올린 받침: 아래 칸이 받침이 아니면 칸 아래 모서리에 앞면 조각을 붙인다.
                bool below = row + 1 < height && col < lines[row + 1].Length && (lines[row + 1][col] == 'S' || lines[row + 1][col] == '#');
                if ((c == 'S' || c == '#') && !below && layout.platformFront != null)
                {
                    GameObject front = new GameObject("PlatformFront", typeof(SpriteRenderer));
                    front.transform.SetParent(map.transform, false);
                    front.transform.localPosition = new Vector3(col + 0.5f, height - 1 - row, 0f);
                    SpriteRenderer fr = front.GetComponent<SpriteRenderer>();
                    fr.sprite = layout.platformFront;
                    fr.sortingOrder = -90;
                }
            }
        }

        // 맵 둘레 잔디: 화면 비율이나 안전 영역(노치·홈 바) 때문에 맵 밖이 보여도 잔디가 보이게 사방 GrassMargin칸을 더 깐다.
        for (int row = -GrassMargin; row < height + GrassMargin; row++)
        {
            for (int col = -GrassMargin; col < width + GrassMargin; col++)
            {
                if (row >= 0 && row < height && col >= 0 && col < width)
                    continue;

                int hash = Mathf.Abs(col * 73856093 ^ row * 19349663);
                tilemap.SetTile(new Vector3Int(col, height - 1 - row, 0), TileFor(layout.grass[hash % layout.grass.Length]));
            }
        }

        List<Vector2Int> loop = MapLayout.TraceLoop(lines);

        // 길 위쪽 (세로형 미리보기와 같게, 1칸 = 90px). 왼쪽 끝과, R 줄 위 끝에서 잰 아래 끝으로 놓는다 (그림 기준점과 상관없음).
        if (loop.Count > 0)
        {
            float roadTop = height - loop[0].y; // R 줄 위 끝 (맵 안 좌표)

            // 큰 탑: 왼쪽은 R 칸 왼쪽에서 39px 밖, 아래는 R 줄 위 끝에서 17.9px 아래. 바닥 위, 적·유닛 아래.
            if (layout.tower != null)
                PlaceSprite("Tower", map.transform, layout.tower, loop[0].x - 39f / 90f, roadTop - 17.9f / 90f, -50);

            BuildFieldStatus(map.transform, width, roadTop);
        }

        // 균열: R 칸 가운데에서 0.35칸 위. 탑 위, 적 아래.
        EnemyRift rift = null;
        if (loop.Count > 0)
        {
            GameObject riftGo = new GameObject("Rift", typeof(SpriteRenderer), typeof(FrameAnimator), typeof(EnemyRift));
            riftGo.transform.SetParent(map.transform, false);
            riftGo.transform.position = CellCenter(loop[0].x, loop[0].y, width, height) + new Vector2(0f, 0.35f);
            SpriteRenderer rr = riftGo.GetComponent<SpriteRenderer>();
            rr.sortingOrder = -40;
            rr.enabled = false;
            rift = riftGo.GetComponent<EnemyRift>();
        }

        Transform pathRoot = NewRoot("Path");
        List<Transform> waypoints = new List<Transform>();
        foreach (Vector2Int p in loop)
            waypoints.Add(NewPoint($"Waypoint_{waypoints.Count + 1}", pathRoot, CellCenter(p.x, p.y, width, height)));

        if (waypoints.Count < 2)
            Debug.LogError("R에서 시작하는 닫힌 길(=)을 찾지 못했습니다.");

        SetArray(summon, "slots", slots.ToArray());
        SetArray(spawner, "waypoints", waypoints.ToArray());
        SerializedObject spawnerSo = new SerializedObject(spawner);
        spawnerSo.FindProperty("rift").objectReferenceValue = rift;
        spawnerSo.ApplyModifiedProperties();
        FitCamera(height);

        EditorSceneManager.MarkSceneDirty(summon.gameObject.scene);
        Debug.Log($"맵 배치 완료: {width}×{height}칸, 배치 칸 {slots.Count}개, 경로 지점 {waypoints.Count}개. Ctrl+S로 저장하세요.");
    }

    private const string ObjectDir = "Assets/Art/Sprites/Maps/Objects/";
    private const int StoneCount = 5; // GameManager의 시작 라이프와 같다

    // 웨이브 깃발과 결계석 5개: 아래 끝을 R 줄 위 끝에 맞춘다. x는 미리보기 맵(폭 540, 가운데 270) px.
    private static void BuildFieldStatus(Transform map, int width, float roadTop)
    {
        float X(float px) => width / 2f + (px - 270f) / 90f;
        Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ObjectDir + name + ".png");

        GameObject root = new GameObject("FieldStatus", typeof(FieldStatus));
        root.transform.SetParent(map, false);

        // 깃발 84.4×95.6, 글자는 왼쪽에서 39.4px가 가운데: WAVE(14px) 위, 3/40(20px) 아래
        const float flagLeft = 168f, flagHeight = 95.6f;
        PlaceSprite("WaveFlag", root.transform, Load("wave_flag"), X(flagLeft), roadTop, -50);
        FlagText(root.transform, "WaveLabel", "WAVE", 14f, new Vector3(X(flagLeft + 39.4f), roadTop + (flagHeight - 25f) / 90f, 0f));
        TMP_Text wave = FlagText(root.transform, "WaveNumber", "1/40", 20f, new Vector3(X(flagLeft + 39.4f), roadTop + (flagHeight - 43f) / 90f, 0f));

        // 결계석 50.6px씩, x 251부터 271px 안에 고르게
        Sprite ok = Load("ward_stone_ok");
        SerializedObject so = new SerializedObject(root.GetComponent<FieldStatus>());
        SerializedProperty stones = so.FindProperty("stones");
        stones.arraySize = StoneCount;
        for (int i = 0; i < StoneCount; i++)
            stones.GetArrayElementAtIndex(i).objectReferenceValue =
                PlaceSprite($"WardStone_{i + 1}", root.transform, ok, X(251f + i * (271f - 50.6f) / (StoneCount - 1)), roadTop, -50);
        so.FindProperty("stoneOk").objectReferenceValue = ok;
        so.FindProperty("stoneCrack").objectReferenceValue = Load("ward_stone_crack");
        so.FindProperty("stoneGone").objectReferenceValue = Load("ward_stone_gone");
        so.FindProperty("waveText").objectReferenceValue = wave;
        so.ApplyModifiedProperties();
    }

    // 그림의 왼쪽 아래 끝을 (left, bottom)에 둔다.
    private static SpriteRenderer PlaceSprite(string name, Transform parent, Sprite sprite, float left, float bottom, int order)
    {
        SpriteRenderer sr = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.sprite = sprite;
        sr.sortingOrder = order;
        if (sprite == null)
            Debug.LogError($"{name} 그림이 없습니다 ({ObjectDir}).");
        else
            sr.transform.localPosition = new Vector3(left - sprite.bounds.min.x, bottom - sprite.bounds.min.y, 0f);
        return sr;
    }

    // 깃발 글자. px는 미리보기 글자 크기 (1칸 = 90px, TMP 월드 글자 크기 10 = 1칸).
    private static TMP_Text FlagText(Transform parent, string name, string value, float px, Vector3 position)
    {
        TextMeshPro text = new GameObject(name, typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        text.transform.SetParent(parent, false);
        text.transform.localPosition = position;
        text.rectTransform.sizeDelta = new Vector2(0.9f, 0.3f);
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/NotoSansKR-Regular SDF.asset");
        text.text = value;
        text.fontSize = px / 9f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(0xff, 0xf3, 0xd6, 0xff);
        text.outlineWidth = 0.25f;
        text.outlineColor = new Color32(0x1d, 0x14, 0x0d, 0xff);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.sortingOrder = -49;
        return text;
    }

    private static MapLayout FindLayout()
    {
        string[] guids = AssetDatabase.FindAssets("t:MapLayout");
        return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<MapLayout>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    // 이웃한 길 칸을 보고 방향에 맞는 타일을 고른다. 길 타일은 돌리지 않는다(angle은 늘 0).
    private static Sprite PathSprite(MapLayout layout, string[] lines, int col, int row, out float angle)
    {
        bool n = IsPathAt(lines, col, row - 1);
        bool s = IsPathAt(lines, col, row + 1);
        bool e = IsPathAt(lines, col + 1, row);
        bool w = IsPathAt(lines, col - 1, row);
        int count = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);
        angle = 0f;

        if (count == 4)
            return layout.pathCross;

        if (count == 3)
            return !s ? layout.tNEW : !w ? layout.tNES : !n ? layout.tESW : layout.tNSW;

        if (count == 2 && !(n && s) && !(e && w))
            return e && s ? layout.cornerES : s && w ? layout.cornerSW : n && w ? layout.cornerNW : layout.cornerNE;

        return (e || w) && !(n || s) ? layout.pathHorizontal : layout.pathVertical;
    }

    private static bool IsPathAt(string[] lines, int col, int row)
    {
        return row >= 0 && row < lines.Length && col >= 0 && col < lines[row].Length && MapLayout.IsPath(lines[row][col]);
    }

    private static Vector2 CellCenter(int col, int row, int width, int height)
    {
        return new Vector2(col - width / 2f + 0.5f, (height - 1 - row) - height / 2f + 0.5f);
    }

    // 스프라이트마다 Tile 에셋 하나를 만들어 재사용한다.
    private static TileBase TileFor(Sprite sprite)
    {
        string path = TileDir + sprite.name + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            System.IO.Directory.CreateDirectory(TileDir);
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            AssetDatabase.CreateAsset(tile, path);
        }

        // 잠금이 있으면 칸별 회전(길)·색(배치 불가 발판)이 무시된다
        tile.flags = TileFlags.None;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    // 세로형 미리보기(combine-preview-portrait.html, 450×975): 맵을 맵 가운데(화면 y 480) 기준 0.83배로 줄여 한 칸 74.7px,
    // 화면 폭 = 길 고리 6칸(448px). 미리보기 맵 맨 위(줄이기 전 y -60)는 줄인 뒤 화면 y 480 - 540 × 0.83 = 31.8에 온다.
    // 화면 높이는 975/74.7칸 이상. 실제 크기는 화면 비율에 맞춰 CameraFit이 정한다.
    private const float MapScale = 0.83f;
    private const float CellPx = 90f * MapScale;
    private const float VisibleWidth = 450f / CellPx;
    private const float ScreenCells = 975f / CellPx;
    private const float TopInset = (480f - 540f * MapScale) / CellPx; // 화면 위쪽 끝에서 맵 맨 위까지 (칸)

    private static void FitCamera(int height)
    {
        // 씬 카메라에 MainCamera 태그가 없으면 Camera.main이 null이라 직접 찾는다.
        Camera cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (cam == null)
            return;

        Undo.RecordObject(cam, "맵 배치");
        Undo.RecordObject(cam.transform, "맵 배치");
        Undo.RecordObject(cam.gameObject, "맵 배치");
        cam.gameObject.tag = "MainCamera";
        cam.orthographic = true;
        float top = height / 2f + TopInset;
        cam.orthographicSize = ScreenCells / 2f;
        cam.transform.position = new Vector3(0f, top - ScreenCells / 2f, -10f);

        CameraFit fit = cam.GetComponent<CameraFit>();
        if (fit == null)
            fit = Undo.AddComponent<CameraFit>(cam.gameObject);
        Undo.RecordObject(fit, "맵 배치");
        fit.Configure(VisibleWidth, ScreenCells, top);
        EditorUtility.SetDirty(fit);
    }

    private static void RemoveOld()
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            // 부모를 먼저 지웠으면 자식은 이미 사라졌다.
            if (t == null)
                continue;

            string n = t.name;
            if (n == "Map" || n.StartsWith("CharacterSpawnPoint") || n == "SpawnPoint" || n == "TargetPoint" || n == "Slots" || n == "Path")
                Undo.DestroyObjectImmediate(t.gameObject);
        }
    }

    private static Transform NewRoot(string name)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "맵 배치");
        return go.transform;
    }

    private static Transform NewPoint(string name, Transform parent, Vector2 position)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = position;
        Undo.RegisterCreatedObjectUndo(go, "맵 배치");
        return go.transform;
    }

    private static void SetArray(Object target, string field, Transform[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        prop.arraySize = values.Length;

        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

        so.ApplyModifiedProperties();
    }
}
