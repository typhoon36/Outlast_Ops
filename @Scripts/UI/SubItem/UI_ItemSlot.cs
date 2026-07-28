using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



public class UI_ItemSlot : UI_Slot
{
    enum Texts { ItemCountText, }

    public ItemData     item;
    public int          itemCount;

    public override void SetInfo()
    {
        base.SetInfo();

        BindText(typeof(Texts));
    }

 
    public virtual void AddItem(ItemData _item, int count = 1)
    {
        item = _item;


        if ((item is UseItemData) == true)
        {
            (item as UseItemData).itemCount = count;
            itemCount = count;
            GetText((int)Texts.ItemCountText).text = itemCount.ToString();
        }
        else
        {
            itemCount = 1;

            if (GetText((int)Texts.ItemCountText).IsNull() == false)
                GetText((int)Texts.ItemCountText).text = "";
        }

        if (item.itemIcon.IsFakeNull() == true)
            item.itemIcon = Managers.Data.Item[item.id].itemIcon;

        try
        {
            icon.sprite = item.itemIcon;
        }
        catch 
        {
            icon.sprite = item.itemIcon = Managers.Data.Item[item.id].itemIcon;
        }

        SetColor(255);
    }

    // 아이템 개수 업데이트
    public virtual void SetCount(int count = 1)
    {
        itemCount += count;
        GetText((int)Texts.ItemCountText).text = itemCount.ToString();
        
        if (item is UseItemData)
            (item as UseItemData).itemCount += count;

        // 개수가 없다면
        if (itemCount <= 0)
            ClearSlot();
    }


    protected override void OnEnterSlot(PointerEventData eventData)
    {
        if (item.IsNull() == false)
        {
            Managers.Game._playScene._slotTip.OnSlotTip(true);
            Managers.Game._playScene._slotTip.background.position = icon.transform.position;
            Managers.Game._playScene._slotTip.RefreshUI(item);
        }
    }

   
    protected override void OnExitSlot(PointerEventData eventData)
    {
        if (item.IsNull() == false)
            Managers.Game._playScene._slotTip.OnSlotTip(false);
    }


    protected override void SetColor(float _alpha)
    {
        base.SetColor(_alpha);

        if (GetText((int)Texts.ItemCountText).IsNull() == false)
            GetText((int)Texts.ItemCountText).color = icon.color;
    }

    public override void ClearSlot()
    {
        base.ClearSlot();
        item = null;
        itemCount = 0;

        if (GetText((int)Texts.ItemCountText).IsNull() == false)
            GetText((int)Texts.ItemCountText).text = "";

        Managers.Game._playScene._slotTip.OnSlotTip(false);
    }
}
