#if UNITY_EDITOR
using System.IO;
#else
using UnityEngine;
#endif

// 멀티 서버(gameServer) 주소. 프로젝트 최상위 local.properties에서 불러온다 (git에 안 올라간다).
// dev_url: 에디터와 개발용 빌드가 쓰는 개발 서버. 없으면 http://localhost:8080
// live_url: 출시 빌드가 쓰는 실제 서버. 없으면 출시 빌드에서는 연결하지 않는다.
// 실기기로 테스트할 때는 dev_url을 PC의 IP 주소로 바꾸고 다시 빌드한다 (예: http://192.168.0.10:8080). 같은 와이파이여야 한다.
// http는 개발용 빌드에서만 열린다 (Player Settings > Allow downloads over HTTP).
public static class ServerConfig
{
#if UNITY_EDITOR
    private const string PropertiesPath = "local.properties";
    private const string DefaultDevUrl = "http://localhost:8080";

    // 플레이할 때 도메인 리로드를 안 하므로, 고친 값이 바로 반영되게 매번 읽는다.
    private static string BaseUrl => DevUrl;

    public static string DevUrl
    {
        get
        {
            string url = ReadProperty("dev_url");
            return url.Length > 0 ? url : DefaultDevUrl;
        }
    }

    public static string LiveUrl => ReadProperty("live_url");

    private static string ReadProperty(string key)
    {
        if (!File.Exists(PropertiesPath))
            return "";

        foreach (string line in File.ReadAllLines(PropertiesPath))
        {
            int split = line.IndexOf('=');
            if (split > 0 && line.Substring(0, split).Trim() == key)
                return line.Substring(split + 1).Trim().TrimEnd('/');
        }
        return "";
    }
#else
    // 기기에서는 local.properties를 읽을 수 없어서, 빌드할 때 ServerUrlBuildStep이 Resources/ServerUrl.txt에 담아 둔다.
    private static string baseUrl;
    private static string BaseUrl => baseUrl ??= LoadUrl();

    private static string LoadUrl()
    {
        TextAsset asset = Resources.Load<TextAsset>("ServerUrl");
        return asset != null ? asset.text.Trim() : "";
    }
#endif

    public static bool IsSet => BaseUrl.Length > 0;
    public static string RoomsUrl => BaseUrl + "/v1/rooms";
    // http → ws, https → wss
    public static string SocketUrl => "ws" + BaseUrl.Substring("http".Length) + "/v1/ws";
}
