using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;



public class UI_ItemDragSlot : UI_ItemSlot
{

    protected override void OnBeginDragSlot(PointerEventData eventData)
    {
        if (item.IsNull() == true) return;

        UI_DragSlot.instance.dragSlotItem = this;
        UI_DragSlot.instance.DragSetImage(icon);

        UI_DragSlot.instance.icon.transform.position = eventData.position;
    }

    protected override void OnDragSlot(PointerEventData eventData)
    {
        if (item.IsNull() == false && UI_DragSlot.instance.dragSlotItem.IsNull() == false)
            UI_DragSlot.instance.icon.transform.position = eventData.position;
    }

    protected override void OnEndDragSlot(PointerEventData eventData)
    {
        UI_DragSlot.instance.SetColor(0);
        UI_DragSlot.instance.dragSlotItem = null;
    }

    protected virtual void ChangeSlot(UI_ItemSlot itemSlot) {}
}
