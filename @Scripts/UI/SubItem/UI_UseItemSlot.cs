using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;


/*
 *  UI_UseItem - 퀵슬롯에서 사용,적용시 key를 눌러 아이템 사용
 */

//TODO : 전용슬롯으로 하기보단 타르코프처럼 무기,소비아이템 등록가능하게
public class UI_UseItemSlot : UI_ItemDragSlot
{
    public int key;

    [SerializeField] TextMeshProUGUI keyText;

    public override void SetInfo()
    {
        base.SetInfo();

     
        keyText.text = key.ToString();

        if (Managers.Game.UseItemBarList.ContainsKey(key) == true)
        {
            UseItemData useItem = Managers.Game.UseItemBarList[key];
            AddItem(useItem, useItem.itemCount);
        }
    }

    public override void AddItem(ItemData _item, int count = 1)
    {
        base.AddItem(_item, count);

        if (Managers.Game.UseItemBarList.ContainsKey(key) == false)
            Managers.Game.UseItemBarList.Add(key, _item as UseItemData);
        else
            Managers.Game.UseItemBarList[key] = _item as UseItemData;
    }

    protected override void OnEndDragSlot(PointerEventData eventData)
    {
        if (item.IsNull() == false && !EventSystem.current.IsPointerOverGameObject())
        {
           
        }

        base.OnEndDragSlot(eventData);
    }

    protected override void OnDropSlot(PointerEventData eventData)
    {
        UI_Slot dragSlot = UI_DragSlot.instance.dragSlotItem;

        if (dragSlot.IsNull() == false)
        {
            if (dragSlot == this) return;

            //인벤슬롯일때 통과
            if ((dragSlot is UI_InvenSlot) == true)
                ChangeSlot(dragSlot as UI_ItemSlot);
        }
    }

    protected override void ChangeSlot(UI_ItemSlot itemSlot)
    {
        //소비 아이템 확인
        if ((itemSlot.item is UseItemData) == false)  return;

        //슬롯에 아이템이 존재시
        if (item.IsNull() == false)
        {
            //Id 확인후 갯수 증가 or 교체
            if (item.id == itemSlot.item.id)
                SetCount((itemSlot.item as UseItemData).itemCount);
            else
            {

                AddItem(itemSlot.item, (itemSlot.item as UseItemData).itemCount);
            }
        }
        else AddItem(itemSlot.item, (itemSlot.item as UseItemData).itemCount);

        //기존에서 온 슬롯 삭제
        if (itemSlot is UI_UseItemSlot) (itemSlot as UI_UseItemSlot).ClearSlot();
        if (itemSlot is UI_InvenSlot) (itemSlot as UI_InvenSlot).ClearSlot();
    }

    public override void ClearSlot()
    {
        base.ClearSlot();

        Managers.Game.UseItemBarList[key] = null;
    }
}
