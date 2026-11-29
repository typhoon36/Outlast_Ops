using System;
using UnityEngine;


/*
 *  탄약 아이템 데이터
 *
 *       NOTE: damage/penetration/armorDamage/bleedChance는 무기가 아니라 탄약이 갖고 있어야 한다. 
 *       같은 총이라도 어떤 탄을 넣었느냐에 따라 관통력/피해가 완전히 달라지는 게 핵심
 *
 *       id/itemName/itemPrice 등 ItemData 공통 필드는 ItemClone()의
 *       AddItemValue<T>()가 채워주므로, 여기선 AmmoData 고유 필드만 복사한다
 *       (WeaponClone/ArmorClone과 동일한 패턴).
 */

[Serializable]
public class AmmoItemData : ItemData
{
    public string caliber;
    public int damage = 0;
    public int penetration = 0;
    public int armorDamage = 0;
    public float bleedChance = 0f;
    public float heavyBleedChance = 0f;

    [NonSerialized] public GameObject charEquipment;

    public AmmoItemData AmmoClone()
    {
        AmmoItemData ammo = new AmmoItemData();

        ammo.caliber = this.caliber;
        ammo.damage = this.damage;
        ammo.penetration = this.penetration;
        ammo.armorDamage = this.armorDamage;
        ammo.bleedChance = this.bleedChance;
        ammo.heavyBleedChance = this.heavyBleedChance;
        ammo.itemCount = this.itemCount;
        ammo.charEquipment = this.charEquipment;

        return ammo;
    }
}
