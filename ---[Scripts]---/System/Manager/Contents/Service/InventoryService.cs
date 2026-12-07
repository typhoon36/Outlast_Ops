using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 인벤토리 기능의 단일 창구(Facade).
/// - 외부(Managers.Game.Inventory.XXX)에서 쓰는 API는 그대로 유지하고, 실제 구현은 기능별 클래스에 위임한다.
///   · InventoryWeightTracker   : 총 무게 계산/캐시
///   · InventoryEquipmentStats  : 방어등급/인체공학/이동속도 보정/내구도
///   · InventoryAmmoService     : 탄약/탄창 장전, 탐색, 반납
///   · InventoryQuestService    : 퀘스트 제출 아이템/열쇠 집계와 차감
///   · InventoryPersistence     : 저장/불러오기 변환
/// - 이 클래스에는 GameData를 감싼 접근자와 용량 계산만 직접 둔다.
/// </summary>
public class InventoryService
{
    readonly GameData _gameData;

    readonly InventoryWeightTracker _weight;
    readonly InventoryEquipmentStats _equipment;
    readonly InventoryAmmoService _ammo;
    readonly InventoryQuestService _quest;
    readonly InventoryPersistence _persistence;

    public InventoryService(GameData gameData)
    {
        _gameData = gameData;

        _weight = new InventoryWeightTracker(gameData);
        _equipment = new InventoryEquipmentStats(gameData);
        _ammo = new InventoryAmmoService(_weight.MarkDirty);
        _quest = new InventoryQuestService(gameData);
        _persistence = new InventoryPersistence(gameData);
    }

    /// <summary>전역 이벤트 구독을 해제한다. (GameManager가 서비스를 교체/종료할 때 호출)</summary>
    public void Dispose() => _weight.Dispose();

    #region GameData 접근자

    public Dictionary<int, ItemData> InvenItem
    {
        get { return _gameData.InvenItem; }
        set { _gameData.InvenItem = value; }
    }

    public Dictionary<int, ItemData> QuestStorageItem
    {
        get { return _gameData.QuestStorageItem; }
        set { _gameData.QuestStorageItem = value; }
    }

    public Dictionary<int, ItemData> QuickSlotList
    {
        get { return _gameData.QuickSlotList; }
        set { _gameData.QuickSlotList = value; }
    }

    public Dictionary<Define.ArmorType, ArmorItemData> CurrentArmor
    {
        get { return _gameData.CurrentArmor; }
        set { _gameData.CurrentArmor = value; }
    }

    public WeaponItemData CurrentWeapon
    {
        get { return _gameData.CurrentWeapon; }
        set { _gameData.CurrentWeapon = value; }
    }

    // 주무기 2. 권총(권총집)/근접무기는 게임 전체에 데이터 필드가 없어 의도적으로 미포함.
    public WeaponItemData SecondaryWeapon
    {
        get { return _gameData.SecondaryWeapon; }
        set { _gameData.SecondaryWeapon = value; }
    }

    // CurrentWeapon/SecondaryWeapon과 동일 패턴(단일 필드, GameData에 직접 저장 -> 재시작 후에도 유지).
    public WeaponItemData PistolWeapon
    {
        get { return _gameData.PistolWeapon; }
        set { _gameData.PistolWeapon = value; }
    }

    #endregion

    #region 용량 (데이터 기반 용량 판정)

    // [현재 외부 호출처 없음] 삭제 후보: PocketCells / GetTotalCapacityCells / GetUsedCapacityCells / HasFreeSpaceFor
    public const int PocketCells = 4;

    /// <summary>주머니 + 보안 컨테이너 + 조끼 + 배낭의 전체 칸 수.</summary>
    public int GetTotalCapacityCells()
    {
        int total = PocketCells;

        total += GetContainerCells(Define.ArmorType.SecureContainer,
            ArmorItemData.DefaultSecureContainerCols, ArmorItemData.DefaultSecureContainerRows);
        total += GetContainerCells(Define.ArmorType.Vest,
            ArmorItemData.DefaultRigCols, ArmorItemData.DefaultRigRows);
        total += GetContainerCells(Define.ArmorType.Backpack,
            ArmorItemData.DefaultBackpackCols, ArmorItemData.DefaultBackpackRows);

        return total;
    }

    /// <summary>장착한 컨테이너 방어구의 칸 수. 데이터에 값이 없으면 기본 크기를 쓴다. 미장착이면 0.</summary>
    int GetContainerCells(Define.ArmorType type, int defaultCols, int defaultRows)
    {
        if (!_gameData.CurrentArmor.TryGetValue(type, out ArmorItemData armor) || armor == null) return 0;

        int cols = armor.containerCols > 0 ? armor.containerCols : defaultCols;
        int rows = armor.containerRows > 0 ? armor.containerRows : defaultRows;
        return cols * rows;
    }

    /// <summary>인벤토리 아이템이 차지한 칸 수 합계.</summary>
    public int GetUsedCapacityCells()
    {
        int used = 0;
        foreach (var item in _gameData.InvenItem.Values)
        {
            if (item == null) continue;
            used += Mathf.Max(1, item.gridWidth) * Mathf.Max(1, item.gridHeight);
        }
        return used;
    }

    /// <summary>item 하나를 더 넣을 자리가 있는지.</summary>
    public bool HasFreeSpaceFor(ItemData item)
    {
        if (item == null) return false;
        int need = Mathf.Max(1, item.gridWidth) * Mathf.Max(1, item.gridHeight);
        return GetTotalCapacityCells() - GetUsedCapacityCells() >= need;
    }

    #endregion

    #region 위임: 무게 / 장비 수치

    public void MarkWeightDirty() => _weight.MarkDirty();
    public float GetTotalCarryWeight() => _weight.GetTotalCarryWeight();

    public int TotalArmorErgonomics => _equipment.TotalArmorErgonomics;
    public int TotalArmorTurnSpeed => _equipment.TotalArmorTurnSpeed;
    public float ArmorMoveSpeedMultiplier => _equipment.ArmorMoveSpeedMultiplier;
    public int GetArmorClass(Define.BodyPart part) => _equipment.GetArmorClass(part);
    public void RefreshAllEquipment() => _equipment.RefreshAllEquipment();
    public void RefreshArmor(ArmorItemData armorItem, bool isEquipping) => _equipment.RefreshArmor(armorItem, isEquipping);
    public void DamageArmor(Define.BodyPart part, int amount) => _equipment.DamageArmor(part, amount);
    public void DamageWeaponDurability(int amount) => _equipment.DamageWeaponDurability(amount);

    #endregion

    #region 위임: 탄약 / 탄창

    public int LoadMagazine(MagazineItemData mag, string ammoCaliber, int amount) => _ammo.LoadMagazine(mag, ammoCaliber, amount);
    public MagazineItemData FindReloadableMagazine(string weaponCaliber, int weaponId = 0) => _ammo.FindReloadableMagazine(weaponCaliber, weaponId);
    public bool HasReloadableMagazine(string weaponCaliber, int weaponId = 0) => _ammo.HasReloadableMagazine(weaponCaliber, weaponId);
    public bool HasAmmo(string caliber) => _ammo.HasAmmo(caliber);
    public bool ReturnMagazineToInventory(MagazineItemData mag) => _ammo.ReturnMagazineToInventory(mag);
    public AmmoItemData ConsumeAmmo(string caliber, int amount) => _ammo.ConsumeAmmo(caliber, amount);

    #endregion

    #region 위임: 퀘스트 아이템 / 열쇠

    public int CountItemAcrossPlayer(int itemId, bool requireFoundInRaid = false)
        => _quest.CountItemAcrossPlayer(itemId, requireFoundInRaid);

    public KeyItemData FindKeyForDoor(string doorId) => _quest.FindKeyForDoor(doorId);
    public bool ConsumeKeyCharge(KeyItemData key) => _quest.ConsumeKeyCharge(key);

    public bool TryConsumeItemAcrossPlayer(int itemId, int count, bool requireFoundInRaid = false)
        => _quest.TryConsumeItemAcrossPlayer(itemId, count, requireFoundInRaid);

    public bool TryConsumeQuestItems(IReadOnlyList<QuestTargetData> targets) => _quest.TryConsumeQuestItems(targets);

    #endregion

    #region 위임: 저장 / 불러오기

    public void ToInvenItem() => _persistence.SaveAll();

    public void FromInvenItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData targetGameData) where TValue : ItemData
        => _persistence.FromInvenItem<TValue>(itemData, targetGameData);

    public void FromQuestStorageItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData targetGameData) where TValue : ItemData
        => _persistence.FromQuestStorageItem<TValue>(itemData, targetGameData);

    public void FromPouchItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData targetGameData) where TValue : ItemData
        => _persistence.FromPouchItem<TValue>(itemData, targetGameData);

    public void FromRigItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData targetGameData) where TValue : ItemData
        => _persistence.FromRigItem<TValue>(itemData, targetGameData);

    public void FromPocketItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData targetGameData) where TValue : ItemData
        => _persistence.FromPocketItem<TValue>(itemData, targetGameData);

    public void FromBackpackItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData targetGameData) where TValue : ItemData
        => _persistence.FromBackpackItem<TValue>(itemData, targetGameData);

    public void FromExtraItems(GameData targetGameData) => _persistence.FromExtraItems(targetGameData);

    #endregion
}