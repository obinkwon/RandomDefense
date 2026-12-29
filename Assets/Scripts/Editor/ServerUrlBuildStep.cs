using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// 빌드 직전에 local.properties의 서버 주소를 Resources/ServerUrl.txt에 담는다. 기기에서는 ServerConfig가 이 파일을 읽는다.
// 개발용 빌드는 dev_url, 출시 빌드는 live_url만 담는다. ServerUrl.txt는 git에 안 올라간다.
public class ServerUrlBuildStep : IPreprocessBuildWithReport
{
    private const string AssetPath = "Assets/Resources/ServerUrl.txt";

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        bool isDev = (report.summary.options & BuildOptions.Development) != 0;
        string key = isDev ? "dev_url" : "live_url";
        string url = isDev ? ServerConfig.DevUrl : ServerConfig.LiveUrl;

        if (url.Length == 0)
            Debug.LogWarning($"local.properties에 {key} 값이 없습니다. 이 빌드는 멀티 서버에 연결하지 않습니다.");
        else if (!url.StartsWith("http://") && !url.StartsWith("https://"))
            throw new BuildFailedException($"local.properties의 {key} 값은 http:// 또는 https:// 로 시작해야 합니다: {url}");

        // 값이 없어도 써서, 지난 빌드의 주소가 남지 않게 한다.
        File.WriteAllText(AssetPath, url);
        AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceSynchronousImport);
    }
}
