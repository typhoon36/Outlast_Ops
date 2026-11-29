/*
 * 시체가 "장착"하고 있어 수색 없이 즉시 노출되는 개별 아이템(주무기1/2, 권총, 칼) 1개를 표현.
 * LootContainer(수색이 필요한 조끼/주머니/배낭)와는 성격이 달라서 별도 클래스로 분리했다.
 */
public class LootEquipSlotData
{
    public string SlotLabel;
    public ItemData Item;
    public System.Action OnPicked; // UI에서 실제로 집어갔을 때 원본(몬스터 등) 데이터 정리용

    public LootEquipSlotData(string slotLabel, ItemData item, System.Action onPicked = null)
    {
        SlotLabel = slotLabel;
        Item = item;
        OnPicked = onPicked;
    }
}