using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public class UI_ArmorSlot : UI_ItemDragSlot
{
    public Define.ArmorType armorType = Define.ArmorType.Unknown;
    public ArmorItemData armorItem;

    public override void SetInfo()
    {
       
        if (Managers.Game.CurrentArmor.TryGetValue(armorType, out armorItem) == true)
        {
            base.AddItem(armorItem);
            AddArmor(armorItem);
        }

        base.SetInfo();
    }

    // 방어구 교체
    public void ChangeArmor(UI_ItemSlot itemSlot)
    {
        ChangeSlot(itemSlot);
    }

    public override void AddItem(ItemData _item, int count = 1)
    {
        base.AddItem(_item, count);

        armorItem = _item as ArmorItemData;

        // 장착 중인 장비가 있다면 비활성화
        if (Managers.Game.CurrentArmor.ContainsKey(armorType) == true)
        {
            // 현재 장착한 장비 가져오기
            ArmorItemData currentArmor = Managers.Game.CurrentArmor[armorType];

            // 플레이어가 현재 입고 있는 장비 오브젝트 비활성화
            EquipmentActive(currentArmor, false);
            Managers.Game.RefreshArmor(currentArmor, false);
        }

        // 방어구 장착
        AddArmor(armorItem);
    }

    protected override void OnClickSlot(PointerEventData eventData)
    {
        if (item.IsNull() == true || UI_DragSlot.instance.dragSlotItem.IsNull() == false)
            return;

      
    }

    protected override void OnEndDragSlot(PointerEventData eventData)
    {
      

        base.OnEndDragSlot(eventData);
    }

    protected override void OnDropSlot(PointerEventData eventData)
    {
        UI_Slot dragSlot = UI_DragSlot.instance.dragSlotItem;

        if (dragSlot.IsNull() == false)
        {
            // 자기 자신이라면 취소
            if (dragSlot == this)
                return;

            // 장비 장착 (or 교체)
            ChangeSlot(dragSlot as UI_ItemSlot);
        }
    }

    protected override void ChangeSlot(UI_ItemSlot itemSlot)
    {
        // 장비 확인
        if ((itemSlot.item is ArmorItemData) == false)
            return;

        // 같은 부위 확인
        ArmorItemData armor = itemSlot.item as ArmorItemData;
        if (armorType != armor.armorType)
            return;

        // 레벨 확인
        if (Managers.Game.Level < armor.minLevel)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("레벨이 부족합니다.", new Color(1f, 0.5f, 0f));
            return;
        }

        ItemData _tempItem = item;

        // 장비 장착
        AddItem(itemSlot.item);

        // 기존 장비 인벤 이동
        UI_InvenSlot inven = itemSlot as UI_InvenSlot;
        if (_tempItem.IsNull() == false)
            inven.AddItem(_tempItem);
        else
            inven.ClearSlot();
    }

    // 장비 장착
     void AddArmor(ArmorItemData armorItem)
    {
        // 장비 장착 진행
        if (Managers.Game.CurrentArmor.ContainsKey(armorType) == false)
            Managers.Game.CurrentArmor.Add(armorType, armorItem);
        else
            Managers.Game.CurrentArmor[armorType] = armorItem;

        // 장비 오브젝트 활성화
        EquipmentActive(armorItem, true);

        // 스탯 적용
        Managers.Game.RefreshArmor(armorItem, true);
    }

    // 캐릭터 장비 파츠 활성화 여부
     void EquipmentActive(ArmorItemData armor, bool isActive)
    {
        
        if (armor.charEquipment.IsNull() == false)
        {
            foreach (GameObject obj in armor.charEquipment)
                obj.SetActive(isActive);

            return;
        }

     
    }

    public override void ClearSlot()
    {
        base.ClearSlot();

        EquipmentActive(armorItem, false);
        Managers.Game.RefreshArmor(armorItem, false);
        armorItem = null;
        Managers.Game.CurrentArmor.Remove(armorType);
    }
}
