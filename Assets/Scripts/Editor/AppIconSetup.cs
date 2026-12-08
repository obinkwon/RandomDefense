using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// 메뉴 RandomDefense > 앱 아이콘 적용
// Assets/Art/Icon/app_icon.png 를 픽셀이 뭉개지지 않게 가져오고, 모든 플랫폼의 기본 앱 아이콘으로 지정한다.
public static class AppIconSetup
{
    private const string IconPath = "Assets/Art/Icon/app_icon.png";

    [MenuItem("RandomDefense/앱 아이콘 적용")]
    public static void Apply()
    {
        TextureImporter importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("앱 아이콘 그림이 없다: " + IconPath);
            return;
        }

        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();

        Debug.Log("앱 아이콘 적용: " + IconPath);
    }
}
