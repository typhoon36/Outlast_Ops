using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/*
 * 무기 아이템 데이터
 */

[Serializable]
public class WeaponItemData : EquipmentData, IRepairable
{
    public Define.WeaponType weaponType = Define.WeaponType.Unknown;
    public string caliber;

    // 무기 구매/스폰 시 기본으로 장착되는 탄창의 MagazineItemData.id.
    // -1이면 탄창 없이 지급(기존 동작과 동일, 회귀 없음).
    public int defaultMagId = -1;


    public float baseErgonomics = 0f;
    public float baseRecoilModifierPercent = 0f;

    public int durability = 100;
    public int maxDurability = 100;

    public const float DURABILITY_LOSS_PER_SHOT = 0.08f;
    public const float ACCURACY_DEGRADE_THRESHOLD = 0.93f;
    public const float JAM_THRESHOLD_RATIO = 0.40f;
    public const float JAM_MAX_CHANCE_PER_SHOT = 0.12f;

    public float DurabilityRatio => maxDurability <= 0 ? 0f : (float)durability / maxDurability;

    public bool NeedsRepair() => durability < maxDurability;
    public int CurrentRepairValue() => durability;
    public int MaxRepairValue() => maxDurability;

    public int RepairCost(TraderData trader, int targetValue)
    {
        int target = Mathf.Clamp(targetValue, durability, maxDurability);
        int missing = target - durability;
        if (missing <= 0 || maxDurability <= 0) return 0;

        float ratio = (float)missing / maxDurability;
        float multiplier = RepairRules.RepairCostMultiplier(trader);
        return Mathf.Max(1, Mathf.CeilToInt(itemPrice * ratio * multiplier));
    }

    public void ApplyRepair(TraderData trader, int targetValue)
    {
        int target = Mathf.Clamp(targetValue, durability, maxDurability);
        int points = target - durability;
        if (points <= 0) return;

        maxDurability = Mathf.Max(1, maxDurability - RepairRules.RollLoss(trader, points));
        durability = Mathf.Min(target, maxDurability);
    }

    public int RepairCost(TraderData trader = null) => RepairCost(trader, maxDurability);
    public void ApplyRepair(TraderData trader = null) => ApplyRepair(trader, maxDurability);

    [NonSerialized]
    public GameObject charEquipment;

    public WeaponItemData WeaponClone()
    {
        WeaponItemData weapon = new WeaponItemData();

        (this as EquipmentData).EquipmentClone(weapon);

        weapon.weaponType = this.weaponType;
        weapon.caliber = this.caliber;
        weapon.defaultMagId = this.defaultMagId;
        weapon.durability = this.durability;
        weapon.maxDurability = this.maxDurability;
        weapon.baseErgonomics = this.baseErgonomics;
        weapon.baseRecoilModifierPercent = this.baseRecoilModifierPercent;
        weapon.charEquipment = this.charEquipment;

        return weapon;
    }

    public override bool CanQuickSlot => true;
    public override void OnQuickSlot() { }

}