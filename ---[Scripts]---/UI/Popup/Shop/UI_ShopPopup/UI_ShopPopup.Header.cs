using Scripts.UI.SubItem;
using TMPro;
using UnityEngine;

/*
 * File: UI_ShopPopup.Header.cs
 * Desc: UI_ShopPopup의 상단 영역 — 상인 탭, 보유 금액, 우호도 패널
 */
public partial class UI_ShopPopup
{
    #region === Header (Trader Tabs / Gold / Loyalty) ===
    void LoadTopTraders()
    {
        GameObject parent = GetObject((int)Gameobjects.TopTraderLayoutGroup);
        if (parent == null) return;

        var traders = Managers.Data.Traders;
        foreach (TraderData trader in traders)
        {
            UI_TraderSlot slot = Managers.UI.MakeSubItem<UI_TraderSlot>(parent.transform);
            slot.SetInfo(trader, this);
            _traderSlots.Add(slot);
        }
    }

    void RefreshTraderTabHighlight()
    {
        foreach (UI_TraderSlot slot in _traderSlots)
        {
            slot.SetSelected(slot.TraderData == CurrentTrader);
        }
    }

    void UpdatePlayerGold()
    {
        if (GetText((int)Texts.PlayerGoldText) == null) return;

        Define.Currency currency = Managers.Game.GetTraderCurrency(CurrentTrader);
        int balance = Managers.Game.GetCurrency(currency);
        SetText(Texts.PlayerGoldText, $"{balance:N0}{CurrencyUtil.GetSymbol(currency)}");
    }

    void RefreshLoyaltyPanel()
    {
        if (CurrentTrader == null) return;

        SetText(Texts.PlayerNameText, Managers.Game.Name);
        SetText(Texts.PlayerLevelText, $"LVL {Managers.Game.Level}");

        int traderId = CurrentTrader.traderId;

        int currentLevel = Managers.Game.GetTraderLoyaltyLevel(traderId);
        float currentValue = Managers.Game.GetTraderLoyalty(traderId);

        SetText(Texts.CurrentLoyaltyLevelText, Loc.Format("현재 상태: {0}", ToRoman(currentLevel)));

        // Fence 상인: 우호도 값 텍스트 자리에 스캐브 카르마를 표시
        string loyaltyValue = CurrentTrader.isFence
            ? $"{Managers.Game.FenceReputation:+0.00;-0.00;0.00}"
            : currentValue.ToString("0.000");
        SetText(Texts.CurrentLoyaltyValueText, loyaltyValue);

        SetText(Texts.TradeVolumeText, Loc.Format("P {0} (거래량)", GameManager.FormatAbbreviated(Managers.Game.GetTraderTradeVolume(traderId))));

        bool hasNext = Managers.Game.TryGetNextLoyaltyRequirement(traderId, out int nextLevel, out int reqPlayerLevel, out float reqValue, out long reqSpend);
        SetText(Texts.NextLoyaltyLevelText, hasNext ? Loc.Format("다음 우호도: {0}", ToRoman(nextLevel)) : Loc.Get("다음 우호도: MAX"));
        SetText(Texts.NextLoyaltyPlayerLevelText, hasNext ? $"LVL {reqPlayerLevel}" : "-");
        SetText(Texts.NextLoyaltyValueText, hasNext ? reqValue.ToString("0.00") : "-");
    }

    static string ToRoman(int level) => level switch { 1 => "I", 2 => "II", 3 => "III", _ => "-" };
    #endregion
}