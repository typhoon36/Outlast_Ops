using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/*
 * File: UI_ArmorSlot.cs
 * Desc : 방어구 슬롯
 */
public class UI_ArmorSlot : UI_ItemDragSlot, IGridDropTarget
{
    public Define.ArmorType armorType = Define.ArmorType.Unknown;
    public ArmorItemData armorItem;
    enum NameTexts { ItemNameText, }
    public bool CanAccept(ItemData item) => item is ArmorItemData a && a.armorType == armorType;

    public override void SetInfo()
    {
        base.SetInfo();
        BindText(typeof(NameTexts));

        if (Managers.Game.CurrentArmor.TryGetValue(armorType, out armorItem) == true)
        {
            base.AddItem(armorItem);
            AddArmor(armorItem);
        }

        RefreshNameText();
    }

    public void OnGridItemDropped(UI_GridItem gridItem)
    {
        ArmorItemData incoming = gridItem.Item as ArmorItemData;
        ItemData prevItem = item;

        UI_GridContainer srcContainer = gridItem.Container;
        Vector2Int pos =
            srcContainer._placed.TryGetValue(gridItem, out var p) ? p : Vector2Int.zero;


        AddItem(incoming);
        srcContainer.RemoveItem(gridItem); // 먼저 점유 해제


        if (prevItem.IsNull() == false)
            srcContainer.AddItem(prevItem, pos.x, pos.y);
    }


    /// <summary>
    /// 방어구 교체
    /// </summary>
    /// <param name="itemSlot"></param>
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

        RefreshNameText();

        // [버그 수정] Rig/Backpack/SecureContainer는 장착한 아이템의 크기에 맞춰
        // 중앙 그리드를 리사이즈해야 함 (기존엔 이 호출이 아예 없었음).
        UI_InvenPopup.Instance?.OnArmorSlotChanged(armorType, armorItem);
    }

    protected override void OnClickSlot(PointerEventData eventData)
    {
        if (item.IsNull() == true || UI_DragSlot.instance.dragSlotItem.IsNull() == false) return;

        // 장착된 방어구 슬롯을 우클릭하면 컨텍스트 메뉴가 뜬다.
        if (eventData.button == PointerEventData.InputButton.Right && !Input.GetKey(KeyCode.LeftAlt))
        {
            UI_ItemContextMenu.OpenFor(new UI_ItemContextMenu.ItemContextInfo
            {
                item = item,
                armorSlot = this,
            }, eventData.position);
            return;
        }

        // 장비 해제(Alt + 좌클릭)
        if (Input.GetKey(KeyCode.LeftAlt) && eventData.button == PointerEventData.InputButton.Left)
        {
            bool moved = UI_InvenPopup.Instance != null
                && UI_InvenPopup.Instance.TryUnequipToCarried(item, this, null);

            if (!moved)
            {
                string message = Managers.Scene.CurrentScene != null
                    && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash
                    ? Loc.Get("스태시에 공간이 없습니다.")
                    : Loc.Get("인벤토리에 공간이 없습니다.");
                Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, Color.red);
            }
        }
    }

    protected override void OnEndDragSlot(PointerEventData eventData)
    {
        if (item.IsNull() == false && UI_DragSlot.instance.dragSlotItem == this)
        {
            bool moved =
                UI_InvenPopup.Instance != null && UI_InvenPopup.Instance.TryUnequipToCarried(item, this, null);

            if (moved == false)
            {
                string message = Managers.Scene.CurrentScene != null
                    && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash
                    ? Loc.Get("스태시에 공간이 없습니다.")
                    : Loc.Get("인벤토리에 공간이 없습니다.");
                Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, Color.red);
            }
        }

        base.OnEndDragSlot(eventData);
    }

    /// <summary>
    ///  장비 장착
    /// </summary>
    /// <param name="armorItem"></param>
    void AddArmor(ArmorItemData armorItem)
    {
        // 장비 장착 진행
        if (Managers.Game.CurrentArmor.ContainsKey(armorType) == false)
        {
            Managers.Game.CurrentArmor.Add(armorType, armorItem);
        }
        else
        {
            Managers.Game.CurrentArmor[armorType] = armorItem;
        }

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
            {
                obj.SetActive(isActive);
            }

            return;
        }
    }

    public override void ClearSlot()
    {
        base.ClearSlot();
        RefreshNameText();

        // 빈 슬롯에서 호출돼도 NRE가 나지 않도록 가드
        if (armorItem.IsNull() == false)
        {
            EquipmentActive(armorItem, false);
            Managers.Game.RefreshArmor(armorItem, false);
        }
        armorItem = null;
        Managers.Game.CurrentArmor.Remove(armorType);

        // 해제 시 기본 크기로 축소 (장착 시와 동일한 경로로 처리)
        UI_InvenPopup.Instance?.OnArmorSlotChanged(armorType, null);
    }

    /// 장착 중이면 아이템 이름, 비어있으면 빈 문자열
    void RefreshNameText()
    {
        TextMeshProUGUI nameText = GetText(typeof(NameTexts), (int)NameTexts.ItemNameText);
        if (nameText.IsNull() == true) return;

        nameText.text = item.IsNull() ? "" : Loc.Get(item.itemName);
    }
}