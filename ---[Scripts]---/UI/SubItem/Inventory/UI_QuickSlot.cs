using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/* 
 * File: UI_QuickSlot.cs
 * Desc : 퀵슬롯 UI 컴포넌트
 */
public class UI_QuickSlot : MonoBehaviour, IGridDropTarget, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public int key;
    [SerializeField] Image icon;
    [SerializeField] TextMeshProUGUI keyText;

    [SerializeField] TextMeshProUGUI nameText;
    [SerializeField] TextMeshProUGUI countText;
    [SerializeField] GameObject selectedOutline;

    [Header("Weapon Slot")]
    [Tooltip("1~2번 슬롯은 무기 전용으로 예약.")]
    [SerializeField] bool isWeaponSlotReserved;

    [Header("Use Progress")]
    [SerializeField] Image progressFill;

    ItemData _item;
    bool _isWeaponSlot;
    bool _isShowingProgress;

    // 퀵슬롯끼리 순서 변경 / 드래그로 배정 해제 지원용.
    // 실제 아이템은 그리드 인벤토리에 그대로 있고, 퀵슬롯은 단축키 참조만 갖고 있으므로
    // 드래그 시에도 아이템을 옮기는 게 아니라 "어느 키에 배정돼 있는지"만 바꾸면 됨.
    static UI_QuickSlot _draggingSlot;
    static readonly List<RaycastResult> _raycastBuffer = new List<RaycastResult>();

    // 켜져 있는 모든 퀵슬롯 (인게임 퀵바 + 인벤 퀵바 동기화용)
    static readonly List<UI_QuickSlot> _instances = new List<UI_QuickSlot>();

    void Awake()
    {
        keyText.text = key.ToString();
        if (selectedOutline != null) selectedOutline.SetActive(false);
        if (progressFill != null)
            progressFill.gameObject.SetActive(false);

        if (_item == null && _isWeaponSlot == false)
            ShowEmpty();   // 등록 전에는 이미지/이름/개수를 숨김 (이미 채워진 슬롯은 건드리지 않음)

        UI_GridContainer.OnItemRemovedGlobal += OnItemRemovedElsewhere;
    }

    void OnEnable()
    {
        MedicalService.OnProgress += OnMedicalProgress;
        MedicalService.OnCanceled += OnMedicalCanceled;
        MedicalService.OnCompleted += OnMedicalCompleted;

        if (_instances.Contains(this) == false) _instances.Add(this);
        RestoreFromList();   // 켜질 때마다 저장된 배정을 반영
    }

    void OnDisable()
    {
        MedicalService.OnProgress -= OnMedicalProgress;
        MedicalService.OnCanceled -= OnMedicalCanceled;
        MedicalService.OnCompleted -= OnMedicalCompleted;

        _instances.Remove(this);
        _isShowingProgress = false;
    }

    void OnDestroy()
    {
        UI_GridContainer.OnItemRemovedGlobal -= OnItemRemovedElsewhere;
    }
    public bool CanAccept(ItemData item) => !isWeaponSlotReserved && !_isWeaponSlot && item is UseItemData u && u.CanQuickSlot;

    public void OnGridItemDropped(UI_GridItem gridItem)
    {
        if (isWeaponSlotReserved) return;
        SetUseItem(gridItem.Item);
        Managers.Game.QuickSlotList[key] = _item;
        RefreshAll();
    }

    public void SetUseItem(ItemData item)
    {
        if (isWeaponSlotReserved) return;

        _item = item;
        _isWeaponSlot = false;

        icon.sprite = item.itemIcon;
        icon.color = Color.white;
        icon.enabled = true;

        if (nameText != null) nameText.text = Loc.Get(item.itemName);
        if (countText != null)
        {
            bool showCount = item.itemMaxCount > 1;
            countText.gameObject.SetActive(showCount);
            if (showCount) countText.text = $"{item.itemCount}/{item.itemMaxCount}";
        }
        if (selectedOutline != null) selectedOutline.SetActive(false);
    }

    public void SetWeaponInfo(string weaponName, Sprite weaponIcon, bool isSelected)
    {
        _item = null;
        _isWeaponSlot = true;

        icon.sprite = weaponIcon;
        icon.color = Color.white;
        icon.enabled = weaponIcon != null;

        if (nameText != null) nameText.text = weaponName;
        if (countText != null) countText.gameObject.SetActive(false);
        if (selectedOutline != null) selectedOutline.SetActive(isSelected);
    }

    // 무기 표시를 해제하고 저장된 퀵슬롯 아이템 배정(QuickSlotList)으로 되돌린다.
    // 장착한 무기가 사라진 슬롯(주무기/권총 해제)에 호출한다.
    public void ClearWeaponInfo()
    {
        if (isWeaponSlotReserved || !_isWeaponSlot) return;

        _isWeaponSlot = false;
        if (selectedOutline != null) selectedOutline.SetActive(false);
        RestoreFromList();
    }

    public void SetSelected(bool isSelected)
    {
        if (selectedOutline != null)
        {
            selectedOutline.SetActive(isSelected);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (isWeaponSlotReserved || _item == null) return;

        _draggingSlot = this;
        UI_DragSlot.instance?.DragSetImage(icon);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_draggingSlot != this) return;

    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_draggingSlot != this) return;
        UI_DragSlot.instance?.SetColor(0);
        _draggingSlot = null;

        // OnDrop이 다른 퀵슬롯에서 이미 스왑을 처리했으면 여기선 더 할 일 없음.
        // 퀵슬롯이 아닌 곳(그리드 인벤토리 등)에 놓였으면 "배정 해제"로 취급.
        EventSystem.current.RaycastAll(eventData, _raycastBuffer);
        foreach (RaycastResult r in _raycastBuffer)
        {
            if (r.gameObject.GetComponentInParent<UI_QuickSlot>() != null) return; // 퀵슬롯 위 = OnDrop에서 처리됨
            if (r.gameObject.GetComponentInParent<UI_GridContainer>() != null)
            {
                Clear();
                RefreshAll();
                return;
            }
        }
        // 그 외(허공 등)에 놓은 경우는 원래대로 유지(회귀 없음 - 기존 실수 클릭 방지 관례와 동일).
    }

    // 다른 퀵슬롯을 드래그해 이 슬롯 위에 놓았을 때 - 두 슬롯의 배정을 서로 교체.
    public void OnDrop(PointerEventData eventData)
    {
        if (_draggingSlot == null || _draggingSlot == this) return;
        if (isWeaponSlotReserved || _draggingSlot.isWeaponSlotReserved) return; // 무기 전용 슬롯은 교체 대상 아님

        ItemData otherItem = _draggingSlot._item;
        ItemData myItem = _item;

        if (myItem != null) _draggingSlot.SetUseItem(myItem); else _draggingSlot.Clear();
        if (otherItem != null) SetUseItem(otherItem); else Clear();

        if (myItem != null) Managers.Game.QuickSlotList[_draggingSlot.key] = myItem; else Managers.Game.QuickSlotList.Remove(_draggingSlot.key);
        if (otherItem != null) Managers.Game.QuickSlotList[key] = otherItem; else Managers.Game.QuickSlotList.Remove(key);
        RefreshAll();
    }

    // ── 치료 아이템 진행 표시 ──────────────────────────────────────
    void OnMedicalProgress(float progress)
    {
        if (Managers.Game.Medical.PendingItem != _item) return;

        _isShowingProgress = true;
        if (progressFill != null)
        {
            progressFill.gameObject.SetActive(true);
            progressFill.fillAmount = progress;
        }
    }


    void OnMedicalCanceled()
    {
        if (!_isShowingProgress) return;

        HideProgress();
    }

    void OnMedicalCompleted(UseItemData.UseResult result)
    {
        if (!_isShowingProgress) return;

        HideProgress();
    }

    void HideProgress()
    {
        _isShowingProgress = false;

        if (progressFill != null)
        {
            progressFill.fillAmount = 0f;
            progressFill.gameObject.SetActive(false);
        }
    }

    void OnItemRemovedElsewhere(ItemData removed)
    {
        if (_item == removed) Clear();
    }

    public void Clear()
    {
        // 무기 전용 슬롯은 아이템 소모/제거 로직 대상이 아님
        if (isWeaponSlotReserved) return;

        _item = null;
        _isWeaponSlot = false;
        Managers.Game.QuickSlotList.Remove(key);

        ShowEmpty();
        if (selectedOutline != null) selectedOutline.SetActive(false);


        HideProgress();
    }

    // 비어있는 슬롯 표시: 이미지는 끄고 이름/개수는 비움
    void ShowEmpty()
    {
        if (icon != null)
        {
            icon.sprite = null;
            icon.enabled = false;
        }

        if (nameText != null) nameText.text = string.Empty;
        if (countText != null) countText.gameObject.SetActive(false);
    }

    /// <summary>
    /// 저장된 퀵슬롯 배정(QuickSlotList)을 이 슬롯에 반영한다.
    /// 등록된 게 없으면 비어있는 표시로 되돌린다. 무기 슬롯은 건드리지 않는다.
    /// </summary>
    public void RestoreFromList()
    {
        if (isWeaponSlotReserved || _isWeaponSlot) return;
        if (Managers.Game == null) return;

        var list = Managers.Game.QuickSlotList;
        if (list != null && list.TryGetValue(key, out ItemData saved) && saved != null)
        {
            SetUseItem(saved);
        }
        else
        {
            _item = null;
            ShowEmpty();
        }
    }

    /// <summary>
    /// 켜져 있는 모든 퀵슬롯을 QuickSlotList 기준으로 다시 맞춘다.
    /// </summary>
    public static void RefreshAll()
    {
        for (int i = 0; i < _instances.Count; i++)
            _instances[i].RestoreFromList();
    }
}