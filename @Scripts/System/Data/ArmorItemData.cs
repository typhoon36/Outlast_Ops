using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * File :   ArmorItemData.cs
 * Desc :   방어구 아이템 데이터
 *
 * NOTE: 타르코프처럼 armorClass/durability/maxDurability/weight/coveredParts는
 *       방어구가 갖고 있어야 한다. 같은 방어구라도 어떤 부위에 착용하느냐에 따라
 *       방어력/내구도/이동속도 등이 달라지는 게 핵심이라, ArmorItemData에서
 *       이 5개 필드를 갖도록 했다.
 *
 *       id/itemName/itemPrice 등 ItemData 공통 필드는 ItemClone()의
 *       AddItemValue<T>()가 채워주므로, 여기선 ArmorData 고유 필드만 복사한다
 *       (WeaponClone/AmmoClone과 동일한 패턴).
 */


[Serializable]
public class ArmorItemData : EquipmentData
{
    public Define.ArmorType armorType = Define.ArmorType.Unknown;
    public int armorClass = 0;     
    public int durability = 100;
    public int maxDurability = 100;
    public float weight = 0f;
    public List<Define.BodyPart> coveredParts = new List<Define.BodyPart>();

    public int moveSpeed = 0;

    [NonSerialized] public List<GameObject> charEquipment;  

    
    public ArmorItemData ArmorClone()
    {
        ArmorItemData armor = new ArmorItemData();

        (this as EquipmentData).EquipmentClone(armor);

        armor.armorType = this.armorType;
        armor.armorClass = this.armorClass;
        armor.durability = this.durability;
        armor.maxDurability = this.maxDurability;
        armor.weight = this.weight;
        armor.coveredParts = this.coveredParts;
        armor.moveSpeed = this.moveSpeed;

        armor.charEquipment = this.charEquipment;

        return armor;
    }
}