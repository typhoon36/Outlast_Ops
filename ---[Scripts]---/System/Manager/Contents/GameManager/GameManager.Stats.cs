// 레벨/경험치/허기/갈증/스태미나/스킬/통화. 실제 로직은 StatsService에 있고 여기선 위임만 한다.
public partial class GameManager
{
    #region ================ 레벨 / 경험치 =========================================================
    public float Exp
    {
        get { return Stats.Exp; }
        set { Stats.Exp = value; }
    }

    public float TotalExp
    {
        get { return Stats.TotalExp; }
        set { Stats.TotalExp = value; }
    }

    public int Level
    {
        get { return Stats.Level; }
        set { Stats.Level = value; }
    }

    // Exp 증가시 레벨업 확인
    public void RefreshExp() => Stats.RefreshExp();

    // 레벨 스탯 가져오기
    public void RefreshStat(int level) => Stats.RefreshStat(level);
    #endregion

    #region ================ 스탯 (UI 표시용) =========================================================
    public int Thirst
    {
        get { return Stats.Thirst; }
        set { Stats.Thirst = value; }
    }

    public int MaxThirst
    {
        get { return Stats.MaxThirst; }
        set { Stats.MaxThirst = value; }
    }

    public int Hunger
    {
        get { return Stats.Hunger; }
        set { Stats.Hunger = value; }
    }

    public int MaxHunger
    {
        get { return Stats.MaxHunger; }
        set { Stats.MaxHunger = value; }
    }

    public int Stamina
    {
        get { return Stats.Stamina; }
        set { Stats.Stamina = value; }
    }

    public int STR
    {
        get { return Stats.STR; }
        set { Stats.STR = value; }
    }

    public float MaxCarryWeight => Stats.MaxCarryWeight;

    public int MoveSpeed
    {
        get { return UnityEngine.Mathf.RoundToInt(Stats.MoveSpeed * TotalMoveSpeedMultiplier); }
        set { Stats.MoveSpeed = value; }
    }

    // 이동속도 스킬과 방어구 보정을 합친 최종 배율. 1.0 = 보정 없음.
    public float TotalMoveSpeedMultiplier => Stats.MoveSpeedMultiplier * Inventory.ArmorMoveSpeedMultiplier;
    #endregion

    #region =========== 스킬 성장 ==============================================================
    public int StrSkillLevel => Stats.StrSkillLevel;
    public int EnduranceSkillLevel => Stats.EnduranceSkillLevel;
    public float StrSkillExp => Stats.StrSkillExp;
    public float EnduranceSkillExp => Stats.EnduranceSkillExp;
    public int VitalitySkillLevel => Stats.VitalitySkillLevel;
    public float VitalitySkillExp => Stats.VitalitySkillExp;
    public int MetabolismSkillLevel => Stats.MetabolismSkillLevel;
    public float MetabolismSkillExp => Stats.MetabolismSkillExp;
    public int AttentionSkillLevel => Stats.AttentionSkillLevel;
    public float AttentionSkillExp => Stats.AttentionSkillExp;

    public void AddStrSkillExp(float amount) => Stats.AddStrSkillExp(amount);
    public void AddEnduranceSkillExp(float amount) => Stats.AddEnduranceSkillExp(amount);
    public void AddVitalitySkillExp(float amount) => Stats.AddVitalitySkillExp(amount);
    public void AddMetabolismSkillExp(float amount) => Stats.AddMetabolismSkillExp(amount);
    public void AddAttentionSkillExp(float amount) => Stats.AddAttentionSkillExp(amount);
    public float HealEfficiencyMultiplier => Stats.HealEfficiencyMultiplier;

    public int SkillLevel(int skillId) => Stats.SkillLevel(skillId);
    public void AddSkillExp(int skillId, float amount) => Stats.AddSkillExp(skillId, amount);

    // DefaultPart와 동일한 패턴: 실제 저장소는 GameData.SkillProgress, 여기선 위임만.
    public System.Collections.Generic.Dictionary<int, SkillProgress> SkillProgress
    {
        get { return _gameData.SkillProgress; }
        set { _gameData.SkillProgress = value; }
    }
    #endregion

    #region ================ 통화 =========================================================
    public int Gold
    {
        get { return Stats.Gold; }
        set { Stats.Gold = value; }
    }

    // 통화별 잔액 직접 조회/증감 (UI에서 상인 선호통화 잔액 표시 등에 사용)
    public int GetCurrency(Define.Currency currency) => Stats.GetCurrency(currency);
    public void AddCurrency(Define.Currency currency, int amount) => Stats.AddCurrency(currency, amount);

    // 다중 통화 지불/자산 계산. 실제 로직은 StatsService(지갑 소유자)에 있다.
    public int GetTotalWealthInRub() => Stats.GetTotalWealthInRub();
    public bool TrySpend(Define.Currency preferredCurrency, int amount) => Stats.TrySpend(preferredCurrency, amount);
    #endregion
}
