using UnityEngine;

/// 수리 열화 계산과 수리업자 표시 문구를 관리합니다.
public static class RepairRules
{
    const float BaseLoss = 0.05f;
    const float QualityLoss = 0.20f;
    const float Spread = 0.25f;

    public static float LossRate(TraderData trader)
    {
        float q = Mathf.Clamp01(trader != null ? trader.repairQualityRatio : 1f);
        return BaseLoss + QualityLoss * (1f - q);
    }

    public static float RepairCostMultiplier(TraderData trader)
    {
        if (trader == null) return 1f;
        float loyaltyDiscount = Managers.Game.Trader.GetTraderLoyaltyDiscount(trader.traderId);
        return trader.repairCostMultiplier * (1f - loyaltyDiscount);
    }

    // 방어구 수리
    public static void GetArmorLossRange(ArmorItemData armor, TraderData trader, int points, out float min, out float max)
    {
        if (points <= 0)
        {
            min = 0f;
            max = 0f;
            return;
        }

        if (armor == null || armor.material == Define.ArmorMaterial.Unknown)
        {
            GetLossRange(trader, points, out min, out max);
            return;
        }

        GetArmorDegradationRange(armor.material, out float minRatio, out float maxRatio);
        float quality = Mathf.Max(0f, trader != null ? trader.repairQualityRatio : 1f);
        float maxDurability = Mathf.Max(0, armor.maxDurability);
        min = minRatio * maxDurability * quality;
        max = maxRatio * maxDurability * quality;
    }

    static void GetArmorDegradationRange(Define.ArmorMaterial material, out float min, out float max)
    {
        switch (material)
        {
            case Define.ArmorMaterial.UHMWPE:
            case Define.ArmorMaterial.Steel:
                min = 0.01f;
                max = 0.03f;
                break;
            case Define.ArmorMaterial.Aramid:
            case Define.ArmorMaterial.Fabric:
                min = 0.03f;
                max = 0.07f;
                break;
            case Define.ArmorMaterial.Titanium:
                min = 0.06f;
                max = 0.10f;
                break;
            case Define.ArmorMaterial.Combined:
                min = 0.10f;
                max = 0.15f;
                break;
            case Define.ArmorMaterial.Ceramic:
                min = 0.17f;
                max = 0.22f;
                break;
            default:
                min = 0f;
                max = 0f;
                break;
        }
    }

    public static int RollArmorLoss(ArmorItemData armor, TraderData trader, int points)
    {
        GetArmorLossRange(armor, trader, points, out float min, out float max);
        return Mathf.RoundToInt(Random.Range(min, max));
    }

    public static void GetLossRange(TraderData trader, int points, out float min, out float max)
    {
        float c = LossRate(trader) * Mathf.Max(0, points);
        min = c * (1f - Spread);
        max = c * (1f + Spread);
    }

    public static int RollLoss(TraderData trader, int points)
    {
        GetLossRange(trader, points, out float min, out float max);
        return Mathf.RoundToInt(Random.Range(min, max));
    }

    static float QualityMultiplier(TraderData trader) => Mathf.Max(0f, trader != null ? trader.repairQualityRatio : 1f);

    public static string QualityLabel(TraderData t) => QualityMultiplier(t) < 0.9f
        ? Loc.Get("좋음")
        : QualityMultiplier(t) < 1.2f
        ? Loc.Get("보통")
        : Loc.Get("끔찍함");

    public static string QualityLine(TraderData t) => QualityMultiplier(t) < 0.9f
        ? Loc.Get("좋은 수리 품질")
        : QualityMultiplier(t) < 1.2f
        ? Loc.Get("보통 수리 품질")
        : Loc.Get("끔찍함 수리 품질");
}