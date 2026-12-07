using System;
using System.Collections.Generic;
using Scripts.Controller.Player;

// 장비/아이템 딕셔너리/탄창/무게. 실제 로직은 InventoryService에 있고 여기선 위임만 한다.
public partial class GameManager
{
    #region ================ 장착 아이템 =========================================================
    // 장착한 무기
    public WeaponItemData CurrentWeapon
    {
        get { return Inventory.CurrentWeapon; }
        set { Inventory.CurrentWeapon = value; }
    }

    // 등에 맨 무기
    public WeaponItemData SecondaryWeapon
    {
        get { return Inventory.SecondaryWeapon; }
        set { Inventory.SecondaryWeapon = value; }
    }

    // 권총
    public WeaponItemData PistolWeapon
    {
        get { return Inventory.PistolWeapon; }
        set { Inventory.PistolWeapon = value; }
    }

    public Dictionary<Define.ArmorType, ArmorItemData> CurrentArmor
    {
        get { return Inventory.CurrentArmor; }
        set { Inventory.CurrentArmor = value; }
    }

    public int GetArmorClass(Define.BodyPart part) => Inventory.GetArmorClass(part);
    public int TotalArmorErgonomics => Inventory.TotalArmorErgonomics;
    public int TotalArmorTurnSpeed => Inventory.TotalArmorTurnSpeed;

    public void DamageArmor(Define.BodyPart part, int amount) => Inventory.DamageArmor(part, amount);
    public void DamageWeaponDurability(int amount) => Inventory.DamageWeaponDurability(amount);

    // 전체 장비 스탯 적용
    public void RefreshAllEquipment() => Inventory.RefreshAllEquipment();

    // 장비 스탯 적용
    public void RefreshArmor(ArmorItemData armorItem, bool isStat) => Inventory.RefreshArmor(armorItem, isStat);
    #endregion

    #region ================ 아이템 저장소 =========================================================
    public Dictionary<int, ItemData> QuickSlotList
    {
        get { return Inventory.QuickSlotList; }
        set { Inventory.QuickSlotList = value; }
    }

    public Dictionary<int, ItemData> InvenItem
    {
        get { return Inventory.InvenItem; }
        set { Inventory.InvenItem = value; }
    }

    public Dictionary<int, ItemData> QuestStorageItem
    {
        get { return Inventory.QuestStorageItem; }
        set { Inventory.QuestStorageItem = value; }
    }

    public Dictionary<int, ItemData> PouchItem
    {
        get { return _gameData.PouchItem; }
        set { _gameData.PouchItem = value; }
    }

    public Dictionary<int, ItemData> RigItem
    {
        get { return _gameData.RigItem; }
        set { _gameData.RigItem = value; }
    }

    public Dictionary<int, ItemData> PocketItem
    {
        get { return _gameData.PocketItem; }
        set { _gameData.PocketItem = value; }
    }

    public Dictionary<int, ItemData> BackpackItem
    {
        get { return _gameData.BackpackItem; }
        set { _gameData.BackpackItem = value; }
    }

    // InvenItem(스태시) 딕셔너리에 아이템을 추가. 상점 구매처럼 UI 그리드를 거치지 않고
    // 데이터에 바로 반영해야 할 때 쓴다. 이미 같은 참조가 들어 있으면 중복 추가하지 않는다.
    public void AddInvenItem(ItemData item)
    {
        if (item == null) return;

        foreach (var kv in InvenItem)
        {
            if (kv.Value == item) return;
        }

        int key = 0;
        while (InvenItem.ContainsKey(key)) key++;
        InvenItem[key] = item;
    }

    // InvenItem 딕셔너리에서 참조가 일치하는 항목을 찾아 제거 (컨텍스트 메뉴 "버리기" 등에서 사용)
    public void RemoveInvenItem(ItemData item)
    {
        if (item == null) return;

        int keyToRemove = -1;
        foreach (var kv in InvenItem)
        {
            if (kv.Value == item)
            {
                keyToRemove = kv.Key;
                break;
            }
        }

        if (keyToRemove != -1)
        {
            InvenItem.Remove(keyToRemove);
        }
    }

    // 플레이어가 NPC와 상호작용할 때 슬롯 기능을 각각에 맞게 수행
    Action<ItemData, UI_GridContainer> _getSlotInteract;
    public void GetSlotInteract(ItemData item, UI_GridContainer container)
    {
        if (_getSlotInteract.IsNull() == false)
            _getSlotInteract.Invoke(item, container);
    }
    #endregion

    #region ================ 탄창 / 무게 =========================================================
    public MagazineItemData FindReloadableMagazine(string weaponCaliber, int weaponId = 0) => Inventory.FindReloadableMagazine(weaponCaliber, weaponId);
    public bool HasReloadableMagazine(string weaponCaliber, int weaponId = 0) => Inventory.HasReloadableMagazine(weaponCaliber, weaponId);
    public bool HasAmmo(string caliber) => Inventory.HasAmmo(caliber);
    public bool ReturnMagazineToInventory(MagazineItemData mag) => Inventory.ReturnMagazineToInventory(mag);
    public int LoadMagazine(MagazineItemData mag, string ammoCaliber, int amount) => Inventory.LoadMagazine(mag, ammoCaliber, amount);

    public float TotalCarryWeight => Inventory.GetTotalCarryWeight() + GetEquippedMagazineWeight();

    // 손에 든 무기에 꽂힌 탄창(탄약 포함)의 무게
    float GetEquippedMagazineWeight()
    {
        if (_player == null) return 0f;

        PlayerController controller = _player.GetComponent<PlayerController>();
        MagazineItemData mag = controller != null ? controller.GetActiveWeaponOrNull()?.LoadedMagazine : null;
        if (mag == null) return 0f;

        float total = mag.weight;
        if (mag.currentAmmoCount > 0 && mag.loadedAmmoId > 0
            && Managers.Data.CallItem(mag.loadedAmmoId) is AmmoItemData loadedAmmoData)
        {
            total += loadedAmmoData.weight * mag.currentAmmoCount;
        }
        return total;
    }
    #endregion
}