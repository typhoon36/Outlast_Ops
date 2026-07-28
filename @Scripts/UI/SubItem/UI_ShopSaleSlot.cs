using UnityEngine.UI;

/*
 * UI_ShopSaleSlot - 아이템 판매가 등록시의 기능
 */
public class UI_ShopSaleSlot : UI_Base
{
    enum Buttons { CloseButton, }
    enum Images { SaleItemIcon, }
    enum Texts { SaleItemCountText, }

    UI_InvenSlot _invenItem;
    Image _icon;

    int _saleItemCount = 0;
    string _itemCountText;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindButton(typeof(Buttons));
        BindImage(typeof(Images));
        BindText(typeof(Texts));

        GetButton((int)Buttons.CloseButton).onClick.AddListener(OnClickCloseButton);
        GetImage((int)Images.SaleItemIcon).sprite = _icon.sprite;
        GetText((int)Texts.SaleItemCountText).text = _itemCountText;

        return true;
    }

    public void SetInfo(UI_InvenSlot invenItem, int subItemCount = 1)
    {
        _invenItem = invenItem;
        _saleItemCount = subItemCount;
        _icon = _invenItem.icon;

        //판매 인벤 슬롯 잠그기
        _invenItem.IsLock = true;

        //탄약 아이템이면 개수 활성화
        if (invenItem.item is AmmoItemData)
            _itemCountText = _saleItemCount.ToString();
        else
            _itemCountText = "";
    }

    //판매 진행
    public void GetSale()
    {

        Managers.Game.Gold += _invenItem.item.itemPrice * _saleItemCount;

        //판매된 슬롯에 개수차감(TODO : Ammo에서만)
        _invenItem.SetCount(-_saleItemCount);

        Clear();
    }


    void OnClickCloseButton()
    {
        Managers.Game._playScene._shop.saleList.Remove(this);

        Clear();
    }

    public void Clear()
    {
        _invenItem.IsLock = false;

        Managers.Resource.Destroy(this.gameObject);
    }
}
