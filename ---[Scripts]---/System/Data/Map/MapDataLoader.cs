using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * File : MapDataLoader.cs
 * Desc : 맵 마스터 데이터를 파싱하고 보관한다.
 */
public sealed class MapDataLoader
{
    const string DefaultDayStartTime = "06:00:00";
    const string DefaultNightStartTime = "22:00:00";

    /// <summary>
    /// 맵 데이터 목록입니다.
    /// </summary>
    public Dictionary<int, MapData> Maps { get; private set; }

    /// <summary>
    /// 맵 데이터를 초기화합니다.
    /// </summary>
    public MapDataLoader()
    {
        Reset();
    }

    /// <summary>
    /// 맵 데이터를 초기화합니다.
    /// </summary>
    public void Reset()
    {
        Maps = new Dictionary<int, MapData>();
    }

    /// <summary>
    /// 맵 시트를 처리합니다.
    /// </summary>
    /// <param name="dataNumber">시트 식별자입니다.</param>
    /// <param name="data">시트 CSV 데이터입니다.</param>
    /// <returns>맵 시트이면 true를 반환합니다.</returns>
    public bool TryLoad(string dataNumber, string data)
    {
        if (dataNumber != Define.MapNumber)
        {
            return false;
        }

        LoadMaps(data);
        return true;
    }

    /// <summary>
    /// 맵 CSV 데이터를 파싱합니다.
    /// </summary>
    /// <param name="data">맵 CSV 데이터입니다.</param>
    void LoadMaps(
        string data)
    {
        List<string> lines =
            CsvParser.SplitLines(data);

        for (int rowIndex = 1;
             rowIndex < lines.Count;
             rowIndex++)
        {
            try
            {
                string[] row =
                    CsvParser.ParseLine(lines[rowIndex]);

                if (row.Length == 0 ||
                    string.IsNullOrEmpty(row[0]))
                {
                    continue;
                }

                int id =
                    CsvValueParser.ParseInt(row[0]);

                string mapName =
                    row.Length > 1
                        ? row[1]
                        : string.Empty;

                string description =
                    row.Length > 2
                        ? row[2]
                        : string.Empty;

                int recommendedLevel =
                    row.Length > 3
                        ? CsvValueParser.ParseInt(row[3])
                        : 0;

                Sprite mapIcon =
                    row.Length > 4 &&
                    string.IsNullOrEmpty(row[4]) == false
                        ? Managers.Resource.Load<Sprite>(
                            "Art/UI/Map/" + row[4])
                        : null;

                string dayStartTime =
                    row.Length > 5 &&
                    string.IsNullOrEmpty(row[5]) == false
                        ? row[5]
                        : DefaultDayStartTime;

                string nightStartTime =
                    row.Length > 6 &&
                    string.IsNullOrEmpty(row[6]) == false
                        ? row[6]
                        : DefaultNightStartTime;
                string sceneName =
                    row.Length > 7 ? row[7] : string.Empty;

                MapData map =
                    new MapData(
                        id,
                        mapName,
                        description,
                        recommendedLevel,
                        mapIcon,
                        dayStartTime,
                        nightStartTime,
                        sceneName);

                Maps[map.id] =
                    map;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[MapDataLoader] row {rowIndex} 파싱 실패: " +
                    $"{exception}");
            }
        }
    }
}