/*
 * File :   IRepairable.cs
 * 상인 수리 대상이 될 수 있는 아이템 공통 인터페이스.
 * 수리하면 최대 내구도가 줄어든다
 */
public interface IRepairable
{
    bool NeedsRepair();
    int CurrentRepairValue();   // 방어구는 가장 낮은 파츠
    int MaxRepairValue();       // 현재 최대 내구도

    // 부분 수리: targetValue까지 수리
    int RepairCost(TraderData trader, int targetValue);
    void ApplyRepair(TraderData trader, int targetValue);

    // 전체 수리 (ShopPopup 등 기존 호출부용)
    int RepairCost(TraderData trader = null);
    void ApplyRepair(TraderData trader = null);
}