using UnityEditor;
using UnityEngine;

// 멀티 화면이 생기기 전에 서버 연결을 콘솔로 확인하는 메뉴. 플레이 중에만 눌린다.
// 1) 서버를 켠다 (gameServer에서 go run ./cmd/server)  2) 플레이  3) "방 만들기"  4) 콘솔에 나온 코드로
//    http://localhost:8080/preview 에서 들어오면 참가·준비·나가기가 콘솔에 찍힌다.
// 대기방 화면을 만들면 지운다.
public static class RoomClientCheck
{
    private const string Menu = "RandomDefense/멀티 연결 확인/";
    private static RoomClient listening;

    [MenuItem(Menu + "방 만들기")]
    private static void Create()
    {
        DifficultyData easy = AssetDatabase.LoadAssetAtPath<DifficultyData>("Assets/Data/Stages/Easy.asset");
        Client().CreateRoom(easy, PlayerProfile.Nickname);
    }

    [MenuItem(Menu + "게임 시작")]
    private static void StartGame() => Client().StartGame();

    [MenuItem(Menu + "나가기")]
    private static void Leave()
    {
        Client().Leave();
        Debug.Log("[멀티] 나갔습니다");
    }

    [MenuItem(Menu + "방 만들기", true)]
    [MenuItem(Menu + "게임 시작", true)]
    [MenuItem(Menu + "나가기", true)]
    private static bool IsPlaying() => Application.isPlaying;

    private static RoomClient Client()
    {
        RoomClient client = RoomClient.Instance;
        if (client == listening)
            return client;

        listening = client;
        Application.runInBackground = true; // 브라우저를 보는 동안에도 메시지를 처리한다 (이번 플레이에만)
        client.Joined += () => Debug.Log($"[멀티] 들어감: 코드 {client.Room.Code}, 내 번호 {client.PlayerId}, 호스트 {client.IsHost}");
        client.RoomChanged += () => Debug.Log($"[멀티] 방 정보: {Describe(client.Room)}");
        client.PlayerLeft += left => Debug.Log($"[멀티] {left.Message}");
        client.Rejected += code => Debug.Log($"[멀티] 거절됨: {code} ({ServerError.Text(code)})");
        client.Closed += code => Debug.Log($"[멀티] 닫힘: {code} ({ServerError.Text(code)})");
        return client;
    }

    private static string Describe(RoomInfo room)
    {
        string text = room.IsPlaying ? $"{room.Status}, 스테이지 {room.Game.Stage}/{room.Game.MaxStage}" : room.Status;
        foreach (RoomPlayer player in room.Players)
            text += $" | {room.NameOf(player)}{(player.Id == room.HostId ? " 호스트" : player.Ready ? " 준비" : "")}";
        return text;
    }
}
