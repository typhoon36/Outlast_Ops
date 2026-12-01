using System.Collections.Generic;
using UnityEngine;

/*
 * File : StatsService
 */
public class StatsService
{
    readonly GameData _gameData;

    public StatsService(GameData gameData)
    {
        _gameData = gameData;
    }

    // 서비스는 UI를 모른다: 알림은 이벤트로만 발행하고, 표시는 구독자(UI 계층)가 담당한다.
    // 구독 연결은 GameManager.CreateDataBoundServices()에서 GuideNotificationPresenter가 한다.
    public event System.Action<string, Color> Notified;
    void Notify(string message, Color color) => Notified?.Invoke(message, color);

    public float Exp
    {
        get { return _gameData.Exp; }
        set
        {
            _gameData.Exp = value;
            RefreshExp();
        }
    }

    public float TotalExp
    {
        get { return _gameData.TotalExp; }
        set { _gameData.TotalExp = value; }
    }

    public int Level
    {
        get { return _gameData.Level; }
        set { _gameData.Level = value; }
    }

    public int STR
    {
        get { return _gameData.STR; }
        set { _gameData.STR = value; }
    }

    public float MaxCarryWeight => 40f + STR * 2f;

    #region 스킬 성장 (Strength/Endurance) ─────────────────────────────────
    //  사용량 기반 스킬.
    // Strength: 과적 상태로 이동할 때 누적. Endurance: 질주할 때 누적.
    // 둘 다 PlayerMotor.UpdateStamina()에서 매 프레임 호출된다.

    // ── 스킬 피로: 레이드 1회당 스킬별 경험치 상한 (레이드 중에만 적용) ──
    public const float RAID_SKILL_EXP_CAP = 600f;
    const int FATIGUE_KEY_METABOLISM = -1;
    const int FATIGUE_KEY_ATTENTION = -2;
    // 레이드 중인지 판정 (GameManager가 주입). static MissionManager에 직접 의존하지 않는다.
    public System.Func<bool> IsInRaid { get; set; }
    readonly Dictionary<int, float> _raidSkillGain = new Dictionary<int, float>();

    public void ResetSkillFatigue() => _raidSkillGain.Clear();

    // 상한 안에서 실제로 반영할 양을 반환
    float ApplyFatigue(int key, float amount)
    {
        if (amount <= 0f || IsInRaid == null || !IsInRaid()) return amount;
        _raidSkillGain.TryGetValue(key, out float used);
        float allowed = Mathf.Clamp(RAID_SKILL_EXP_CAP - used, 0f, amount);
        _raidSkillGain[key] = used + allowed;
        return allowed;
    }

    #region 아이템 획득 경험치 (루팅)
    // 레이드 중 루팅 컨테이너에서 아이템을 "처음" 꺼낼 때(isFoundInRaid: false -> true) 1회만 지급한다.
    // 스태시에 넣었다 빼거나 다시 옮겨도 이미 true라서 중복 지급되지 않는다.
    // 경험치 = 아이템 단가 / 1000 (최소 1, 최대 50). 수량과 무관해서 탄약 같은 스택으로 경험치를 불릴 수 없다.
    public const int LOOT_EXP_PRICE_DIVISOR = 1000;
    public const int LOOT_EXP_MIN = 1;
    public const int LOOT_EXP_MAX = 50;

    // 아이템을 루팅 컨테이너에서 꺼낼 때 호출. 지급한 경험치를 반환(지급 안 했으면 0).
    public int OnItemLooted(ItemData item)
    {
        if (item == null || item.isFoundInRaid) return 0;

        item.isFoundInRaid = true;

        if (MissionManager.State != RaidState.InRaid) return 0;

        int exp = Mathf.Clamp(item.itemPrice / LOOT_EXP_PRICE_DIVISOR, LOOT_EXP_MIN, LOOT_EXP_MAX);

        Exp += exp;                                      // 몬스터 처치/퀘스트와 동일한 경험치 경로
        RaidStats.AddExp(exp);                           // 레이드 결과 화면의 획득 경험치에 합산
        _gameData.LifetimeStats.TotalLootedExp += exp;   // 종합정보 "아이템 획득 경험치"
        return exp;
    }
    #endregion

    public const int MIN_SKILL_LEVEL = 1;  // 모든 스킬은 1레벨부터 시작
    public const int MAX_SKILL_LEVEL = 51; // 타르코프 실제 상한(0~51)에 맞춤 (시작 레벨만 1로 변경)

    // 시트(SkillData)의 스킬 id 중 전용 스킬(근력/지구력/생명력)과 같은 스킬.
    // 같은 스킬이 두 벌의 레벨을 갖지 않도록, 이 id들은 전용 스킬의 값을 그대로 읽고 올린다.
    // Health는 타르코프처럼 근력/지구력/생명력 경험치를 얻을 때 함께 오른다.
    public const int SKILL_ID_ENDURANCE = 1;
    public const int SKILL_ID_HEALTH = 2;
    public const int SKILL_ID_IMMUNITY = 3;
    public const int SKILL_ID_STRENGTH = 4;
    public const int SKILL_ID_VITALITY = 5;
    public const int SKILL_ID_METABOLISM = 6;
    public const int SKILL_ID_ATTENTION = 7;

    public float StrSkillExp
    {
        get { return _gameData.StrSkillExp; }
        set { _gameData.StrSkillExp = value; }
    }
    public int StrSkillLevel
    {
        get { return Mathf.Max(MIN_SKILL_LEVEL, _gameData.StrSkillLevel); }
        set { _gameData.StrSkillLevel = value; }
    }

    public float EnduranceSkillExp
    {
        get { return _gameData.EnduranceSkillExp; }
        set { _gameData.EnduranceSkillExp = value; }
    }
    public int EnduranceSkillLevel
    {
        get { return Mathf.Max(MIN_SKILL_LEVEL, _gameData.EnduranceSkillLevel); }
        set { _gameData.EnduranceSkillLevel = value; }
    }

    // 레벨 n -> n+1 에 필요한 누적 경험치 (레벨이 오를수록 더 오래 걸리도록 완만한 2차 곡선)
    // public: UI_SkillPopup에서 진행률(%) 표시에 동일한 공식을 재사용한다.
    public static float ExpRequiredForLevel(int level) => 100f * level + 20f * level * level;

    public void AddStrSkillExp(float amount)
    {
        if (amount <= 0f) return;
        amount = ApplyFatigue(SKILL_ID_STRENGTH, amount);
        if (amount <= 0f) return;

        AddProgressSkillExp(SKILL_ID_HEALTH, amount);

        if (StrSkillLevel >= MAX_SKILL_LEVEL) return;

        StrSkillExp += amount;
        while (StrSkillLevel < MAX_SKILL_LEVEL && StrSkillExp >= ExpRequiredForLevel(StrSkillLevel + 1))
        {
            StrSkillLevel++;
            // 레벨업 보상: STR +1 (MaxCarryWeight가 자동으로 +2kg 늘어남)
            STR += 1;
            Notify(Loc.Format("근력 스킬 레벨업! (Lv.{0})", StrSkillLevel), Color.yellow);
        }
    }

    public void AddEnduranceSkillExp(float amount)
    {
        if (amount <= 0f) return;
        amount = ApplyFatigue(SKILL_ID_ENDURANCE, amount);
        if (amount <= 0f) return;

        AddProgressSkillExp(SKILL_ID_HEALTH, amount);

        if (EnduranceSkillLevel >= MAX_SKILL_LEVEL) return;

        EnduranceSkillExp += amount;
        while (EnduranceSkillLevel < MAX_SKILL_LEVEL && EnduranceSkillExp >= ExpRequiredForLevel(EnduranceSkillLevel + 1))
        {
            EnduranceSkillLevel++;
            // 레벨업 보상: 최대 스태미나 +5
            MaxStamina += 5;
            Notify(Loc.Format("지구력 스킬 레벨업! (Lv.{0})", EnduranceSkillLevel), Color.yellow);
        }
    }

    // ── Vitality(생명력): 치료 아이템으로 회복할 때마다 회복량에 비례해 누적.
    // UseItemData.UseItem()의 MediKit 분기에서 실제 회복량만큼 호출한다.
    public float VitalitySkillExp
    {
        get { return _gameData.VitalitySkillExp; }
        set { _gameData.VitalitySkillExp = value; }
    }
    public int VitalitySkillLevel
    {
        get { return Mathf.Max(MIN_SKILL_LEVEL, _gameData.VitalitySkillLevel); }
        set { _gameData.VitalitySkillLevel = value; }
    }

    // 레벨당 회복 효율 +1% (최대 레벨에서 +51%). MediKit/자연 회복 등 Heal() 호출부에서 곱해서 쓴다.
    public float HealEfficiencyMultiplier => 1f + SumSkillEffectLevel(Define.SkillEffect.Vitality) * 0.01f;

    public void AddVitalitySkillExp(float amount)
    {
        if (amount <= 0f) return;
        amount = ApplyFatigue(SKILL_ID_VITALITY, amount);
        if (amount <= 0f) return;

        AddProgressSkillExp(SKILL_ID_HEALTH, amount);

        if (VitalitySkillLevel >= MAX_SKILL_LEVEL) return;

        VitalitySkillExp += amount;
        while (VitalitySkillLevel < MAX_SKILL_LEVEL && VitalitySkillExp >= ExpRequiredForLevel(VitalitySkillLevel + 1))
        {
            VitalitySkillLevel++;
            Notify(Loc.Format("생명력 스킬 레벨업! (Lv.{0})", VitalitySkillLevel), Color.yellow);
        }
    }

    // ── Metabolism(신진대사): 음식/음료를 섭취할 때 회복량에 비례해 누적.
    // UseItemData.UseItem()의 Food/Drink 분기에서 실제 회복량만큼 호출한다.
    public float MetabolismSkillExp
    {
        get { return _gameData.MetabolismSkillExp; }
        set { _gameData.MetabolismSkillExp = value; }
    }
    public int MetabolismSkillLevel
    {
        get { return Mathf.Max(MIN_SKILL_LEVEL, _gameData.MetabolismSkillLevel); }
        set { _gameData.MetabolismSkillLevel = value; }
    }

    public void AddMetabolismSkillExp(float amount)
    {
        amount = ApplyFatigue(FATIGUE_KEY_METABOLISM, amount);
        if (amount <= 0f || MetabolismSkillLevel >= MAX_SKILL_LEVEL) return;

        MetabolismSkillExp += amount;
        while (MetabolismSkillLevel < MAX_SKILL_LEVEL && MetabolismSkillExp >= ExpRequiredForLevel(MetabolismSkillLevel + 1))
        {
            MetabolismSkillLevel++;
            // 레벨업 보상: 최대 허기/갈증 수치 +3 (같은 양을 먹어도 더 오래 버팀)
            MaxHunger += 3;
            MaxThirst += 3;
            Notify(Loc.Format("신진대사 스킬 레벨업! (Lv.{0})", MetabolismSkillLevel), Color.yellow);
        }
    }
    #endregion

    #region 스킬 성장 (Attention - 주의력) ─────────────────────────────────
    // 레벨당 수색/루팅 속도 +2%, Elite(레벨 51)에서 +100%(= 절반 시간).
    // UI_InvenPopup이 컨테이너 수색 완료(OnContainerSearched) 시 경험치를 지급한다.
    public float AttentionSkillExp
    {
        get { return _gameData.AttentionSkillExp; }
        set { _gameData.AttentionSkillExp = value; }
    }
    public int AttentionSkillLevel
    {
        get { return Mathf.Max(MIN_SKILL_LEVEL, _gameData.AttentionSkillLevel); }
        set { _gameData.AttentionSkillLevel = value; }
    }

    // 실제 적용할 배율. 1.0 = 기본, 2.0 = 절반 시간(Elite).
    public float SearchSpeedMultiplier => 1f + SumSkillEffectLevel(Define.SkillEffect.Attention) * 0.02f;

    public void AddAttentionSkillExp(float amount)
    {
        amount = ApplyFatigue(FATIGUE_KEY_ATTENTION, amount);
        if (amount <= 0f || AttentionSkillLevel >= MAX_SKILL_LEVEL) return;

        AttentionSkillExp += amount;
        while (AttentionSkillLevel < MAX_SKILL_LEVEL && AttentionSkillExp >= ExpRequiredForLevel(AttentionSkillLevel + 1))
        {
            AttentionSkillLevel++;
            Notify(Loc.Format("주의력 스킬 레벨업! (Lv.{0})", AttentionSkillLevel), Color.yellow);
        }
    }
    #endregion


    public int MoveSpeed
    {
        get { return _gameData.MoveSpeed; }
        set { _gameData.MoveSpeed = value; }
    }

    #region 패시브 스킬
    // Strength/Endurance와 완전히 동일한 방식: "가지고 있다/없다"가 아니라
    // 관련 행동을 할 때마다 exp가 쌓여서 레벨(0~MAX_SKILL_LEVEL)이 오른다.
    // 어떤 행동이 어떤 skillId를 키우는지는 그 행동이 일어나는 코드에서
    // Managers.Game.AddSkillExp(skillId, amount)를 직접 호출해서 결정 (Str/Endurance와 동일 컨벤션).
    //
    // SkillData 자체(이름/설명/아이콘/skillEffects)는 Managers.Data.Skill(CSV)에 있고,
    // 여기 _gameData.SkillProgressData는 "이 세이브가 그 스킬을 얼마나 키웠는가"만 담당한다.
    public int SkillLevel(int skillId)
    {
        switch (skillId)
        {
            case SKILL_ID_ENDURANCE: return EnduranceSkillLevel;
            case SKILL_ID_STRENGTH: return StrSkillLevel;
            case SKILL_ID_VITALITY: return VitalitySkillLevel;
            case SKILL_ID_METABOLISM: return MetabolismSkillLevel;
            case SKILL_ID_ATTENTION: return AttentionSkillLevel;
        }

        return _gameData.SkillProgress.TryGetValue(skillId, out SkillProgress p)
            ? Mathf.Max(MIN_SKILL_LEVEL, p.level) : MIN_SKILL_LEVEL;
    }

    public float SkillExp(int skillId)
    {
        switch (skillId)
        {
            case SKILL_ID_ENDURANCE: return EnduranceSkillExp;
            case SKILL_ID_STRENGTH: return StrSkillExp;
            case SKILL_ID_VITALITY: return VitalitySkillExp;
            case SKILL_ID_METABOLISM: return MetabolismSkillExp;
            case SKILL_ID_ATTENTION: return AttentionSkillExp;
        }

        return _gameData.SkillProgress.TryGetValue(skillId, out SkillProgress p) ? p.exp : 0f;
    }

    public void AddSkillExp(int skillId, float amount)
    {
        switch (skillId)
        {
            case SKILL_ID_ENDURANCE: AddEnduranceSkillExp(amount); return;
            case SKILL_ID_STRENGTH: AddStrSkillExp(amount); return;
            case SKILL_ID_VITALITY: AddVitalitySkillExp(amount); return;
            case SKILL_ID_METABOLISM: AddMetabolismSkillExp(amount); return;
            case SKILL_ID_ATTENTION: AddAttentionSkillExp(amount); return;
        }

        AddProgressSkillExp(skillId, ApplyFatigue(skillId, amount));
    }

    // 전용 스킬이 없는 스킬(Health, Immunity 등)의 경험치를 SkillProgress에 누적한다.
    void AddProgressSkillExp(int skillId, float amount)
    {
        if (amount <= 0f) return;

        if (!Managers.Data.Skill.TryGetValue(skillId, out SkillData skillData))
        {
            Debug.LogWarning($"[StatsService] AddSkillExp: 존재하지 않는 skillId({skillId})");
            return;
        }

        if (!_gameData.SkillProgress.TryGetValue(skillId, out SkillProgress progress))
        {
            progress = new SkillProgress { level = MIN_SKILL_LEVEL };
            _gameData.SkillProgress.Add(skillId, progress);
        }

        if (progress.level < MIN_SKILL_LEVEL) progress.level = MIN_SKILL_LEVEL;

        if (progress.level >= MAX_SKILL_LEVEL) return;

        progress.exp += amount;
        while (progress.level < MAX_SKILL_LEVEL && progress.exp >= ExpRequiredForLevel(progress.level + 1))
        {
            progress.level++;
            Notify(Loc.Format("{0} 스킬 레벨업! (Lv.{1})", Loc.Get(skillData.skillName), progress.level), Color.cyan);
        }
    }

    // 보유한 모든 스킬 중 지정한 효과를 가진 스킬들의 "레벨 합"을 반환.
    // 레벨이 오를수록 효과가 점점 세지도록(스킬 하나를 깊게 키울수록 이득) count가 아니라 레벨 합으로 계산.
    public int SumSkillEffectLevel(Define.SkillEffect effect)
    {
        int sum = 0;

        if (Managers.Data.Skill == null) return sum;

        foreach (var kv in Managers.Data.Skill)
        {
            SkillData data = kv.Value;
            if (data.skillEffects == null) continue;

            int level = SkillLevel(kv.Key);
            if (level <= 0) continue;

            for (int i = 0; i < data.skillEffects.Count; i++)
            {
                if (data.skillEffects[i] == effect)
                    sum += level;
            }
        }
        return sum;
    }

    // 건강(Health) 스킬: 레벨당 에너지/수분 소모 0.6% 감소 (레벨 51에서 -30%).
    const float ENERGY_CONSUMPTION_REDUCTION_PER_HEALTH_LEVEL = 0.006f;
    const float ENERGY_CONSUMPTION_MIN_MULTIPLIER = 0.7f;

    public float EnergyConsumptionMultiplier
        => Mathf.Max(ENERGY_CONSUMPTION_MIN_MULTIPLIER,
            1f - SumSkillEffectLevel(Define.SkillEffect.Health) * ENERGY_CONSUMPTION_REDUCTION_PER_HEALTH_LEVEL);

    // 건강(Health) 스킬: 레벨당 팔다리 골절 확률 1.2% 감소 (레벨 51에서 -60%로 제한).
    const float FRACTURE_CHANCE_REDUCTION_PER_HEALTH_LEVEL = 0.012f;
    const float FRACTURE_CHANCE_MIN_MULTIPLIER = 0.4f;

    public float FractureChanceMultiplier
        => Mathf.Max(FRACTURE_CHANCE_MIN_MULTIPLIER,
            1f - SumSkillEffectLevel(Define.SkillEffect.Health) * FRACTURE_CHANCE_REDUCTION_PER_HEALTH_LEVEL);

    // 생명력(Vitality) 스킬 레벨당 출혈 발생 확률이 줄어든다
    const float BLEED_CHANCE_REDUCTION_PER_VITALITY_LEVEL = 0.01f;

    public float BleedChanceMultiplier
        => Mathf.Max(0.1f, 1f - SumSkillEffectLevel(Define.SkillEffect.Vitality) * BLEED_CHANCE_REDUCTION_PER_VITALITY_LEVEL);

    // 신진대사(Metabolism) 스킬. 
    //  - 음식/음료의 긍정 효과 레벨당 +1% (레벨 51에서 +50%)
    //  - 스팀/음식/물의 부정 효과 지속시간 레벨당 -1% (레벨 51에서 -50%)
    //  - 엘리트(레벨 51): 탈진/탈수로 인한 피해를 받지 않는다 (다른 효과는 유지)
    const float FOOD_DRINK_BONUS_PER_METABOLISM_LEVEL = 0.01f;
    const float NEGATIVE_EFFECT_REDUCTION_PER_METABOLISM_LEVEL = 0.01f;

    // 음식/음료 회복량에 곱한다. 1.0 = 보정 없음.
    public float FoodDrinkEffectMultiplier
        => 1f + SumSkillEffectLevel(Define.SkillEffect.Metabolism) * FOOD_DRINK_BONUS_PER_METABOLISM_LEVEL;

    public float MetabolismNegativeEffectMultiplier
        => Mathf.Max(0.5f, 1f - SumSkillEffectLevel(Define.SkillEffect.Metabolism) * NEGATIVE_EFFECT_REDUCTION_PER_METABOLISM_LEVEL);

    // 부정 효과 지속시간에 곱한다 (신진대사와 면역 보정을 곱해서 적용). 1.0 = 보정 없음.
    public float NegativeEffectDurationMultiplier
        => MetabolismNegativeEffectMultiplier * ImmunityNegativeEffectMultiplier;

    // 엘리트 신진대사는 탈진/탈수 피해를 받지 않는다.
    public bool IsImmuneToDepletionDamage => SumSkillEffectLevel(Define.SkillEffect.Metabolism) >= MAX_SKILL_LEVEL;

    // 면역(Immunity) 스킬. 스팀 부작용을 겪으면 경험치가 쌓이고, 레벨이 높을수록 부작용이 짧아지며
    // 진통제 지속시간이 길어진다. 수치는 단일 팬 사이트(tarkovforge) 기준의 임시값이며 밸런스 튜닝 대상이다.
    //  - 부정 효과 감소: 레벨당 1% (레벨 51에서 50%로 제한)
    //  - 진통제 지속시간 증가: 레벨당 0.6%
    const float NEGATIVE_EFFECT_REDUCTION_PER_IMMUNITY_LEVEL = 0.01f;
    const float PAINKILLER_DURATION_BONUS_PER_IMMUNITY_LEVEL = 0.006f;

    public int ImmunitySkillLevel => SkillLevel(SKILL_ID_IMMUNITY);

    // 1.0 = 보정 없음. 부작용 지속시간에 곱한다.
    public float ImmunityNegativeEffectMultiplier
        => Mathf.Max(0.5f, 1f - SumSkillEffectLevel(Define.SkillEffect.Immunity) * NEGATIVE_EFFECT_REDUCTION_PER_IMMUNITY_LEVEL);

    // 1.0 = 보정 없음. 진통제 지속시간에 곱한다.
    public float PainKillerDurationMultiplier
        => 1f + SumSkillEffectLevel(Define.SkillEffect.Immunity) * PAINKILLER_DURATION_BONUS_PER_IMMUNITY_LEVEL;

    public void AddImmunitySkillExp(float amount) => AddProgressSkillExp(SKILL_ID_IMMUNITY, amount);

    // MoveSpeedUp 스킬 레벨 1당 +1% 이동속도
    public float MoveSpeedMultiplier => 1f + SumSkillEffectLevel(Define.SkillEffect.MoveSpeedUp) * 0.01f;
    #endregion

    public int Thirst
    {
        get { return _gameData.Thirst; }
        set { _gameData.Thirst = Mathf.Clamp(value, 0, MaxThirst); }
    }

    public int MaxThirst
    {
        get { return _gameData.MaxThirst; }
        set { _gameData.MaxThirst = value; }
    }

    public int Hunger
    {
        get { return _gameData.Hunger; }
        set { _gameData.Hunger = Mathf.Clamp(value, 0, MaxHunger); }
    }

    public int MaxHunger
    {
        get { return _gameData.MaxHunger; }
        set { _gameData.MaxHunger = value; }
    }

    public int Stamina
    {
        get { return _gameData.Stamina; }
        set { _gameData.Stamina = Mathf.Clamp(value, 0, MaxStamina); }
    }

    // StartData 시트에 스태미나 컬럼이 없어 값이 0으로 남던 문제 방지용 기본값
    // (MaxStamina가 0이면 Stamina가 항상 0으로 clamp되어 점프/달리기가 불가능했다)
    const int DEFAULT_MAX_STAMINA = 100;

    public int MaxStamina
    {
        get { return _gameData.MaxStamina > 0 ? _gameData.MaxStamina : DEFAULT_MAX_STAMINA; }
        set { _gameData.MaxStamina = value; }
    }



    // 레거시 호환용 - RUB 지갑 잔액과 동일. 기존 코드 17곳이 Managers.Game.Gold를 "그 돈"으로 쓰고 있어
    // 새 Wallet 시스템에서도 RUB를 그대로 가리키게 해서 회귀 없이 다중 통화를 도입한다.
    public int Gold
    {
        get { return GetCurrency(Define.Currency.Credit); }
        set { SetCurrency(Define.Currency.Credit, value); }
    }

    public int GetCurrency(Define.Currency currency)
    {
        return _gameData.Wallet.TryGetValue(currency, out int v) ? v : 0;
    }

    public void SetCurrency(Define.Currency currency, int value)
    {
        _gameData.Wallet[currency] = Mathf.Max(0, value);
    }

    public void AddCurrency(Define.Currency currency, int amount)
    {
        SetCurrency(currency, GetCurrency(currency) + amount);
    }


    public int GetTotalWealthInRub()
    {
        int total = 0;

        foreach (Define.Currency currency in System.Enum.GetValues(typeof(Define.Currency)))
        {
            total += CurrencyExchange.ConvertToRub(GetCurrency(currency), currency);
        }

        return total;
    }

    // 타르코프처럼: 지정 통화로 지불을 시도하되, 그 통화가 모자라면 스태시의 다른 통화를 자동환전해서 충당한다.
    // 실제로 통화별 잔액을 차감하고 true를 반환. 총 자산이 부족하면 아무것도 차감하지 않고 false.
    public bool TrySpend(Define.Currency preferredCurrency, int amount)
    {
        if (amount <= 0) return true;

        // 1) 선호 통화만으로 충분하면 그대로 차감
        int have = GetCurrency(preferredCurrency);
        if (have >= amount)
        {
            AddCurrency(preferredCurrency, -amount);
            return true;
        }

        // 2) 총 자산(RUB 환산)이 부족하면 실패
        int amountInRub = CurrencyExchange.ConvertToRub(amount, preferredCurrency);
        if (GetTotalWealthInRub() < amountInRub)
            return false;

        // 3) 선호 통화를 먼저 다 쓰고, 나머지 부족분을 다른 통화에서 환전해서 충당 (스태시 자동환전)
        int remainingRub = amountInRub - CurrencyExchange.ConvertToRub(have, preferredCurrency);
        AddCurrency(preferredCurrency, -have); // 선호 통화 전액 소진

        foreach (Define.Currency currency in System.Enum.GetValues(typeof(Define.Currency)))
        {
            if (currency == preferredCurrency || remainingRub <= 0) continue;

            int balance = GetCurrency(currency);
            if (balance <= 0) continue;

            int balanceInRub = CurrencyExchange.ConvertToRub(balance, currency);
            if (balanceInRub <= remainingRub)
            {
                AddCurrency(currency, -balance);
                remainingRub -= balanceInRub;
            }
            else
            {
                int needed = CurrencyExchange.ConvertFromRub(remainingRub, currency);
                needed = Mathf.Min(needed, balance);
                AddCurrency(currency, -needed);
                remainingRub -= CurrencyExchange.ConvertToRub(needed, currency);
            }
        }

        return true;
    }


    /// <summary>
    /// 새 게임 시작 시 StartData의 초기 능력치와 지갑을 적용합니다.
    /// </summary>
    public void ApplyStartData(StartData data)
    {
        TotalExp = data.totalExp;
        Exp = data.exp;
        Level = data.level;
        MoveSpeed = data.moveSpeed;
        Gold = data.gold; // Wallet[RUB]

        if (data.startEUR > 0) AddCurrency(Define.Currency.TetherCoin, data.startEUR);
        if (data.startUSD > 0) AddCurrency(Define.Currency.ChronoChip, data.startUSD);

        _gameData.MaxHp = data.maxHp;
        _gameData.Hp = data.maxHp;

        MaxHunger = data.maxHunger;
        Hunger = data.maxHunger;

        MaxThirst = data.maxThirst;
        Thirst = data.maxThirst;

        MaxStamina = DEFAULT_MAX_STAMINA;
        Stamina = MaxStamina;
    }

    public void RefreshExp()
    {
        if (Managers.Data.Level.ContainsKey(Level + 1) == false)
        {
            Debug.Log("만렙 입니다!");
            return;
        }

        if (Exp < TotalExp) return;

        RefreshStat(++Level);
        Debug.Log("Level UP!!");
    }

    public void RefreshStat(int level)
    {
        Debug.Log("RefreshStat Level : " + level);
        LevelData stat = Managers.Data.Level[level];

        Exp = 0;
        TotalExp = stat.totalExp;
    }
}