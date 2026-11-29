using System.Collections.Generic;

/// <summary>
/// 인벤토리 저장/불러오기 변환을 담당한다.
/// - 저장: ItemData 딕셔너리를 타입별(Use/Weapon/Armor)로 나눈 뒤 직렬화용 리스트(DataDictionary)로 변환한다.
/// - 불러오기: 직렬화 리스트를 딕셔너리로 되돌려 대상 저장소(Inven/QuestStorage/Pouch/Rig/Pocket/Backpack)에 채운다.
/// - Ammo/Magazine/Mod/Key/Junk는 기존 저장 방식부터가 Use/Weapon/Armor 3종류만 분할해왔던 한계라 동일하게 유지한다.
/// </summary>
public class InventoryPersistence
{
    readonly GameData _gameData;

    public InventoryPersistence(GameData gameData)
    {
        _gameData = gameData;
    }

    #region 저장 (딕셔너리 → 직렬화 리스트)

    /// <summary>모든 저장소(인벤토리/퀘스트 창고/파우치/조끼/주머니/배낭)를 직렬화용 리스트로 변환한다.</summary>
    public void SaveAll()
    {
        SaveStorage(_gameData.InvenItem,
            _gameData.InvenUseItem, _gameData.InvenWeaponItem, _gameData.InvenArmorItem,
            out _gameData.InvenUseItemData, out _gameData.InvenArmorItemData, out _gameData.InvenWeaponItemData);

        // 퀘스트 아이템 전용 창고 (InvenItem과 완전히 분리된 별도 딕셔너리)
        SaveStorage(_gameData.QuestStorageItem,
            _gameData.QuestStorageUseItem, _gameData.QuestStorageWeaponItem, _gameData.QuestStorageArmorItem,
            out _gameData.QuestStorageUseItemData, out _gameData.QuestStorageArmorItemData, out _gameData.QuestStorageWeaponItemData);

        // 파우치(보안 컨테이너) - 사망해도 유지되는 내용물도 완전 영속화 대상
        SaveStorage(_gameData.PouchItem,
            _gameData.PouchUseItem, _gameData.PouchWeaponItem, _gameData.PouchArmorItem,
            out _gameData.PouchUseItemData, out _gameData.PouchArmorItemData, out _gameData.PouchWeaponItemData);

        // 전술조끼(Rig) 내용물
        SaveStorage(_gameData.RigItem,
            _gameData.RigUseItem, _gameData.RigWeaponItem, _gameData.RigArmorItem,
            out _gameData.RigUseItemData, out _gameData.RigArmorItemData, out _gameData.RigWeaponItemData);

        // 주머니(Pocket) 내용물
        SaveStorage(_gameData.PocketItem,
            _gameData.PocketUseItem, _gameData.PocketWeaponItem, _gameData.PocketArmorItem,
            out _gameData.PocketUseItemData, out _gameData.PocketArmorItemData, out _gameData.PocketWeaponItemData);

        // 배낭(Backpack) 내용물
        SaveStorage(_gameData.BackpackItem,
            _gameData.BackpackUseItem, _gameData.BackpackWeaponItem, _gameData.BackpackArmorItem,
            out _gameData.BackpackUseItemData, out _gameData.BackpackArmorItemData, out _gameData.BackpackWeaponItemData);
    }

    /// <summary>
    /// 저장소 1개를 타입별 스크래치 딕셔너리로 나눈 뒤, 직렬화용 리스트 3개로 변환한다.
    /// </summary>
    static void SaveStorage(
        Dictionary<int, ItemData> src,
        Dictionary<int, UseItemData> use, Dictionary<int, WeaponItemData> weapon, Dictionary<int, ArmorItemData> armor,
        out List<DataDictionary<int, UseItemData>> useData,
        out List<DataDictionary<int, ArmorItemData>> armorData,
        out List<DataDictionary<int, WeaponItemData>> weaponData)
    {
        SplitItems(src, use, weapon, armor);

        useData = GameManager.ToDictionary<int, UseItemData>(use);
        armorData = GameManager.ToDictionary<int, ArmorItemData>(armor);
        weaponData = GameManager.ToDictionary<int, WeaponItemData>(weapon);
    }

    /// <summary>ItemData 딕셔너리를 타입별(Use/Weapon/Armor)로 나눠 담는다.</summary>
    static void SplitItems(Dictionary<int, ItemData> src,
        Dictionary<int, UseItemData> use, Dictionary<int, WeaponItemData> weapon, Dictionary<int, ArmorItemData> armor)
    {
        use.Clear(); weapon.Clear(); armor.Clear();
        if (src == null) return;

        foreach (var kv in src)
        {
            if (kv.Value is UseItemData u) use.Add(kv.Key, u);
            else if (kv.Value is ArmorItemData a) armor.Add(kv.Key, a);
            else if (kv.Value is WeaponItemData w) weapon.Add(kv.Key, w);
        }
    }

    #endregion

    #region 불러오기 (직렬화 리스트 → 딕셔너리)

    // 아래 6개는 대상 저장소만 다르다. (각각 완전히 분리된 저장소라 서로 섞이지 않는다.)
    public void FromInvenItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData target) where TValue : ItemData
        => AppendTo<TValue>(itemData, target.InvenItem);

    public void FromQuestStorageItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData target) where TValue : ItemData
        => AppendTo<TValue>(itemData, target.QuestStorageItem);

    public void FromPouchItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData target) where TValue : ItemData
        => AppendTo<TValue>(itemData, target.PouchItem);

    public void FromRigItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData target) where TValue : ItemData
        => AppendTo<TValue>(itemData, target.RigItem);

    public void FromPocketItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData target) where TValue : ItemData
        => AppendTo<TValue>(itemData, target.PocketItem);

    public void FromBackpackItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData target) where TValue : ItemData
        => AppendTo<TValue>(itemData, target.BackpackItem);

    /// <summary>직렬화 리스트를 딕셔너리로 복원해 대상 저장소에 이어 붙인다.</summary>
    static void AppendTo<TValue>(List<DataDictionary<int, TValue>> itemData, Dictionary<int, ItemData> target)
        where TValue : ItemData
    {
        Dictionary<int, TValue> dict = GameManager.FromDictionary<int, TValue>(itemData);

        foreach (int key in dict.Keys)
            target.Add(key, dict[key]);
    }

    #endregion
}
