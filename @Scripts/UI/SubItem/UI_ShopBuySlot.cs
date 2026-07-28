using UnityEngine;
using UnityEngine.EventSystems;

/*
 * UI_ShopBuySlot - 아이템 구매 버튼 
 */
public class UI_ShopBuySlot : UI_ItemSlot
{
    enum Images { BuyItemImage, }

    enum Texts
    {
        BuyItemName,
        BuyItemPrice,
    }

    Sprite buySprite;
    string itemNameText;
    string itemPriceText;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindImage(typeof(Images));
        BindText(typeof(Texts));

        icon = GetImage((int)Images.BuyItemImage);
        icon.sprite = buySprite;

        GetText((int)Texts.BuyItemName).text = itemNameText;
        GetText((int)Texts.BuyItemPrice).text = itemPriceText;

        //AddListener(Bind)
        gameObject.BindEvent(OnClickBuyButton, Define.UIEvent.Click);

        SetEventHandler();

        return true;
    }

    public void SetInfo(ItemData itemData)
    {
        item = itemData;

        buySprite = item.itemIcon;
        itemNameText = item.itemName;
        itemPriceText = item.itemPrice.ToString();
    }

    void OnClickBuyButton(PointerEventData eventData)
    {

        Managers.Game._playScene._slotTip.OnSlotTip(false);

        //금액 확인
        if (Managers.Game.Gold < item.itemPrice)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("금액이 부족합니다.", Color.yellow);
            return;
        }

        //실제 구매 시작
        // 모든 아이템들은 개수 선택
        UI_NumberCheckPopup _NumberCheckPopup = Managers.UI.ShowPopupUI<UI_NumberCheckPopup>();


    }

    public override void SetInfo() { }
}
