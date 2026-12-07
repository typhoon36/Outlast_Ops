using System;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;



/*
 * 개수 선택 팝업 (스택 분리 / 버리기 개수 지정 공용)
 */
public class UI_NumberCheckPopup : UI_Popup
{
    enum Gameobjects
    {
        Background,
    }

    enum Buttons
    {
        MinusButton,
        PlusButton,
        NoButton,
        YesButton,
    }

    int itemCount = 0;      // 현재 개수
    int itemMaxCount = 0;   // 최대 개수

    Action<int> _onClickYesButton;  // 확인 버튼 누를 시 호출
    UI_GridItem _gridItem;       // 인벤토리 슬롯

    [SerializeField] Slider numberSlider;

    [SerializeField] TextMeshProUGUI _itemCountText;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        // 자식 객체 불러오기
        BindObject(typeof(Gameobjects));
        BindButton(typeof(Buttons));

        // 버튼 기능 등록
        GetButton((int)Buttons.MinusButton).onClick.AddListener(OnClickMinusButton);
        GetButton((int)Buttons.PlusButton).onClick.AddListener(OnClickPlusButton);
        GetButton((int)Buttons.NoButton).onClick.AddListener(OnClickNoButton);
        GetButton((int)Buttons.YesButton).onClick.AddListener(OnClickYesButton);

        // Order 설정
        GetObject((int)Gameobjects.Background).BindEvent((PointerEventData eventData) =>
        {
            Managers.UI.SetOrder(GetComponent<Canvas>());
        }, Define.UIEvent.Click);

        // 슬라이더 사용 시 기능 등록
        numberSlider.onValueChanged.AddListener((float value) =>
        {
            itemCount = (int)value;
            _itemCountText.text = itemCount.ToString();
        });

        return true;
    }

    /// <summary>
    /// 인벤토리 받으며 세팅 (스택 분리(Split)에서 사용 — UI_GridItem.OpenSplitPopup)
    /// allowFullStack=true면 버리기처럼 스택 전체(count까지)도 선택 가능하게 한다.
    /// </summary>
    public void SetInfo(UI_GridItem gridItem, Action<int> onClickYesButton, bool allowFullStack = false)
    {
        _onClickYesButton = onClickYesButton;
        _gridItem = gridItem;

        // 분리는 원본 스택에 최소 1개는 남아야 하므로 count-1까지, 버리기는 count 전체까지 허용
        itemMaxCount
            = allowFullStack ? Mathf.Max(1, gridItem.Item.itemCount) : Mathf.Max(1, gridItem.Item.itemCount - 1);

        RefreshUI();
    }

    /// <summary>
    /// 아이템 받으며 세팅 (구매할 때 사용 중)
    /// </summary>
    /// <param name="item"></param>
    /// <param name="onClickYesButton"></param>
    public void SetInfo(ItemData item, Action<int> onClickYesButton)
    {
        _onClickYesButton = onClickYesButton;

        // 여러 통화를 쓰는 상황에서도 안전한 상한을 위해 총 자산 기준으로 계산
        itemMaxCount = item.itemPrice > 0 ? Mathf.Max(1, Managers.Game.GetTotalWealthInRub() / item.itemPrice) : 1;

        RefreshUI();
    }

    /// <summary>
    /// 최대 개수를 직접 지정해 세팅 (Ctrl+드래그 개수 지정 이동에서 사용 — UI_GridContainer / UI_GridItem)
    /// 이동은 스택 전체(maxCount)까지 선택할 수 있다.
    /// </summary>
    public void SetInfo(int maxCount, Action<int> onClickYesButton)
    {
        _onClickYesButton = onClickYesButton;
        itemMaxCount = Mathf.Max(1, maxCount);

        RefreshUI();
    }

    /// <summary>
    /// 마이너스 버튼
    /// </summary>
    void OnClickMinusButton()
    {
        itemCount = Mathf.Clamp(--itemCount, 1, itemMaxCount);
        numberSlider.value = itemCount;
        _itemCountText.text = itemCount.ToString();
    }

    /// <summary>
    /// 플러스 버튼
    /// </summary>
    void OnClickPlusButton()
    {
        itemCount = Mathf.Clamp(++itemCount, 1, itemMaxCount);
        numberSlider.value = itemCount;
        _itemCountText.text = itemCount.ToString();
    }

    /// <summary>
    /// 확인 버튼
    /// </summary>
    void OnClickYesButton()
    {
        Managers.UI.ClosePopupUI(this);

        if (_onClickYesButton.IsNull() == false)
            _onClickYesButton.Invoke(itemCount);
    }

    /// <summary>
    /// 취소 버튼
    /// </summary>
    void OnClickNoButton()
    {
        Managers.UI.ClosePopupUI(this);
    }

    void RefreshUI()
    {
        Managers.UI.SetOrder(GetComponent<Canvas>());

        itemCount = 1;

        numberSlider.minValue = itemCount;
        numberSlider.maxValue = itemMaxCount;
        numberSlider.value = itemCount;

        _itemCountText.text = itemCount.ToString();
    }
}