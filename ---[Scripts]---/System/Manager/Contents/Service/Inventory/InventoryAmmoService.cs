using System;
using UnityEngine;

/// <summary>
/// 인벤토리 그리드 안의 탄약/탄창을 다루는 기능(탄창 장전, 재장전용 탄창 탐색, 탄창 반납, 탄약 소모)을 담당한다.
/// - 탐색 대상은 플레이어가 지닌 모든 그리드(UI_GridContainer.PlayerCarriedContainers)이다.
/// </summary>
public class InventoryAmmoService
{
    // 탄약 스택이 줄어도 그리드 Add/Remove 이벤트가 뜨지 않는 경우가 있어, 무게 캐시 무효화를 직접 요청할 때 쓴다.
    readonly Action _markWeightDirty;

    public InventoryAmmoService(Action markWeightDirty)
    {
        _markWeightDirty = markWeightDirty;
    }

    /// <summary>
    /// 탄창에 탄약을 채운다. 인벤토리에서 amount만큼 차감하고 탄창에 로드한다.
    /// </summary>
    /// <returns>실제로 장전된 탄약 수</returns>
    public int LoadMagazine(MagazineItemData mag, string ammoCaliber, int amount)
    {
        if (mag == null || string.IsNullOrEmpty(ammoCaliber) || amount <= 0) return 0;

        int totalLoaded = 0;

        foreach (UI_GridContainer container in UI_GridContainer.PlayerCarriedContainers)
        {
            if (totalLoaded >= amount || mag.IsFull) break;

            UI_GridItem gi = FindAmmoStack(container, ammoCaliber);
            if (gi == null) continue;

            AmmoItemData stack = gi.Item as AmmoItemData;
            int loaded = mag.LoadAmmo(stack, amount - totalLoaded);
            if (loaded <= 0) continue;

            stack.itemCount -= loaded;
            totalLoaded += loaded;

            if (stack.itemCount <= 0) container.RemoveItem(gi); // OnItemRemovedGlobal이 알아서 무게 캐시를 무효화한다.
            else gi.RefreshUI();
        }

        // 탄약이 소모된 스택이 그리드에 남아있는 경우(위 else 분기)엔 Add/Remove 이벤트가 안 뜨므로,
        // 여기서 직접 무게 캐시를 무효화해야 한다 - 안 하면 탄창에 탄을 채워도 무게 증가가 갱신되지 않음.
        if (totalLoaded > 0) _markWeightDirty();

        return totalLoaded;
    }

    /// <summary>
    /// 인벤토리에서 구경이 맞고 잔탄이 가장 많은 탄창을 찾아 그리드에서 꺼내 반환한다.
    /// </summary>
    public MagazineItemData FindReloadableMagazine(string weaponCaliber)
    {
        MagazineItemData best = null;
        UI_GridItem bestSlot = null;

        foreach (UI_GridContainer container in UI_GridContainer.PlayerCarriedContainers)
        {
            UI_GridItem gi = container.FindItemByPrdicate(i =>
                i is MagazineItemData m && m.caliber == weaponCaliber && !m.IsEmpty);

            if (gi == null) continue;

            MagazineItemData candidate = gi.Item as MagazineItemData;
            if (best == null || candidate.currentAmmoCount > best.currentAmmoCount)
            {
                best = candidate;
                bestSlot = gi;
            }
        }

        if (bestSlot != null) bestSlot.Container.RemoveItem(bestSlot);
        return best;
    }

    /// <summary>
    /// 재장전에 쓸 수 있는 탄창이 있는지만 확인한다. (FindReloadableMagazine과 달리 그리드에서 꺼내지 않는다)
    /// </summary>
    public bool HasReloadableMagazine(string weaponCaliber)
    {
        foreach (UI_GridContainer container in UI_GridContainer.PlayerCarriedContainers)
        {
            if (container.FindItemByPrdicate(i => i is MagazineItemData m && m.caliber == weaponCaliber && !m.IsEmpty) != null)
                return true;
        }

        return false;
    }

    /// <summary>분리한 탄창을 첫 번째로 자리가 나는 그리드(First-Fit)에 되돌린다.</summary>
    /// <returns>배치에 성공하면 true</returns>
    public bool ReturnMagazineToInventory(MagazineItemData mag)
    {
        if (mag == null) return false;

        foreach (UI_GridContainer container in UI_GridContainer.PlayerCarriedContainers)
        {
            if (container.TryAdd(mag)) return true;
        }

        return false;
    }

    /// <summary>
    /// 구경이 맞는 탄약을 최대 amount만큼 인벤토리에서 꺼내 복제본으로 반환한다. 맞는 탄이 없으면 null.
    /// (현재 외부 호출처 없음)
    /// </summary>
    public AmmoItemData ConsumeAmmo(string caliber, int amount)
    {
        if (string.IsNullOrEmpty(caliber) || amount < 0) return null;

        foreach (UI_GridContainer container in UI_GridContainer.PlayerCarriedContainers)
        {
            UI_GridItem gi = FindAmmoStack(container, caliber);
            if (gi == null) continue;

            AmmoItemData stack = gi.Item as AmmoItemData;
            int take = Mathf.Min(amount, stack.itemCount);
            stack.itemCount -= take;

            AmmoItemData result = stack.AmmoClone();
            result.itemCount = take;

            if (stack.itemCount <= 0) container.RemoveItem(gi);
            else gi.RefreshUI();

            return result;
        }

        return null; // 맞는 구경의 탄이 없음
    }

    /// <summary>해당 그리드에서 구경이 같고 수량이 남아있는 탄약 스택 슬롯을 찾는다.</summary>
    static UI_GridItem FindAmmoStack(UI_GridContainer container, string caliber)
    {
        return container.FindItemByPrdicate(i => i is AmmoItemData a && a.caliber == caliber && a.itemCount > 0);
    }
}
