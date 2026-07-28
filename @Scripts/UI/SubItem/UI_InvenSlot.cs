using UnityEngine;
using UnityEngine.EventSystems;



public class UI_InvenSlot : UI_ItemDragSlot
{
    enum GameObjects { Lock, }


    public int invenNumber;     
     bool isLock = false;

    public bool IsLock
    {
        get { return isLock; }
        set
        {
            isLock = value;
            GetObject((int)GameObjects.Lock).SetActive(isLock);
        }
    }

    public override void SetInfo()
    {
        base.SetInfo();

        BindObject(typeof(GameObjects));

        GetObject((int)GameObjects.Lock).SetActive(false);
    }

    
    public override void AddItem(ItemData _item, int count = 1)
    {
        base.AddItem(_item, count);

    
        if (Managers.Game.InvenItem.ContainsKey(invenNumber) == false)
            Managers.Game.InvenItem.Add(invenNumber, _item);
        else
            Managers.Game.InvenItem[invenNumber] = _item;
    }

 
    protected override void OnClickSlot(PointerEventData eventData)
    {
        if (isLock == true)
            return;

        if (item.IsNull() == true || UI_DragSlot.instance.dragSlotItem.IsNull() == false)
            return;

       
        if (Input.GetMouseButtonUp(1))
        {
           
            if (Managers.Game.IsInteract == true)
            {
                Managers.Game.GetSlotInteract(this);
                return;
            }

            if ((item is UseItemData) == true)
            {
                
                
            }
        }
    }

    protected override void OnBeginDragSlot(PointerEventData eventData)
    {
        if (IsLock == true)return;

        base.OnBeginDragSlot(eventData);
    }


    protected override void OnDropSlot(PointerEventData eventData)
    {
        if (UI_DragSlot.instance.dragSlotItem.IsNull() == true) return;

        UI_Slot dragSlot = UI_DragSlot.instance.dragSlotItem;

        if (dragSlot == this) return;

    
        switch (dragSlot)
        {
           
            case UI_ArmorSlot armorSlot:        
                {
                    if (ItemTypeCheck<ArmorItemData>() == true)
                    {
                        if ((armorSlot.armorType == (item as ArmorItemData).armorType))
                        {
                            armorSlot.ChangeArmor(this);
                            return;
                        }
                    }

                    AddSlot<UI_ArmorSlot>(armorSlot);
                }
                break;
            case UI_WeaponSlot weaponSlot: 
                {
                   
                    if (ItemTypeCheck<WeaponItemData>() == true)
                    {
                        weaponSlot.ChangeWeapon(this);
                        return;
                    }

                    AddSlot<UI_WeaponSlot>(weaponSlot);
                }
                break;
            case UI_UseItemSlot useSlot:  
                {
                    AddSlot<UI_UseItemSlot>(useSlot, useSlot.itemCount);
                }
                break;
            case UI_InvenSlot invenSlot:  
                {
                    if (item == invenSlot.item && (invenSlot.item is UseItemData))
                    {
                        int addValue = itemCount + invenSlot.itemCount;
                        if (addValue > item.itemMaxCount)
                        {
                            invenSlot.SetCount(-(item.itemMaxCount - itemCount));
                            SetCount(item.itemMaxCount - itemCount);
                        }
                        else
                        {
                            SetCount(invenSlot.itemCount);
                            invenSlot.ClearSlot();  
                        }
                    }
                    else
                        ChangeSlot(invenSlot);
                }
                break;
        }
    }

    protected override void ChangeSlot(UI_ItemSlot itemSlot)
    {
        ItemData _tempItem = item;
        int _tempItemCount = itemCount;

    
        UI_InvenSlot invenSlot = itemSlot as UI_InvenSlot;

   
        AddItem(invenSlot.item, invenSlot.itemCount);

   
        if (_tempItem.IsNull() == false)
            invenSlot.AddItem(_tempItem, _tempItemCount);
        else
            invenSlot.ClearSlot();
    }


     bool ItemTypeCheck<T>() where T : EquipmentData
    {
        if (item.IsNull() == false)
        {
            if ((item is T) == true)
                return true;
        }

        return false;
    }

  
     void AddSlot<T>(T slot, int count = 1) where T : UI_ItemDragSlot
    {
       

        slot.ClearSlot();
    }

    
    public override void ClearSlot()
    {
        base.ClearSlot();

        IsLock = false;

   
        if (Managers.Game.InvenItem.ContainsKey(invenNumber) == true)
            Managers.Game.InvenItem[invenNumber] = null;
    }
}
