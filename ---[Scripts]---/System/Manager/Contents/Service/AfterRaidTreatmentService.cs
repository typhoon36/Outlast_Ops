using System.Collections.Generic;
using UnityEngine;

/*
 * File : AfterRaidTreatmentService.cs
 * Desc : 레이드 후 상인 치료 계산과 적용.
 *        현재 부상 상태에서 치료 항목 목록(일반 체력 + 부위별 출혈/골절/파괴)을 만들고,
 *        선택한 항목의 비용을 합산해 결제한 뒤 HealthService를 통해 적용한다.
 */

public enum TreatmentKind
{
    GeneralHealth,  // 파괴되지 않은 모든 부위의 잃은 체력
    LightBleed,
    HeavyBleed,
    Fracture,
    Destroyed,      // 파괴된 부위를 되살리고 최대 체력까지 회복
}

public class TreatmentOption
{
    public TreatmentKind kind;
    public Define.BodyPart part;    // GeneralHealth에서는 의미 없음
    public int amount;              // GeneralHealth: 회복할 HP 합계, 그 외 0
    public int cost;                // 상인 통화 기준 (우호도 할인 적용 후)
    public bool isSelected = true;
}

public static class AfterRaidTreatmentService
{
    #region Names
    public static string GetPartName(Define.BodyPart part)
    {
        return part switch
        {
            Define.BodyPart.Head => Loc.Get("머리"),
            Define.BodyPart.Thorax => Loc.Get("흉부"),
            Define.BodyPart.Stomach => Loc.Get("복부"),
            Define.BodyPart.LeftArm => Loc.Get("왼팔"),
            Define.BodyPart.RightArm => Loc.Get("오른팔"),
            Define.BodyPart.LeftLeg => Loc.Get("왼다리"),
            Define.BodyPart.RightLeg => Loc.Get("오른다리"),
            _ => part.ToString(),
        };
    }

    public static string GetOptionName(TreatmentOption option)
    {
        string partName = GetPartName(option.part);

        return option.kind switch
        {
            TreatmentKind.GeneralHealth => Loc.Get("전반적인 건강 상태"),
            TreatmentKind.LightBleed => Loc.Format("{0} 약한 출혈", partName),
            TreatmentKind.HeavyBleed => Loc.Format("{0} 과출혈", partName),
            TreatmentKind.Fracture => Loc.Format("{0} 골절", partName),
            TreatmentKind.Destroyed => Loc.Format("{0} 파괴 (수술 필요)", partName),
            _ => option.kind.ToString(),
        };
    }
    #endregion

    #region Query
    /// <summary> 치료 가능한 상인(canHeal)을 찾는다. 설계상 1명. 없으면 null. </summary>
    public static TraderData FindHealer()
    {
        foreach (TraderData trader in Managers.Data.Traders)
        {
            if (trader.canHeal == true)
            {
                return trader;
            }
        }

        return null;
    }


    /// <summary> 현재 부상 상태에서 치료 항목을 만든다. 치료할 것이 없으면 빈 목록. </summary>
    public static List<TreatmentOption> BuildOptions(HealthService health, TraderData healer)
    {
        List<TreatmentOption> options = new List<TreatmentOption>();

        if (health == null || healer.IsNull() == true) return options;

        // 1) 일반 체력: 파괴되지 않은 부위의 잃은 체력 합계
        int missingHp = 0;

        for (int i = 0; i < (int)Define.BodyPart.MaxCount; i++)
        {
            BodyPartHealth bp = health.GetPart((Define.BodyPart)i);

            if (bp.IsDestroyed == true) continue;

            missingHp += Mathf.Max(0, bp.maxHp - bp.currentHp);
        }

        if (missingHp > 0)
        {
            options.Add(new TreatmentOption
            {
                kind = TreatmentKind.GeneralHealth,
                amount = missingHp,
                cost = ApplyDiscount(Mathf.CeilToInt(missingHp * healer.healCostPerHp), healer),
            });
        }

        // 2) 부위별 부상 (파괴 -> 과출혈 -> 약한 출혈 -> 골절 순)
        for (int i = 0; i < (int)Define.BodyPart.MaxCount; i++)
        {
            Define.BodyPart part = (Define.BodyPart)i;
            BodyPartHealth bp = health.GetPart(part);

            if (bp.IsDestroyed == true)
            {
                AddStateOption(options, TreatmentKind.Destroyed, part, healer.healCostDestroyed, healer);
            }

            if (bp.HasState(Define.BodyState.HeavyBleed) == true)
            {
                AddStateOption(options, TreatmentKind.HeavyBleed, part, healer.healCostHeavyBleed, healer);
            }

            if (bp.HasState(Define.BodyState.LightBleed) == true)
            {
                AddStateOption(options, TreatmentKind.LightBleed, part, healer.healCostLightBleed, healer);
            }

            if (bp.HasState(Define.BodyState.Fracture) == true)
            {
                AddStateOption(options, TreatmentKind.Fracture, part, healer.healCostFracture, healer);
            }
        }

        return options;
    }

    public static int GetSelectedCost(List<TreatmentOption> options)
    {
        int total = 0;

        if (options == null) return total;

        foreach (TreatmentOption option in options)
        {
            if (option.isSelected == true)
            {
                total += option.cost;
            }
        }

        return total;
    }
    #endregion

    #region Apply
    /// <summary>
    /// 선택한 항목을 결제하고 적용한다. 선택한 항목이 없거나 돈이 부족하면 false (아무것도 바뀌지 않음).
    /// </summary>
    public static bool TryApply(StatsService stats, HealthService health, TraderData healer, List<TreatmentOption> options, out int paid)
    {
        paid = 0;

        if (stats == null || health == null || healer.IsNull() == true || options == null) return false;

        int total = GetSelectedCost(options);

        if (total <= 0) return false;

        if (stats.TrySpend(healer.preferredCurrency, total) == false) return false;

        // 파괴 복구 -> 출혈/골절 제거 -> 일반 체력 순서로 적용
        foreach (TreatmentOption option in options)
        {
            if (option.isSelected == true && option.kind == TreatmentKind.Destroyed)
            {
                health.TraderReviveDestroyed(option.part);
            }
        }

        foreach (TreatmentOption option in options)
        {
            if (option.isSelected == false) continue;

            switch (option.kind)
            {
                case TreatmentKind.LightBleed:
                    health.TraderRemoveState(option.part, Define.BodyState.LightBleed);
                    break;
                case TreatmentKind.HeavyBleed:
                    health.TraderRemoveState(option.part, Define.BodyState.HeavyBleed);
                    break;
                case TreatmentKind.Fracture:
                    health.TraderRemoveState(option.part, Define.BodyState.Fracture);
                    break;
            }
        }

        foreach (TreatmentOption option in options)
        {
            if (option.isSelected == true && option.kind == TreatmentKind.GeneralHealth)
            {
                health.TraderHealGeneral();
            }
        }

        paid = total;
        return true;
    }
    #endregion

    #region Private
    static void AddStateOption(List<TreatmentOption> options, TreatmentKind kind, Define.BodyPart part, int baseCost, TraderData healer)
    {
        options.Add(new TreatmentOption
        {
            kind = kind,
            part = part,
            cost = ApplyDiscount(baseCost, healer),
        });
    }

    // 우호도 레벨 할인을 적용하고 상인 통화로 환산한다. (치료비 기준값은 Credit)
    static int ApplyDiscount(int baseCost, TraderData healer)
    {
        float discount = Managers.Game.Trader.GetTraderLoyaltyDiscount(healer.traderId);
        int discounted = Mathf.CeilToInt(baseCost * (1f - discount));

        return CurrencyExchange.ConvertFromRub(discounted, healer.preferredCurrency);
    }
    #endregion
}