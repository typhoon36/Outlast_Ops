using UnityEngine;
using UnityEngine.EventSystems;

/*
 * UI_WeaponSlot - 무기 아이템을 장착/해제
 */

public class UI_WeaponSlot : UI_ItemDragSlot
{
    [SerializeField] Define.WeaponType weaponType = Define.WeaponType.Unknown;
    WeaponItemData weaponItem;

    /// <summary>
    /// SetInfo - 현재 장착된 무기 정보를 UI에 설정
    /// </summary>
    public override void SetInfo()
    {

        //해당 부위에 장착시 GameManager의 CurrentWeapon로 변경
        if (Managers.Game.CurrentWeapon.id != 0)
            AddItem(Managers.Game.CurrentWeapon);

        //아닌경우 CurrentWeapon을 null로 설정
        else
            Managers.Game.CurrentWeapon = null;

        base.SetInfo();
    }

    //무기 장착
    public void ChangeWeapon(UI_ItemSlot itemSlot) { ChangeSlot(itemSlot); }

    public override void AddItem(ItemData _item, int count = 1)
    {
        base.AddItem(_item, count);

        weaponItem = _item as WeaponItemData;

        //현재 장착된 무기가 있다면 비활성화
        if (Managers.Game.CurrentWeapon.IsNull() == false)
        {
            //장비 파츠 확인
            GetPart(Managers.Game.CurrentWeapon);
            Managers.Game.CurrentWeapon.charEquipment.SetActive(false);
        }

        //장비 파츠 확인
        GetPart(weaponItem);
        Managers.Game.CurrentWeapon = weaponItem;

        weaponItem.charEquipment.SetActive(true);
    }


    protected override void OnClickSlot(PointerEventData eventData)
    {
        if (item.IsNull() == true || UI_DragSlot.instance.dragSlotItem.IsNull() == false) return;

        // 장비 해제(Alt + 우클릭)
        if (Input.GetKey(KeyCode.LeftAlt) && eventData.button == PointerEventData.InputButton.Right)
        {

        }
    }

    protected override void OnEndDragSlot(PointerEventData eventData)
    {
        //아이템을 버린 위치에 아이템이 존재하는 경우
        if (item.IsNull() == false && UI_DragSlot.instance.dragSlotItem.IsNull() == false
            && !EventSystem.current.IsPointerOverGameObject())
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

            ChangeSlot(dragSlot as UI_ItemSlot);
        }
    }

    protected override void ChangeSlot(UI_ItemSlot itemSlot)
    {
        //장비 확인
        if ((itemSlot.item is WeaponItemData) == false) return;

        //같은 부위인지 확인
        WeaponItemData weapon = itemSlot.item as WeaponItemData;
        if (weaponType != weapon.weaponType) return;

        ItemData _tempItem = item;

        //장비 장착(무기)
        AddItem(itemSlot.item);

        //기존 장비를 인벤으로 이동
        UI_InvenSlot inven = itemSlot as UI_InvenSlot;
        if (_tempItem.IsNull() == false)
            inven.AddItem(_tempItem);
        else
            inven.ClearSlot();
    }

    void GetPart(WeaponItemData weapon)
    {
        if (weapon.charEquipment.IsNull() == true)
            weapon.charEquipment = (Managers.Data.Item[weapon.id] as WeaponItemData).charEquipment;
    }

    public override void ClearSlot()
    {
        base.ClearSlot();

        Managers.Game.CurrentWeapon.charEquipment.SetActive(false);
        Managers.Game.CurrentWeapon = null;
        weaponItem = null;
    }
}
