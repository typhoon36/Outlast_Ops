using UnityEngine;

// 통화 환율 유틸리티. RUB를 기준 통화로 삼아 EUR/USD로 상호 환산한다.
// 타르코프처럼 "구매 시 스태시에서 자동환전" 로직(GameManager.TrySpend)이 이 클래스를 사용한다.
// 실제 서비스에서는 상인/이벤트에 따라 환율이 변동할 수 있으므로, 필요 시 SetRate로 런타임 조정 가능하게 열어둠.
public static class CurrencyExchange
{
    // 1 EUR/USD = 몇 RUB인지 (타르코프 대략적인 기본값과 유사한 비율)
    static float _rubPerEur = 140f;
    static float _rubPerUsd = 125f;

    public static void SetRate(Define.Currency currency, float rubPerUnit)
    {
        if (currency == Define.Currency.TetherCoin) _rubPerEur = Mathf.Max(0.0001f, rubPerUnit);
        else if (currency == Define.Currency.ChronoChip) _rubPerUsd = Mathf.Max(0.0001f, rubPerUnit);
    }

    public static float GetRubPerUnit(Define.Currency currency)
    {
        return currency switch
        {
            Define.Currency.TetherCoin => _rubPerEur,
            Define.Currency.ChronoChip => _rubPerUsd,
            _ => 1f,
        };
    }

    // Credit 금액 -> 다른 통화로 환산 (내림 없이 올림 처리해서 손해 안 보게)
    public static int ConvertFromRub(int rubAmount, Define.Currency to)
    {
        if (to == Define.Currency.Credit) return rubAmount;
        float rate = GetRubPerUnit(to);
        return Mathf.Max(0, Mathf.CeilToInt(rubAmount / rate));
    }

    // 임의 통화 -> Credit 환산
    public static int ConvertToRub(int amount, Define.Currency from)
    {
        if (from == Define.Currency.Credit) return amount;
        float rate = GetRubPerUnit(from);
        return Mathf.Max(0, Mathf.RoundToInt(amount * rate));
    }

    // 임의 통화 -> 임의 통화
    public static int Convert(int amount, Define.Currency from, Define.Currency to)
    {
        if (from == to) return amount;
        int rub = ConvertToRub(amount, from);
        return ConvertFromRub(rub, to);
    }
}

/// <summary>
/// 통화 표시와 관련된 공통 유틸리티입니다.
/// </summary>
public static class CurrencyUtil
{
    // 통화 종류에 해당하는 표시 기호를 반환합니다.
    public static string GetSymbol(Define.Currency currency) => currency switch
    {
        Define.Currency.TetherCoin => "T",
        Define.Currency.ChronoChip => "CP",
        _ => "C",
    };
}
