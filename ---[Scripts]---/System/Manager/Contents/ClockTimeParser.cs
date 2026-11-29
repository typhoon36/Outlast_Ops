/// <summary>
/// 시트의 시각 문자열("6", "6:00", "06:00:00")을 시(hour) 값으로 바꾸는 순수 유틸입니다.
/// GameManager.RaidHour가 사용합니다.
/// </summary>
public static class ClockTimeParser
{
    /// <summary>
    /// 0~24 미만의 시(분은 소수로 환산)로 변환합니다. 형식이 잘못되면 false입니다.
    /// </summary>
    public static bool TryParseHour(string text, out float hour)
    {
        hour = 0f;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string[] parts = text.Trim().Split(':');
        if (parts.Length > 3) return false;

        if (int.TryParse(parts[0], out int h) == false || h < 0 || h > 24) return false;

        int m = 0;
        if (parts.Length >= 2 && (int.TryParse(parts[1], out m) == false || m < 0 || m > 59)) return false;

        hour = (h + m / 60f) % 24f;
        return true;
    }
}
