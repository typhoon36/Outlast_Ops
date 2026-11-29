using System;
using UnityEngine.EventSystems;

/*
 * File : UI_ShopSellChip.cs
 * Desc : 판매 영역에 쌓이는 개별 아이템 칩.
 */
public class UI_ShopSellChip : UI_Base
{
    enum Images { ChipIcon, }
    enum Texts { ChipPrice, ChipCount }

    Action _onRemove;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindImage(typeof(Images));
        BindText(typeof(Texts));

        gameObject.BindEvent(OnClickChip, Define.UIEvent.Click);
        return true;
    }

    public void SetInfo(ItemData item, Action onRemove, int? displayPrice = null)
    {
        _onRemove = onRemove;

        if (GetImage((int)Images.ChipIcon) != null)
            GetImage((int)Images.ChipIcon).sprite = item.itemIcon;

        if (GetText((int)Texts.ChipPrice) != null)
            GetText((int)Texts.ChipPrice).text = (displayPrice ?? item.itemPrice).ToString();

        if (GetText((int)Texts.ChipCount) != null)
            GetText((int)Texts.ChipCount).text = item.itemCount.ToString();
    }

    void OnClickChip(PointerEventData eventData) => _onRemove?.Invoke();
}