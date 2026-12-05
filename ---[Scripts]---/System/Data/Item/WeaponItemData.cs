using System;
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

    // ── 리볼버 실린더(탈착 탄창 없음) 상태: 스태시에서 드래그&드롭으로 장전하고 세이브에 남긴다 ──
    public int cylinderAmmoId = -1;
    public int cylinderAmmoCount = 0;
    public int cylinderCapacity = 6;

    // 탄창 없이 지급되는 권총 = 리볼버 (R08). CSV 빈 칸이 0으로 파싱돼도 걸리도록 id<=0 도 허용.
    public bool IsRevolver => weaponType == Define.WeaponType.Pistol && defaultMagId <= 0;
    public bool IsCylinderFull => cylinderAmmoCount >= cylinderCapacity;
    public bool CanLoadCylinder(AmmoItemData ammo)
        => ammo != null && ammo.caliber == caliber && (cylinderAmmoCount == 0 || cylinderAmmoId == ammo.id);

    // ── 탈착 탄창 상태: 스태시/인벤토리에서 드래그&드롭으로 꽂고 빼며, 세이브에 남긴다 ──
    // JsonUtility는 null 클래스 필드를 빈 객체로 저장/복원하므로, capacity > 0 인 것만 "실제 탄창"으로 본다.
    public MagazineItemData attachedMag;
    public int chamberedAmmoId = -1;   // 약실에 들어 있는 탄(AmmoItemData.id), 없으면 -1

    public MagazineItemData AttachedMag => (attachedMag != null && attachedMag.capacity > 0) ? attachedMag : null;
    public void SetAttachedMag(MagazineItemData mag) => attachedMag = mag;

    // ── 샷건 내장 튜브(탈착 불가): 컨트롤러가 이 객체를 그대로 물려받아 쓰므로 사격/장전 결과가 곧바로 남는다 ──
    // 스태시/보험 화면/인게임 어디서든 같은 값을 읽을 수 있고, 세이브에도 남는다.
    public MagazineItemData tubeMag;
    public MagazineItemData TubeMag => (tubeMag != null && tubeMag.capacity > 0) ? tubeMag : null;
    public void SetTubeMag(MagazineItemData mag) => tubeMag = mag;

    // 슬롯에 표시할 "현재/최대" 장전 탄약. 리볼버=실린더, 샷건=튜브, 그 외=꽂힌 탄창(없으면 0/0). 빈 무기는 "".
    public string AmmoDisplayText()
    {
        if (id == 0) return "";
        if (IsRevolver) return $"{cylinderAmmoCount}/{cylinderCapacity}";

        MagazineItemData mag = weaponType == Define.WeaponType.Shotgun ? TubeMag : AttachedMag;
        return mag == null ? "0/0" : $"{mag.currentAmmoCount}/{mag.capacity}";
    }

    // 산탄총(내장 튜브)과 리볼버(내장 실린더)는 탈착 탄창을 쓰지 않는다.
    public bool SupportsMagazine => weaponType != Define.WeaponType.Shotgun && !IsRevolver;
    public bool CanAttachMag(MagazineItemData mag)
        => mag != null && SupportsMagazine && mag.caliber == caliber && mag.IsCompatibleWith(id);

    public int LoadCylinder(AmmoItemData ammo, int amount)
    {
        if (!IsRevolver || !CanLoadCylinder(ammo) || amount <= 0) return 0;
        int loaded = Mathf.Min(cylinderCapacity - cylinderAmmoCount, amount);
        if (loaded <= 0) return 0;
        cylinderAmmoId = ammo.id;
        cylinderAmmoCount += loaded;
        Debug.Log($"[Fire] LoadCylinder data#{GetHashCode()} id={id} +{loaded} -> {cylinderAmmoCount}/{cylinderCapacity} ammoId={cylinderAmmoId}"); // TODO(디버그)
        return loaded;
    }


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
        weapon.cylinderAmmoId = this.cylinderAmmoId;
        weapon.cylinderAmmoCount = this.cylinderAmmoCount;
        weapon.cylinderCapacity = this.cylinderCapacity;
        weapon.attachedMag = this.AttachedMag != null ? this.AttachedMag.ItemClone() as MagazineItemData : null;
        weapon.chamberedAmmoId = this.chamberedAmmoId;
        weapon.tubeMag = this.TubeMag != null ? this.TubeMag.ItemClone() as MagazineItemData : null;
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