using System;



/*
 * 모든 장비 아이템의 부모
 */

[Serializable]
public class EquipmentData : ItemData
{
    public void EquipmentClone(EquipmentData equip)
    {
        // 지금은 옮길 EquipmentData 전용 필드가 없다 (공통 필드는 ItemData.AddItemValue<T>()가 처리).
        // 나중에 EquipmentData에만 있는 필드가 생기면 여기서 복사하면 된다.
    }
}