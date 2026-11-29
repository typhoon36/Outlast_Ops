using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * 방어구 아이템 데이터
 */

[Serializable]
public class ArmorItemData : EquipmentData, IRepairable
{
    public Define.ArmorType armorType = Define.ArmorType.Unknown;
    public int armorClass = 0;
    public int durability = 100;
    public int maxDurability = 100;
    public List<Define.BodyPart> coveredParts = new List<Define.BodyPart>();
    public Define.ArmorMaterial material = Define.ArmorMaterial.Unknown;

    // 파괴율(0~1). 값이 클수록 같은 피격 데미지에도 내구도가 더 크게 깎인다.
    public float destructibility = 1f;

    // 관통 실패(비관통) 시 그래도 전달되는 피해 비율(0~1). CombatMath에서 하드코딩됐던
    // 0.15f를 아이템별로 대체하기 위한 필드. 시트에 값이 없으면 기존 기본값 0.15f로 폴백.
    public float bluntThroughput = 0.15f;

    // 인체공학 페널티(무기 조작감에 영향, 음수일수록 나쁨).
    public int ergonomics = 0;

    // 회전 속도 페널티(마우스 감도에 영향, 음수일수록 나쁨).
    public int turnSpeed = 0;

    // ── 부위(파츠)별 개별 내구도 ──────────────────────────────────────────
    // Dictionary는 JsonUtility로 저장이 안 되므로 리스트+Serializable 엔트리로 구성.
    [Serializable]
    public class PartDurabilityEntry
    {
        public Define.BodyPart part;
        public int durability;
    }

    public List<PartDurabilityEntry> partDurabilities = new List<PartDurabilityEntry>();

    /// <summary>
    /// 최초 접근 시 coveredParts 각각을 내구도 값으로 채워 마이그레이션한다.
    /// </summary>
    void EnsurePartDurabilities()
    {
        if (partDurabilities.Count > 0) return;

        foreach (Define.BodyPart part in coveredParts)
        {
            partDurabilities.Add(new PartDurabilityEntry { part = part, durability = this.durability });
        }
    }

    public int GetPartDurability(Define.BodyPart part)
    {
        EnsurePartDurabilities();
        PartDurabilityEntry e = partDurabilities.Find(x => x.part == part);
        return e != null ? e.durability : this.durability;
    }

    public void SetPartDurability(Define.BodyPart part, int value)
    {
        EnsurePartDurabilities();
        value = Mathf.Clamp(value, 0, maxDurability);

        PartDurabilityEntry e = partDurabilities.Find(x => x.part == part);
        if (e != null) e.durability = value;
        else partDurabilities.Add(new PartDurabilityEntry { part = part, durability = value });
    }

    // 특정 부위만 내구도를 소모시킨다 (예: 흉부 피격 시 등판/어깨 파츠는 그대로 유지).
    public void DamagePart(Define.BodyPart part, int amount)
    {
        if (amount <= 0) return;
        SetPartDurability(part, GetPartDurability(part) - amount);
    }

    // 가장 닳은 파츠 기준 요약치. 인벤토리 아이콘/한 줄 요약처럼 부위별로 나눠 보여주기 어려운 곳에서 사용.
    public int MinPartDurability()
    {
        EnsurePartDurabilities();
        if (partDurabilities.Count == 0) return durability;

        int min = maxDurability;
        foreach (PartDurabilityEntry e in partDurabilities)
            min = Mathf.Min(min, e.durability);
        return min;
    }

    public int moveSpeed = 0;

    // 조끼(Vest)/배낭(Backpack)일 때 실제 수납 그리드 크기. 0이면 아래 기본값으로 폴백.
    public int containerCols = 0;
    public int containerRows = 0;

    // 데이터에 값이 없을 때 쓰는 기본 용량 (UI_InvenPopup, InventoryService 공용 - 여기 한 곳에서만 관리)
    public const int DefaultRigCols = 4, DefaultRigRows = 2;
    public const int DefaultBackpackCols = 10, DefaultBackpackRows = 9;
    public const int DefaultSecureContainerCols = 2, DefaultSecureContainerRows = 2; // 기존 고정 파우치(2x2)와 동일한 기본값 유지

    [NonSerialized] public List<GameObject> charEquipment;

    public bool NeedsRepair()
    {
        EnsurePartDurabilities();
        return MinPartDurability() < maxDurability;
    }
    public int CurrentRepairValue() { EnsurePartDurabilities(); return MinPartDurability(); }
    public int MaxRepairValue() => maxDurability;

    // 커버하는 모든 파츠의 부족분을 합산해서 비용을 낸다 (전 파츠 일괄 수리).
    public int RepairCost(TraderData trader, int targetValue)
    {
        EnsurePartDurabilities();
        if (maxDurability <= 0 || partDurabilities.Count == 0) return 0;

        int target = Mathf.Clamp(targetValue, 0, maxDurability);
        int totalMissing = 0;
        foreach (PartDurabilityEntry e in partDurabilities)
            totalMissing += Mathf.Max(0, target - e.durability);
        if (totalMissing <= 0) return 0;

        float ratio = (float)totalMissing / (maxDurability * partDurabilities.Count);
        float multiplier = RepairRules.RepairCostMultiplier(trader);
        return Mathf.Max(1, Mathf.CeilToInt(itemPrice * ratio * multiplier));
    }

    public void ApplyRepair(TraderData trader, int targetValue)
    {
        EnsurePartDurabilities();
        int current = MinPartDurability();
        int target = Mathf.Clamp(targetValue, current, maxDurability);
        int points = target - current;
        if (points <= 0) return;

        int loss = RepairRules.RollArmorLoss(this, trader, points);
        int newMax = Mathf.Max(1, maxDurability - loss);
        foreach (PartDurabilityEntry e in partDurabilities)
            e.durability = Mathf.Min(Mathf.Max(e.durability, target), newMax);

        maxDurability = newMax;
        durability = MinPartDurability();
    }

    public int RepairCost(TraderData trader = null) => RepairCost(trader, maxDurability);
    public void ApplyRepair(TraderData trader = null) => ApplyRepair(trader, maxDurability);

    public ArmorItemData ArmorClone()
    {
        ArmorItemData armor = new ArmorItemData();

        (this as EquipmentData).EquipmentClone(armor);

        armor.armorType = this.armorType;
        armor.armorClass = this.armorClass;
        armor.durability = this.durability;
        armor.maxDurability = this.maxDurability;
        armor.coveredParts = this.coveredParts;
        armor.moveSpeed = this.moveSpeed;
        armor.containerCols = this.containerCols;
        armor.containerRows = this.containerRows;

        armor.material = this.material;
        armor.destructibility = this.destructibility;
        armor.bluntThroughput = this.bluntThroughput;
        armor.ergonomics = this.ergonomics;
        armor.turnSpeed = this.turnSpeed;

        armor.charEquipment = this.charEquipment;

        armor.partDurabilities = new List<PartDurabilityEntry>();

        foreach (PartDurabilityEntry e in this.partDurabilities)
        {
            armor.partDurabilities.Add
            (
                new PartDurabilityEntry
                {
                    part = e.part,
                    durability = e.durability
                }
            );
        }
        return armor;
    }
}