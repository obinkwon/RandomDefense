using System.Linq;
using UnityEngine;

// 플레이어 닉네임. 기기(PlayerPrefs)에 저장한다. 서버가 없어 다른 사람과 겹치는지는 확인하지 않는다.
public static class PlayerProfile
{
    public const int MinLength = 2;
    public const int MaxLength = 8;

    private const string NicknameKey = "nickname";
    private const string DefaultNickname = "소환술사";

    public static string Nickname => PlayerPrefs.GetString(NicknameKey, DefaultNickname);

    // 글자(한글·영문)와 숫자만 받는다. 조건에 안 맞으면 저장하지 않고 false.
    public static bool TrySetNickname(string value)
    {
        value = value.Trim();
        if (value.Length < MinLength || value.Length > MaxLength || !value.All(char.IsLetterOrDigit))
            return false;

        PlayerPrefs.SetString(NicknameKey, value);
        PlayerPrefs.Save();
        return true;
    }
}
