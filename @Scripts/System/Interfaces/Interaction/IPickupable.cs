using UnityEngine;

/// <summary>
/// 상호작용 가능한 객체를 나타내는 인터페이스. 
/// 구현체는 GetItemData 호출을 통해 아이템 데이터를 제공하고, 
/// OnPickup 호출을 통해 아이템이 픽업될 때의 동작을 정의한다.
/// </summary>


public interface IPickupable
{
    ItemData GetItemData();
    void OnPickup(GameObject picker);
}