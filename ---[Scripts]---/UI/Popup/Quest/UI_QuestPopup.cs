using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Scripts.UI.Scene;
using Scripts.UI.SubItem;
using TMPro;

/*
 * File : UI_QuestPopup.cs
 * Desc: 임무 목록과 선택한 임무의 상세 정보를 표시하는 팝업입니다.
 *
 * 이 클래스는 책임별 partial class로 나뉘어 있습니다. (폴더: UI_QuestPopup/)
 *   UI_QuestPopup.cs          : 바인딩 enum, 상태 필드, Init, 이벤트 등록, 열기/닫기
 *   UI_QuestPopup.List.cs     : 표시용 퀘스트 조회, 목록 구성, 필터
 *   UI_QuestPopup.Detail.cs   : 퀘스트 선택, 상세 표시, 목표 행, 보상 아이콘
 *   UI_QuestPopup.Layout.cs   : 상세 패널의 코드 배치 (앵커, 목표 컨테이너, 수락 버튼 생성)
 *   UI_QuestPopup.Actions.cs  : 수락/완료 버튼 처리
 */
public partial class UI_QuestPopup : UI_Popup
{
    enum Gameobjects
    {
        TopTraderLayoutGroup,
        QuestListContent,
        QuestDetailPanel,
        RewardListContent,
        ShowClearedToggle,
        ShowLockedToggle,
    }

    enum Buttons
    {
        ExitButton,
        GoShopButton,
        CompleteButton,
    }

    enum Texts
    {
        DetailTitleText,
        RegionText,
        CompleteText,

        DetailDescText,
        DetailObjectiveText,
        DetailRewardText,
    }

    QuestData _selectedQuest;
    readonly List<UI_TraderSlot> _traderSlots = new List<UI_TraderSlot>();
    Image _questPreviewImage;

    public TraderData CurrentTrader { get; set; }
    public override bool Init()
    {
        if (base.Init() == false) return false;

        popupType = Define.Popup.Quest;

        BindObject(typeof(Gameobjects));
        BindObject(typeof(Buttons));
        BindText(typeof(Texts));

        ConfigureDetailPanel();
        SetEventHandler();

        LoadTopTraders();

        HideDetailPanel();

        UI_BottomMenuBar.Create(transform);

        return true;
    }

    void SetEventHandler()
    {
        GetObject(typeof(Buttons), (int)Buttons.ExitButton)?.BindEvent((PointerEventData eventData)
            => ExitPopup(), Define.UIEvent.Click);

        GameObject goShopButton = GetObject(typeof(Buttons), (int)Buttons.GoShopButton);

        if (goShopButton != null)
        {
            goShopButton.BindEvent(OnClickGoShopButton, Define.UIEvent.Click);
        }

        GetObject(typeof(Buttons), (int)Buttons.CompleteButton)?.
            BindEvent(OnClickCompleteButton, Define.UIEvent.Click);

        Toggle clearedToggle =
            GetObject((int)Gameobjects.ShowClearedToggle)?.GetComponent<Toggle>();

        clearedToggle?.onValueChanged.AddListener(OnFilterToggleChanged);

        Toggle lockedToggle =
            GetObject((int)Gameobjects.ShowLockedToggle)?.GetComponent<Toggle>();

        lockedToggle?.onValueChanged.AddListener(OnFilterToggleChanged);
    }

    public void Open(TraderData trader)
    {
        Init();

        CurrentTrader = trader;

        RefreshTraderTabHighlight();

        RefreshQuestList();

        ShowUI();
    }

    public void ExitPopup()
    {
        CurrentTrader = null;
        _selectedQuest = null;

        HideUI();

        UI_ShopPopup.Instance?.CloseFromQuestTab();
    }

    void OnClickGoShopButton(PointerEventData eventData)
    {
        HideUI();

        // 임무 탭에서 상인을 바꿨을 수 있으므로 상점도 같은 상인으로 맞춘 뒤 보여준다.
        UI_ShopPopup shop = UI_ShopPopup.Instance;
        if (shop == null) return;

        if (CurrentTrader != null) shop.Open(CurrentTrader);
        shop.ShowUI();

    }

    #region UI Helpers
    void LoadTopTraders()
    {
        GameObject parent = GetObject((int)Gameobjects.TopTraderLayoutGroup);
        if (parent == null) return;

        foreach (TraderData trader in Managers.Data.Traders)
        {
            UI_TraderSlot slot = Managers.UI.MakeSubItem<UI_TraderSlot>(parent.transform);
            slot.SetInfo(trader, this);   // 클릭 시 UI_TraderSlot이 이 팝업의 Open(trader)를 호출
            _traderSlots.Add(slot);
        }
    }

    void RefreshTraderTabHighlight()
    {
        foreach (UI_TraderSlot slot in _traderSlots)
            slot.SetSelected(slot.TraderData == CurrentTrader);
    }


    /// <summary>
    /// 현재 상인의 퀘스트 목록으로 목록을 다시 구성합니다.
    /// </summary>
    void RefreshQuestList()
    {
        FillQuestList(CurrentTrader != null ? CurrentTrader.availableQuestIds : null);
    }

    /// <summary>
    /// 상세 패널과 수락/완료 버튼을 모두 숨깁니다.
    /// </summary>
    void HideDetailPanel()
    {
        GetObject((int)Gameobjects.QuestDetailPanel)?.SetActive(false);
        GetObject(typeof(Buttons), (int)Buttons.CompleteButton)?.SetActive(false);
    }

    /// <summary>
    /// 바인딩된 텍스트가 있을 때만 문자열을 대입한다. (프리팹에 없는 텍스트는 건너뜀)
    /// </summary>
    void SetText(Texts key, string value)
    {
        TextMeshProUGUI text = GetText((int)key);
        if (text != null)
            text.text = value;
    }
    #endregion
}