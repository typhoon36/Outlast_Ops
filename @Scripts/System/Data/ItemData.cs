using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[Serializable]
public abstract class ItemData
{
    public int id;
    public string itemName;
    public Define.ItemType itemType = Define.ItemType.Unknown;
    public Define.itemGrade itemGrade = Define.itemGrade.Common;
    public int itemPrice;
    public int itemMaxCount = 99;

    public GameObject itemObject;

    [TextArea] public string itemDesc;

    //grid Size
    public int gridWidth = 1;
    public int gridHeight = 1;


    public Sprite itemIcon;

    // Deep Copy 
    public ItemData ItemClone()
    {
        if (this is EquipmentData)
        {
            if (this is ArmorItemData)
            {
                return AddItemValue<ArmorItemData>((this as ArmorItemData).ArmorClone());
            }
            else if (this is WeaponItemData)
            {
                return AddItemValue<WeaponItemData>((this as WeaponItemData).WeaponClone());
            }
        }
        else if (this is UseItemData)
        {
            return AddItemValue<UseItemData>((this as UseItemData).UseClone());
        }
        else if (this is AmmoItemData)
        {
            return AddItemValue<AmmoItemData>((this as AmmoItemData).AmmoClone());
        }

        return null;
    }

    T AddItemValue<T>(T item) where T : ItemData
    {
        item.id = this.id;
        item.itemName = this.itemName;
        item.itemType = this.itemType;
        item.itemGrade = this.itemGrade;
        item.itemPrice = this.itemPrice;
        item.itemMaxCount = this.itemMaxCount;
        item.gridWidth = this.gridWidth;
        item.gridHeight = this.gridHeight;
        item.itemObject = this.itemObject;
        item.itemDesc = this.itemDesc;
        item.itemIcon = this.itemIcon;

        return item;
    }
}