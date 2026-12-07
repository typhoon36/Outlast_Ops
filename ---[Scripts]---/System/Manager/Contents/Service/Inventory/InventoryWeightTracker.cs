using System;
using UnityEngine;

/// <summary>
/// 플레이어가 지닌 모든 아이템(그리드 + 장착 무기/방어구)의 총 무게를 계산하고 캐싱한다.
/// - 그리드에 아이템이 추가/제거되면 캐시를 무효화(dirty)하고, 다음 조회 때 한 번만 다시 계산한다.
/// - PlayerMotor가 매 프레임 조회하므로 캐시를 유지하는 것이 핵심이다.
/// </summary>
public class InventoryWeightTracker
{
    readonly GameData _gameData;

    // 전역 이벤트 구독 해제용으로 같은 델리게이트 인스턴스를 보관한다.
    readonly Action<ItemData, UI_GridContainer> _onItemAdded;
    readonly Action<ItemData> _onItemRemoved;

    float _cachedWeight;
    bool _isDirty = true;

    public InventoryWeightTracker(GameData gameData)
    {
        _gameData = gameData;

        _onItemAdded = (item, container) => MarkDirty();
        _onItemRemoved = item => MarkDirty();

        UI_GridContainer.OnItemAddedGlobal += _onItemAdded;
        UI_GridContainer.OnItemRemovedGlobal += _onItemRemoved;
    }

    /// <summary>전역 그리드 이벤트 구독을 해제한다. (GameManager가 서비스를 교체/종료할 때 호출)</summary>
    public void Dispose()
    {
        UI_GridContainer.OnItemAddedGlobal -= _onItemAdded;
        UI_GridContainer.OnItemRemovedGlobal -= _onItemRemoved;
    }

    /// <summary>무게 캐시를 무효화한다. 다음 GetTotalCarryWeight() 호출 때 다시 계산된다.</summary>
    public void MarkDirty() => _isDirty = true;

    /// <summary>
    /// 인벤토리 + 장착 아이템의 총 무게를 반환한다. (스태미나/이동속도 페널티 계산용)
    /// </summary>
    public float GetTotalCarryWeight()
    {
        if (!_isDirty) return _cachedWeight;

        float total = SumGridItemWeight() + SumEquippedWeight();

        _cachedWeight = total;
        _isDirty = false;
        return total;
    }

    // 무게는 "몸에 지닌" 그리드(주머니/조끼/배낭/보안 컨테이너)만 센다.
    // PlayerCarriedContainers에는 상점이 스태시 그리드를 등록해 두기 때문에(탄약/열쇠 검색용) 그대로 쓰면
    // 스태시 아이템 무게가 합산된다. 인벤토리 팝업이 있으면 그 휴대 그리드만 사용한다.
    static System.Collections.Generic.IEnumerable<UI_GridContainer> GetCarriedGrids()
    {
        UI_InvenPopup inven = UI_InvenPopup.Instance;
        if (inven != null) return inven.GetRaidCarriedGrids();

        return UI_GridContainer.PlayerCarriedContainers;
    }

    /// <summary>플레이어가 들고 있는 모든 그리드(주머니/조끼/배낭 등)의 아이템 무게 합.</summary>
    float SumGridItemWeight()
    {
        float total = 0f;

        // 파괴된 그리드(fake null)와 중복 등록된 그리드는 건너뛴다. (같은 아이템이 두 번 합산되는 것 방지)
        var seen = new System.Collections.Generic.HashSet<UI_GridContainer>();
        foreach (UI_GridContainer container in GetCarriedGrids())
        {
            if (container == null || !seen.Add(container)) continue;

            foreach (UI_GridItem gi in container.GetPlacedItems())
            {
                ItemData item = gi.Item;
                if (item == null) continue;

                int stackCount = (item is AmmoItemData ammo) ? ammo.itemCount : 1;
                total += item.weight * stackCount;

                // 탄창 자체 무게(빈 탄창 기준)에 더해, 안에 장전된 탄약의 무게도 합산해야 한다.
                // 안 그러면 꽉 찬 탄창이나 빈 탄창이나 인컴브런스가 동일하게 계산되는 오류가 생김.
                if (item is MagazineItemData mag && mag.currentAmmoCount > 0 && mag.loadedAmmoId > 0)
                {
                    if (Managers.Data.CallItem(mag.loadedAmmoId) is AmmoItemData loadedAmmoData)
                        total += loadedAmmoData.weight * mag.currentAmmoCount;
                }
            }
        }

        return total;
    }

    /// <summary>장착 중인 무기(주/보조/권총)와 방어구의 무게 합.</summary>
    float SumEquippedWeight()
    {
        float total = 0f;

        if (_gameData.CurrentWeapon != null) total += _gameData.CurrentWeapon.weight;
        if (_gameData.SecondaryWeapon != null) total += _gameData.SecondaryWeapon.weight;

        if (_gameData.PistolWeapon != null && !_gameData.PistolWeapon.IsNull())
            total += _gameData.PistolWeapon.weight;

        foreach (ArmorItemData armor in _gameData.CurrentArmor.Values)
        {
            if (armor != null) total += armor.weight;
        }

        return total;
    }
}