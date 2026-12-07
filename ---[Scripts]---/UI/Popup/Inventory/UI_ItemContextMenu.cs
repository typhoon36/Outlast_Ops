using Scripts.Contents.Controllers.Player.Weapon;
using Scripts.Controller.Player;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/*
 * UI_ItemContextMenu -  슬롯 클릭 컨텍스트 메뉴
 *
 * 인벤토리/스태시 그리드의 아이템(UI_GridItem)이나 장착 슬롯(UI_ArmorSlot/UI_WeaponSlot)을
 * 좌클릭하면 뜨는 팝업. 상세정보 / 재장전 / 착용(해제)·소모품은 사용 / 수리 / 보험들기 / 이 아이템 검색 / 버리기
 * 7개 액션을 제공한다.
 *
 * 호출 대상이 그리드 아이템인지 장착 슬롯인지에 따라 같은 액션이라도 처리(장착/버리기)가 달라지므로
 * ItemContextInfo로 출처를 함께 받는다.
 */
public class UI_ItemContextMenu : UI_Popup
{
    // 컨텍스트 메뉴가 뜬 아이템이 어디서 왔는지 표시.
    // container+gridItem: 그리드에 놓인 아이템 / armorSlot 또는 weaponSlot: 이미 장착된 아이템
    public class ItemContextInfo
    {
        public ItemData item;
        public UI_GridContainer container;
        public UI_GridItem gridItem;
        public UI_ArmorSlot armorSlot;
        public UI_WeaponSlot weaponSlot;

        public bool IsEquippedSource => armorSlot != null || weaponSlot != null;
    }

    enum Gameobjects
    {
        TouchBlock,   // 화면 전체를 덮는 투명 이미지. 메뉴 바깥을 누르면 닫는다.
        Panel,
    }

    enum Buttons
    {
        DetailButton,
        ReloadButton,
        EquipButton,
        RepairButton,
        InsureButton,
        SearchButton,
        DiscardButton,
    }

    enum Texts
    {
        EquipButtonText,
    }

    const int ContextMenuSortingOrder = 28000;
    static UI_ItemContextMenu _current;

    ItemContextInfo _info;
    bool _openRequested;   // Open이 Init보다 먼저 불렸는지(첫 생성 직후 호출) 구분

    public override bool Init()
    {
        if (base.Init() == false) return false;

        popupType = Define.Popup.ItemContext;
        _current = this;

        BindObject(typeof(Gameobjects));
        BindButton(typeof(Buttons));
        BindText(typeof(Texts));

        GetButton((int)Buttons.DetailButton).onClick.AddListener(OnClickDetail);
        GetButton((int)Buttons.ReloadButton).onClick.AddListener(OnClickReload);
        GetButton((int)Buttons.EquipButton).onClick.AddListener(OnClickEquip);
        GetButton((int)Buttons.RepairButton).onClick.AddListener(OnClickRepair);
        GetButton((int)Buttons.InsureButton).onClick.AddListener(OnClickInsure);
        GetButton((int)Buttons.SearchButton).onClick.AddListener(OnClickSearch);
        GetButton((int)Buttons.DiscardButton).onClick.AddListener(OnClickDiscard);

        BindTouchBlock();

        // 미리 만들어 둔 인스턴스만 숨긴다. 열기 요청으로 막 생성된 경우에는 닫으면 안 된다.
        if (_openRequested == false)
            Managers.UI.ClosePopupUI(this);

        return true;
    }


    // TouchBlock(전체 화면 투명 이미지)을 눌렀을 때 메뉴를 닫는다.
    // EventTrigger를 쓰면 좌/우/휠 클릭 모두 받을 수 있고, Button처럼 눌림 전환 효과도 없다.
    // 프리팹에 TouchBlock이 없으면 건너뛴다. (Bind 실패 로그는 UI_Base가 남김)
    void BindTouchBlock()
    {
        GameObject block = GetObject((int)Gameobjects.TouchBlock);
        if (block == null) return;

        EventTrigger trigger = block.GetComponent<EventTrigger>();
        if (trigger == null) trigger = block.AddComponent<EventTrigger>();

        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
        entry.callback.AddListener(_ => Close());
        trigger.triggers.Add(entry);
    }

    public static void OpenFor(ItemContextInfo info, Vector2 screenPos)
    {
        if (info == null || info.item == null) return;

        if (_current != null)
        {
            _current.Open(info, screenPos);
            return;
        }

        UI_ItemContextMenu menu = Managers.UI.ShowPopupUI<UI_ItemContextMenu>();
        menu?.Open(info, screenPos);
    }

    void Open(ItemContextInfo info, Vector2 screenPos)
    {
        // ShowPopupUI 직후에는 Start()(→Init)가 아직 실행되지 않아 바인딩이 비어 있다. 직접 초기화한다.
        _openRequested = true;
        if (_init == false) Init();

        _info = info;

        Managers.UI.OnPopupUI(this);
        // 팝업 스택(10부터 1씩 증가/감소)은 열고 닫는 순서에 따라 값이 꼬여 컨텍스트 메뉴가 다른 패널 뒤로 가려질 수 있다.
        // 툴팁(29000)·가이드(30000)보다는 아래, 일반 팝업보다는 항상 위에 고정한다.
        Canvas menuCanvas = GetComponent<Canvas>();
        if (menuCanvas != null)
        {
            menuCanvas.overrideSorting = true;
            menuCanvas.sortingOrder = ContextMenuSortingOrder;
        }

        RectTransform panelRect = GetObject((int)Gameobjects.Panel)?.GetComponent<RectTransform>();
        if (panelRect != null)
            panelRect.position = screenPos;

        RefreshButtons();
    }

    void RefreshButtons()
    {
        bool isWeapon = _info.item is WeaponItemData;
        bool isEquipment = _info.item is EquipmentData;
        bool isUseItem = _info.item is UseItemData;

        SetInteractable(Buttons.ReloadButton, isWeapon);
        // 소모품은 EquipButton이 "사용" 버튼 역할을 한다. (그리드에 놓인 아이템만 사용 가능)
        SetInteractable(Buttons.EquipButton,
            isEquipment || (isUseItem && _info.container != null && _info.gridItem != null));
        SetInteractable(Buttons.RepairButton, _info.item is IRepairable);
        SetInteractable(Buttons.InsureButton, isEquipment && !_info.item.isInsured);
        // 퀘스트 아이템과 보안 컨테이너는 버릴 수 없다.
        SetInteractable(Buttons.DiscardButton,
            !_info.item.isQuestItem &&
            !(_info.item is ArmorItemData ar && ar.armorType == Define.ArmorType.SecureContainer));

        TextMeshProUGUI equipText = GetText((int)Texts.EquipButtonText);
        if (equipText != null)
            equipText.text = isUseItem ? Loc.Get("사용하기")
                : _info.IsEquippedSource ? Loc.Get("해제하기") : Loc.Get("착용하기");
    }

    // 프리팹에서 버튼이 빠졌거나 이름이 달라도 NullReference 없이 건너뛴다. (Bind 실패 로그는 UI_Base가 남김)
    void SetInteractable(Buttons button, bool value)
    {
        var target = GetButton((int)button);
        if (target != null) target.interactable = value;
    }

    void Close() => Managers.UI.ClosePopupUI(this);

    void OnDestroy()
    {
        if (_current == this) _current = null;
    }


    void OnClickDetail()
    {
        ItemData item = _info.item;
        Close();

        UI_ItemDetailPopup popup = Managers.UI.ShowPopupUI<UI_ItemDetailPopup>();
        popup?.Open(item);
    }


    void OnClickReload()
    {
        ItemData item = _info.item;
        Close();

        if (!(item is WeaponItemData weapon))
        {
            Guide("무기 아이템이 아닙니다.");
            return;
        }

        if (Managers.Game.CurrentWeapon != weapon && Managers.Game.SecondaryWeapon != weapon
            && Managers.Game.PistolWeapon != weapon)
        {
            Guide("장착 중인 무기만 재장전할 수 있습니다.");
            return;
        }

        // 확인만 한다. 여기서 탄창을 그리드에서 꺼내면 급탄 시 다시 찾지 못해 탄창이 사라진다.
        // 탄창식 무기는 호환 탄창, 리볼버/샷건은 낱탄이 있어야 한다.
        bool usesMag = weapon.SupportsMagazine;
        bool hasSupply = usesMag
            ? Managers.Game.HasReloadableMagazine(weapon.caliber, weapon.id)
            : Managers.Game.HasAmmo(weapon.caliber);
        if (!hasSupply)
        {
            Guide(usesMag ? "탄창이 없습니다." : "탄약이 없습니다.");
            return;
        }

        PlayerController player = Managers.Game.GetPlayer()?.GetComponent<PlayerController>();
        WeaponController wc = player?.FindWeaponByItemId(weapon.id);
        if (wc == null)
        {
            Guide("무기를 장착 중이 아닙니다.");
            return;
        }

        // 손에 든 무기: 재장전 애니메이션이 끝나면 급탄된다. 손에 들지 않은 장착 무기는 즉시 급탄.
        if (player.IsActiveWeapon(wc)) player.RequestReload();
        else wc.ReloadWeapon();
    }


    void OnClickEquip()
    {
        ItemContextInfo info = _info;
        Close();

        // 소모품: EquipButton = 사용. 우클릭 빠른 사용과 같은 경로(치료 시작/소모 처리)를 쓴다.
        if (info.item is UseItemData useItem)
        {
            if (UI_InvenPopup.Instance == null)
            {
                Guide("인벤토리가 열려있지 않습니다.");
                return;
            }

            if (info.container == null)
            {
                Guide("사용할 수 없는 위치입니다.");
                return;
            }

            UI_InvenPopup.Instance.TryUseItem(useItem, info.container);
            return;
        }

        if (!(info.item is EquipmentData))
        {
            Guide("장착할 수 없는 아이템입니다.");
            return;
        }

        if (UI_InvenPopup.Instance == null)
        {
            Guide("인벤토리가 열려있지 않습니다.");
            return;
        }

        if (info.IsEquippedSource)
        {
            if (!UI_InvenPopup.Instance.TryUnequipToCarried(info.item, info.armorSlot, info.weaponSlot))
                Guide("보관할 공간이 부족합니다.");
            return;
        }

        if (info.gridItem == null || info.container == null)
        {
            Guide("장착할 수 없는 위치입니다.");
            return;
        }

        UI_InvenPopup.Instance.EquipItem(info.item, info.container, info.gridItem);
    }

    //수리
    void OnClickRepair()
    {
        ItemData item = _info.item;
        Close();

        if (!(item is IRepairable repairable))
        {
            Guide("수리할 수 없는 아이템입니다.");
            return;
        }

        if (!repairable.NeedsRepair())
        {
            Guide("이미 최상의 상태입니다.");
            return;
        }

        List<TraderData> traders = FilterTraders(t => t.canRepair);
        if (traders.Count == 0)
        {
            Guide("수리가 가능한 상인이 없습니다.");
            return;
        }

        UI_RepairPopup popup = Managers.UI.ShowPopupUI<UI_RepairPopup>();
        popup?.Open(item, traders);
    }


    void OnClickInsure()
    {
        ItemData item = _info.item;
        Close();

        if (!(item is EquipmentData))
        {
            Guide("보험에 가입할 수 없는 아이템입니다.");
            return;
        }

        if (item.isInsured)
        {
            Guide("이미 보험에 가입된 아이템입니다.");
            return;
        }

        List<TraderData> traders = FilterTraders(t => t.canInsure);
        if (traders.Count == 0)
        {
            Guide("보험 가입이 가능한 상인이 없습니다.");
            return;
        }

        UI_InsurancePopup popup = Managers.UI.ShowPopupUI<UI_InsurancePopup>();
        popup?.Open(item, traders);
    }


    void OnClickSearch()
    {
        ItemData item = _info.item;
        Close();

        List<TraderData> traders = FilterTraders(t => t.SellsItem(item.id));
        if (traders.Count == 0)
        {
            Guide("이 아이템을 판매하는 상인이 없습니다.");
            return;
        }

        UI_ShopPopup shop = Managers.UI.ShowPopupUI<UI_ShopPopup>();
        if (shop == null) shop = UI_ShopPopup.Instance;
        shop?.Open(traders[0]);   // 상단 상인 바에서 다른 판매 상인으로 전환
    }


    void OnClickDiscard()
    {
        ItemContextInfo info = _info;
        Close();

        if (info.item.isQuestItem)
        {
            Guide("퀘스트 아이템은 버릴 수 없습니다.");
            return;
        }

        // 그리드에 놓인 스택형 아이템(2개 이상)은 몇 개를 버릴지 먼저 물어본다.
        if (info.gridItem != null && info.item.itemCount > 1)
        {
            UI_NumberCheckPopup numberPopup = Managers.UI.ShowPopupUI<UI_NumberCheckPopup>();
            numberPopup?.SetInfo(info.gridItem, count => ConfirmDiscard(info, count), allowFullStack: true);
            return;
        }

        ConfirmDiscard(info, info.item.itemCount);
    }

    void ConfirmDiscard(ItemContextInfo info, int discardCount)
    {
        UI_ConfirmPopup confirm = Managers.UI.ShowPopupUI<UI_ConfirmPopup>();
        confirm?.SetInfo(() => ExecuteDiscard(info, discardCount), Loc.Get("정말 삭제하시겠습니까?"));
    }

    void ExecuteDiscard(ItemContextInfo info, int discardCount)
    {
        if (info.gridItem != null && info.container != null)
        {
            // 스택 일부만 버리는 경우: 개수만 줄이고 그리드에서 빼지 않는다.
            if (discardCount < info.item.itemCount)
            {
                info.item.itemCount -= discardCount;
                info.gridItem.RefreshUI();
                Guide(Loc.Format("{0}개 삭제했습니다.", discardCount), Color.white);
                return;
            }

            Managers.Game.RemoveInvenItem(info.item);
            info.container.RemoveItem(info.gridItem);
        }
        else if (info.armorSlot != null)
        {
            info.armorSlot.ClearSlot();
        }
        else if (info.weaponSlot != null)
        {
            info.weaponSlot.ClearSlot();
        }

        Guide("삭제했습니다.", Color.white);
    }


    List<TraderData> FilterTraders(System.Func<TraderData, bool> predicate)
    {
        var all = Managers.Data.Traders;
        List<TraderData> result = new List<TraderData>();
        foreach (TraderData t in all)
            if (predicate(t)) result.Add(t);
        return result;
    }

    void Guide(string message, Color? color = null)
    {
        Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, color ?? Color.yellow);
    }
}