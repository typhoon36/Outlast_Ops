using System;
using System.Collections.Generic;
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
    /// 탄약/탄창을 찾을 그리드 목록.
    /// 레이드 중에는 주머니·조끼(리그)·배낭·시큐어 컨테이너를 항상 포함한다(인벤토리가 닫혀 있어도).
    /// 스태시 등 그 외에는 기존처럼 IsCarriedByPlayer로 등록된 그리드를 쓴다. 루팅 패널은 아직 내 물건이 아니므로 제외.
    /// </summary>
    static List<UI_GridContainer> Sources()
    {
        var list = new List<UI_GridContainer>();

        if (MissionManager.State == RaidState.InRaid)
        {
            UI_InvenPopup inven = UI_InvenPopup.Instance;
            if (inven != null)
            {
                foreach (UI_GridContainer g in inven.GetRaidCarriedGrids())
                    if (g != null && !list.Contains(g)) list.Add(g);
            }
        }

        foreach (UI_GridContainer g in UI_GridContainer.PlayerCarriedContainers)
            if (g != null && !g.IsLootSource && !list.Contains(g)) list.Add(g);

        return list;
    }

    /// <summary>구경이 맞는 탄약이 하나라도 있는지 (꺼내지 않고 확인).</summary>
    public bool HasAmmo(string caliber)
    {
        foreach (UI_GridContainer container in Sources())
            if (FindAmmoStack(container, caliber) != null) return true;

        return false;
    }

    /// <summary>
    /// 탄창에 탄약을 채운다. 인벤토리에서 amount만큼 차감하고 탄창에 로드한다.
    /// </summary>
    /// <returns>실제로 장전된 탄약 수</returns>
    public int LoadMagazine(MagazineItemData mag, string ammoCaliber, int amount)
    {
        if (mag == null || string.IsNullOrEmpty(ammoCaliber) || amount <= 0) return 0;

        int totalLoaded = 0;

        foreach (UI_GridContainer container in Sources())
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

    // 구경 + 호환 무기(CompatibleWeaponIds)가 모두 맞는 비어있지 않은 탄창인지. weaponId<=0이면 호환 검사 생략.
    static bool IsUsableMag(ItemData i, string caliber, int weaponId)
        => i is MagazineItemData m && m.caliber == caliber && !m.IsEmpty
           && (weaponId <= 0 || m.IsCompatibleWith(weaponId));

    /// <summary>
    /// 인벤토리에서 구경이 맞고 잔탄이 가장 많은 탄창을 찾아 그리드에서 꺼내 반환한다.
    /// </summary>
    public MagazineItemData FindReloadableMagazine(string weaponCaliber, int weaponId = 0)
    {
        MagazineItemData best = null;
        UI_GridItem bestSlot = null;

        foreach (UI_GridContainer container in Sources())
        {
            UI_GridItem gi = container.FindItemByPrdicate(i =>
                IsUsableMag(i, weaponCaliber, weaponId));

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
    public bool HasReloadableMagazine(string weaponCaliber, int weaponId = 0)
    {
        foreach (UI_GridContainer container in Sources())
        {
            if (container.FindItemByPrdicate(i => IsUsableMag(i, weaponCaliber, weaponId)) != null)
                return true;
        }

        return false;
    }

    /// <summary>분리한 탄창을 첫 번째로 자리가 나는 그리드(First-Fit)에 되돌린다.</summary>
    /// <returns>배치에 성공하면 true</returns>
    public bool ReturnMagazineToInventory(MagazineItemData mag)
    {
        if (mag == null) return false;

        foreach (UI_GridContainer container in Sources())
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

        foreach (UI_GridContainer container in Sources())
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