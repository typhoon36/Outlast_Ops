using System.Collections.Generic;
using UnityEngine;



public class HealthService
{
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

            if (leftLeg.HasState(Define.BodyState.Fracture)) mod *= 0.65f;
            if (rightLeg.HasState(Define.BodyState.Fracture)) mod *= 0.65f;
            if (leftLeg.IsDestroyed) mod *= 0.5f;
            if (rightLeg.IsDestroyed) mod *= 0.5f;
            return mod;
        }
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
    public bool OnAttacked(DamageInfo info, int armorClass = 0)
    {
        BodyPartHealth bp = _gameData.BodyParts[info.hitPart];


        int finalDamage = info.amount;
        if (info.penetration < armorClass)
            finalDamage = Mathf.Max(1, info.amount - (armorClass - info.penetration) * 5);


        int overflow = Mathf.Max(0, finalDamage - bp.currentHp);
        bp.TakeDamage(finalDamage);

        if (overflow > 0)
            SpreadOverflow(info.hitPart, overflow);

        return IsDead;
    }


    //맞은 부위의 체력이 0이 되면, 그 피해를 다른 부위로 분산시키는 메서드
    void SpreadOverflow(Define.BodyPart from, int overflow)
    {
        Define.BodyPart target = from switch
        {
            Define.BodyPart.LeftArm or Define.BodyPart.RightArm => Define.BodyPart.Thorax,
            Define.BodyPart.LeftLeg or Define.BodyPart.RightLeg => Define.BodyPart.Stomach,
            Define.BodyPart.Stomach => Define.BodyPart.Thorax,
            _ => Define.BodyPart.Thorax,
        };

        // 만약 분산 대상이 공격받은 부위와 같지 않다면, 분산 피해를 적용
        if (target != from)
        {
            int spread = Mathf.RoundToInt(overflow * 0.5f);
            _gameData.BodyParts[target].TakeDamage(spread);
        }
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

        return IsDead;
    }
}