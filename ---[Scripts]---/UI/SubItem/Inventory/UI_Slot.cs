using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/*
 * File: UI_Slot.cs
 * Desc : UI_Slot 모든 슬롯은 이 클래스를 상속
 */

public abstract class UI_Slot : UI_Base
{
    enum Images { ItemImage, }

    public Image icon;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        SetInfo();
        SetEventHandler();

        return true;
    }

    public virtual void SetInfo()
    {
        BindImage(typeof(Images));
        icon = GetImage((int)Images.ItemImage);
    }

    public virtual void RefreshUI() { }

    protected virtual void SetEventHandler()
    {
        gameObject.BindEvent((PointerEventData eventData) => { OnEnterSlot(eventData); }, Define.UIEvent.Enter);
        gameObject.BindEvent((PointerEventData eventData) => { OnExitSlot(eventData); }, Define.UIEvent.Exit);
        gameObject.BindEvent((PointerEventData eventData) => { OnClickSlot(eventData); }, Define.UIEvent.Click);
        gameObject.BindEvent((PointerEventData eventData) => { OnBeginDragSlot(eventData); }, Define.UIEvent.BeginDrag);
        gameObject.BindEvent((PointerEventData eventData) => { OnDragSlot(eventData); }, Define.UIEvent.Drag);
        gameObject.BindEvent((PointerEventData eventData) => { OnEndDragSlot(eventData); }, Define.UIEvent.EndDrag);
        gameObject.BindEvent((PointerEventData eventData) => { OnDropSlot(eventData); }, Define.UIEvent.Drop);
    }

    protected virtual void OnEnterSlot(PointerEventData eventData) { }
    protected virtual void OnExitSlot(PointerEventData eventData) { }
    protected virtual void OnClickSlot(PointerEventData eventData) { }
    protected virtual void OnBeginDragSlot(PointerEventData eventData)
    {
        if (this is UI_ItemSlot itemSlot && itemSlot.item.IsNull() == false)
            Managers.Cursor.BeginDragCursor();
    }
    protected virtual void OnDragSlot(PointerEventData eventData) { }
    protected virtual void OnEndDragSlot(PointerEventData eventData)
    {
        Managers.Cursor.EndDragCursor();
    }
    protected virtual void OnDropSlot(PointerEventData eventData)
    {
        Managers.Cursor.ShowDropCursor();
    }

    //투명도 설정
    protected virtual void SetColor(float _alpha)
    {
        Color color = icon.color;
        color.a = _alpha;
        icon.color = color;
    }

    //슬롯 초기화
    public virtual void ClearSlot()
    {
        icon.sprite = null;

        SetColor(0);
    }
}
