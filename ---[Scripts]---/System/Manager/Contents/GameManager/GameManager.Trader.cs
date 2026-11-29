using System.Collections.Generic;

// 상인/보험/평판. 실제 로직은 TraderService, TraderTransactions에 있고 여기선 위임만 한다.
public partial class GameManager
{
    #region ================ 카르마(Fence 평판) =========================================================
    public float FenceReputation
    {
        get { return Trader.FenceReputation; }
        set { Trader.FenceReputation = value; }
    }

    public const float FENCE_REP_BONUS_SCAV_EXTRACT = TraderService.FENCE_REP_BONUS_SCAV_EXTRACT;

    public static float GetFenceRepRatio() => Managers.Game.Trader.GetFenceRepRatio();

    // MonsterHealth.OnDeath()에서 호출.
    public void RegisterKillKarma(Define.MonsterType monsterType) => Trader.RegisterKillKarma(monsterType);
    #endregion

    #region ================ 우호도 / 거래량 =========================================================
    public Dictionary<int, float> TraderLoyalty
    {
        get { return Trader.TraderLoyalty; }
        set { Trader.TraderLoyalty = value; }
    }

    public Dictionary<int, long> TraderTradeVolume
    {
        get { return Trader.TraderTradeVolume; }
        set { Trader.TraderTradeVolume = value; }
    }

    public float GetTraderLoyalty(int traderId) => Trader.GetTraderLoyalty(traderId);
    public void AddTraderLoyalty(int traderId, float amount) => Trader.AddTraderLoyalty(traderId, amount);
    public int GetTraderLoyaltyLevel(int traderId) => Trader.GetTraderLoyaltyLevel(traderId);

    public bool TryGetNextLoyaltyRequirement(int traderId, out int nextLevel, out int requiredPlayerLevel, out float requiredValue, out long requiredSpend)
        => Trader.TryGetNextLoyaltyRequirement(traderId, out nextLevel, out requiredPlayerLevel, out requiredValue, out requiredSpend);

    public long GetTraderTradeVolume(int traderId) => Trader.GetTraderTradeVolume(traderId);
    public void AddTraderTradeVolume(int traderId, long amount) => Trader.AddTraderTradeVolume(traderId, amount);
    public static string FormatAbbreviated(long value) => TraderService.FormatAbbreviated(value);
    #endregion

    #region ================ 가격 / 재고 =========================================================
    public int GetBuyPrice(TraderData trader, ItemData item) => Trader.GetBuyPrice(trader, item);
    public int GetSellPrice(TraderData trader, ItemData item) => Trader.GetSellPrice(trader, item);
    public Define.Currency GetTraderCurrency(TraderData trader) => Trader.GetTraderCurrency(trader);

    public float GetTraderRestockRemaining(int traderId) => Trader.GetTraderRestockRemaining(traderId);
    public void ResetTraderRestock(int traderId) => Trader.ResetTraderRestock(traderId);

    public int GetItemStock(TraderData trader, int itemId) => Trader.GetItemStock(trader, itemId);
    public bool ConsumeItemStock(TraderData trader, int itemId, int count) => Trader.ConsumeItemStock(trader, itemId, count);

    // Fence 중고 진열
    public IReadOnlyList<TraderService.FenceOffer> GetFenceOffers(TraderData trader) => Trader.GetFenceOffers(trader);
    public bool TryGetFenceOffer(TraderData trader, int itemId, out TraderService.FenceOffer offer) => Trader.TryGetFenceOffer(trader, itemId, out offer);

    public int GetPurchasedCount(TraderData trader, int itemId) => Trader.GetPurchasedCount(trader, itemId);
    public int GetRemainingBuyLimit(TraderData trader, int itemId) => Trader.GetRemainingBuyLimit(trader, itemId);
    public void AddPurchasedCount(TraderData trader, int itemId, int count) => Trader.AddPurchasedCount(trader, itemId, count);
    #endregion

    #region ================ 보험 / 치료 =========================================================
    // 컨텍스트 메뉴 "보험들기"
    public bool TryInsureItem(ItemData item, TraderData trader, out int cost)
        => TraderTransactions.TryInsure(Stats, Trader, item, trader, out cost);

    public int GetInsuranceCost(ItemData item, TraderData trader)
        => TraderTransactions.GetInsuranceCost(Trader, item, trader);

    // 레이드 후 상인 치료
    public bool TryHealAtTrader(TraderData trader, out int cost)
        => TraderTransactions.TryHeal(Stats, Health, trader, out cost);


    // 레이드 후 치료 화면: 선택한 항목을 결제하고 적용
    public bool TryApplyTreatment(TraderData trader, List<TreatmentOption> options, out int paid)
        => AfterRaidTreatmentService.TryApply(Stats, Health, trader, options, out paid);

    #endregion
}
