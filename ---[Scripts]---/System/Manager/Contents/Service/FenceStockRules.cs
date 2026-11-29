using UnityEngine;

/*
 * File: FenceStockRules.cs
 * Desc: Fence(중고 상인) 진열 상품의 내구도 처리 규칙.
 *       - 어떤 아이템이 내구도 비율을 가질 수 있는지 판정
 *       - 구매한 개체에 내구도 비율을 적용
 *       - 내구도에 따른 가격 배율
 */
public static class FenceStockRules
{
    // 내구도 0%일 때 정가 대비 가격 비율(내구도 100%면 1.0). 값이 낮을수록 낡은 물건이 더 싸다.
    public const float MIN_PRICE_RATIO = 0.4f;

    /// <summary> 내구도 비율을 줄여 팔 수 있는 아이템인가. (무기, 보호 부위가 있는 방어구) </summary>
    public static bool SupportsCondition(ItemData item)
    {
        if (item is WeaponItemData weapon) return weapon.maxDurability > 0;

        if (item is ArmorItemData armor)
            return armor.maxDurability > 0 && armor.coveredParts != null && armor.coveredParts.Count > 0;
        
        if (item is UseItemData use) return use.maxUseValue > 1;

        return false;
    }

    /// <summary> 내구도 비율(0~1)에 따른 가격 배율. </summary>
    public static float GetPriceMultiplier(float conditionRatio)
        => Mathf.Lerp(MIN_PRICE_RATIO, 1f, Mathf.Clamp01(conditionRatio));

    public static int ToPercent(float conditionRatio)
        => Mathf.RoundToInt(Mathf.Clamp01(conditionRatio) * 100f);

    /// <summary>
    /// 복제된 개체(CallItem 결과)의 현재 내구도를 비율만큼 낮춘다. 최대 내구도는 그대로 둔다.
    /// 방어구는 모든 부위 내구도를 같은 값으로 맞춘다.
    /// </summary>
    public static void ApplyCondition(ItemData item, float conditionRatio)
    {
        float ratio = Mathf.Clamp01(conditionRatio);

        if (item is WeaponItemData weapon && weapon.maxDurability > 0)
        {
            weapon.durability = Mathf.Clamp(Mathf.RoundToInt(weapon.maxDurability * ratio), 1, weapon.maxDurability);
            return;
        }

        if (item is ArmorItemData armor && SupportsCondition(armor))
        {
            int value = Mathf.Clamp(Mathf.RoundToInt(armor.maxDurability * ratio), 1, armor.maxDurability);
            armor.durability = value;

            foreach (Define.BodyPart part in armor.coveredParts)
                armor.SetPartDurability(part, value);
        }

        if (item is UseItemData use && use.maxUseValue > 1)
        {
            use.currentValue = Mathf.Clamp(Mathf.RoundToInt(use.maxUseValue * ratio), 1, use.maxUseValue);
            return;
        }
    }
}