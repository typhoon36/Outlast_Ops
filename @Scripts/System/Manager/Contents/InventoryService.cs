using System;
using System.Collections.Generic;
using UnityEngine;



public class InventoryService
{
     readonly GameData _gameData;

    public InventoryService(GameData gameData)
    {
        _gameData = gameData;
    }

    public Dictionary<int, UseItemData> UseItemBarList
    {
        get { return _gameData.UseItemBarList; }
        set { _gameData.UseItemBarList = value; }
    }

    public Dictionary<Define.ArmorType, ArmorItemData> CurrentArmor
    {
        get { return _gameData.CurrentArmor; }
        set { _gameData.CurrentArmor = value; }
    }

    public Dictionary<int, ItemData> InvenItem
    {
        get { return _gameData.InvenItem; }
        set { _gameData.InvenItem = value; }
    }

    public WeaponItemData CurrentWeapon
    {
        get { return _gameData.CurrentWeapon; }
        set { _gameData.CurrentWeapon = value; }
    }


    public int addMoveSpeed = 0;
    public int GetArmorClass(Define.BodyPart part)
    {
        foreach (ArmorItemData armor in CurrentArmor.Values)
        {
            if (armor.IsNull())
                continue;
            if (armor.coveredParts.Contains(part))
                return armor.armorClass;
        }

        return 0;
    }


    public void RefreshAllEquipment()
    {
        addMoveSpeed = 0;

        for (Define.ArmorType i = 0; i < Define.ArmorType.MaxCount; i++)
        {
            if (CurrentArmor.TryGetValue(i, out ArmorItemData armorData) == true)
                addMoveSpeed -= armorData.moveSpeed;
        }
    }


    public void RefreshArmor(ArmorItemData armorItem, bool isEquipping)
    {
        if (armorItem.IsNull())
            return;

        if (isEquipping == true)
            addMoveSpeed -= armorItem.moveSpeed;
        else
            addMoveSpeed += armorItem.moveSpeed;
    }


    public Action<UI_InvenSlot> _getSlotInteract;
    public void GetSlotInteract(UI_InvenSlot invenSlot)
    {
        if (_getSlotInteract.IsNull() == false)
            _getSlotInteract.Invoke(invenSlot);
    }


    public void ToInvenItem()
    {
        _gameData.InvenUseItem.Clear();
        _gameData.InvenArmorItem.Clear();
        _gameData.InvenWeaponItem.Clear();

        foreach (int key in InvenItem.Keys)
        {
            ItemData item = InvenItem[key];
            if (item is UseItemData)
                _gameData.InvenUseItem.Add(key, item as UseItemData);
            else if (item is ArmorItemData)
                _gameData.InvenArmorItem.Add(key, item as ArmorItemData);
            else if (item is WeaponItemData)
                _gameData.InvenWeaponItem.Add(key, item as WeaponItemData);
        }

        _gameData.InvenUseItemData = GameManager.ToDictionary<int, UseItemData>(_gameData.InvenUseItem);
        _gameData.InvenArmorItemData = GameManager.ToDictionary<int, ArmorItemData>(_gameData.InvenArmorItem);
        _gameData.InvenWeaponItemData = GameManager.ToDictionary<int, WeaponItemData>(_gameData.InvenWeaponItem);
    }

    public void FromInvenItem<TValue>(List<DataDictionary<int, TValue>> itemData, GameData targetGameData) where TValue : ItemData
    {
        Dictionary<int, TValue> dict = GameManager.FromDictionary<int, TValue>(itemData);

        foreach (int key in dict.Keys)
        {
            targetGameData.InvenItem.Add(key, dict[key]);
        }
    }
}