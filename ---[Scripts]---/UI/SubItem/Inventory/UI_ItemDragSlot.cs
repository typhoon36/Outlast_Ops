using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;


/*
 * File: UI_ItemDragSlot.cs
 * Desc : Drag, Drop 필요한 슬롯이 상속받음 
 */
public class UI_ItemDragSlot : UI_ItemSlot
{

    protected override void OnBeginDragSlot(PointerEventData eventData)
    {
        //아이템 존재시 들기 가능
        if (item.IsNull() == true) return;

        UI_DragSlot.instance.dragSlotItem = this;
        UI_DragSlot.instance.DragSetImage(icon);

        UI_DragSlot.instance.icon.transform.position = eventData.position;
    }

    protected override void OnDragSlot(PointerEventData eventData)
    {
        //마우스 드래그 방향으로 아이템 이동
        if (item.IsNull() == false && UI_DragSlot.instance.dragSlotItem.IsNull() == false)
            UI_DragSlot.instance.icon.transform.position = eventData.position;
    }

    protected override void OnEndDragSlot(PointerEventData eventData)
    {
        //드래그 슬롯 초기화
        UI_DragSlot.instance.SetColor(0);
        UI_DragSlot.instance.dragSlotItem = null;
    }

    //슬롯 바꾸기
    protected virtual void ChangeSlot(UI_ItemSlot itemSlot) {}
}
