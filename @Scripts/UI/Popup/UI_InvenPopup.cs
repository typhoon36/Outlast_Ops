using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;



public class UI_InvenPopup : UI_Popup
{
    [Header("Equipment Slots (왼쪽 패널)")]
    [SerializeField]  UI_ArmorSlot[] _armorSlots;       // ArmorType 0~5 순서
    [SerializeField]  UI_WeaponSlot _weaponPrimary;
    [SerializeField]  UI_WeaponSlot _weaponSecondary;

    [Header("Container Grids (중앙 패널)")]
    [SerializeField]  UI_GridContainer _rigGrid;
    [SerializeField]  UI_GridContainer _backpackGrid;
    [SerializeField]  UI_GridContainer _pocketGrid;

    [Header("Stash Panel (오른쪽, 루팅 시 활성화)")]
    [SerializeField]  GameObject _stashPanel;
    [SerializeField]  UI_GridContainer _lootGrid;
    [SerializeField]  UI_GridContainer _playerStashGrid;
    [SerializeField]  TextMeshProUGUI _lootTargetName;

    [Header("Item Info")]
    [SerializeField]  GameObject _infoPanel;
    [SerializeField]  Image _infoIcon;
    [SerializeField]  TextMeshProUGUI _infoName;
    [SerializeField]  TextMeshProUGUI _infoDesc;
    [SerializeField]  TextMeshProUGUI _infoSize;



    // ── Initialize ──
    public override bool Init()
    {
        if (base.Init() == false) return false;

        popupType = Define.Popup.Inventory;

        // 스태시 패널: 인게임에선 처음부터 비활성화
        _stashPanel?.SetActive(false);
        _infoPanel?.SetActive(false);

        // 아이템 호버/우클릭 이벤트 구독
        GearPopupEvents.OnItemHover = OnItemHover;
        GearPopupEvents.OnItemRightClick = OnItemRightClick;

        // Saved Inventory Item → Grid 
        RestoreInventoryToStash();

        Managers.UI.ClosePopupUI(this);
        return true;
    }


    void Update()
    {
        if (Keyboard.current.tabKey.wasPressedThisFrame) TogglePopup();
    }

     void TogglePopup()
    {
        bool isOpen = Managers.Game.isPopups[Define.Popup.Inventory];
        Managers.Game.isPopups[Define.Popup.Inventory] = !isOpen;

        if (!isOpen)
        {
            Managers.UI.OnPopupUI(this);
            // 인게임 상태: 스태시 패널 OFF (루팅 중에만 ON)
            _stashPanel?.SetActive(false);
        }
        else
        {
            Managers.UI.ClosePopupUI(this);
            _infoPanel?.SetActive(false);
        }
    }

    // ── 루팅 시작/종료 (외부에서 호출) ────────────────────────────────────────
    /// <summary>
    /// 시체나 상자를 열 때 호출. 오른쪽 Stash 패널을 열고 루팅 그리드를 채운다.
    /// </summary>
    public void OpenLoot(string targetName, List<ItemData> lootItems)
    {
        if (_stashPanel == null) return;

        _stashPanel.SetActive(true);
        if (_lootTargetName != null)
            _lootTargetName.text = targetName;

        // 루팅 그리드 비우기
        _lootGrid?.transform.DestroyAllChildren();

        // 아이템 배치
        if (_lootGrid != null)
            foreach (var item in lootItems)
                _lootGrid.TryAdd(item);

        // 팝업이 닫혀 있으면 열기
        if (!Managers.Game.isPopups[Define.Popup.Inventory])
            TogglePopup();
    }

    public void CloseLoot()
    {
        _stashPanel?.SetActive(false);
    }

    // ── 장비 슬롯 연동 ─────────────────────────────────────────────────────────
    // UI_ArmorSlot의 AddItem/ClearSlot은 기존 로직 그대로.
    // Rig 장착 시 중앙 그리드 크기를 Rig 데이터 기반으로 변경.
    public void OnRigEquipped(ArmorItemData rig)
    {
        if (_rigGrid == null || rig == null) return;
        // ArmorItemData에 containerCols/containerRows 필드를 추가해 활용
        // 지금은 기본 4×2 고정
        _rigGrid.Resize(4, 2);
    }

    public void OnBackpackEquipped(ArmorItemData backpack)
    {
        if (_backpackGrid == null || backpack == null) return;
        _backpackGrid.Resize(10, 9);
    }

    // ── 아이템 호버 → 정보 패널 ───────────────────────────────────────────────
     void OnItemHover(ItemData item)
    {
        if (_infoPanel == null) return;

        if (item == null)
        {
            _infoPanel.SetActive(false);
            return;
        }

        _infoPanel.SetActive(true);

        if (_infoIcon != null)
        {
            _infoIcon.sprite = item.itemIcon;
            _infoIcon.color = item.itemIcon != null ? Color.white : Color.gray;
        }
        if (_infoName != null) _infoName.text = item.itemName;
        if (_infoDesc != null) _infoDesc.text = item.itemDesc;
        if (_infoSize != null) _infoSize.text = $"{item.gridWidth}×{item.gridHeight}";
    }

    // ── 우클릭 → 빠른 이동 ────────────────────────────────────────────────────
    // 타르코프처럼 Ctrl+클릭 또는 우클릭으로 루트↔인벤 빠른 이동
     void OnItemRightClick(ItemData item, UI_GridContainer sourceContainer)
    {
        if (sourceContainer == _lootGrid)
        {
            // 루팅 그리드 → 플레이어 스태시로 빠른 이동
            if (_playerStashGrid != null && _playerStashGrid.TryAdd(item))
            {
                // lootGrid에서 해당 UI_GridItem 찾아 제거
                RemoveFromContainer(_lootGrid, item);
                SaveInvenToManager();
            }
            else
            {
                Debug.Log("[GearPopup] 스태시 공간 부족");
            }
        }
        else if (sourceContainer == _playerStashGrid)
        {
            // 스태시 → 루팅 그리드로 역이동 (상자에 넣기)
            if (_lootGrid != null && _lootGrid.TryAdd(item))
                RemoveFromContainer(_playerStashGrid, item);
        }
        else
        {
            // 일반 인벤 그리드 → 장착 시도 (ArmorSlot, WeaponSlot 등)
            GearPopupEvents.OnEquipRequested?.Invoke(item);
        }
    }

    // ── 인벤 저장 복원 ─────────────────────────────────────────────────────────
     void RestoreInventoryToStash()
    {
        if (_playerStashGrid == null) return;
        foreach (var kv in Managers.Game.InvenItem)
        {
            if (kv.Value == null) continue;
            _playerStashGrid.TryAdd(kv.Value);
        }
    }

    // 저장: 스태시 그리드 → GameManager.InvenItem
     void SaveInvenToManager()
    {
        Managers.Game.InvenItem.Clear();
        int idx = 0;
        foreach (Transform child in _playerStashGrid.transform)
        {
            var gi = child.GetComponent<UI_GridItem>();
            if (gi != null && gi.Item != null)
                Managers.Game.InvenItem[idx++] = gi.Item;
        }
    }

    // ── 유틸 ──────────────────────────────────────────────────────────────────
     void RemoveFromContainer(UI_GridContainer container, ItemData item)
    {
        foreach (Transform child in container.transform)
        {
            var gi = child.GetComponent<UI_GridItem>();
            if (gi != null && gi.Item == item)
            {
                container.RemoveItem(gi);
                return;
            }
        }
    }

     void OnDestroy()
    {
        GearPopupEvents.OnItemHover = null;
        GearPopupEvents.OnItemRightClick = null;
    }
}
