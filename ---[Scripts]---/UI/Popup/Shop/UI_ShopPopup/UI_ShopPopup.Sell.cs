using System.Collections.Generic;
using TMPro;
using UnityEngine;

/*
 * File: UI_ShopPopup.Sell.cs
 * Desc: UI_ShopPopup의 판매 흐름 — 판매 대기열, 합계 표시, 정산
 */
public partial class UI_ShopPopup
{
    #region === Sell Flow ===
    public bool CanAcceptForSell(ItemData item)
    {
        return IsSellMode && item != null;
    }

    public void AddToSellStaging(UI_GridItem gridItem)
    {
        if (gridItem == null || gridItem.Item == null) return;
        if (_sellStaging.Contains(gridItem)) return; // 중복 드롭 방지

        _sellStaging.Add(gridItem);
        SpawnSellChip(gridItem);
        RefreshSellTotal();
    }

    void SpawnSellChip(UI_GridItem gridItem)
    {
        GameObject content = GetObject((int)Gameobjects.ToSellContent);
        if (content == null) return;

        UI_ShopSellChip chip = Managers.UI.MakeSubItem<UI_ShopSellChip>(parent: content.transform);
        int displayPrice = Managers.Game.GetSellPrice(CurrentTrader, gridItem.Item);
        chip.SetInfo(gridItem.Item, () => RemoveFromSellStaging(gridItem), displayPrice);
        _sellChipByGridItem[gridItem] = chip.gameObject;
    }

    void RemoveFromSellStaging(UI_GridItem gridItem, bool refreshTotal = true)
    {
        _sellStaging.Remove(gridItem);

        if (_sellChipByGridItem.TryGetValue(gridItem, out GameObject chipGo))
        {
            Managers.Resource.Destroy(chipGo);
            _sellChipByGridItem.Remove(gridItem);
        }

        if (refreshTotal)
        {
            RefreshSellTotal();
        }
    }

    void ClearSellStaging()
    {
        foreach (GameObject chipGo in _sellChipByGridItem.Values)
            Managers.Resource.Destroy(chipGo);

        _sellChipByGridItem.Clear();
        _sellStaging.Clear();

        RefreshSellTotal();
    }

    void RefreshSellTotal()
    {
        RefreshDealButtonInteractable();

        // 구매 모드에서는 합계 텍스트/버튼 문구를 건드리지 않는다. (Open → ClearSellStaging이 0원으로 덮어쓰던 원인)
        if (IsSellMode == false) return;

        int total = 0;
        foreach (UI_GridItem gi in _sellStaging)
        {
            if (gi == null || gi.Item == null) continue;
            total += Managers.Game.GetSellPrice(CurrentTrader, gi.Item);
        }

        Define.Currency currency = Managers.Game.GetTraderCurrency(CurrentTrader);

        TextMeshProUGUI totalText = GetText((int)Texts.TotalPriceText);
        if (totalText != null)
        {
            totalText.text = $"{total:N0}{CurrencyUtil.GetSymbol(currency)}";
            totalText.color = Color.white;
        }

        SetText(Texts.DealButtonText, "판매");
    }

    void ExecuteSellAll()
    {
        if (_sellStaging.Count == 0) return;

        Define.Currency currency = Managers.Game.GetTraderCurrency(CurrentTrader);
        int earnAmount = SellStagedItems();

        Managers.Game.AddCurrency(currency, earnAmount);
        UpdatePlayerGold();
        if (CurrentTrader != null)
        {
            Managers.Game.AddTraderTradeVolume(CurrentTrader.traderId, earnAmount);
            RefreshLoyaltyPanel();
        }

        Managers.UI.MakeSubItem<UI_Guide>().SetInfo($"{CurrencyUtil.GetSymbol(currency)} {earnAmount:N0}+", Color.yellow);

        ClearSellStaging();
    }

    /// <summary>
    /// 판매 대기 아이템을 인벤토리에서 제거하고 판매 금액 합계를 반환한다.
    /// </summary>
    int SellStagedItems()
    {
        int earnAmount = 0;
        List<UI_GridItem> toRemove = new List<UI_GridItem>(_sellStaging);

        foreach (UI_GridItem gridItem in toRemove)
        {
            if (gridItem == null || gridItem.Item == null) continue;

            earnAmount += Managers.Game.GetSellPrice(CurrentTrader, gridItem.Item);
            ItemData soldItem = gridItem.Item;
            Managers.Game.RemoveInvenItem(soldItem);
            gridItem.Container?.RemoveItem(gridItem);
            SyncInvenStash(soldItem, false);   // 인벤토리 팝업의 스태시 그리드에서도 제거
        }

        return earnAmount;
    }
    #endregion
}