using Scripts.Contents.Controllers.Player.Weapon;
using Scripts.Controller.Player;
using UnityEngine;

/*
 * File : WeaponMagazineService.cs
 * Desc : 무기-탄창 연동 서비스. 무기에 탄창을 꽂고 빼는 인벤토리 UI 동작을 담당한다.
 *        무기 컨트롤러는 WeaponController.RefreshMagazineFromData()를 통해 데이터 변경을 반영한다.
 */
public static class WeaponMagazineService
{
    /// <summary>
    /// 드래그한 탄창을 무기에 꽂는다. 이미 꽂힌 탄창이 있으면 드래그한 탄창이 있던 자리로 돌려놓는다(교체).
    /// 돌려놓을 자리가 없으면 아무것도 바꾸지 않는다.
    /// </summary>
    public static bool TryAttach(WeaponItemData weapon, UI_GridItem magGridItem, UI_GridItem weaponGridItem)
    {
        if (weapon == null || magGridItem == null) return false;
        if (!(magGridItem.Item is MagazineItemData mag) || !weapon.CanAttachMag(mag)) return false;

        UI_GridContainer source = magGridItem.Container;
        if (source == null || !source._placed.TryGetValue(magGridItem, out Vector2Int pos)) return false;

        magGridItem.RestoreRotationForRemoval(); // 드래그 중 R키로 돌렸어도 점유 칸을 정확히 해제하기 위해
        bool rotated = magGridItem.IsRotated;

        MagazineItemData previous = weapon.AttachedMag;

        // 먼저 비워야 같은 자리에 이전 탄창이 들어갈 수 있다.
        source.RemoveItem(magGridItem);

        if (previous != null && !StoreNear(source, previous, pos))
        {
            source.AddItem(mag, pos.x, pos.y, rotated); // 롤백: 탄창을 원래 칸에 되돌린다
            Guide("교체할 탄창을 보관할 공간이 없습니다.");
            return false;
        }

        weapon.SetAttachedMag(mag);
        weaponGridItem?.RefreshUI();
        RefreshLiveWeapon(weapon);
        return true;
    }

    /// <summary>무기에서 탄창을 분리해 보관한다. preferred 그리드를 먼저 시도하고, 없으면 씬에 맞는 보관 그리드를 쓴다.</summary>
    public static bool TryDetach(WeaponItemData weapon, UI_GridContainer preferred, UI_GridItem weaponGridItem)
    {
        MagazineItemData mag = weapon?.AttachedMag;
        if (mag == null)
        {
            Guide("분리할 탄창이 없습니다.");
            return false;
        }

        bool stored = (preferred != null && preferred.TryAdd(mag))
            || (UI_InvenPopup.Instance != null && UI_InvenPopup.Instance.TryStoreToCarried(mag));

        if (!stored)
        {
            Guide("탄창을 보관할 공간이 없습니다.");
            return false;
        }

        weapon.SetAttachedMag(null);
        weaponGridItem?.RefreshUI();
        RefreshLiveWeapon(weapon);
        return true;
    }

    /// <summary>
    /// 레이드 중 손에 든 무기의 재장전이면 재장전 애니메이션을 먼저 재생하고, 끝난 뒤 apply를 실행한다.
    /// (apply가 null이면 인벤토리에서 탄창/탄약을 찾아 급탄하는 기본 재장전)
    /// 반환 true  = 라이브 무기로 처리됨(예약했거나, 지금은 불가해서 거부함) → 호출자는 즉시 처리하지 말 것.
    /// 반환 false = 플레이어/손에 든 무기가 아님(스태시 등) → 호출자가 즉시 처리.
    /// </summary>
    public static bool TryReloadWithAnimation(WeaponItemData weapon, System.Action apply, bool force)
    {
        GameObject playerObject = Managers.Game.GetPlayer();
        PlayerController player = playerObject != null ? playerObject.GetComponent<PlayerController>() : null;
        if (player == null || weapon == null) return false;

        WeaponController live = player.FindWeaponByItemId(weapon.id);
        if (live == null || !player.IsActiveWeapon(live)) return false;

        player.RequestReload(apply, force);
        return true;
    }

    // 같은 칸 -> 같은 그리드의 빈 칸 -> 씬에 맞는 보관 그리드 순서로 시도
    static bool StoreNear(UI_GridContainer container, MagazineItemData mag, Vector2Int pos)
    {
        return container.AddItem(mag, pos.x, pos.y)
            || container.TryAdd(mag)
            || (UI_InvenPopup.Instance != null && UI_InvenPopup.Instance.TryStoreToCarried(mag));
    }

    static void RefreshLiveWeapon(WeaponItemData weapon)
    {
        GameObject playerObject = Managers.Game.GetPlayer();
        PlayerController player = playerObject != null ? playerObject.GetComponent<PlayerController>() : null;
        if (player == null) return; // 스태시 씬 등 플레이어가 없으면 데이터만 바꾸면 된다

        player.FindWeaponByItemId(weapon.id)?.RefreshMagazineFromData();
    }

    static void Guide(string message)
    {
        Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, Color.red);
    }
}