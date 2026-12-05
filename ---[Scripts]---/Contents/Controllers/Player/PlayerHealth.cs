using UnityEngine;

/*
 * 플레이어 체력
 */
public class PlayerHealth : MonoBehaviour, IDamageable
{
    const int FRACTURE_MIN_DAMAGE = 40;
    const float FRACTURE_BASE_CHANCE = 0.25f;

    public int CurrentHP => Managers.Game.TotalHp;

    // 마지막 피격 시각(Time.time). 탈출 카운트다운 취소 판정에 사용.
    public static float LastHitTime { get; set; } = -999f;

    public void TakeDamage(DamageInfo info)
    {
        if (Managers.Game.IsDead || Managers.Game.IsPlayerDown) return;

        LastHitTime = Time.time;

        float effectiveArmorClass = GetArmorClassForPart(info.hitPart, out float bluntThroughput);
        if (HasArmorEquipped(info.hitPart)) Managers.Game.DamageArmor(info.hitPart, info.armorDamage);

        Managers.Game.OnAttacked(info, effectiveArmorClass, bluntThroughput);
        RaidStats.AddDamageTaken(info.amount);

        float bleedMultiplier = Managers.Game.Stats.BleedChanceMultiplier;

        if (Random.value < info.heavyBleedChance * bleedMultiplier)
        {
            Managers.Game.GetPart(info.hitPart).AddState(Define.BodyState.HeavyBleed);
            RaidStats.AddBleedEvent();
        }
        else if (Random.value < info.bleedChance * bleedMultiplier)
        {
            Managers.Game.GetPart(info.hitPart).AddState(Define.BodyState.LightBleed);
            RaidStats.AddBleedEvent();
        }

        // 골절 굴림 (다리/팔 + 큰 데미지)
        bool isLimb = info.hitPart == Define.BodyPart.LeftArm || info.hitPart == Define.BodyPart.RightArm ||
            info.hitPart == Define.BodyPart.LeftLeg || info.hitPart == Define.BodyPart.RightLeg;

        if (isLimb && info.amount >= FRACTURE_MIN_DAMAGE && Random.value < FRACTURE_BASE_CHANCE * Managers.Game.Stats.FractureChanceMultiplier)
        {
            Managers.Game.GetPart(info.hitPart).AddState(Define.BodyState.Fracture);
            RaidStats.AddFractureEvent();
        }

    }

    public void OnDeath() { }


    /// <summary>
    /// 내구도 비율(durability/maxDurability)만큼 방어등급을 선형으로 깎아서 반환한다.
    /// </summary>
    /// <param name="part"></param>
    /// <param name="bluntThroughput"></param>
    /// <returns></returns>
    float GetArmorClassForPart(Define.BodyPart part, out float bluntThroughput)
    {
        float maxEffectiveClass = 0f;
        bluntThroughput = 0.15f;

        foreach (var armor in Managers.Game.CurrentArmor.Values)
        {
            if (armor == null) continue;
            if (!armor.coveredParts.Contains(part) || armor.GetPartDurability(part) <= 0) continue;

            float durabilityRatio = armor.maxDurability > 0 ? Mathf.Clamp01((float)armor.GetPartDurability(part) / armor.maxDurability) : 0f;

            float effectiveClass = armor.armorClass * durabilityRatio;

            if (effectiveClass >= maxEffectiveClass)
            {
                maxEffectiveClass = effectiveClass;
                bluntThroughput = armor.bluntThroughput;
            }
        }
        return maxEffectiveClass;
    }

    bool HasArmorEquipped(Define.BodyPart part)
    {
        // 내구도가 남아있는 방어구가 해당 부위를 커버하고 있는지 확인
        foreach (var armor in Managers.Game.CurrentArmor.Values)
        {
            if (armor.IsNull() == true) continue;

            if (armor.coveredParts.Contains(part) && armor.GetPartDurability(part) > 0 && armor.armorClass > 0)
            {
                return true;
            }
        }

        return false;
    }
}