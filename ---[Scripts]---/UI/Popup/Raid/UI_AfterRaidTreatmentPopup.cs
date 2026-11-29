using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * File : UI_AfterRaidTreatmentPopup.cs
 * Desc : 레이드 후 치료 팝업
 *        왼쪽  : 부위별 현재 체력과 총 체력
 *        오른쪽: 치료 항목 목록(체크박스 + 회복량 + 비용), 보유 금액, 총 지불액
 *        하단  : 초기화(Reset) / 치료 적용(Apply) / 이전(Back) / 다음(Next)
 *        UI_RaidDeathPopup의 2페이지에서 다음 버튼을 누르면 열리고,
 *        이전은 레이드 종료 팝업으로 돌아가며 다음은 레이드 종료를 확정한다.
 */
public class UI_AfterRaidTreatmentPopup : UI_Popup
{
    #region Enums
    enum Gameobjects
    {
        TreatmentListArea,      // 항목 목록 영역 (치료할 것이 없으면 숨김)
        TreatmentListContent,   // 행이 쌓이는 곳 (Vertical Layout Group)
    }

    enum Texts
    {
        TitleText,
        BannerText,
        TotalHpText,
        CashText,
        TotalCostText,
    }

    enum Buttons
    {
        ResetButton,
        ApplyButton,
        BackButton,
        NextButton,
    }
    #endregion

    static string TitleMessage => Loc.Get("레이드 종료 - 치료");
    static string BannerMessage => Loc.Get("상인에게 즉시 치료받을 항목을 고르세요. 꼭 받아야 하는 것은 아니며 스태시의 의료품으로도 회복할 수 있습니다. 총 비용은 우호도 레벨에 따라 달라집니다.");

    static string HealthyMessage => Loc.Get("캐릭터가 완전히 건강합니다.");


    [SerializeField] UI_BodyPartStatus[] _bodyViews;

    TraderData _healer;
    Action _onBack;
    Action _onNext;

    readonly List<TreatmentOption> _options = new List<TreatmentOption>();
    readonly List<UI_TreatmentRow> _rows = new List<UI_TreatmentRow>();

    public override bool Init()
    {
        if (base.Init() == false) return false;

        popupType = Define.Popup.Treatment;

        BindObject(typeof(Gameobjects));
        BindText(typeof(Texts));
        BindButton(typeof(Buttons));

        GetButton((int)Buttons.ResetButton)?.onClick.AddListener(OnClickReset);
        GetButton((int)Buttons.ApplyButton)?.onClick.AddListener(OnClickApply);
        GetButton((int)Buttons.BackButton)?.onClick.AddListener(OnClickBack);
        GetButton((int)Buttons.NextButton)?.onClick.AddListener(OnClickNext);

        return true;
    }

    // onBack: 이전 버튼(레이드 종료 팝업 다시 보이기), onNext: 다음 버튼(레이드 종료 확정)
    public void SetInfo(TraderData healer, Action onBack, Action onNext)
    {
        Init();

        _healer = healer;
        _onBack = onBack;
        _onNext = onNext;

        Managers.UI.SetOrder(GetComponent<Canvas>());
        GetText((int)Texts.TitleText).text = TitleMessage;

        Rebuild();
    }

    // 현재 부상 상태 기준으로 화면 전체를 다시 그린다. (처음 열 때, 치료 적용 후)
    void Rebuild()
    {
        _options.Clear();
        _options.AddRange(AfterRaidTreatmentService.BuildOptions(Managers.Game.Health, _healer));

        RefreshBodyViews();
        RebuildRows();
        RefreshBanner();
        RefreshFooter();
    }

    void RefreshBodyViews()
    {
        HealthService health = Managers.Game.Health;

        if (_bodyViews != null)
        {
            foreach (UI_BodyPartStatus view in _bodyViews)
            {
                if (view != null)
                {
                    view.Refresh(health.GetPart(view.Part));
                }
            }
        }

        GetText((int)Texts.TotalHpText).text = $"{health.TotalHp}/{health.TotalMaxHp}";
    }

    void RebuildRows()
    {
        GameObject content = GetObject((int)Gameobjects.TreatmentListContent);

        if (content.IsNull() == true) return;

        foreach (UI_TreatmentRow row in _rows)
        {
            if (row.IsNull() == false)
            {
                Managers.Resource.Destroy(row.gameObject);
            }
        }

        _rows.Clear();

        string symbol = CurrencyUtil.GetSymbol(_healer.preferredCurrency);

        foreach (TreatmentOption option in _options)
        {
            UI_TreatmentRow row = Managers.UI.MakeSubItem<UI_TreatmentRow>(content.transform);
            string amountText = option.kind == TreatmentKind.GeneralHealth ? $"{option.amount} HP" : "";

            row.SetInfo(option, AfterRaidTreatmentService.GetOptionName(option), amountText, $"{option.cost:N0}{symbol}", OnToggleOption);
            _rows.Add(row);
        }
    }

    void RefreshBanner()
    {
        bool isHealthy = _options.Count == 0;

        GetText((int)Texts.BannerText).text = isHealthy ? HealthyMessage : BannerMessage;

        GameObject listArea = GetObject((int)Gameobjects.TreatmentListArea);

        if (listArea.IsNull() == false)
        {
            listArea.SetActive(isHealthy == false);
        }

        GetButton((int)Buttons.ResetButton)?.gameObject.SetActive(isHealthy == false);
        GetButton((int)Buttons.ApplyButton)?.gameObject.SetActive(isHealthy == false);
    }

    void RefreshFooter()
    {
        Define.Currency currency = _healer.preferredCurrency;
        string symbol = CurrencyUtil.GetSymbol(currency);

        int total = AfterRaidTreatmentService.GetSelectedCost(_options);
        int wealthInRub = Managers.Game.GetTotalWealthInRub();

        GetText((int)Texts.CashText).text = $"{CurrencyExchange.ConvertFromRub(wealthInRub, currency):N0}{symbol}";
        GetText((int)Texts.TotalCostText).text = $"{total:N0}{symbol}";

        // 스태시 자동환전 기준으로 지불할 수 없으면 빨간색 (상점과 같은 판정)
        bool canPay = wealthInRub >= CurrencyExchange.ConvertToRub(total, currency);
        GetText((int)Texts.TotalCostText).color = canPay ? Color.white : Color.red;
    }

    // 이전: 치료 화면만 닫고 레이드 종료 팝업(2페이지)으로 돌아간다. 이미 치료한 내용은 그대로 유지된다.
    void OnClickBack()
    {
        Action callback = _onBack;

        Managers.UI.ClosePopupUI(this);
        callback?.Invoke();
    }

    // 다음: 치료 화면을 닫고 레이드 종료를 확정한다. (레이드 종료 팝업의 확인 동작)
    void OnClickNext()
    {
        Action callback = _onNext;

        Managers.UI.ClosePopupUI(this);
        callback?.Invoke();
    }

    #region Callbacks
    void OnToggleOption(TreatmentOption option, bool isOn)
    {
        option.isSelected = isOn;
        RefreshFooter();
    }

    void OnClickReset()
    {
        for (int i = 0; i < _options.Count; i++)
        {
            _options[i].isSelected = true;
            _rows[i].SetCheckedWithoutNotify(true);
        }

        RefreshFooter();
    }

    void OnClickApply()
    {
        if (AfterRaidTreatmentService.GetSelectedCost(_options) <= 0)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("치료할 항목을 선택하세요.", Color.yellow);
            return;
        }

        if (Managers.Game.TryApplyTreatment(_healer, _options, out int paid) == false)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("금액이 부족합니다.", Color.yellow);
            return;
        }

        Managers.UI.MakeSubItem<UI_Guide>().SetInfo("치료를 받았습니다.", Color.white);
        // 저장은 하지 않는다. 레이드 종료가 확정될 때(손실 처리 뒤) 한 번에 저장해야 레이드 도중 상태가 저장되지 않는다.

        // 남은 부상(선택하지 않은 항목)만 다시 표시. 모두 치료했으면 "완전히 건강합니다" 상태가 된다.
        Rebuild();
    }
    #endregion
}