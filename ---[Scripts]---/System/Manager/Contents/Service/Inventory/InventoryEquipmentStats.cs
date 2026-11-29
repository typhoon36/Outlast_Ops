using UnityEngine;

/// <summary>
/// 장착 중인 방어구/무기에서 파생되는 수치(방어등급, 인체공학, 회전속도, 이동속도 보정, 내구도)를 담당한다.
/// - 장착 목록은 항상 GameData.CurrentArmor를 직접 읽는다. (스캐브 런 등에서 딕셔너리가 통째로 교체되기 때문)
/// </summary>
public class InventoryEquipmentStats
{
    readonly GameData _gameData;

    // 장착한 방어구의 이동속도 보정 합계(%). 음수가 감속이다.
    int _armorMoveSpeedPercent;

    public InventoryEquipmentStats(GameData gameData)
    {
        _gameData = gameData;
    }

    /// <summary>방어구 이동속도 보정 배율. -50%~+50%로 제한한다. 1.0 = 보정 없음.</summary>
    public float ArmorMoveSpeedMultiplier => Mathf.Clamp(1f + _armorMoveSpeedPercent / 100f, 0.5f, 1.5f);

    /// <summary>장착 중인 모든 방어구(파츠) 슬롯의 인체공학 페널티 합산.</summary>
    public int TotalArmorErgonomics
    {
        get
        {
            int total = 0;
            foreach (ArmorItemData armor in _gameData.CurrentArmor.Values)
            {
                if (armor.IsNull()) continue;
                total += armor.ergonomics;
            }
            return total;
        }
    }

    /// <summary>장착 중인 모든 방어구(파츠) 슬롯의 회전속도 페널티 합산.</summary>
    public int TotalArmorTurnSpeed
    {
        get
        {
            int total = 0;
            foreach (ArmorItemData armor in _gameData.CurrentArmor.Values)
            {
                if (armor.IsNull()) continue;
                total += armor.turnSpeed;
            }
            return total;
        }
    }

    /// <summary>
    /// 이 부위를 커버하는 방어구 중 "유효(내구도 스케일링된) 방어등급"이 가장 높은 값을 반환한다.
    /// 헬멧+안면보호구처럼 같은 부위를 2겹으로 커버해도 순회 순서와 무관하게 결과가 같고,
    /// 내구도가 닳으면 등급도 낮아진다. (PlayerHealth.GetArmorClassForPart()의 전투 판정 공식과 동일)
    /// </summary>
    public int GetArmorClass(Define.BodyPart part)
    {
        float maxEffectiveClass = 0f;

        foreach (ArmorItemData armor in _gameData.CurrentArmor.Values)
        {
            if (armor.IsNull()) continue;
            if (!armor.coveredParts.Contains(part) || armor.GetPartDurability(part) <= 0) continue;

            float durabilityRatio = armor.maxDurability > 0
                ? Mathf.Clamp01((float)armor.GetPartDurability(part) / armor.maxDurability)
                : 0f;
            float effectiveClass = armor.armorClass * durabilityRatio;
            if (effectiveClass > maxEffectiveClass) maxEffectiveClass = effectiveClass;
        }

        return Mathf.RoundToInt(maxEffectiveClass);
    }

    /// <summary>장착 중인 모든 방어구를 기준으로 이동속도 보정 합계를 처음부터 다시 계산한다.</summary>
    public void RefreshAllEquipment()
    {
        _armorMoveSpeedPercent = 0;

        for (Define.ArmorType i = 0; i < Define.ArmorType.MaxCount; i++)
        {
            if (_gameData.CurrentArmor.TryGetValue(i, out ArmorItemData armorData) == true)
                _armorMoveSpeedPercent += armorData.moveSpeed;
        }
    }

    /// <summary>방어구 1개를 장착/해제할 때 이동속도 보정 합계에 증감분만 반영한다.</summary>
    public void RefreshArmor(ArmorItemData armorItem, bool isEquipping)
    {
        if (armorItem.IsNull()) return;

        _armorMoveSpeedPercent += isEquipping ? armorItem.moveSpeed : -armorItem.moveSpeed;
    }

    /// <summary>피격 부위를 커버하는 방어구의 해당 부위 내구도를 소재 파괴율(destructibility)만큼 깎는다.</summary>
    public void DamageArmor(Define.BodyPart part, int amount)
    {
        foreach (ArmorItemData armor in _gameData.CurrentArmor.Values)
        {
            if (armor == null) continue;
            if (!armor.coveredParts.Contains(part)) continue;

            // 소재 파괴율(destructibility) 반영
            int scaledAmount = Mathf.CeilToInt(amount * Mathf.Max(0f, armor.destructibility));
            armor.DamagePart(part, scaledAmount); // 맞은 부위만 소모
        }
    }

    /// <summary>현재 장착 무기의 내구도를 소모한다. (0 미만으로 내려가지 않음)</summary>
    public void DamageWeaponDurability(int amount)
    {
        WeaponItemData weapon = _gameData.CurrentWeapon;
        if (weapon == null || weapon.IsNull() || weapon.durability <= 0) return;

        weapon.durability = Mathf.Max(0, weapon.durability - amount);
    }
}
