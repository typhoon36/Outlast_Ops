using TMPro;
using UnityEngine;

/*
 * File: UI_ShopPopup.Buy.cs
 * Desc: UI_ShopPopup의 구매 흐름 — 아이템 선택, 수량, 결제, 아이템 지급
 */
public partial class UI_ShopPopup
{
    #region === Buy Flow ===
    public void SelectItemForBuy(ItemData item)
    {
        if (!_isBuying) SetMode(true);

        int stock = CurrentTrader != null ? Managers.Game.GetItemStock(CurrentTrader, item.id) : -1;

        //재고가 없다면
        if (stock == 0)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("품절된 아이템입니다.", Color.yellow);
            return;
        }

        // 검사를 통과하기 전에는 필드에 대입하지 않는다.
        // (구매 제한에 걸린 아이템을 눌렀을 때, 이전에 선택해 둔 아이템의 제한 수량이 덮어써지는 것을 막기 위함)
        int limitRemaining = CurrentTrader != null ? Managers.Game.GetRemainingBuyLimit(CurrentTrader, item.id) : -1;
        if (limitRemaining == 0)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("구매 제한 수량에 도달했습니다.", Color.yellow);
            return;
        }

        _purchaseLimitRemaining = limitRemaining;
        _selectedItem = item;
        _quantity = 1;
        _maxQuantity = stock < 0 ? UnlimitedStockMaxQuantity : stock;
        if (_purchaseLimitRemaining >= 0)
            _maxQuantity = Mathf.Min(_maxQuantity, _purchaseLimitRemaining);

        UpdateTransactionPanel();
    }

    void UpdateTransactionPanel()
    {
        if (_selectedItem == null)
        {
            GetObject((int)Gameobjects.TransactionPanel).SetActive(false);
            GetObject((int)Gameobjects.PurchaseLimitPanel)?.SetActive(false);
            return;
        }

        GetObject((int)Gameobjects.TransactionPanel).SetActive(true);

        GetImage((int)Images.SelectedItemIcon).sprite = _selectedItem.itemIcon;
        GetText((int)Texts.SelectedItemName).text = Loc.Get(_selectedItem.itemName);

        GetText((int)Texts.DealButtonText).text = Loc.Get("구매");

        RefreshPurchaseLimitPanel();
        RefreshQuantityUI();
    }

    void RefreshPurchaseLimitPanel()
    {
        GameObject panel = GetObject((int)Gameobjects.PurchaseLimitPanel);
        if (panel == null) return;

        if (_selectedItem == null || CurrentTrader == null || _purchaseLimitRemaining < 0)
        {
            panel.SetActive(false);
            return;
        }

        int maxBuyLimit = CurrentTrader.GetMaxBuyLimit(_selectedItem.id);
        int purchased = Managers.Game.GetPurchasedCount(CurrentTrader, _selectedItem.id);

        panel.SetActive(true);
        SetText(Texts.PurchaseLimitText, Loc.Format("이 아이템을 {0}개 구매했었습니다.\n(최대 {1}개 구매 가능)", purchased, maxBuyLimit));
    }

    void RefreshQuantityUI()
    {
        if (_selectedItem == null) return;

        TMP_InputField qtyField = GetQuantityField();
        if (qtyField != null)
            qtyField.SetTextWithoutNotify(_quantity.ToString());

        Define.Currency currency = Managers.Game.GetTraderCurrency(CurrentTrader);
        int totalPrice = GetUnitBuyPrice(_selectedItem) * _quantity;
        GetText((int)Texts.TotalPriceText).text = $"{totalPrice:N0}{CurrencyUtil.GetSymbol(currency)}";

        // 총 자산(모든 통화 환산)으로 지불 가능한지 확인 - 스태시 자동환전 기준
        if (Managers.Game.GetTotalWealthInRub() < CurrencyExchange.ConvertToRub(totalPrice, currency))
            GetText((int)Texts.TotalPriceText).color = Color.red;
        else
            GetText((int)Texts.TotalPriceText).color = Color.white;
    }

    void OnQuantityInputEndEdit(string text)
    {
        if (_selectedItem == null) return;

        if (!int.TryParse(text, out int typed))
            typed = _quantity;

        _quantity = Mathf.Clamp(typed, 1, Mathf.Max(1, _maxQuantity));
        RefreshQuantityUI();
    }

    void ExecuteBuy()
    {
        Define.Currency currency = Managers.Game.GetTraderCurrency(CurrentTrader);
        int unitPrice = GetUnitBuyPrice(_selectedItem);
        int totalPrice = unitPrice * _quantity;

        if (Managers.Game.GetTotalWealthInRub() < CurrencyExchange.ConvertToRub(totalPrice, currency))
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("금액이 부족합니다.", Color.yellow);
            return;
        }

        int grantedCount = GrantPurchaseItems(_selectedItem.id, _quantity);

        if (grantedCount <= 0)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("인벤토리 공간이 부족합니다!", Color.yellow);
            return;
        }

        // 위에서 총 자산을 확인했으므로 실패하지 않아야 한다. 실패하면 아이템이 이미 지급된 상태이므로 로그로 남긴다.
        if (Managers.Game.TrySpend(currency, unitPrice * grantedCount) == false)
        {
            Debug.LogWarning($"[UI_ShopPopup] 결제 실패: 아이템 {_selectedItem.id} x{grantedCount}는 이미 지급되었습니다.");
        }

        UpdatePlayerGold();
        Managers.Game.ConsumeItemStock(CurrentTrader, _selectedItem.id, grantedCount); // 무제한 재고면 내부에서 아무 일도 안 함
        Managers.Game.AddPurchasedCount(CurrentTrader, _selectedItem.id, grantedCount); // 누적 구매 제한 카운트 갱신
        Managers.Game.AddTraderTradeVolume(CurrentTrader.traderId, unitPrice * grantedCount); // 거래량 누적 (실거래가 기준)
        RefreshLoyaltyPanel();

        if (grantedCount < _quantity)
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo(Loc.Format("공간 부족으로 {0}개만 구매했습니다.", grantedCount), Color.yellow);
        else
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("구매 완료", Color.green);

        _selectedItem = null;
        UpdateTransactionPanel();
        FillBuyList();
    }

    /// <summary>
    /// 요청한 수량만큼 아이템을 생성해 휴대 인벤토리 그리드에 배치한다.
    /// 공간이 부족하거나 아이템 생성에 실패하면 그때까지 배치한 수량을 반환한다.
    /// </summary>
    int GrantPurchaseItems(int itemId, int quantity)
    {
        int grantedCount = 0;
        for (int i = 0; i < quantity; i++)
        {
            ItemData purchased = Managers.Data.CallItem(itemId);
            if (purchased == null) break;
            if (TryGetFenceCondition(itemId, out float cond))
            {
                FenceStockRules.ApplyCondition(purchased, cond); // Fence 중고 내구도 적용
            }

            bool added = false;
            foreach (UI_GridContainer container in UI_GridContainer.PlayerCarriedContainers)
            {
                if (container.TryAdd(purchased))
                {
                    added = true;
                    break;
                }
            }

            if (!added) break;
            grantedCount++;
        }

        return grantedCount;
    }
    #endregion
}