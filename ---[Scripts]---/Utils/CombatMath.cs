using UnityEngine;
using Random = UnityEngine.Random;

/*
 * File: CombatMath.cs
 * Desc : 전투 관련 수학 계산 유틸리티 클래스.
 * - 사거리 기반 관통력 감쇠 계산
 * - 방어구와 관통 확률을 고려한 최종 데미지 산출
 * 주의: UnityEngine의 <see cref="Mathf"/> 및 <see cref="Random"/>에 의존합니다.
 */
public static class CombatMath
{
    //감쇠가 적용되지않는 사거리(기본은 15m)
    const float NoFalloffRange = 15f;

    //NoFalloffRange 이후 1m당 감소되는 관통력 비율
    const float FalloffPerMeter = 0.4f;


    /// <summary>
    /// 주어진 거리(미터)에 따라 적용할 관통력 감쇠량을 계산합니다.
    /// </summary>
    /// <param name="distance">발사체와 목표 간 거리(미터)</param>
    /// <returns>감쇠량(음수가 될 수 없으며, NoFalloffRange 이내면 0)</returns>
    public static float CalculatePenetrationFalloff(float distance)
    {
        if (distance <= NoFalloffRange) return 0f;

        // 초과 거리당 고정 비율로 감쇠
        return (distance - NoFalloffRange) * FalloffPerMeter;
    }

    // 방어구가 없을 때 사용하는 기본 둔기(비관통) 피해 전달률 (0 ~ 1)
    const float DefaultBluntThroughput = 0.15f;

    /// <summary>
    /// 최종 데미지 계산 (기본 둔기 전달률 사용).
    /// 거리 기반 관통 감쇠와 방어구 판정이 적용됩니다.
    /// </summary>
    /// <param name="rawDamage">무기 원시 데미지</param>
    /// <param name="penetration">무기의 관통 값(정수)</param>
    /// <param name="armorClass">피격 대상의 방어 등급(실수). 내부 계산에서 10배로 환산하여 사용됨.</param>
    /// <param name="distance">사거리(미터)</param>
    /// <param name="isPenetrated">출력값: 관통 여부(true면 관통)</param>
    /// <returns>적용된 최종 데미지(정수)</returns>
    public static int ResolveDamage(int rawDamage, int penetration, float armorClass, float distance, out bool isPenetrated)
        => ResolveDamage(rawDamage, penetration, armorClass, distance, DefaultBluntThroughput, out isPenetrated);


    /// <summary>
    /// 최종 데미지 계산 (아이템별 둔기 전달률 사용).
    /// - 관통 판정: 유효 관통력과 방어 등급(armorClass * 10)을 비교하여 확률 산정
    /// - 비관통 시: 둔기 전달률(bluntThroughput)만큼 데미지 적용
    /// - 관통 시에도 방어구에 의한 흡수(absorb)가 있어 일부 에너지 손실
    /// </summary>
    /// <param name="rawDamage">무기 원시 데미지</param>
    /// <param name="penetration">무기의 관통 값(정수)</param>
    /// <param name="armorClass">피격 대상의 방어 등급(실수). 내부적으로 10배로 환산하여 비교에 사용</param>
    /// <param name="distance">사거리(미터)</param>
    /// <param name="bluntThroughput">비관통(둔기) 시 전달되는 데미지 비율 (0..1)</param>
    /// <param name="isPenetrated">출력값: 관통 여부(true면 관통)</param>
    /// <returns>적용된 최종 데미지(정수)</returns>
    public static int ResolveDamage(int rawDamage, int penetration, float armorClass, float distance,
        float bluntThroughput, out bool isPenetrated)
    {
        isPenetrated = true;

        if (armorClass <= 0) return rawDamage;

        // 사거리로 인해 감소된 실제 관통력 (음수가 되지 않도록 보정)
        float effectivePenetration = Mathf.Max(0f, penetration - CalculatePenetrationFalloff(distance));

        // 내부 비교를 위해 방어 등급은 10배 스케일로 사용
        float factor = effectivePenetration - (armorClass * 10);

        // 기본 성공 확률 50%를 기준으로 factor에 비례해 가감, 0..1 범위로 클램프
        float penetrateChance = Mathf.Clamp01(0.5f + (factor * 0.05f));

        // UnityEngine.Random.value 를 사용해 관통 여부 결정
        isPenetrated = Random.value < penetrateChance;

        if (!isPenetrated)
        {
            // 비관통 시: 소재/아이템에 정의된 둔기 전달률만큼만 데미지 적용 (0..1로 클램프)
            float blunt = Mathf.Clamp01(bluntThroughput);
            return Mathf.RoundToInt(rawDamage * blunt);
        }

        // 관통 성공이라도 방어구가 일부를 흡수.(방어구 흡수율은 방어구 등급에 따라 0~30%까지)
        float absorb = Mathf.Clamp(armorClass * 0.05f, 0f, 0.3f);


        return Mathf.RoundToInt(rawDamage * (1f - absorb));
    }
}