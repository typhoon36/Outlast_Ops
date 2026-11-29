using System;

/*
 * File :   JunkItemData.cs
 * Desc :   잡동사니(Junk) 아이템 데이터.
 */
[Serializable]
public class JunkItemData : ItemData
{
    public JunkItemData JunkClone()
    {
        JunkItemData junk = new JunkItemData
        {
            id = this.id,
            itemName = this.itemName,
            itemType = Define.ItemType.Junk,
            itemPrice = this.itemPrice,
            itemCount = this.itemCount,
            itemMaxCount = this.itemMaxCount,
            weight = this.weight,
            itemDesc = this.itemDesc,
            itemIcon = this.itemIcon,
            itemObject = this.itemObject,
            gridWidth = this.gridWidth,
            gridHeight = this.gridHeight,
        };
        return junk;
    }
}