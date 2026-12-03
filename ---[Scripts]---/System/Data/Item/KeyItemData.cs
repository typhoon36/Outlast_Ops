using System;
using UnityEngine;

/*
 * File : KeyItemData.cs
 * Desc : 열쇠 아이템 데이터. 열 수 있는 문 ID(targetDoorId)와 남은 사용 횟수를 가진다.
 */
[Serializable]
public class KeyItemData : ItemData
{
    [Header("Key Info")]
    public string targetDoorId; // 이 열쇠가 열 수 있는 문의 ID
    public int maxUses = 1;     // 최대 사용 가능 횟수 (1이면 1회용)
    public int currentUses;     // 현재 남은 횟수

    public KeyItemData()
    {
        itemType = Define.ItemType.Key;
    }

    public virtual void Setup()
    {
        currentUses = maxUses;
    }

    // 열쇠 사용 (true: 사용 성공, false: 횟수 소진 등으로 실패)
    public bool TryUseKey()
    {
        if (currentUses > 0)
        {
            currentUses--;
            return true;
        }
        return false;
    }

    // 아이템 인스턴스 복제용
    public KeyItemData KeyClone()
    {
        KeyItemData clone = new KeyItemData();
        clone.targetDoorId = this.targetDoorId;
        clone.maxUses = this.maxUses;
        clone.currentUses = this.currentUses;
        return clone;
    }
}
