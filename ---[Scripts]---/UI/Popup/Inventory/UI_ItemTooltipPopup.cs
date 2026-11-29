using UnityEngine;

/*
 *  File : UI_ItemTooltipPopup
 *  Desc  :마우스를 댈시 나오는 아이템 호버 툴팁 팝업
 */

public class UI_ItemTooltipPopup : UI_Popup
{
    enum Gameobjects { Background, }

    enum Texts { ItemNameText, PriceText, }

    static readonly Color NotBuyableColor = new Color(0.85f, 0.25f, 0.25f);

    public RectTransform background;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindObject(typeof(Gameobjects));
        BindText(typeof(Texts));

        background = GetObject((int)Gameobjects.Background).GetComponent<RectTransform>();

        Managers.UI.ClosePopupUI(this);

        return true;
    }

    // 슬롯 팁 활성화
    public void OnSlotTip(bool isActive)
    {
        if (isActive)
        {
            Managers.UI.OnPopupUI(this);
        }

        else
        {
            if (this.gameObject.activeSelf == true)
            {
                Managers.UI.ClosePopupUI(this);
            }
        }
    }

    // 아이템 정보 확인시 새로고침
    public void RefreshUI(ItemData item, TraderData shopTrader = null)
    {
        if (item.IsNull() == true)
        {
            Debug.Log("아이템 정보가 없습니다.");
            OnSlotTip(false);
            return;
        }

        // 위치 설정
        RectTransform tipRect = background;
        Vector3 slotTipPos = background.anchoredPosition;
        slotTipPos.x = slotTipPos.x + (tipRect.rect.width * 0.65f);
        slotTipPos.y = slotTipPos.y - (tipRect.rect.height * 0.65f);
        background.anchoredPosition = slotTipPos;

        GetText((int)Texts.ItemNameText).text = BuildDisplayName(item);

        GetText((int)Texts.ItemNameText).color = Color.white;

        SetPriceText(item, shopTrader);
    }


    static string BuildDisplayName(ItemData item)
    {
        string name = Loc.Get(item.itemName);
        if (!string.IsNullOrEmpty(item.customTag))
            name = $"<color=#66CCFF>[{item.customTag}]</color> {name}";
        if (item.isFoundInRaid)
            name = $"<color=#FFA500>FIR</color> {name}";
        return name;
    }

    void SetPriceText(ItemData item, TraderData shopTrader)
    {
        var priceText = GetText((int)Texts.PriceText);

        if (shopTrader == null)
        {
            priceText.text = "";
            return;
        }


        if (shopTrader.CanBuyItem(item))
        {
            priceText.color = Color.white;
            priceText.text = $"￦{item.itemPrice:N0}";
        }
        else
        {
            priceText.color = NotBuyableColor;
            priceText.text = "이 상인은 매입하지 않습니다.";
        }
    }
}