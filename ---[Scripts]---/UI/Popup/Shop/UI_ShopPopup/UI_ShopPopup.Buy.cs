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
        UI_GridContainer stashContainer = GetStashContainer();
        bool useStash = stashContainer != null;
        var targets = new System.Collections.Generic.List<UI_GridContainer>();
        if (useStash) targets.Add(stashContainer);
        else targets.AddRange(UI_GridContainer.PlayerCarriedContainers);

        bool hasFence = TryGetFenceCondition(itemId, out float cond);
        int grantedCount = 0;

        while (grantedCount < quantity)
        {
            ItemData purchased = Managers.Data.CallItem(itemId);
            if (purchased == null) break;
            if (hasFence) FenceStockRules.ApplyCondition(purchased, cond); // Fence 중고 내구도 적용

            int remaining = quantity - grantedCount;

            // 스택형(탄약 등)은 무조건 겹친다: 기존 스택의 빈 자리를 먼저 채우고, 남으면 최대 스택 단위로 새 칸에 배치.
            if (purchased.itemMaxCount > 1 && !hasFence)
            {
                int merged = FillExistingStacks(targets, purchased, remaining);
                grantedCount += merged;
                remaining -= merged;
                if (remaining <= 0) break;

                purchased.itemCount = Mathf.Min(purchased.itemMaxCount, remaining);
            }
            else
            {
                purchased.itemCount = 1;
            }

            if (!TryPlacePurchased(targets, useStash, purchased)) break;
            grantedCount += purchased.itemCount;
        }

        return grantedCount;
    }

    // 같은 id의 미충전 스택에 amount만큼 채우고 실제로 채운 수를 반환한다.
    int FillExistingStacks(System.Collections.Generic.List<UI_GridContainer> targets, ItemData sample, int amount)
    {
        int filled = 0;
        foreach (UI_GridContainer container in targets)
        {
            foreach (UI_GridItem gi in new System.Collections.Generic.List<UI_GridItem>(container.GetPlacedItems()))
            {
                if (filled >= amount) return filled;
                ItemData existing = gi.Item;
                if (existing == null || existing.id != sample.id || existing.itemCount >= existing.itemMaxCount) continue;
                if (!UI_GridItem.CanStackTogether(existing, sample)) continue;

                int add = Mathf.Min(existing.itemMaxCount - existing.itemCount, amount - filled);
                existing.itemCount += add;
                filled += add;
                gi.RefreshUI();
                UI_InvenPopup.Instance?.RefreshStashItem(existing); // 인벤토리 팝업 스태시 그리드 표시 갱신
            }
        }
        return filled;
    }

    bool TryPlacePurchased(System.Collections.Generic.List<UI_GridContainer> targets, bool useStash, ItemData purchased)
    {
        // 타르코프처럼 구매한 아이템은 스태시로 들어간다. 스태시 그리드가 없을 때만 휴대 그리드를 쓴다.
        foreach (UI_GridContainer container in targets)
        {
            if (!container.TryAdd(purchased)) continue;

            if (useStash)
            {
                // 상점의 스태시 그리드는 UI 사본이라 데이터(InvenItem)에 직접 반영해야 스태시 화면에서 보인다.
                Managers.Game.AddInvenItem(purchased);
                SyncInvenStash(purchased, true);
            }
            return true;
        }
        return false;
    }
    #endregion
}