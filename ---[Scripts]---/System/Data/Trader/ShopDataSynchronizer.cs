using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 상점 시트 데이터를 TraderData의 판매 목록에 반영합니다.
/// </summary>
public sealed class ShopDataSynchronizer
{
    /// <summary>
    /// 상점 데이터를 모든 트레이더의 판매 목록에 반영합니다.
    /// </summary>
    /// <param name="shops">트레이더 ID별 판매 아이템 목록입니다.</param>
    public void Synchronize(
        IReadOnlyDictionary<int, List<int>> shops,
        IReadOnlyList<TraderData> traders)
    {
        if (shops == null || shops.Count == 0)
        {
            return;
        }

        if (traders == null || traders.Count == 0)
        {
            return;
        }

        foreach (TraderData trader in traders)
        {
            if (trader == null)
            {
                continue;
            }

            if (shops.TryGetValue(
                    trader.traderId,
                    out List<int> sheetItemIds) == false)
            {
                // 시트에 없는 트레이더는 기존 설정을 유지합니다.
                continue;
            }

            List<TraderData.TraderStockEntry> existing =
                trader.stockEntries ??
                new List<TraderData.TraderStockEntry>();

            List<TraderData.TraderStockEntry> synchronizedEntries =
                new List<TraderData.TraderStockEntry>();

            foreach (int itemId in sheetItemIds)
            {
                TraderData.TraderStockEntry existingEntry =
                    existing.Find(entry =>
                        entry != null &&
                        entry.itemId == itemId);

                if (existingEntry != null)
                {
                    synchronizedEntries.Add(existingEntry);
                }
                else
                {
                    synchronizedEntries.Add(
                        new TraderData.TraderStockEntry
                        {
                            itemId = itemId,
                            maxStock = -1,
                            maxBuyLimit = -1,
                        });
                }
            }

            trader.stockEntries = synchronizedEntries;
        }
    }
}