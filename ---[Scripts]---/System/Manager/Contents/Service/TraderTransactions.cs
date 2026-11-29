using UnityEngine;

/// <summary>
/// 상인과의 거래 중 여러 서비스를 조합하는 로직(보험 가입, 치료)을 담당합니다.
/// 상태를 갖지 않으며, Stats/Health 등은 Init/LoadGame에서 교체되므로
/// 호출 때마다 현재 서비스 인스턴스를 전달받습니다.
/// </summary>
public static class TraderTransactions
{
    /// <summary>
    /// 보험료 계산 (우호도 할인 포함). 화면 표시와 실제 결제가 같은 값을 쓰도록 한 곳에서 계산합니다.
    /// </summary>
    public static int GetInsuranceCost(TraderService traderService, ItemData item, TraderData trader)
    {
        if (item == null || trader == null) return 0;
        float discount = traderService.GetTraderLoyaltyDiscount(trader.traderId);
        float rate = Mathf.Max(0.01f, trader.insuranceRate * (1f - discount));
        return Mathf.Max(1, Mathf.CeilToInt(item.GetPrice(trader.preferredCurrency) * rate));
    }

    /// <summary>
    /// 아이템에 보험을 겁니다. 보험료를 지불할 수 없으면 아무것도 바꾸지 않고 false를 반환합니다.
    /// </summary>
    public static bool TryInsure(StatsService stats, TraderService traderService, ItemData item, TraderData trader, out int cost)
    {
        cost = 0;

        if (item == null || trader == null) return false;
        if (!trader.canInsure) return false;
        if (item.isInsured) return false;

        cost = GetInsuranceCost(traderService, item, trader);
        Define.Currency currency = trader.preferredCurrency;

        if (!stats.TrySpend(currency, cost)) return false;

        item.isInsured = true;
        item.insuredTraderId = trader.traderId;
        return true;
    }

    /// <summary>
    /// 레이드 후 상인에게 치료를 받습니다. 치료할 곳이 없거나 비용을 낼 수 없으면 false입니다.
    /// </summary>
    public static bool TryHeal(StatsService stats, HealthService health, TraderData trader, out int cost)
    {
        cost = 0;

        if (trader == null || !trader.canHeal) return false;

        cost = health.GetHealCost(trader.healCostPerHp);

        if (cost <= 0) return false; // 이미 만피 상태 - 치료할 게 없음
        if (!stats.TrySpend(trader.preferredCurrency, cost)) return false;

        health.TraderHeal();
        return true;
    }
}