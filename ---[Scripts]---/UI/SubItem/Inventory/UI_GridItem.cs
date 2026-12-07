using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/*
 * File: UI_GridItem.cs
 * Desc : 그리드 아이템 UI 컴포넌트
 */

[RequireComponent(typeof(RectTransform))]
public class UI_GridItem : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IGridDropTarget
{
    [SerializeField] Image _iconImage;
    [SerializeField] TextMeshProUGUI _countText;
    [SerializeField] Image _background;

    public ItemData Item { get; set; }
    public UI_GridContainer Container { get; set; }
    public bool IsLocked { get; set; }

    #region ── 회전(Rotate) ──────────────────────────────────────────────────────
    // 배치 인스턴스별 상태(같은 ItemData라도 놓을 때마다 다르게 회전 가능하므로 ItemData가 아닌 여기에 둠)
    public bool IsRotated { get; set; }
    public int EffectiveWidth => IsRotated ? Item.gridHeight : Item.gridWidth;
    public int EffectiveHeight => IsRotated ? Item.gridWidth : Item.gridHeight;
    #endregion

    // 프리팹의 ItemImage 여백(Stretch + 음수 sizeDelta)을 Init 때 한 번만 읽어 둔다.
    Vector2 _iconPadding;
    bool _iconPaddingCaptured;

    // 드래그 시작 시점의 회전 상태 (맞교환/복귀 계산용)
    public bool OriginRotated => _origRotated;
    public bool IsSearched => _isSearched;

    // Ctrl을 누른 채 드래그하면 "개수 지정 이동"(스택 일부만 이동)으로 처리한다.
    // 스태시/인벤토리/루팅 그리드 모두 UI_GridItem + UI_GridContainer를 공용으로 쓰므로 여기서 한 번만 판정한다.
    bool _splitMoveHeld;
    public bool IsSplitMoveRequested => _splitMoveHeld && Item != null && Item.itemCount > 1;

    static bool IsCtrlHeld() => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);


    /// <summary>드래그 중 R키로 돌렸더라도, 그리드에 기록된 점유 칸 기준(원래 회전)으로 되돌린다. 제거 직전에 호출.</summary>
    public void RestoreRotationForRemoval()
    {
        if (UI_GridContainer.DraggingItem == this) SetRotated(_origRotated);
    }

    public void SetRotated(bool rotated)
    {
        IsRotated = rotated;
        ApplyRotationVisual();
    }

    /// <summary>
    /// 회전 상태에 맞게 루트 크기와 아이콘 배치를 갱신한다.
    /// - 루트: 회전 후 점유 칸(EffectiveWidth x EffectiveHeight) 크기로 맞춘다. (피벗이 좌상단이라 위치 유지)
    /// - 아이콘: 기본은 루트를 꽉 채우는 Stretch. 회전 시에는 가로/세로를 바꾼 크기로 두고 90도 돌린다.
    ///   (Stretch 상태로 그냥 돌리면 가로/세로가 뒤바뀐 채 칸을 넘치거나 찌그러진다.)
    /// </summary>
    void ApplyRotationVisual()
    {
        if (_rt == null || Container == null || Item == null || _iconImage == null) return; // Init 이전 호출 방어

        Vector2 size = Container.GetPixelSize(EffectiveWidth, EffectiveHeight);
        _rt.sizeDelta = size;

        RectTransform icon = _iconImage.rectTransform;

        if (IsRotated)
        {
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.anchoredPosition = Vector2.zero;
            icon.sizeDelta = new Vector2(size.y - _iconPadding.y, size.x - _iconPadding.x);
            icon.localEulerAngles = new Vector3(0f, 0f, 90f);
        }
        else
        {
            icon.anchorMin = Vector2.zero;
            icon.anchorMax = Vector2.one;
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.offsetMin = new Vector2(_iconPadding.x * 0.5f, _iconPadding.y * 0.5f);
            icon.offsetMax = new Vector2(-_iconPadding.x * 0.5f, -_iconPadding.y * 0.5f);
            icon.localEulerAngles = Vector3.zero;
        }
    }

    Canvas _canvas;
    RectTransform _rt;
    Vector2 _grabOffset;                       // 잡은 지점 - 아이템 좌상단 (스크린 px)
    readonly Vector3[] _corners = new Vector3[4];

    // 드래그 중 아이템 좌상단 모서리의 스크린 좌표 (드롭 칸 계산용)
    public Vector2 DragTopLeftScreen { get; private set; }
    Transform _originalParent;
    int _originalSiblingIndex;
    // 원위치 복귀용 스냅샷 (앵커/피벗/크기/위치/회전). 부모만 되돌리면 드롭한 화면 위치에 그대로 남는다.
    Vector2 _origAnchorMin, _origAnchorMax, _origPivot, _origAnchoredPos, _origSize;
    bool _origRotated;
    CanvasGroup _dragGroup;   // 드래그 중 레이캐스트 차단 해제용 (자기 자신이 드롭 대상을 가로채는 것 방지)

    UI_GridContainer _hoverContainer;
    Component _dropTargetHit;

    // ── Delete키 폐기 ─────────────────────────────────────────────────────
    // 현재 마우스가 올라가 있는 그리드 아이템을 전역에서 추적. Delete 키는
    // 특정 UI에 포커스가 없는 전역 입력이라 정적 참조로 "지금 호버 중인 아이템"을 기억해둔다.
    static UI_GridItem _hoveredItem;

    // ── 개별 슬롯 수색(Search) ────────────────────────────────────
    // 루팅 그리드에 배치된 아이템만 미수색 상태로 시작. 클릭 시 진행바가 차오르고
    // X 버튼으로 취소 가능. 완료 전까지는 드래그/우클릭 이동 불가.
    bool _isSearched = true;
    float _searchDuration;
    string _unsearchedLabel = "UNSEARCHED";
    Coroutine _searchRoutine;
    GameObject _unsearchedOverlay;
    Image _progressFill;
    Button _cancelButton;

    // 수색 중 표시: 회전 로딩 아이콘 + 남은 시간(m:ss)
    const float SpinnerDegreesPerSecond = 180f;
    static Sprite s_spinnerSprite;          // 코드로 만든 링 스프라이트(전 인스턴스 공유)
    TextMeshProUGUI _unsearchedLabelText;
    RectTransform _spinner;
    TextMeshProUGUI _remainingTimeText;

    // 수색 완료 시 1회 호출. LootContainer 자리표시(ContainerLootItem)가 컨테이너 개봉 후
    // 자기 자신을 제거하고 실제 내용물을 그리드에 풀어놓는 용도로 사용.
    public System.Action<UI_GridItem> OnSearchCompleted;

    public void Init(ItemData item, UI_GridContainer container)
    {
        Item = item;
        Container = container;
        _rt = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();

        if (_iconImage != null && _iconPaddingCaptured == false)
        {
            Vector2 d = _iconImage.rectTransform.sizeDelta;
            _iconPadding = new Vector2(Mathf.Max(0f, -d.x), Mathf.Max(0f, -d.y));
            _iconPaddingCaptured = true;
        }

        RefreshUI();
    }

    public void RefreshUI()
    {
        Item?.RestoreAssets();

        if (_iconImage != null)
        {
            _iconImage.sprite = Item.itemIcon;
            _iconImage.color = Item.itemIcon != null ? Color.white : Color.clear;
        }

        if (_countText != null)
        {
            if (Item is AmmoItemData ammoItem && ammoItem.itemCount > 1)
            {
                _countText.text = ammoItem.itemCount.ToString();
                _countText.enabled = true;
            }
            else if (Item is MagazineItemData magItem)
            {
                _countText.text = $"{magItem.currentAmmoCount}/{magItem.capacity}";
                _countText.enabled = true;
            }
            else if (Item is WeaponItemData weaponItem && weaponItem.AttachedMag != null)
            {
                // 탄창이 꽂힌 무기: 잔탄/용량 표시
                _countText.text = $"{weaponItem.AttachedMag.currentAmmoCount}/{weaponItem.AttachedMag.capacity}";
                _countText.enabled = true;
            }

            else _countText.enabled = false;
        }

        if (_background != null)
            _background.color = CategoryColor(Item.itemType);
    }


    public void OnBeginDrag(PointerEventData e)
    {
        if (IsLocked || !_isSearched) return;

        if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
        UI_GridContainer.DraggingItem = this;
        _splitMoveHeld = IsCtrlHeld();

        _originalParent = transform.parent;
        _originalSiblingIndex = transform.GetSiblingIndex();
        _origAnchorMin = _rt.anchorMin; _origAnchorMax = _rt.anchorMax; _origPivot = _rt.pivot;
        _origAnchoredPos = _rt.anchoredPosition; _origSize = _rt.sizeDelta; _origRotated = IsRotated;

        // 드래그 중인 아이템이 커서 아래에서 레이캐스트를 먹으면 그리드 OnDrop/슬롯 판정이 전부 막힌다.
        if (_dragGroup == null && !TryGetComponent(out _dragGroup)) _dragGroup = gameObject.AddComponent<CanvasGroup>();
        _dragGroup.blocksRaycasts = false;

        // 잡은 지점이 아이템 좌상단에서 얼마나 떨어져 있는지 기억 (스크린 px)
        Camera cam = GetEventCamera();
        _rt.GetWorldCorners(_corners);                       // 0:좌하 1:좌상 2:우상 3:우하
        Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(cam, _corners[1]);
        _grabOffset = e.position - topLeft;
        DragTopLeftScreen = topLeft;

        transform.SetParent(_canvas.transform, true);
        transform.SetAsLastSibling();

    }

    public void OnDrag(PointerEventData e)
    {
        // 드롭 직전에 Ctrl을 눌렀다 뗐다 해도 반영되도록 매 프레임 갱신
        _splitMoveHeld = IsCtrlHeld();

        Camera cam = GetEventCamera();
        DragTopLeftScreen = e.position - _grabOffset;

        // 잡은 지점이 커서 아래에 그대로 유지되도록, 좌상단 모서리를 목표 위치로 옮긴다.
        // 앵커/피벗과 무관하게 월드 모서리 기준으로 보정한다.
        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            (RectTransform)_canvas.transform, DragTopLeftScreen, cam, out Vector3 target);
        _rt.GetWorldCorners(_corners);
        _rt.position += target - _corners[1];

        // R키: 드래그 중 회전 토글
        if (Input.GetKeyDown(KeyCode.R))
            SetRotated(!IsRotated);

        // Component (UI_GridContainer 또는 IGridDropTarget 구현체)
        _dropTargetHit = GetDropTargetUnderPointer(e);

        // 하이라이트는 UI_GridContainer일 때만
        UI_GridContainer hov = _dropTargetHit as UI_GridContainer;
        if (hov != _hoverContainer)
        {
            _hoverContainer?.ClearHighlight();
            _hoverContainer = hov;
        }

        if (_hoverContainer != null)
        {
            Vector2Int cell = _hoverContainer.WorldToCell(DragTopLeftScreen, EffectiveWidth, EffectiveHeight);
            bool ok = _hoverContainer.CanPlace(EffectiveWidth, EffectiveHeight,
                                               cell.x, cell.y, this, Item)
                      || _hoverContainer.CanSwap(this, cell); // 맞교환 가능해도 초록으로 표시

            _hoverContainer.ShowHighlight(cell.x, cell.y,
                                          EffectiveWidth, EffectiveHeight, ok);
        }
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (_dragGroup != null) _dragGroup.blocksRaycasts = true;

        _hoverContainer?.ClearHighlight();
        _hoverContainer = null;

        // OnDrop(그리드 배치)이 성공했으면 DraggingItem이 null이고 이 오브젝트는 이미 제거됨.
        if (UI_GridContainer.DraggingItem != this)
        {
            _dropTargetHit = null;
            return;
        }

        // 슬롯/탄창/스택 병합 등 IGridDropTarget 처리
        if (_dropTargetHit is IGridDropTarget quick && quick.CanAccept(Item))
        {
            quick.OnGridItemDropped(this);

            // 대상이 이 아이템을 그리드에서 제거했다면(장착/병합 완료) 복귀할 필요 없음
            if (Container == null || !Container._placed.ContainsKey(this))
            {
                _dropTargetHit = null;
                UI_GridContainer.DraggingItem = null;
                return;
            }
        }
        else if (_fullMessage != null)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo(_fullMessage, Color.yellow);
        }
        _dropTargetHit = null;
        _fullMessage = null;

        // 유효하지 않은 곳/가득 찬 대상 -> 원래 칸으로 복귀. 회전도 원래대로.
        RestoreToOrigin();
        UI_GridContainer.DraggingItem = null;
    }

    void RestoreToOrigin()
    {
        transform.SetParent(_originalParent, false);
        transform.SetSiblingIndex(_originalSiblingIndex);
        _rt.anchorMin = _origAnchorMin; _rt.anchorMax = _origAnchorMax; _rt.pivot = _origPivot;
        SetRotated(_origRotated);
        _rt.sizeDelta = _origSize;
        _rt.anchoredPosition = _origAnchoredPos;
    }

    // 이 캔버스를 그리는 카메라 (Overlay 캔버스면 null)
    Camera GetEventCamera()
    {
        Canvas c = _canvas != null ? _canvas.rootCanvas : null;
        return (c == null || c.renderMode == RenderMode.ScreenSpaceOverlay) ? null : c.worldCamera;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (!_isSearched) return;
        // 두 번째 인자(RectTransform)는 UI_ItemTooltipPopup의 위치 기준점으로 쓰인다.
        GearPopupEvents.OnItemHover?.Invoke(Item, transform as RectTransform);
        _hoveredItem = this;
    }

    public void OnPointerExit(PointerEventData e)
    {
        GearPopupEvents.OnItemHover?.Invoke(null, null);
        if (_hoveredItem == this) _hoveredItem = null;
    }

    void Update()
    {
        // 잠긴 슬롯/미수색 아이템/퀘스트 아이템은 컨텍스트 메뉴와 동일하게 폐기 대상에서 제외.
        if (_hoveredItem != this || IsLocked || !_isSearched) return;
        if (!Input.GetKeyDown(KeyCode.Delete)) return;

        RequestDiscard();
    }

    // ── Delete키 폐기 ─────────────────────────────────────────────────────
    void RequestDiscard()
    {
        // 보안 컨테이너는 월드에 버릴 수 없다 (ItemObject 없음 → 큐브 생성 및 유실 방지)
        if (Item is ArmorItemData sc && sc.armorType == Define.ArmorType.SecureContainer)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("보안 컨테이너는 버릴 수 없습니다.", Color.yellow);
            return;
        }

        if (Item.isQuestItem)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("퀘스트 아이템은 버릴 수 없습니다.", Color.yellow);
            return;
        }

        // 스택형 아이템(2개 이상)은 몇 개를 버릴지 먼저 물어본다 (컨텍스트 메뉴 버리기와 동일 규칙).
        if (Item.itemCount > 1)
        {
            UI_NumberCheckPopup numberPopup = Managers.UI.ShowPopupUI<UI_NumberCheckPopup>();
            numberPopup?.SetInfo(this, ExecuteDiscard, allowFullStack: true);
            return;
        }

        ExecuteDiscard(Item.itemCount);
    }

    // Delete키: 플레이어가 바라보는 위치에 월드 아이템으로 버린다. (단, 탄약은 월드에 생성하지 않고 삭제만 한다.)
    void ExecuteDiscard(int discardCount)
    {
        bool dropAll = discardCount >= Item.itemCount;
        bool deleteOnly = Item is AmmoItemData; // 탄약은 월드 오브젝트 없이 삭제 처리

        // 스택 일부만 버리면 복제본을 월드에 생성
        ItemData dropped = dropAll ? Item : Item.ItemClone();
        if (dropped == null) return;
        if (!dropAll) dropped.itemCount = discardCount;

        // 월드 생성이 성공했을 때만 인벤토리에서 차감 (실패 시 아이템 유실 방지)
        if (!deleteOnly && !DroppedItem.Spawn(dropped))
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("이곳에는 버릴 수 없습니다.", Color.yellow);
            return;
        }

        if (dropAll)
        {
            if (_hoveredItem == this) _hoveredItem = null;
            Managers.Game.RemoveInvenItem(Item);
            Container.RemoveItem(this);
        }
        else
        {
            Item.itemCount -= discardCount;
            RefreshUI();
        }

        string droppedName = Loc.Get(dropped.itemName);
        string message = deleteOnly
            ? Loc.Format("{0} {1}개를 삭제했습니다.", droppedName, discardCount)
            : Loc.Format("{0} {1}개를 버렸습니다.", droppedName, discardCount);
        Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, Color.white);
    }

    public void OnPointerClick(PointerEventData e)
    {
        // 잠긴 아이템(컨테이너 자체를 나타내는 장식용 슬롯 등)은 상호작용 메뉴를 열지 않음
        if (IsLocked) return;

        if (e.button == PointerEventData.InputButton.Left)
        {
            // 미수색 상태에서 좌클릭 → 수색 시작 (이미 진행 중이면 무시, 취소는 X 버튼으로만)
            if (!_isSearched)
            {
                StartSearch();
                return;
            }

            // Ctrl+좌클릭: 무기에 꽂힌 탄창 분리
            if (Input.GetKey(KeyCode.LeftControl) && Item is WeaponItemData magWeapon && magWeapon.SupportsMagazine)
            {
                WeaponMagazineService.TryDetach(magWeapon, Container, this);
                return;
            }

            // Alt+좌클릭: 장비 빠른 장착 (컨텍스트 메뉴 '착용하기'와 동일 경로)
            if (Input.GetKey(KeyCode.LeftAlt) && Item is EquipmentData && UI_InvenPopup.Instance.IsNull() == false)
            {
                UI_InvenPopup.Instance.EquipItem(Item, Container, this);
                return;
            }

            // Shift+좌클릭: 스택 분리 (2개 이상 쌓여있을 때만)
            if (Input.GetKey(KeyCode.LeftShift) && Item.itemCount > 1)
            {
                OpenSplitPopup();
                return;
            }

            // 일반 좌클릭: 아이템 컨텍스트 메뉴 (상세정보/재장전/착용/수리/보험/검색/버리기)
            UI_ItemContextMenu.OpenFor(new UI_ItemContextMenu.ItemContextInfo
            {
                item = Item,
                container = Container,
                gridItem = this,
            }, e.position);

            return;
        }

        if (e.button == PointerEventData.InputButton.Right)
        {
            if (!_isSearched) return; // 수색 전엔 빠른 이동 불가
            GearPopupEvents.OnItemRightClick?.Invoke(Item, Container);
        }
    }

    // ── 스택 분리(Split) ────────────────────────────────────────────────────
    void OpenSplitPopup()
    {
        UI_NumberCheckPopup popup = Managers.UI.ShowPopupUI<UI_NumberCheckPopup>();
        popup?.SetInfo(this, OnSplitConfirmed);
    }

    // splitCount만큼 원본 스택에서 떼어내 같은 컨테이너의 빈 자리에 새 스택으로 배치.
    // 공간이 없으면 아무것도 바뀌지 않는다(원자성 보장).
    void OnSplitConfirmed(int splitCount)
    {
        if (splitCount <= 0 || splitCount >= Item.itemCount) return;

        ItemData clone = Item.ItemClone();
        clone.itemCount = splitCount;

        if (!Container.TryAdd(clone))
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("공간이 부족합니다!", Color.yellow);
            return;
        }

        Item.itemCount -= splitCount;
        RefreshUI();
    }

    // ── 수색(Search) 시스템 ──────────────────────────────────────────────────
    // 루팅 그리드에 아이템이 배치된 직후 UI_InvenPopup이 호출. duration초 동안
    // 클릭 상태를 유지할 필요 없이, 한 번 클릭하면 자동으로 진행되고 X로만 취소된다.
    public void SetUnsearched(float duration, string label = "UNSEARCHED")
    {
        _isSearched = false;
        _searchDuration = Mathf.Max(0.1f, duration);
        _unsearchedLabel = label;
        BuildUnsearchedOverlay();
    }

    /// <summary>
    /// 미수색 아이템을 덮는 오버레이와 진행 표시, 취소 버튼을 구성한다.
    /// </summary>
    void BuildUnsearchedOverlay()
    {
        _unsearchedOverlay = new GameObject("UnsearchedOverlay", typeof(RectTransform));
        RectTransform overlayRect = _unsearchedOverlay.GetComponent<RectTransform>();
        overlayRect.SetParent(transform, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image background = _unsearchedOverlay.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.75f);
        background.raycastTarget = false; // 클릭은 부모(UI_GridItem)의 OnPointerClick이 받는다

        CreateUnsearchedLabel();
        CreateSearchProgressFill();
        CreateSearchCancelButton();
        CreateSearchStatusIndicators();

        if (_iconImage != null) _iconImage.color = Color.clear;
        if (_countText != null) _countText.enabled = false;
    }

    /// <summary>
    /// 오버레이 전체를 채우는 미수색 안내 문구를 생성한다.
    /// </summary>
    void CreateUnsearchedLabel()
    {
        TextMeshProUGUI label = CreateText(_unsearchedLabel, 10, _unsearchedOverlay.transform);
        _unsearchedLabelText = label;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// 오버레이 하단에 검색 진행률 표시 이미지를 생성한다.
    /// </summary>
    void CreateSearchProgressFill()
    {
        GameObject fillGo = new GameObject("SearchFill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(_unsearchedOverlay.transform, false);
        RectTransform fillRect = fillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 0.15f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        _progressFill = fillGo.GetComponent<Image>();
        _progressFill.color = Color.white;
        _progressFill.type = Image.Type.Filled;
        _progressFill.fillMethod = Image.FillMethod.Horizontal;
        _progressFill.fillAmount = 0f;
        _progressFill.raycastTarget = false;
    }

    /// <summary>
    /// 수색 중에만 보이는 취소 버튼을 생성하고 취소 동작을 연결한다.
    /// </summary>
    void CreateSearchCancelButton()
    {
        GameObject buttonObject = new GameObject("CancelBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(_unsearchedOverlay.transform, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(1f, 1f);
        buttonRect.anchorMax = new Vector2(1f, 1f);
        buttonRect.sizeDelta = new Vector2(16f, 16f);
        buttonRect.anchoredPosition = new Vector2(-2f, -2f);
        buttonObject.GetComponent<Image>().color = new Color(0.6f, 0.1f, 0.1f, 0.9f);

        _cancelButton = buttonObject.GetComponent<Button>();
        _cancelButton.onClick.AddListener(CancelSearch);

        TextMeshProUGUI label = CreateText("X", 10, buttonObject.transform);
        label.raycastTarget = false;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;

        buttonObject.SetActive(false); // 수색 시작 전엔 취소 버튼 숨김
    }

    /// <summary>
    /// 수색 중에만 보이는 회전 로딩 아이콘과 남은 시간(m:ss) 텍스트를 생성한다.
    /// </summary>
    void CreateSearchStatusIndicators()
    {
        GameObject spinnerGo = new GameObject("Spinner", typeof(RectTransform), typeof(Image));
        spinnerGo.transform.SetParent(_unsearchedOverlay.transform, false);
        _spinner = spinnerGo.GetComponent<RectTransform>();
        _spinner.anchorMin = _spinner.anchorMax = new Vector2(0.5f, 0.62f);
        _spinner.pivot = new Vector2(0.5f, 0.5f);
        _spinner.sizeDelta = new Vector2(22f, 22f);
        _spinner.anchoredPosition = Vector2.zero;

        Image spinnerImage = spinnerGo.GetComponent<Image>();
        spinnerImage.sprite = GetSpinnerSprite();
        spinnerImage.type = Image.Type.Filled;
        spinnerImage.fillMethod = Image.FillMethod.Radial360;
        spinnerImage.fillAmount = 0.75f;           // 비어 있는 구간이 있어야 회전이 눈에 보인다
        spinnerImage.color = Color.white;
        spinnerImage.raycastTarget = false;

        GameObject timeGo = new GameObject("RemainingTime", typeof(RectTransform), typeof(TextMeshProUGUI));
        timeGo.transform.SetParent(_unsearchedOverlay.transform, false);
        RectTransform timeRect = timeGo.GetComponent<RectTransform>();
        timeRect.anchorMin = new Vector2(0f, 0.15f);
        timeRect.anchorMax = new Vector2(1f, 0.45f);
        timeRect.offsetMin = Vector2.zero;
        timeRect.offsetMax = Vector2.zero;

        _remainingTimeText = timeGo.GetComponent<TextMeshProUGUI>();
        _remainingTimeText.font = GetUIFont();   // 지정하지 않으면 TMP 기본 폰트가 붙는다
        _remainingTimeText.alignment = TextAlignmentOptions.Center;
        _remainingTimeText.color = Color.white;
        _remainingTimeText.enableAutoSizing = true;
        _remainingTimeText.fontSizeMin = 6f;
        _remainingTimeText.fontSizeMax = 18f;
        _remainingTimeText.textWrappingMode = TextWrappingModes.NoWrap;
        _remainingTimeText.raycastTarget = false;

        SetSearchingVisual(false);  // 수색 시작 전에는 숨김
    }

    /// <summary>
    /// 수색 중에는 스피너/남은 시간을 보이고 안내 문구를 숨기며, 취소하면 반대로 되돌린다.
    /// </summary>
    void SetSearchingVisual(bool searching)
    {
        if (_unsearchedLabelText != null) _unsearchedLabelText.gameObject.SetActive(!searching);

        if (_spinner != null)
        {
            _spinner.gameObject.SetActive(searching);
            _spinner.localRotation = Quaternion.identity;
        }

        if (_remainingTimeText != null) _remainingTimeText.gameObject.SetActive(searching);
    }

    /// <summary> 남은 시간을 m:ss 형식으로 표시한다. (올림 처리: 0.3초 남아도 0:01) </summary>
    void UpdateRemainingTime(float remainingSeconds)
    {
        if (_remainingTimeText == null) return;

        int total = Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds));
        _remainingTimeText.text = $"{total / 60}:{total % 60:00}";
    }

    // 스프라이트 에셋 없이 쓰기 위해 링 모양을 코드로 한 번만 만든다.
    static Sprite GetSpinnerSprite()
    {
        if (s_spinnerSprite != null) return s_spinnerSprite;

        const int size = 64;
        const float outer = 30f;
        const float inner = 22f;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                // 바깥/안쪽 경계 1px를 부드럽게 처리
                float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();

        s_spinnerSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return s_spinnerSprite;
    }

    // 프로젝트 공용 폰트(SCDream6 SDF). Resources 폴더 기준 경로, 확장자(.asset) 제외.
    // 폰트를 Art/Fonts 바로 아래로 옮겼든, S-Core_Dream_OTF 하위 폴더에 두었든 찾도록 순서대로 시도한다.
    static readonly string[] UIFontPaths =
    {
        "Art/Fonts/SCDream6 SDF",
        "Art/Fonts/S-Core_Dream_OTF/SCDream6 SDF",
    };
    static TMP_FontAsset s_uiFont;

    static TMP_FontAsset GetUIFont()
    {
        if (s_uiFont != null) return s_uiFont;

        foreach (string path in UIFontPaths)
        {
            s_uiFont = Resources.Load<TMP_FontAsset>(path);
            if (s_uiFont != null) return s_uiFont;
        }

        Debug.LogWarning("[UI_GridItem] SCDream6 SDF를 Resources/Art/Fonts 아래에서 찾지 못했습니다.");
        return null;
    }

    // 레거시 Text(LegacyRuntime.ttf)는 한글 글리프가 없어 □로 나오므로 TMP + SCDream6 SDF를 사용한다.
    TextMeshProUGUI CreateText(string content, int size, Transform parent)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = GetUIFont();
        if (font != null) t.font = font;
        t.text = content;
        t.fontSize = size;
        t.enableAutoSizing = true;          // 좁은 칸(그리드 1칸)에서 글자가 넘치지 않게 축소
        t.fontSizeMin = 4f;
        t.fontSizeMax = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;            // 클릭은 부모(UI_GridItem)가 받는다
        return t;
    }

    void StartSearch()
    {
        if (_searchRoutine != null) return;
        _cancelButton.gameObject.SetActive(true);
        SetSearchingVisual(true);
        UpdateRemainingTime(_searchDuration);
        _searchRoutine = StartCoroutine(SearchRoutine());
    }

    IEnumerator SearchRoutine()
    {
        float t = 0f;
        while (t < _searchDuration)
        {
            t += Time.deltaTime;
            _progressFill.fillAmount = t / _searchDuration;

            if (_spinner != null)
                _spinner.Rotate(0f, 0f, -SpinnerDegreesPerSecond * Time.deltaTime);
            UpdateRemainingTime(_searchDuration - t);

            yield return null;
        }
        CompleteSearch();
    }

    void CancelSearch()
    {
        if (_searchRoutine != null)
        {
            StopCoroutine(_searchRoutine);
            _searchRoutine = null;
        }
        _progressFill.fillAmount = 0f;
        _cancelButton.gameObject.SetActive(false);
        SetSearchingVisual(false);
    }

    void CompleteSearch()
    {
        _isSearched = true;
        _searchRoutine = null;

        if (_unsearchedOverlay != null) Destroy(_unsearchedOverlay);
        _unsearchedOverlay = null;
        _unsearchedLabelText = null;
        _spinner = null;
        _remainingTimeText = null;

        RefreshUI();

        OnSearchCompleted?.Invoke(this);
    }


    // 반환 타입은 Component 하나로 통일 (UI_GridContainer[] 아님, 배열 아님)
    string _fullMessage;

    Component GetDropTargetUnderPointer(PointerEventData e)
    {
        _fullMessage = null;
        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(e, results);
        foreach (var r in results)
        {
            if (r.gameObject == gameObject || r.gameObject.transform.IsChildOf(transform)) continue;
            var quick = r.gameObject.GetComponentInParent<IGridDropTarget>();
            if (quick != null && quick.CanAccept(Item)) return quick as Component;

            // 같은 구경의 탄창/리볼버가 이미 가득 찬 경우: 드롭 시 안내 문구를 띄우기 위해 기억
            if (quick is UI_GridItem target && Item is AmmoItemData ammoItem)
            {
                if (target.Item is MagazineItemData m && m.caliber == ammoItem.caliber && m.IsFull)
                    _fullMessage = "탄창이 가득 찼습니다.";
                else if (target.Item is WeaponItemData w && w.IsRevolver && w.caliber == ammoItem.caliber && w.IsCylinderFull)
                    _fullMessage = "실린더가 가득 찼습니다.";
            }

            var cont = r.gameObject.GetComponentInParent<UI_GridContainer>();
            if (cont != null) return cont;
        }
        return null;
    }


    static Color CategoryColor(Define.ItemType type) => type switch
    {
        Define.ItemType.Ammo => new Color(0.75f, 0.65f, 0.10f, 0.45f),   // 탄약: 노랑
        Define.ItemType.Weapon => new Color(0.08f, 0.08f, 0.08f, 0.55f),   // 무기: 검정
        Define.ItemType.Armor => new Color(0.15f, 0.30f, 0.55f, 0.45f),   // 방어구: 파랑
        Define.ItemType.Use => new Color(0.40f, 0.28f, 0.15f, 0.45f),   // 소모품(의료/전술): 갈색
        Define.ItemType.Magazine => new Color(0.20f, 0.20f, 0.20f, 0.50f),   // 탄창: 무기(검정)보다 밝은 회흑색
        _ => new Color(0.35f, 0.55f, 0.60f, 0.35f),                    // 미분류/잡화: 하늘색 계열
    };

    // 탄창 위에 탄약을 드롭 -> 장전 / 동일 아이템끼리 드롭 -> 스택 병합
    public bool CanAccept(ItemData item)
    {
        if (Item is MagazineItemData mag && item is AmmoItemData ammo)
            return ammo.caliber == mag.caliber && !mag.IsFull;

        // 리볼버(탈착 탄창 없음) 위에 탄약 드롭 -> 실린더 장전
        if (Item is WeaponItemData rv && rv.IsRevolver && item is AmmoItemData rAmmo)
            return rAmmo.caliber == rv.caliber && !rv.IsCylinderFull && rv.CanLoadCylinder(rAmmo);

        // 탄창을 무기(그리드 위) 위에 드롭 -> 탄창 장착 (이미 꽂힌 탄창이 있으면 교체)
        if (Item is WeaponItemData wpn && item is MagazineItemData dropMag)
            return wpn.CanAttachMag(dropMag);

        // 스택형 아이템(itemMaxCount > 1)끼리 같은 id면 병합 가능. 자기 자신 제외.
        if (item != Item && Item.id == item.id && Item.itemMaxCount > 1 && Item.itemCount < Item.itemMaxCount
            && CanStackTogether(Item, item))
            return true;

        return false;
    }

    // 용량이 서로 다른 소모품(반쯤 쓴 MFAK 등)을 합치면 남은 용량 정보가 사라지므로 병합을 막는다.
    public static bool CanStackTogether(ItemData a, ItemData b)
    {
        if (a is UseItemData ua && b is UseItemData ub)
            return ua.maxUseValue <= 1 || ua.currentValue == ub.currentValue;

        return true;
    }

    public void OnGridItemDropped(UI_GridItem droppedGridItem)
    {
        if (Item is MagazineItemData mag && droppedGridItem.Item is AmmoItemData ammo)
        {
            int loaded = mag.LoadAmmo(ammo, ammo.itemCount); // 갖고 있는 만큼 최대한 채움
            if (loaded <= 0) return;

            ammo.itemCount -= loaded;
            RefreshUI(); // 탄창 쪽 표시 갱신 (잔탄수 등)

            if (ammo.itemCount <= 0)
                droppedGridItem.Container.RemoveItem(droppedGridItem); // 탄약 스택 완전히 소모되면 제거
            else
                droppedGridItem.RefreshUI(); // 남은 탄약 개수만 갱신
            return;
        }
        if (Item is WeaponItemData targetWeapon && droppedGridItem.Item is MagazineItemData)
        {
            WeaponMagazineService.TryAttach(targetWeapon, droppedGridItem, this);
            return;
        }


        if (Item is WeaponItemData revolver && droppedGridItem.Item is AmmoItemData rammo && revolver.IsRevolver)
        {
            int loaded = revolver.LoadCylinder(rammo, rammo.itemCount);
            if (loaded <= 0) return;

            rammo.itemCount -= loaded;
            if (rammo.itemCount <= 0)
                droppedGridItem.Container.RemoveItem(droppedGridItem);
            else
                droppedGridItem.RefreshUI();
            return;
        }

        // 동일 아이템 스택 병합
        if (Item.id == droppedGridItem.Item.id && Item.itemMaxCount > 1 && CanStackTogether(Item, droppedGridItem.Item))
        {
            int space = Item.itemMaxCount - Item.itemCount;
            if (space <= 0) return;

            int movable = Mathf.Min(space, droppedGridItem.Item.itemCount);

            // Ctrl+드래그: 옮길 개수를 먼저 묻는다. 드래그한 아이템은 OnEndDrag에서 원위치로 복귀하고,
            // 병합은 팝업 확인 시점에 실행된다. (옮길 수 있는 개수가 1개뿐이면 물어볼 필요가 없다)
            if (droppedGridItem.IsSplitMoveRequested && movable > 1)
            {
                UI_NumberCheckPopup popup = Managers.UI.ShowPopupUI<UI_NumberCheckPopup>();
                popup?.SetInfo(movable, count => MergeStackFrom(droppedGridItem, count));
                return;
            }

            MergeStackFrom(droppedGridItem, movable);
        }
    }

    /// <summary>
    /// source 스택에서 requestedCount개를 이 스택으로 옮긴다.
    /// 팝업 확인 사이에 아이템이 사라지거나 바뀌었을 수 있어 실행 시점에 다시 검증한다.
    /// </summary>
    void MergeStackFrom(UI_GridItem source, int requestedCount)
    {
        if (this == null || source == null) return;
        if (Container == null || !Container._placed.ContainsKey(this)) return;
        if (source.Container == null || !source.Container._placed.ContainsKey(source)) return;
        if (Item.id != source.Item.id || !CanStackTogether(Item, source.Item)) return;

        int moved = Mathf.Min(requestedCount, Item.itemMaxCount - Item.itemCount, source.Item.itemCount);
        if (moved <= 0) return;

        Item.itemCount += moved;
        source.Item.itemCount -= moved;
        RefreshUI();

        if (source.Item.itemCount <= 0)
            source.Container.RemoveItem(source); // 원본 스택 전부 옮겨졌으면 제거
        else
            source.RefreshUI(); // 남은 만큼만 갱신

        // 병합은 추가/제거 이벤트가 없어 무게 캐시가 갱신되지 않으므로 직접 무효화한다.
        Managers.Game.Inventory?.MarkWeightDirty();
    }
}

public static class GearPopupEvents
{
    // [변경] 두 번째 인자로 호버된 아이템의 RectTransform을 추가.
    // UI_ItemTooltipPopup의 위치 기준점(= UI_ItemSlot이 넘기는 icon.transform과 동일한 역할)으로 사용된다.
    public static System.Action<ItemData, RectTransform> OnItemHover;
    public static System.Action<ItemData, UI_GridContainer> OnItemRightClick;
    public static System.Action<ItemData> OnEquipRequested;
}