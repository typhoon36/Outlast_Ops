using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    public int CurrentHP => Managers.Game.TotalHp;

    public void TakeDamage(DamageInfo info)
    {
        if (Managers.Game.IsDead) return;

        int armorClass = GetArmorClassForPart(info.hitPart);

        Managers.Game.OnAttacked(info, armorClass);

        // 출혈 굴림
        if (Random.value < info.heavyBleedChance)
            Managers.Game.GetPart(info.hitPart).AddState(Define.BodyState.HeavyBleed);
        else if (Random.value < info.bleedChance)
            Managers.Game.GetPart(info.hitPart).AddState(Define.BodyState.LightBleed);

        // 골절 굴림 (다리/팔 + 큰 데미지)
        bool isLimb =
            info.hitPart == Define.BodyPart.LeftArm ||
            info.hitPart == Define.BodyPart.RightArm ||
            info.hitPart == Define.BodyPart.LeftLeg ||
            info.hitPart == Define.BodyPart.RightLeg;
        if (isLimb && info.amount >= 40 && Random.value < 0.25f)
            Managers.Game.GetPart(info.hitPart).AddState(Define.BodyState.Fracture);

        // 방어구 내구도 차감 (Step 10에서 구현)
        
    }

    public void OnDeath() => Managers.Game.OnDead();

     int GetArmorClassForPart(Define.BodyPart part)
    {
        int maxClass = 0;
        foreach (var armor in Managers.Game.CurrentArmor.Values)
        {
            if (armor == null) continue;
            if (armor.coveredParts.Contains(part) && armor.durability > 0)
                maxClass = Mathf.Max(maxClass, armor.armorClass);
        }
        return maxClass;
    }
}
