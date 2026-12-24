// 오류 코드와 화면에 띄울 문구. 서버의 message는 바뀔 수 있어 code로만 구분한다 (통신 명세서 3장).
public static class ServerError
{
    // 서버가 아니라 게임이 정하는 코드
    public const string CannotConnect = "cannot_connect"; // 서버에 닿지 못했다
    public const string Disconnected = "disconnected";    // 방에 있다가 연결이 끊겼다
    public const string Kicked = "kicked";                // 강퇴당했다 (서버의 kicked 메시지)

    public static string Text(string code) => code switch
    {
        CannotConnect => "서버에 연결하지 못했습니다",
        Disconnected => "연결이 끊겨 방에서 나갔습니다",
        Kicked => "방에서 강퇴되었습니다",
        "room_not_found" => "방을 찾을 수 없습니다",
        "room_full" => "방이 가득 찼습니다",
        "bad_nickname" => $"닉네임은 한글·영문·숫자 {PlayerProfile.MinLength}~{PlayerProfile.MaxLength}자여야 합니다",
        "bad_difficulty" => "난이도를 다시 골라 주세요",
        "game_started" => "이미 시작한 방입니다",
        "not_host" => "호스트만 할 수 있습니다",
        "not_enough_players" => "2명 이상이어야 시작할 수 있습니다",
        "not_ready" => "아직 준비하지 않은 사람이 있습니다",
        "cannot_kick" => "지금은 내보낼 수 없는 사람입니다",
        "cannot_rejoin" => "게임에 다시 들어갈 수 없습니다",
        "game_not_started" => "아직 게임이 시작되지 않았습니다",
        "cannot_watch" => "지금은 관전할 수 없는 사람입니다",
        "bad_result" => "아직 클리어할 수 없습니다",
        "too_many_requests" => "잠시 뒤 다시 시도해 주세요",
        "server_busy" => "지금은 방을 만들 수 없습니다. 잠시 뒤 다시 시도해 주세요",
        "unsupported_version" => "앱을 업데이트해 주세요",
        _ => "문제가 생겼습니다. 잠시 뒤 다시 시도해 주세요"
    };
}
