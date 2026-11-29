using System.Collections.Generic;
using UnityEngine;

/*
 * 체력 관련 서비스
 */
public class HealthService
{
    // 공격 결과를 풍부하게 전달하기 위한 중첩 타입
    public struct AttackResult
    {
        public bool isDead;           // 이 공격으로 플레이어(또는 대상)가 사망했는지
        public bool isPenetrated;     // 공격이 아머를 관통했는지
        public int damage;            // 최종 적용된 피해량 (부위에 적용된 양)
        public int overflow;          // 해당 부위에서 넘쳐 흉부 등으로 전달된 피해량
        public Define.BodyPart hitPart; // 맞은 부위
    }

    readonly GameData _gameData;

    public HealthService(GameData gameData) { _gameData = gameData; }

    public BodyPartHealth GetPart(Define.BodyPart p) => _gameData.BodyParts[p];

    // 총 체력과 최대 체력을 계산하는 속성
    public int TotalHp
    {
        get
        {
            int sum = 0;
            foreach (var bp in _gameData.BodyParts.Values) sum += bp.currentHp;
            return sum;
        }
    }

    // 총 최대 체력을 계산하는 속성
    public int TotalMaxHp
    {
        get
        {
            int sum = 0;
            foreach (var bp in _gameData.BodyParts.Values) sum += bp.maxHp;
            return sum;
        }
    }



    public bool IsDead =>
        _gameData.BodyParts[Define.BodyPart.Head].IsDestroyed || _gameData.BodyParts[Define.BodyPart.Thorax].IsDestroyed;


    public float MoveSpeedModifier
    {
        get
        {
            // 다리 상태에 따라 이동 속도 보정치를 계산
            float mod = 1f;
            var leftLeg = _gameData.BodyParts[Define.BodyPart.LeftLeg];
            var rightLeg = _gameData.BodyParts[Define.BodyPart.RightLeg];

            // 진통제 효과 중엔 골절로 인한 "통증" 페널티만 무시(파괴된 다리는 별개로 여전히 페널티 적용)
            if (!IsPainKillerActive)
            {
                if (leftLeg.HasState(Define.BodyState.Fracture)) mod *= 0.65f;
                if (rightLeg.HasState(Define.BodyState.Fracture)) mod *= 0.65f;
            }
            if (leftLeg.IsDestroyed) mod *= 0.5f;
            if (rightLeg.IsDestroyed) mod *= 0.5f;

            // 지혈대 적용 중인 다리: 압박으로 인한 기능 저하(골절과 별개로 중첩 적용)
            if (leftLeg.HasState(Define.BodyState.TourniquetApplied)) mod *= 0.6f;
            if (rightLeg.HasState(Define.BodyState.TourniquetApplied)) mod *= 0.6f;

            // 스팀 버프 중엔 이동속도 15% 증가, 버프가 끝나고 부작용 구간에선 10% 감소(피로)
            if (IsStimBuffActive) mod *= 1.15f;
            else if (IsStimSideEffectActive) mod *= 0.9f;

            return mod;
        }
    }

    // 골절/파괴된 다리로 질주할 때 사지에 주는 추가 피해 설정
    const float FRACTURE_SPRINT_DAMAGE_INTERVAL_SEC = 1f;
    const int FRACTURE_SPRINT_DAMAGE = 5;

    float _fractureSprintTimer;

    /// <summary>
    /// 매 프레임 호출합니다. 질주 중이면 간격마다 다친 다리에 피해를 주고,
    /// 질주하지 않으면 타이머를 초기화합니다.
    /// </summary>
    public void TickFractureSprintDamage(float deltaTime, bool isSprinting)
    {
        if (!isSprinting)
        {
            _fractureSprintTimer = 0f;
            return;
        }

        _fractureSprintTimer += deltaTime;

        if (_fractureSprintTimer < FRACTURE_SPRINT_DAMAGE_INTERVAL_SEC)
        {
            return;
        }

        _fractureSprintTimer = 0f;
        DamageInjuredLegs();
    }

    /// <summary>
    /// 골절되었거나 파괴된 다리에 피해를 줍니다.
    /// </summary>
    void DamageInjuredLegs()
    {
        BodyPartHealth leftLeg = GetPart(Define.BodyPart.LeftLeg);
        BodyPartHealth rightLeg = GetPart(Define.BodyPart.RightLeg);

        if (leftLeg.HasState(Define.BodyState.Fracture) || leftLeg.IsDestroyed)
        {
            leftLeg.TakeDamage(FRACTURE_SPRINT_DAMAGE);
        }

        if (rightLeg.HasState(Define.BodyState.Fracture) || rightLeg.IsDestroyed)
        {
            rightLeg.TakeDamage(FRACTURE_SPRINT_DAMAGE);
        }
    }

    // ── 진통제(PainKiller) ────────────────────────────────────────────────
    // 세이브에 걸쳐 유지될 필요 없는 순수 런타임 버프라 GameData가 아닌 여기 보관.
    float _painKillerEndTime = -1f;
    public bool IsPainKillerActive => Time.time < _painKillerEndTime;

    public void ApplyPainKiller(float durationSeconds)
    {
        // 갱신형(덮어쓰기): 이미 걸려있어도 새로 쓰면 그 시점부터 다시 duration만큼 지속
        _painKillerEndTime = Time.time + durationSeconds;
    }

    // ── 스팀/각성제(Stim) ────────────────────────────────────────────────
    // 타르코프의 각성제류(SJ6 등)처럼 "즉시 버프 → 종료 후 부작용" 2단계 구조.
    // PainKiller와 달리 순수 런타임 버프가 아니라 부작용까지 있어 별도 타이머 2개로 관리한다.
    // _stimSideEffectEndTime은 "버프가 끝난 시점부터" 흘러가는 게 아니라 ApplyStim() 시점에
    // buffDuration + sideEffectDuration을 미리 더해 절대시각으로 고정해둔다 (도중에 재투여해도
    // 버프/부작용 구간이 밀리지 않고 항상 최신 투여 기준으로 갱신되게 하기 위함).
    float _stimBuffEndTime = -1f;
    float _stimSideEffectEndTime = -1f;

    public bool IsStimBuffActive => Time.time < _stimBuffEndTime;
    public bool IsStimSideEffectActive => !IsStimBuffActive && Time.time < _stimSideEffectEndTime;

    // 스팀 버프 동안 추가되는 스태미나 회복 속도(초당). 타르코프의 스팀은 즉시 회복이 아니라
    // 지속시간 동안 회복 속도를 올리는 방식이다 (예: SJ6는 +2/초).
    float _stimStaminaRecoveryBonus;

    public float StimStaminaRecoveryBonus => IsStimBuffActive ? _stimStaminaRecoveryBonus : 0f;

    public void ApplyStim(float buffDurationSeconds, float sideEffectDurationSeconds, float staminaRecoveryBonusPerSec = 0f)
    {
        _stimBuffEndTime = Time.time + buffDurationSeconds;
        _stimSideEffectEndTime = _stimBuffEndTime + sideEffectDurationSeconds;
        _stimStaminaRecoveryBonus = staminaRecoveryBonusPerSec;
    }

    // ── 뇌진탕/이명(Concussion) ──────────────────────────────────────────
    // 원본 타르코프처럼 "헬멧이 관통을 막아낸 순간"에 뇌진탕 상태가 잠깐 걸린다.
    // 순수 런타임 버프(세이브 불필요)라 PainKiller/Stim과 같은 패턴으로 여기 보관.
    float _concussionEndTime = -1f;
    public bool IsConcussed => Time.time < _concussionEndTime;

    // 조준 감도 저하 배율 (PlayerLook.UpdateLook에서 곱해서 사용) - 얼얼해서 조준이 둔해지는 느낌.
    public float ConcussionLookMultiplier => IsConcussed ? 0.5f : 1f;
    // 청각 둔화 배율 (SoundManager.Play의 Effect 사운드 볼륨에 곱해서 사용) - 이명으로 소리가 먹먹해짐.
    // 0~1 강도. 걸린 순간 1, 종료 직전 FadeSec 동안 서서히 0으로 (사운드 연출용)
    const float ConcussionFadeSec = 2f;
    public float ConcussionIntensity => IsConcussed ? Mathf.Clamp01((_concussionEndTime - Time.time) / ConcussionFadeSec) : 0f;
    public float ConcussionHearingMultiplier => Mathf.Lerp(1f, 0.3f, ConcussionIntensity);

    public void ApplyConcussion(float durationSeconds)
    {
        // 갱신형(덮어쓰기): 이미 걸려있어도 새로 맞으면 그 시점부터 다시 duration만큼 지속
        _concussionEndTime = Time.time + durationSeconds;
    }

    // ── 출혈 화면 연출 강도 ──────────────────────────────────────────────
    // UpdateBodyStates의 틱 피해와 같은 기준(파괴된 부위 제외)으로 계산한다.
    const float BleedVisualLight = 0.4f;
    const float BleedVisualHeavy = 1f;

    public float BleedIntensity
    {
        get
        {
            if (_gameData.BodyParts == null) return 0f;

            float k = 0f;
            foreach (var bp in _gameData.BodyParts.Values)
            {
                if (bp.IsDestroyed) continue;
                if (bp.HasState(Define.BodyState.HeavyBleed)) return BleedVisualHeavy;
                if (bp.HasState(Define.BodyState.LightBleed)) k = BleedVisualLight;
            }
            return k;
        }
    }

    // ── 지혈대(Tourniquet) ──────────────────────────────────────────────
    // 지혈제(Hemostatic)와 달리 즉시 출혈은 멎지만, 적용 부위가 durationSeconds 동안
    // TourniquetApplied 상태로 남아 이동 페널티를 받는다(사지 압박으로 인한 기능 저하 모사).
    // 시간이 지나면 UpdateBodyStates() 틱에서 자동으로 해제된다.
    readonly Dictionary<Define.BodyPart, float> _tourniquetEndTime = new Dictionary<Define.BodyPart, float>();

    public void ApplyTourniquet(Define.BodyPart part, float durationSeconds)
    {
        BodyPartHealth bp = _gameData.BodyParts[part];
        bp.RemoveState(Define.BodyState.LightBleed);
        bp.RemoveState(Define.BodyState.HeavyBleed);
        bp.AddState(Define.BodyState.TourniquetApplied);
        _tourniquetEndTime[part] = Time.time + durationSeconds;
    }

    public void InitBodyParts()
    {
        if (_gameData.BodyParts == null)
            _gameData.BodyParts = new Dictionary<Define.BodyPart, BodyPartHealth>();

        for (int i = 0; i < (int)Define.BodyPart.MaxCount; i++)
        {
            var part = (Define.BodyPart)i;
            if (_gameData.BodyParts.ContainsKey(part)) continue;

            int max = BodyPartHealth.DefaultMaxHp(part);
            _gameData.BodyParts[part] = new BodyPartHealth
            {
                part = part,
                maxHp = max,
                currentHp = max,
            };
        }
    }

    // 공격을 받았을 때 처리하는 메서드
    // bluntThroughput: 관통 실패 시 전달되는 피해 비율. 호출자가 지정하지 않으면(몬스터 등)
    // CombatMath의 기본값(구버전 하드코딩값 0.15f)을 그대로 사용한다.
    public AttackResult OnAttacked(DamageInfo info, float armorClass = 0f, float? bluntThroughput = null)
    {
        BodyPartHealth bp = _gameData.BodyParts[info.hitPart];

        // 관통 판정/데미지 계산은 몬스터 쪽과 동일하게 CombatMath.ResolveDamage로 통합
        // (예전엔 여기서 같은 공식을 손으로 다시 구현해서, 밸런스 패치 시 한쪽만 고치면
        //  플레이어/몬스터 방어구 판정이 어긋나는 문제가 있었음)
        int finalDamage;
        bool isPenetrated;
        if (bluntThroughput.HasValue)
            finalDamage = CombatMath.ResolveDamage(info.amount, info.penetration, armorClass, info.distance, bluntThroughput.Value, out isPenetrated);
        else
            finalDamage = CombatMath.ResolveDamage(info.amount, info.penetration, armorClass, info.distance, out isPenetrated);

        // 이미 파괴된 부위(HP 0)에 맞았거나 이번 타격으로 오버플로우가 생겼을 때의 피해 확산 계산
        int overflow = 0;
        if (bp.IsDestroyed)
        {
            // 이미 부위가 파괴된 상태에서 피격당했다면 데미지 전체가 오버플로우가 됨
            overflow = finalDamage;
        }
        else
        {
            overflow = Mathf.Max(0, finalDamage - bp.currentHp);
            bp.TakeDamage(finalDamage);
        }

        if (overflow > 0)
        {
            SpreadOverflow(info.hitPart, overflow);
        }

        // 실제 부위에 적용된 피해량 = 총 피해 - 오버플로우
        int applied = Mathf.Max(0, finalDamage - overflow);

        AttackResult result = new AttackResult
        {
            isDead = IsDead,
            isPenetrated = isPenetrated,
            damage = applied,
            overflow = overflow,
            hitPart = info.hitPart
        };

        // 헬멧이 관통을 막아낸 순간 뇌진탕(이명) 부여 - 원본 타르코프의 "헬멧 도탄 시 이명" 재현.
        // 몸통 등 다른 부위가 방어구로 막아낸 경우는 해당 없음(머리 피격 한정).
        if (info.hitPart == Define.BodyPart.Head && armorClass > 0f && !isPenetrated)
            ApplyConcussion(GetConcussionDuration(armorClass));

        return result;
    }

    // 헬멧 등급별 뇌진탕 지속시간(초). 등급이 낮을수록(=더 관통되기 쉬운 헬멧일수록) 더 오래 얼얼함.
    private static readonly float[] CONCUSSION_DURATION_BY_ARMOR_CLASS = { 0f, 8f, 7f, 6f, 5f, 4f, 3f };

    // 등급 데이터가 정수가 아니거나(예: 2.5) 배열 범위를 벗어나는 경우를 대비한 안전한 조회 함수.
    private float GetConcussionDuration(float armorClass)
    {
        int cls = Mathf.Clamp(Mathf.RoundToInt(armorClass), 1, CONCUSSION_DURATION_BY_ARMOR_CLASS.Length - 1);
        return CONCUSSION_DURATION_BY_ARMOR_CLASS[cls];
    }


    // 맞은 부위의 체력이 0이 되면, 그 피해를 다른 부위로 분산시키는 메서드 (타르코프 부위별 배율 적용)
    void SpreadOverflow(Define.BodyPart from, int overflow)
    {
        // 머리(Head)나 흉부(Thorax)가 파괴되면 사망하므로 데미지 분산 필요 없음
        if (from == Define.BodyPart.Head || from == Define.BodyPart.Thorax) return;

        // 팔: 0.7배, 다리: 1.0배, 위: 1.5배 피해 분산 배율 적용
        float multiplier = from switch
        {
            Define.BodyPart.LeftArm or Define.BodyPart.RightArm => 0.7f,
            Define.BodyPart.LeftLeg or Define.BodyPart.RightLeg => 1.0f,
            Define.BodyPart.Stomach => 1.5f,
            _ => 1.0f
        };

        int spreadDamage = Mathf.RoundToInt(overflow * multiplier);

        // 피해를 뿌릴 대상 부위들 (머리, 흉부, 그리고 자기 자신 제외)
        var targetParts = new List<Define.BodyPart>();
        for (int i = 0; i < (int)Define.BodyPart.MaxCount; i++)
        {
            var part = (Define.BodyPart)i;
            if (part == Define.BodyPart.Head || part == Define.BodyPart.Thorax || part == from) continue;

            // 아직 파괴되지 않은 부위들만 선정
            if (!_gameData.BodyParts[part].IsDestroyed)
            {
                targetParts.Add(part);
            }
        }

        // 만약 팔/다리/위 외에 다른 살아있는 사지가 없다면 흉부(Thorax)로 피해가 흡수됨
        if (targetParts.Count == 0)
        {
            _gameData.BodyParts[Define.BodyPart.Thorax].TakeDamage(spreadDamage);
            return;
        }

        int damagePerPart = spreadDamage / targetParts.Count;
        foreach (var part in targetParts)
        {
            _gameData.BodyParts[part].TakeDamage(damagePerPart);
        }
    }


    // ── 레이드 후 상인 치료 ──────────────────────────────────
    public int GetHealCost(float goldPerMissingHp)
    {
        int missing = TotalMaxHp - TotalHp;
        return Mathf.CeilToInt(missing * goldPerMissingHp);
    }

    public void TraderHeal()
    {
        foreach (var bp in _gameData.BodyParts.Values)
        {
            if (bp.IsDestroyed)
                bp.SurgeryRevive(0f); // 상인 치료는 필드 수술과 달리 최대 체력 페널티 없이 완전 복구

            bp.Heal(bp.maxHp);
            bp.RemoveState(Define.BodyState.LightBleed);
            bp.RemoveState(Define.BodyState.HeavyBleed);
            bp.RemoveState(Define.BodyState.Fracture);
            bp.RemoveState(Define.BodyState.TourniquetApplied);
        }

        _tourniquetEndTime.Clear();
        _painKillerEndTime = -1f; // 진통제 버프도 함께 정리 (레이드 종료 후에는 의미 없는 상태라 리셋)
    }

    // 사망/실종 후 복귀: 모든 신체 부위를 최대 체력의 일정 비율로 설정한다 (타르코프의 사망 후 30%).
    // 파괴된 부위도 되살리며 최대 체력은 줄이지 않는다. 출혈과 지혈대는 제거해 복귀 직후 다시 죽지 않게 한다.
    public void SetHealthAfterDeath(float ratio = 0.3f)
    {
        foreach (BodyPartHealth bp in _gameData.BodyParts.Values)
        {
            bp.currentHp = Mathf.Max(1, Mathf.RoundToInt(bp.maxHp * ratio));
            bp.RemoveState(Define.BodyState.Destroyed);
            bp.RemoveState(Define.BodyState.LightBleed);
            bp.RemoveState(Define.BodyState.HeavyBleed);
            bp.RemoveState(Define.BodyState.TourniquetApplied);
        }

        _tourniquetEndTime.Clear();
    }

    // ── 레이드 후 치료 화면(AfterRaidTreatmentService)에서 항목별로 호출 ─────────────
    // 파괴되지 않은 모든 부위를 최대 체력까지 회복한다. (파괴된 부위는 TraderReviveDestroyed로 따로 처리)
    public void TraderHealGeneral()
    {
        foreach (BodyPartHealth bp in _gameData.BodyParts.Values)
        {
            if (bp.IsDestroyed == true) continue;

            bp.Heal(bp.maxHp - bp.currentHp);
        }
    }

    // 부위의 출혈/골절 상태 하나를 제거한다. 출혈이 모두 사라지면 지혈대 상태와 타이머도 정리한다.
    public void TraderRemoveState(Define.BodyPart part, Define.BodyState state)
    {
        BodyPartHealth bp = _gameData.BodyParts[part];

        bp.RemoveState(state);

        bool stillBleeding = bp.HasState(Define.BodyState.LightBleed) || bp.HasState(Define.BodyState.HeavyBleed);

        if (stillBleeding == false)
        {
            bp.RemoveState(Define.BodyState.TourniquetApplied);
            _tourniquetEndTime.Remove(part);
        }
    }

    // 파괴된 부위를 최대 체력 페널티 없이 되살리고 최대 체력까지 회복한다.
    public void TraderReviveDestroyed(Define.BodyPart part)
    {
        BodyPartHealth bp = _gameData.BodyParts[part];

        if (bp.IsDestroyed == false) return;

        bp.SurgeryRevive(0f);
        bp.Heal(bp.maxHp - bp.currentHp);
    }

    float _stateTickTimer = 0f;

    public bool UpdateBodyStates(float deltaTime)
    {
        _stateTickTimer += deltaTime;
        if (_stateTickTimer < 1f) return IsDead;
        _stateTickTimer = 0f;

        foreach (var bp in _gameData.BodyParts.Values)
        {
            if (bp.IsDestroyed) continue;

            if (bp.HasState(Define.BodyState.HeavyBleed))
                bp.TakeDamage(4);
            else if (bp.HasState(Define.BodyState.LightBleed))
                bp.TakeDamage(1);
        }

        if (_tourniquetEndTime.Count > 0)
        {
            List<Define.BodyPart> expired = null;
            foreach (var kv in _tourniquetEndTime)
            {
                if (Time.time < kv.Value) continue;
                (expired ??= new List<Define.BodyPart>()).Add(kv.Key);
            }
            if (expired != null)
            {
                foreach (var part in expired)
                {
                    _gameData.BodyParts[part].RemoveState(Define.BodyState.TourniquetApplied);
                    _tourniquetEndTime.Remove(part);
                }
            }
        }

        return IsDead;
    }
}