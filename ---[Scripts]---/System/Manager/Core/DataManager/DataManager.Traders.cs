using System.Collections.Generic;
using UnityEngine;

// ScriptableObject 상인 데이터 접근과, CSV 퀘스트 데이터 기준의 상인별 퀘스트 목록 동기화.
public partial class DataManager
{
    #region Traders (ScriptableObject 상인 데이터 단일 접근 창구)
    const string TRADER_RESOURCE_PATH = "Data/Traders";
    List<TraderData> _traders;
    Dictionary<int, TraderData> _traderById;

    /// <summary>로드된 모든 상인(에셋 로드 순서 유지). 첫 접근 시 한 번만 로드합니다.</summary>
    public IReadOnlyList<TraderData> Traders
    {
        get { EnsureTraders(); return _traders; }
    }

    /// <summary>traderId로 상인을 조회합니다. 없으면 null.</summary>
    public TraderData GetTrader(int traderId)
    {
        EnsureTraders();
        return _traderById.TryGetValue(traderId, out TraderData trader) ? trader : null;
    }

    void EnsureTraders()
    {
        if (_traders != null) return;

        _traders = new List<TraderData>();
        _traderById = new Dictionary<int, TraderData>();

        foreach (TraderData trader in Resources.LoadAll<TraderData>(TRADER_RESOURCE_PATH))
        {
            if (trader == null) continue;

            _traders.Add(trader);
            if (_traderById.ContainsKey(trader.traderId))
            {
                Debug.LogWarning($"[DataManager] 중복 traderId({trader.traderId}): {trader.name}");
                continue;
            }
            _traderById.Add(trader.traderId, trader);
        }
    }
    #endregion

    /// <summary>
    /// QuestData.traderId를 기준으로 각 상인의 퀘스트 목록을 구성합니다.
    /// </summary>
    void SynchronizeTraderQuests()
    {
        if (Quest == null || Traders == null)
            return;

        foreach (TraderData trader in Traders)
        {
            if (trader == null)
                continue;

            List<int> ids = new List<int>();

            foreach (KeyValuePair<int, QuestData> pair in Quest)
            {
                if (pair.Value != null &&
                    pair.Value.traderId == trader.traderId)
                {
                    ids.Add(pair.Key);
                }
            }

            ids.Sort();
            trader.SetAvailableQuests(ids);
        }
    }
}
