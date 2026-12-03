using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * File : MagazineItemData.cs
 * Desc : 탄창 아이템 데이터.
 *        구경, 용량, 장전된 탄약, 호환 무기 목록을 가지며 탄약 장전(LoadAmmo)을 처리한다.
 */
[Serializable]
public class MagazineItemData : ItemData
{
    public string caliber;
    public int capacity;
    public int loadedAmmoId = -1;
    public int currentAmmoCount;

    public string sizeModText = "";          // 예: "아래쪽:+1"
    public string malfunctionChanceText = ""; // 예: "매우 낮음"

    public List<string> compatibleItemNames = new List<string>(); // "호환 가능한 물품" 드롭다운 목록

    // 호환 무기 개별 화이트리스트(옵션). 비어있으면 caliber 일치만으로 장착 가능(기존 동작과 동일, 회귀 없음).
    // 타르코프처럼 "구경은 같아도 이 무기엔 안 맞는 탄창" 표현용 (예: AK 계열 전용 탄창).
    public List<int> compatibleWeaponIds = new List<int>();

    [NonSerialized] public GameObject charEquipment;

    // WeaponController.AttachMagazine에서 caliber 체크 다음으로 호출.
    public bool IsCompatibleWith(int weaponId)
        => compatibleWeaponIds == null || compatibleWeaponIds.Count == 0 || compatibleWeaponIds.Contains(weaponId);

    public bool IsEmpty => currentAmmoCount <= 0;
    public bool IsFull => currentAmmoCount >= capacity;

    public MagazineItemData MagazineClone()
    {
        MagazineItemData mag = new MagazineItemData();
        mag.caliber = this.caliber;
        mag.capacity = this.capacity;
        mag.loadedAmmoId = this.loadedAmmoId;
        mag.currentAmmoCount = this.currentAmmoCount;
        mag.charEquipment = this.charEquipment;
        mag.sizeModText = this.sizeModText;
        mag.malfunctionChanceText = this.malfunctionChanceText;
        mag.compatibleItemNames = new List<string>(this.compatibleItemNames);
        mag.compatibleWeaponIds = new List<int>(this.compatibleWeaponIds);
        return mag;
    }

    public int LoadAmmo(AmmoItemData ammo, int amount)
    {
        if (ammo == null || amount <= 0) return 0;
        if (ammo.caliber != caliber) return 0;
        if (currentAmmoCount > 0 && loadedAmmoId != ammo.id) return 0;

        int loaded = Mathf.Min(capacity - currentAmmoCount, amount);
        if (loaded <= 0) return 0;

        loadedAmmoId = ammo.id;
        currentAmmoCount += loaded;
        return loaded;
    }

    public bool TryEjectRound(out int ammoId)
    {
        ammoId = -1;
        if (currentAmmoCount <= 0) return false;

        ammoId = loadedAmmoId;
        currentAmmoCount--;
        if (currentAmmoCount == 0) loadedAmmoId = -1;
        return true;
    }
}