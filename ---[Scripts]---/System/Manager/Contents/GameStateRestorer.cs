using System.Collections.Generic;

/// <summary>
/// 세이브 파일에서 읽은 GameData를 런타임 형태로 복원합니다.
/// 파일 입출력과 서비스 생성은 하지 않고, 데이터 변환만 담당합니다.
/// </summary>
public static class GameStateRestorer
{
    /// <summary>
    /// 저장용 List를 Dictionary로 되돌리고, 구버전 세이브를 마이그레이션합니다.
    /// </summary>
    public static void RestoreCollections(GameManager game, GameData data)
    {
        data.DefaultPart =
            GameManager.FromDictionary<Define.DefaultPart, SkinnedData>(data.DefaultPartData);

        data.QuickSlotList =
            GameManager.FromDictionary<int, ItemData>(data.QuickSlotListData);

        data.CurrentArmor =
            GameManager.FromDictionary<Define.ArmorType, ArmorItemData>(data.CurrentArmorData);

        data.BodyParts =
            GameManager.FromDictionary<Define.BodyPart, BodyPartHealth>(data.BodyPartsData);

        data.TraderLoyalty =
            GameManager.FromDictionary<int, float>(data.TraderLoyaltyData);

        data.TraderTradeVolume =
            GameManager.FromDictionary<int, long>(data.TraderTradeVolumeData);

        game.SkillProgress =
            GameManager.FromDictionary<int, SkillProgress>(data.SkillProgressData);

        data.Wallet =
            GameManager.FromDictionary<Define.Currency, int>(data.WalletData);

        // 구버전 세이브 마이그레이션: 단일 Gold -> Wallet[Credit]
        if (data.Wallet.Count == 0 &&
            data.Gold != 0)
        {
            data.Wallet[Define.Currency.Credit] = data.Gold;
        }
    }

    /// <summary>
    /// 타입별로 나뉘어 저장된 아이템 목록을 인벤토리 딕셔너리로 복원합니다.
    /// 반드시 SaveData 교체 전에 호출해야 합니다.
    /// </summary>
    public static void RestoreInventoryItems(InventoryService inventory, GameData data)
    {
        inventory.FromInvenItem<UseItemData>(data.InvenUseItemData, data);
        inventory.FromInvenItem<ArmorItemData>(data.InvenArmorItemData, data);
        inventory.FromInvenItem<WeaponItemData>(data.InvenWeaponItemData, data);

        inventory.FromQuestStorageItem<UseItemData>(data.QuestStorageUseItemData, data);
        inventory.FromQuestStorageItem<ArmorItemData>(data.QuestStorageArmorItemData, data);
        inventory.FromQuestStorageItem<WeaponItemData>(data.QuestStorageWeaponItemData, data);

        inventory.FromPouchItem<UseItemData>(data.PouchUseItemData, data);
        inventory.FromPouchItem<ArmorItemData>(data.PouchArmorItemData, data);
        inventory.FromPouchItem<WeaponItemData>(data.PouchWeaponItemData, data);

        inventory.FromRigItem<UseItemData>(data.RigUseItemData, data);
        inventory.FromRigItem<ArmorItemData>(data.RigArmorItemData, data);
        inventory.FromRigItem<WeaponItemData>(data.RigWeaponItemData, data);

        inventory.FromPocketItem<UseItemData>(data.PocketUseItemData, data);
        inventory.FromPocketItem<ArmorItemData>(data.PocketArmorItemData, data);
        inventory.FromPocketItem<WeaponItemData>(data.PocketWeaponItemData, data);

        inventory.FromBackpackItem<UseItemData>(data.BackpackUseItemData, data);
        inventory.FromBackpackItem<ArmorItemData>(data.BackpackArmorItemData, data);
        inventory.FromBackpackItem<WeaponItemData>(data.BackpackWeaponItemData, data);

        // 탄약/탄창/열쇠/잡템 (구버전 세이브는 빈 리스트라 그대로 통과)
        inventory.FromExtraItems(data);
    }

    /// <summary>
    /// 퀵슬롯 배정을 복원합니다. 슬롯 번호 → 아이템 ID로 저장해 둔 값을 인벤토리의 실제 아이템에 다시 연결합니다.
    /// 아이템 본체는 JsonUtility로 복원되지 않으므로(ItemData가 abstract), 반드시 인벤토리 복원 이후에 호출해야 합니다.
    /// 구버전 세이브(ID 목록 없음)는 기존 값을 그대로 둡니다.
    /// </summary>
    public static void RestoreQuickSlots(GameData data)
    {
        if (data.QuickSlotItemIdData == null || data.QuickSlotItemIdData.Count == 0) return;

        Dictionary<int, int> ids = GameManager.FromDictionary<int, int>(data.QuickSlotItemIdData);
        Dictionary<int, ItemData> restored = new Dictionary<int, ItemData>();

        foreach (KeyValuePair<int, int> pair in ids)
        {
            ItemData found = FindItemById(data, pair.Value);

            // 그사이 사용/판매로 사라진 아이템이면 그 슬롯은 비운다.
            if (found != null) restored[pair.Key] = found;
        }

        data.QuickSlotList = restored;
    }

    // 레이드에 들고 가는 곳(주머니 → 조끼 → 배낭)부터, 마지막으로 스태시 순서로 같은 ID의 아이템을 찾는다.
    static ItemData FindItemById(GameData data, int itemId)
    {
        Dictionary<int, ItemData>[] storages =
        {
            data.PocketItem, data.RigItem, data.BackpackItem, data.InvenItem
        };

        foreach (Dictionary<int, ItemData> storage in storages)
        {
            if (storage == null) continue;

            foreach (ItemData item in storage.Values)
            {
                if (item != null && item.id == itemId) return item;
            }
        }

        return null;
    }

    /// <summary>
    /// 세이브에 없는 정적 데이터(대사 등)를 DataManager 원본에서 다시 연결하고,
    /// 손상된 퀘스트 우편을 정리합니다.
    /// </summary>
    public static void RelinkStaticData(GameData data)
    {
        RelinkQuests(data.CurrentQuest);
        RelinkQuests(data.ClearQuest);
        RestoreQuestMailbox(data);
    }

    /// <summary>
    /// 퀘스트 목록의 정적 대사 데이터를 다시 연결합니다.
    /// </summary>
    static void RelinkQuests(List<QuestData> quests)
    {
        if (quests == null)
        {
            return;
        }

        foreach (QuestData quest in quests)
        {
            if (quest != null)
            {
                quest.RelinkStaticData();
            }
        }
    }

    /// <summary>
    /// 퀘스트 우편함의 손상 항목을 제거하고 정적 데이터를 다시 연결합니다.
    /// </summary>
    static void RestoreQuestMailbox(GameData data)
    {
        if (data.QuestMailbox == null)
        {
            data.QuestMailbox = new List<QuestMailEntry>();
        }

        // 손상되었거나 퀘스트 참조가 없는 우편은 UI에 보이지 않은 채 세이브에 남으므로 로드 시 제거합니다.
        data.QuestMailbox.RemoveAll(mail => mail == null || mail.quest == null);

        foreach (QuestMailEntry mail in data.QuestMailbox)
        {
            if (mail.pendingItems == null)
            {
                mail.pendingItems = new List<ItemData>();
            }

            mail.quest.RelinkStaticData();
        }
    }
}