using System.Globalization;

/*
 * File : CsvValueParser.cs
 * Desc : CSV 문자열을 숫자 값으로 변환하는 유틸리티.
 */
public static class CsvValueParser
{
    /// <summary>
    /// 문자열을 정수로 변환합니다.
    /// 변환할 수 없는 값은 0을 반환합니다.
    /// </summary>
    public static int ParseInt(string field)
    {
        if (string.IsNullOrEmpty(field))
            return 0;

        int value;

        if (int.TryParse(
            field.Replace(",", ""),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out value))
        {
            return value;
        }

        return 0;
    }

    /// <summary>
    /// 문자열을 실수로 변환합니다.
    /// 변환할 수 없는 값은 0을 반환합니다.
    /// </summary>
    public static float ParseFloat(string field)
    {
        if (string.IsNullOrEmpty(field))
            return 0f;

        float value;

        if (float.TryParse(
            field.Replace(",", ""),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value))
        {
            return value;
        }

        return 0f;
    }
}