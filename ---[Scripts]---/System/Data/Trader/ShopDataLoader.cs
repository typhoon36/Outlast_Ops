using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 상점 마스터 데이터를 파싱하고 보관합니다.
/// </summary>
public sealed class ShopDataLoader
{
    /// <summary>
    /// 상점별 판매 아이템 ID 목록입니다.
    /// </summary>
    public Dictionary<int, List<int>> Shops
    {
        get;
        private set;
    }

    /// <summary>
    /// 상점 데이터를 초기화합니다.
    /// </summary>
    public ShopDataLoader()
    {
        Reset();
    }

    /// <summary>
    /// 상점 데이터를 초기화합니다.
    /// </summary>
    public void Reset()
    {
        Shops = new Dictionary<int, List<int>>();
    }

    /// <summary>
    /// 상점 시트를 처리합니다.
    /// </summary>
    public bool TryLoad(string dataNumber, string data)
    {
        if (dataNumber != Define.ShopNumber)
            return false;

        LoadShops(data);
        return true;
    }

    /// <summary>
    /// 상점 CSV 데이터를 파싱합니다.
    /// </summary>
    void LoadShops(string data)
    {
        List<string> lines = CsvParser.SplitLines(data);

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

                int shopId =
                    CsvValueParser.ParseInt(row[0]);

                List<int> itemIds =
                    new List<int>();

                if (row.Length > 1 &&
                    string.IsNullOrEmpty(row[1]) == false)
                {
                    foreach (string itemId in row[1].Split('|'))
                    {
                        if (string.IsNullOrEmpty(itemId))
                            continue;

                        itemIds.Add(
                            CsvValueParser.ParseInt(itemId));
                    }
                }

                Shops[shopId] = itemIds;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[ShopDataLoader] row {rowIndex} 파싱 실패: " +
                    $"{exception}");
            }
        }
    }
}