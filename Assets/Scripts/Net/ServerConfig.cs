// 멀티 서버(gameServer) 주소. 에디터와 개발용 빌드는 개발 서버, 출시 빌드는 실제 서버를 쓴다.
// 실기기로 테스트할 때는 DevUrl을 PC의 IP 주소로 바꾼다 (예: http://192.168.0.10:8080). 같은 와이파이여야 한다.
// http는 개발용 빌드에서만 열린다 (Player Settings > Allow downloads over HTTP).
public static class ServerConfig
{
    private const string DevUrl = "http://localhost:8080";
    // 서버 올릴 곳이 정해지면 https:// 주소를 넣는다. 비어 있으면 출시 빌드에서는 연결하지 않는다.
    private const string LiveUrl = "";

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static string BaseUrl => DevUrl;
#else
    private static string BaseUrl => LiveUrl;
#endif

    public static bool IsSet => BaseUrl.Length > 0;
    public static string RoomsUrl => BaseUrl + "/v1/rooms";
    // http → ws, https → wss
    public static string SocketUrl => "ws" + BaseUrl.Substring("http".Length) + "/v1/ws";
}
