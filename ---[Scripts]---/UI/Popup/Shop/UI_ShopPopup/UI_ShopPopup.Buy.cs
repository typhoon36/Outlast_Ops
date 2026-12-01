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

        _limitInfoItem = item;   // 선택 실패(품절/제한 도달)해도 구매 현황은 보이게 한다

        int stock = CurrentTrader != null ? Managers.Game.GetItemStock(CurrentTrader, item.id) : -1;

        //재고가 없다면
        if (stock == 0)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("품절된 아이템입니다.", Color.yellow);
            RefreshPurchaseLimitPanel();
            return;
        }

        // 검사를 통과하기 전에는 필드에 대입하지 않는다.
        // (구매 제한에 걸린 아이템을 눌렀을 때, 이전에 선택해 둔 아이템의 제한 수량이 덮어써지는 것을 막기 위함)
        int limitRemaining = CurrentTrader != null ? Managers.Game.GetRemainingBuyLimit(CurrentTrader, item.id) : -1;
        if (limitRemaining == 0)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("구매 제한 수량에 도달했습니다.", Color.yellow);
            RefreshPurchaseLimitPanel();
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
            RefreshPurchaseLimitPanel();   // 패널은 숨기지 않고 마지막 아이템의 현황을 유지한다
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

        panel.SetActive(true);   // 항상 켜 둔다 (TransactionPanel 밖에 있어야 함)

        if (_limitInfoItem == null || CurrentTrader == null)
        {
            SetText(Texts.PurchaseLimitText, Loc.Get("아이템을 선택하면 구매 현황이 표시됩니다."));
            return;
        }

        int maxBuyLimit = CurrentTrader.GetMaxBuyLimit(_limitInfoItem.id);
        if (maxBuyLimit < 0)
        {
            SetText(Texts.PurchaseLimitText, Loc.Get("이 아이템은 구매 제한이 없습니다."));
            return;
        }

        int purchased = Managers.Game.GetPurchasedCount(CurrentTrader, _limitInfoItem.id);
        int remaining = Managers.Game.GetRemainingBuyLimit(CurrentTrader, _limitInfoItem.id);
        SetText(Texts.PurchaseLimitText,
            Loc.Format("이 아이템을 {0}개 구매했었습니다.\n(최대 {1}개 구매 가능)", purchased, maxBuyLimit)
            + "\n" + Loc.Format("남은 구매 가능 수량: {0}개", remaining));
    }

    /// <summary> 마지막 구매 합계를 합계 텍스트에 다시 표시한다. (상인 전환/모드 전환 시 0으로 보이는 것 방지) </summary>
    void ShowLastBuyTotal()
    {
        if (_hasLastBuyTotal == false) return;

        TextMeshProUGUI totalText = GetText((int)Texts.TotalPriceText);
        if (totalText == null) return;

        totalText.text = $"{_lastBuyTotal:N0}{CurrencyUtil.GetSymbol(_lastBuyCurrency)}";
        totalText.color = Color.white;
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
        _lastBuyTotal = totalPrice; _lastBuyCurrency = currency; _hasLastBuyTotal = true;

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

        _lastBuyTotal = unitPrice * grantedCount; _lastBuyCurrency = currency; _hasLastBuyTotal = true;

        if (grantedCount < _quantity)
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo(Loc.Format("공간 부족으로 {0}개만 구매했습니다.", grantedCount), Color.yellow);
        else
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("구매 완료", Color.green);

        _selectedItem = null;
        UpdateTransactionPanel();
        ShowLastBuyTotal();   // 구매 직후에도 방금 구매한 합계를 계속 보여 준다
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

            // 타르코프처럼 구매한 아이템은 스태시로 들어간다. 상점의 스태시 그리드를 먼저 쓰고,
            // 그 그리드를 쓸 수 없을 때(없음)만 기존 휴대 그리드로 넘어간다.
            bool added = false;
            UI_GridContainer stashContainer = GetStashContainer();
            if (stashContainer != null && stashContainer.TryAdd(purchased))
            {
                // 상점의 스태시 그리드는 UI 사본이라 데이터(InvenItem)에 직접 반영해야 스태시 화면에서 보인다.
                Managers.Game.AddInvenItem(purchased);
                SyncInvenStash(purchased, true);   // 인벤토리 팝업의 스태시 그리드에도 즉시 반영
                added = true;
            }
            else if (stashContainer == null)
            {
                foreach (UI_GridContainer container in UI_GridContainer.PlayerCarriedContainers)
                {
                    if (container.TryAdd(purchased))
                    {
                        added = true;
                        break;
                    }
                }
            }

            if (!added) break;
            grantedCount++;
        }

        return grantedCount;
    }
    #endregion
}