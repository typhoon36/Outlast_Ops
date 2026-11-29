using System;
using UnityEngine;
using UnityEngine.UI;

/*
 * File : UI_TreatmentRow.cs
 * Desc : 치료 항목 1줄 (체크박스 + 이름 + 회복량 + 비용).
 */
public class UI_TreatmentRow : UI_Base
{
    #region Enums
    enum Gameobjects
    {
        SelectToggle,
    }

    enum Texts
    {
        NameText,
        AmountText,
        CostText,
    }
    #endregion

    TreatmentOption _option;
    Action<TreatmentOption, bool> _onToggle;

    public TreatmentOption Option => _option;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindObject(typeof(Gameobjects));
        BindText(typeof(Texts));

        Toggle toggle = GetObject((int)Gameobjects.SelectToggle)?.GetComponent<Toggle>();
        toggle?.onValueChanged.AddListener(OnToggleChanged);

        return true;
    }

    // amountText가 비어 있으면(상태 치료 항목) 회복량 칸을 비운다.
    public void SetInfo(TreatmentOption option, string nameText, string amountText, string costText, Action<TreatmentOption, bool> onToggle)
    {
        Init();

        _option = option;
        _onToggle = null; // 값 세팅 중 콜백 오발화 방지

        GetText((int)Texts.NameText).text = nameText;
        GetText((int)Texts.AmountText).text = amountText;
        GetText((int)Texts.CostText).text = costText;

        Toggle toggle = GetObject((int)Gameobjects.SelectToggle)?.GetComponent<Toggle>();

        if (toggle != null)
        {
            toggle.SetIsOnWithoutNotify(option.isSelected);
        }

        _onToggle = onToggle;
    }

    // Reset 버튼용: 콜백 없이 체크 상태만 바꾼다. (옵션 값은 호출한 쪽에서 이미 바꿈)
    public void SetCheckedWithoutNotify(bool value)
    {
        Toggle toggle = GetObject((int)Gameobjects.SelectToggle)?.GetComponent<Toggle>();

        if (toggle != null)
        {
            toggle.SetIsOnWithoutNotify(value);
        }
    }

    void OnToggleChanged(bool isOn)
    {
        _onToggle?.Invoke(_option, isOn);
    }
}
