using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Scripts.Controller.Player;

/*
 *  File : UI_WeaponSlot
 *  Desc : 무기 장착 슬롯 UI
 */
public enum SlotRole
{
    Primary,
    Secondary,
    Pistol
}
public class UI_WeaponSlot : UI_ItemDragSlot, IGridDropTarget
{
    [SerializeField] SlotRole role = SlotRole.Primary;
    enum Texts
    {
        ItemNameText,
        ItemSubNameText,
    }

    #region WeaponItemData
    WeaponItemData weaponItem;

    // 장착된 무기 아이템 데이터
    WeaponItemData GearWeapon
    {
        get
        {
            switch (role)
            {
                case SlotRole.Primary:
                    return Managers.Game.CurrentWeapon;
                case SlotRole.Secondary:
                    return Managers.Game.SecondaryWeapon;
                case SlotRole.Pistol:
                    return Managers.Game.PistolWeapon;
                default:
                    return null;
            }
        }
        set
        {
            switch (role)
            {
                case SlotRole.Primary:
                    Managers.Game.CurrentWeapon = value;
                    break;
                case SlotRole.Secondary:
                    Managers.Game.SecondaryWeapon = value;
                    break;
                case SlotRole.Pistol:
                    Managers.Game.PistolWeapon = value;
                    break;
            }
        }
    }
    #endregion

    /// 권총집엔 권총만, 주무기1/2엔 권총이 아닌 무기만 장착 가능.
    /// 장착된 무기가 있으면: 호환 탄창 -> 탄창 장착, 호환 탄약 -> 리볼버 실린더/샷건 튜브 장전.
    public bool CanAccept(ItemData incoming)
    {
        if (incoming is WeaponItemData weapon)
        {
            return role == SlotRole.Pistol
                ? weapon.weaponType == Define.WeaponType.Pistol
                : weapon.weaponType != Define.WeaponType.Pistol;
        }

        WeaponItemData equipped = item as WeaponItemData;
        if (equipped == null || equipped.IsNull()) return false;

        if (incoming is MagazineItemData mag) return equipped.CanAttachMag(mag);

        if (incoming is AmmoItemData ammo)
        {
            if (equipped.IsRevolver)
                return !equipped.IsCylinderFull && equipped.CanLoadCylinder(ammo);

            // 샷건: 구경이 맞는 낱탄을 튜브에 채운다. (스태시에서는 튜브가 아직 없을 수 있음)
            if (equipped.weaponType == Define.WeaponType.Shotgun)
                return ammo.caliber == equipped.caliber
                       && (equipped.TubeMag == null || !equipped.TubeMag.IsFull);

            return false;
        }

        return false;
    }

    public bool IsEmpty => item.IsNull();

    public override void SetInfo()
    {
        base.SetInfo();
        BindText(typeof(Texts));     // base.SetInfo() 뒤에 바인딩

        _ammoText = ComponentUtil.FindChild<TextMeshProUGUI>(gameObject, "ItemCountText", true);

        if (GearWeapon.IsNull() == false && GearWeapon.id != 0)
            AddItem(GearWeapon);
        else
            GearWeapon = null;

        RefreshNameText();
    }

    public override void AddItem(ItemData _item, int count = 1)
    {
        base.AddItem(_item, count);

        weaponItem = _item as WeaponItemData;
        GearWeapon = weaponItem;

        RefreshNameText();

        UI_QuickSlot.RefreshAll();   // 장착한 무기를 퀵슬롯 1~3번에 자동 표시

        _lastAmmoText = null;
        RefreshAmmoText();

        // 인벤토리에서 장착한 무기를 플레이어의 실제 활성 무기로 전환
        PlayerController player = Managers.Game.GetPlayer()?.GetComponent<PlayerController>();

        // 플레이어의 weaponPrefabs 핫바에 해당 무기가 없으면 전환 실패
        if (player.IsNull() == false && player.SelectWeaponByItemId(weaponItem.id) == false)
        {
            Debug.Log($"[UI_WeaponSlot] WeaponId {weaponItem.id}가 " +
                $"PlayerController의 weaponPrefabs 핫바에 없어 " +
                "실제 무기 비주얼을 전환하지 못했습니다.");
        }

    }

    // 장착 중이면 이름/서브이름 설정, 비어있으면 둘 다 빈 문자열
    void RefreshNameText()
    {
        TextMeshProUGUI nameText = GetText(typeof(Texts), (int)Texts.ItemNameText);
        TextMeshProUGUI subText = GetText(typeof(Texts), (int)Texts.ItemSubNameText);

        WeaponItemData weapon = item as WeaponItemData;

        if (nameText.IsNull() == false)
        {
            nameText.text = weapon.IsNull() ? "" : Loc.Get(weapon.itemName);
        }
        if (subText.IsNull() == false)
        {
            subText.text = weapon.IsNull() ? "" : weapon.caliber;   // 서브이름 기준은 아래 확인 필요
        }
    }

    #region 아이템 드래그 드롭 
    public void OnGridItemDropped(UI_GridItem gridItem)
    {
        // 장착된 무기 위에 탄창/탄약을 드롭한 경우
        if (gridItem.Item is MagazineItemData)
        {
            WeaponItemData equippedWeapon = item as WeaponItemData;

            // 레이드 중 손에 든 무기: 재장전 애니메이션이 끝난 뒤에 탄창이 교체된다.
            if (WeaponMagazineService.TryReloadWithAnimation(equippedWeapon,
                    () => WeaponMagazineService.TryAttach(equippedWeapon, gridItem, null), true))
                return;

            WeaponMagazineService.TryAttach(equippedWeapon, gridItem, null);   // 스태시 등: 즉시
            return;
        }

        if (gridItem.Item is AmmoItemData ammo)
        {
            LoadRevolverCylinder(ammo, gridItem);
            return;
        }

        WeaponItemData incoming = gridItem.Item as WeaponItemData;
        if (incoming == null) return;

        ItemData prevItem = item;
        UI_GridContainer srcContainer = gridItem.Container;

        if (srcContainer == null || !srcContainer._placed.TryGetValue(gridItem, out Vector2Int pos))
            pos = Vector2Int.zero;

        gridItem.RestoreRotationForRemoval();
        bool rotated = gridItem.IsRotated;

        // 먼저 칸을 비운 뒤 기존 무기를 그 자리(또는 빈 칸)에 돌려놓는다. 자리가 없으면 교체를 취소한다.
        // (예전엔 TryAdd 실패를 무시해서 기존 무기가 사라질 수 있었다)
        srcContainer.RemoveItem(gridItem);

        if (prevItem.IsNull() == false
            && !(srcContainer.AddItem(prevItem, pos.x, pos.y) || srcContainer.TryAdd(prevItem)))
        {
            srcContainer.AddItem(incoming, pos.x, pos.y, rotated); // 롤백
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo(Loc.Get("교체할 공간이 없습니다."), Color.red);
            return;
        }

        AddItem(incoming);
    }

    // 장착된 리볼버 위로 탄약을 드롭 -> 실린더 장전. 남은 탄약은 원래 칸에 남는다.
    // 레이드 중이면 RevolverController.Update가 데이터 변화를 감지해 실린더에 바로 반영한다.
    void LoadRevolverCylinder(AmmoItemData ammo, UI_GridItem ammoGridItem)
    {
        WeaponItemData weapon = item as WeaponItemData;
        if (weapon == null) return;

        // 레이드 중 손에 든 리볼버/샷건: 재장전 애니메이션이 끝난 뒤 인벤토리 탄약으로 급탄된다.
        if (WeaponMagazineService.TryReloadWithAnimation(weapon, null, false)) return;

        int loaded = 0;
        if (weapon.IsRevolver)
        {
            loaded = weapon.LoadCylinder(ammo, ammo.itemCount);
        }
        else if (weapon.weaponType == Define.WeaponType.Shotgun && ammo.caliber == weapon.caliber)
        {
            // 샷건은 탄창이 아니라 튜브에 낱탄을 채운다.
            // 스태시에서는 튜브가 아직 없을 수 있어 임시 용량을 준다. (레이드에선 ShotgunController가 실제 용량으로 덮어씀)
            MagazineItemData tube = weapon.TubeMag;
            if (tube == null)
            {
                tube = new MagazineItemData { caliber = weapon.caliber, capacity = 8 };
                weapon.SetTubeMag(tube);
            }
            loaded = tube.LoadAmmo(ammo, ammo.itemCount);
        }
        if (loaded <= 0) return;

        ammo.itemCount -= loaded;
        if (ammo.itemCount <= 0) ammoGridItem.Container.RemoveItem(ammoGridItem);
        else ammoGridItem.RefreshUI();
    }

    protected override void OnClickSlot(PointerEventData eventData)
    {
        //아이템이 비어있고 드래그슬롯자체에 없으면 리턴
        if (item.IsNull() == true || UI_DragSlot.IsDragging) return;

        //마우스 우클릭시 아이템 컨텍스트 메뉴 열기
        if (eventData.button == PointerEventData.InputButton.Right && !Input.GetKey(KeyCode.LeftAlt))
        {
            UI_ItemContextMenu.OpenFor(new UI_ItemContextMenu.ItemContextInfo
            {
                item = item,
                weaponSlot = this,
            }, eventData.position);

            return;
        }

        // Ctrl + 좌클릭으로 꽂힌 탄창 분리
        if (Input.GetKey(KeyCode.LeftControl) && eventData.button == PointerEventData.InputButton.Left)
        {
            WeaponMagazineService.TryDetach(item as WeaponItemData, null, null);
            return;
        }


        // Alt + 좌클릭으로 장착 해제
        if (Input.GetKey(KeyCode.LeftAlt) && eventData.button == PointerEventData.InputButton.Left)
        {
            bool moved = UI_InvenPopup.Instance != null
                && UI_InvenPopup.Instance.TryUnequipToCarried(item, null, this);

            if (!moved)
            {
                string message
                    = Managers.Scene.CurrentScene != null
                    && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash
                    ? Loc.Get("스태시에 공간이 없습니다.")
                    : Loc.Get("인벤토리에 공간이 없습니다.");
                Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, Color.red);
            }
        }
    }

    protected override void OnEndDragSlot(PointerEventData eventData)
    {
        if (item.IsNull() == false && UI_DragSlot.IsDragging && UI_DragSlot.instance.dragSlotItem == this)
        {
            bool moved
                = UI_InvenPopup.Instance.IsNull() == false
                && UI_InvenPopup.Instance.TryUnequipToCarried(item, null, this);

            if (moved == false)
            {
                string message
                    = Managers.Scene.CurrentScene != null
                    && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash
                    ? Loc.Get("스태시에 공간이 없습니다.")
                    : Loc.Get("인벤토리에 공간이 없습니다.");

                Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, Color.red);
            }
        }

        base.OnEndDragSlot(eventData);
    }
    #endregion

    /// <summary>
    /// 현재 GearWeapon 데이터 기준으로 슬롯을 다시 그린다.
    /// ClearSlot()과 달리 GearWeapon을 null로 만들지 않는다. (스캐브 로드아웃 교체/복구용)
    /// </summary>
    public void ReloadFromData()
    {
        // 이전 무기 비주얼은 필드(weaponItem)로 끈다. GearWeapon은 이미 새 데이터를 가리킨다.
        weaponItem?.charEquipment?.SetActive(false);
        base.ClearSlot();
        weaponItem = null;

        if (GearWeapon != null && GearWeapon.id != 0) AddItem(GearWeapon);
        else RefreshNameText();

        UI_QuickSlot.RefreshAll();
        _lastAmmoText = null;
        RefreshAmmoText();
    }

    public override void ClearSlot()
    {
        base.ClearSlot();

        // 장착 해제시 플레이어의 실제 무기 비주얼을 비활성화
        GearWeapon?.charEquipment?.SetActive(false);
        GearWeapon = null;
        weaponItem = null;

        RefreshNameText();
        UI_QuickSlot.RefreshAll();   // 장착 해제된 무기를 퀵슬롯 1~3번에서 제거
        _lastAmmoText = null;
        RefreshAmmoText();
    }

    #region 장전 탄약 표시 (cur/max)
    TextMeshProUGUI _ammoText;
    string _lastAmmoText;

    // 레이드 중 탄 소모, 탄창 교체, 실린더 장전 등 어디서 바뀌어도 반영되도록 매 프레임 확인(문자열이 바뀔 때만 갱신).
    void Update() => RefreshAmmoText();

    void RefreshAmmoText()
    {
        if (_ammoText == null) return;

        string text = BuildAmmoText(item as WeaponItemData);
        if (text == _lastAmmoText) return;

        _lastAmmoText = text;
        _ammoText.text = text;
    }

    // 리볼버=실린더 / 샷건=튜브 / 탄창식=꽂힌 탄창. 계산은 WeaponItemData.AmmoDisplayText 한 곳에 둬서
    // 스태시, 보험 화면, 인게임 인벤토리가 항상 같은 값을 보여준다.
    static string BuildAmmoText(WeaponItemData weapon)
        => weapon == null || weapon.IsNull() ? "" : weapon.AmmoDisplayText();
    #endregion
}