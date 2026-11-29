using UnityEngine;

/*
 * File : UI_ShopSaleDropZone.cs
 * Desc : ToSellContent에 붙는 드롭존. 
 */
public class UI_ShopSaleDropZone : MonoBehaviour, IGridDropTarget
{
    UI_ShopPopup _shop;

    void Awake() => _shop = GetComponentInParent<UI_ShopPopup>();

    public bool CanAccept(ItemData item) => _shop != null && _shop.CanAcceptForSell(item);

    public void OnGridItemDropped(UI_GridItem gridItem) => _shop.AddToSellStaging(gridItem);
}