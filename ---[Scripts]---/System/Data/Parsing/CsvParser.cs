using System.Collections.Generic;
using System.Text.RegularExpressions;

/*
 * File : CsvParser.cs
 * Desc : CSV 문자열을 행과 컬럼 단위로 분리하는 유틸리티.
 *        따옴표로 감싼 컬럼 내부의 쉼표와 줄바꿈을 보존한다.
 */
public static class CsvParser
{
    static readonly Regex CsvSplitRegex =
        new Regex(
            ",(?=(?:[^\"]*[^\"]*\")*[^\"]*$)",
            RegexOptions.Compiled);

    /// <summary>
    /// CSV 문자열을 행 단위로 분리합니다.
    /// </summary>
    public static List<string> SplitLines(string data)
    {
        List<string> lines = new List<string>();

        if (string.IsNullOrEmpty(data))
            return lines;

        System.Text.StringBuilder builder = new System.Text.StringBuilder();

        bool inQuotes = false;

        for (int i = 0; i < data.Length; i++)
        {
            char current = data[i];

            if (current == '"')
            {
                if (inQuotes &&
                    i + 1 < data.Length &&
                    data[i + 1] == '"')
                {
                    builder.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                    builder.Append(current);
                }
            }
            else if (current == '\n' || current == '\r')
            {
                if (inQuotes)
                {
                    builder.Append(current);
                    continue;
                }

                if (current == '\r' &&
                    i + 1 < data.Length &&
                    data[i + 1] == '\n')
                {
                    i++;
                }

                lines.Add(builder.ToString());
                builder.Length = 0;
            }
            else
            {
                builder.Append(current);
            }
        }

        if (builder.Length > 0)
            lines.Add(builder.ToString());

        return lines;
    }

    /// <summary>
    /// CSV 한 행을 컬럼 배열로 변환합니다.
    /// </summary>
    public static string[] ParseLine(string line)
    {
        if (string.IsNullOrEmpty(line))
            return new string[0];

        List<string> columns = new List<string>();
        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        bool inQuotes = false;
        bool wasQuoted = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    builder.Append('"'); // "" → "
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                    wasQuoted = true;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                // 따옴표 밖 공백만 Trim (기존 동작 유지)
                columns.Add(wasQuoted ? builder.ToString() : builder.ToString().Trim());
                builder.Length = 0;
                wasQuoted = false;
            }
            else
            {
                builder.Append(c);
            }
        }

        columns.Add(wasQuoted ? builder.ToString() : builder.ToString().Trim());
        return columns.ToArray();
    }
}