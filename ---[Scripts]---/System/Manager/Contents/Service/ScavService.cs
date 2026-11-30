using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/*
/// 스캐브 전용 장비와 쿨다운을 관리합니다.
/// </summary>
/// <remarks>
/// 스캐브 장비는 PMC 장비와 분리된 임시 장비입니다.
/// 스캐브 레이드 시작 시 PMC 장비를 백업하고 랜덤 장비를 장착하며,
/// 레이드 종료 시 기존 PMC 장비를 복구합니다.
*/
[Serializable]
public class ScavService
{
    /// <summary>
    /// 스캐브 레이드 종료 후 기본 쿨다운 시간입니다.
    /// </summary>
    public const float DEFAULT_COOLDOWN_SEC = 900f;

    /// <summary>
    /// 쿨다운 종료 시각입니다.
    /// </summary>
    long _cooldownEndTicks;

    /// <summary>
    /// 스캐브 레이드 시작 전 PMC 무기 백업 데이터입니다.
    /// </summary>
    WeaponItemData _backupWeapon;

    /// <summary>
    /// 스캐브 레이드 시작 전 PMC 방어구 백업 데이터입니다.
    /// </summary>
    Dictionary<Define.ArmorType, ArmorItemData> _backupArmor;

    /// <summary>
    /// PMC 장비 백업 여부입니다.
    /// </summary>
    bool _hasBackup;

    /// <summary>
    /// 추첨에 성공했는지 여부입니다. (데이터 미로드 상태의 빈 결과가 캐시되는 것을 막는다)
    /// </summary>
    bool _rolledOk;

    /// <summary>
    /// 맵 선택 화면에서 미리 추첨한 스캐브 무기입니다. 레이드 시작 시 그대로 지급됩니다.
    /// </summary>
    WeaponItemData _pendingWeapon;

    /// <summary>
    /// 맵 선택 화면에서 미리 추첨한 스캐브 방어구입니다. 레이드 시작 시 그대로 지급됩니다.
    /// </summary>
    Dictionary<Define.ArmorType, ArmorItemData> _pendingArmor;

    /// <summary>
    /// 스캐브 서비스를 생성합니다.
    /// </summary>
    /// <param name="savedCooldownEndTicks">
    /// 저장된 쿨다운 종료 시각입니다.
    /// </param>
    public ScavService(long savedCooldownEndTicks)
    {
        _cooldownEndTicks = savedCooldownEndTicks;
    }

    /// <summary>
    /// 쿨다운 종료 시각을 반환합니다.
    /// </summary>
    public long CooldownEndTicks
    {
        get
        {
            return _cooldownEndTicks;
        }
    }

    // 현재 스캐브 레이드에 입장할 수 있는지
    public bool IsAvailable
    {
        get
        {
            // UTC기준으로 계산
            return DateTime.UtcNow.Ticks >= _cooldownEndTicks;
        }
    }

    public float RemainingCooldownSec
    {
        get
        {
            long remain =
                _cooldownEndTicks -
                DateTime.UtcNow.Ticks;

            return remain <= 0
                ? 0f
                : (float)TimeSpan
                    .FromTicks(remain)
                    .TotalSeconds;
        }
    }

    /// <summary>
    /// 맵 선택 화면 미리보기용 스캐브 방어구입니다.
    /// 한 번 추첨하면 레이드를 시작할 때까지 같은 결과를 반환합니다.
    /// (보여준 장비 == 실제 지급 장비, 재진입 리롤 방지)
    /// </summary>
    public Dictionary<Define.ArmorType, ArmorItemData> PreviewArmor
    {
        get
        {
            EnsureRolled();
            return _pendingArmor;
        }
    }

    /// <summary>
    /// 아직 추첨하지 않았다면 스캐브 무기/방어구를 한 번 추첨합니다.
    /// </summary>
    void EnsureRolled()
    {
        // 이미 성공적으로 추첨했다면 그대로 사용한다.
        if (_pendingArmor != null && _rolledOk)
        {
            return;
        }

        _pendingWeapon =
            RollRandomWeapon();

        _pendingArmor =
            new Dictionary<Define.ArmorType, ArmorItemData>();

        bool anyRolled = false;

        foreach (Define.ArmorType type in
                 Enum.GetValues(typeof(Define.ArmorType)))
        {
            if (type == Define.ArmorType.Unknown ||
                type == Define.ArmorType.MaxCount)
            {
                continue;
            }

            ArmorItemData rolled = RollRandomArmor(type);

            if (rolled != null)
            {
                _pendingArmor[type] = rolled;
                anyRolled = true;
            }
        }

        // 아이템 데이터가 아직 없으면 결과를 확정하지 않는다. (다음 호출 때 다시 추첨)
        _rolledOk = anyRolled;

        if (anyRolled == false)
        {
            Debug.LogWarning("[ScavService] 방어구 추첨 실패: 아이템 데이터가 로드되지 않았습니다.");
        }
    }

    /// <summary>
    /// 스캐브 레이드를 시작합니다.
    /// PMC 장비를 백업하고 (미리 추첨된) 랜덤 스캐브 장비를 장착합니다.
    /// </summary>
    public void BeginScavRaid()
    {
        _backupWeapon =
            Managers.Game.CurrentWeapon;

        _backupArmor =
            new Dictionary<Define.ArmorType, ArmorItemData>(
                Managers.Game.CurrentArmor);

        _hasBackup = true;

        EnsureRolled();

        Managers.Game.CurrentWeapon = _pendingWeapon;

        Managers.Game.CurrentArmor = _pendingArmor;

        // 다음 스캐브 런은 새로 추첨한다.
        _pendingWeapon = null;
        _pendingArmor = null;
        _rolledOk = false;
    }

    /// <summary>
    /// 스캐브 레이드를 종료합니다.
    /// PMC 장비를 복구하고 쿨다운을 시작합니다.
    /// </summary>
    public void EndScavRaid()
    {
        if (_hasBackup)
        {
            Managers.Game.CurrentWeapon = _backupWeapon;

            Managers.Game.CurrentArmor = _backupArmor;

            _hasBackup = false;
            _backupWeapon = null;
            _backupArmor = null;
        }

        float reputationFactor = Mathf.Lerp(1.3f, 0.7f, RepRatio);

        _cooldownEndTicks
            = DateTime.UtcNow.AddSeconds(DEFAULT_COOLDOWN_SEC * reputationFactor).Ticks;
    }

    /// <summary>
    /// Fence 평판을 0~1 범위로 변환한 값입니다.
    /// </summary>
    static float RepRatio
    {
        get
        {
            return GameManager.GetFenceRepRatio();
        }
    }

    /// <summary>
    /// 아이템 데이터에서 무기 하나를 무작위로 선택합니다.
    /// </summary>
    /// <returns>
    /// 복제된 무기 데이터입니다.
    /// 선택할 무기가 없으면 null입니다.
    /// </returns>
    WeaponItemData RollRandomWeapon()
    {
        List<WeaponItemData> pool =
            Managers.Data.GetAllItems().OfType<WeaponItemData>().ToList();

        if (pool.Count == 0) return null;

        pool = ApplyKarmaGearFilter(pool);

        WeaponItemData picked = pool[Random.Range(0, pool.Count)];

        return picked.ItemClone() as WeaponItemData;
    }

    /// <summary>
    /// 지정한 방어구 타입에서 방어구 하나를 무작위로 선택합니다.
    /// </summary>
    /// <param name="type">선택할 방어구 타입입니다.</param>
    /// <returns>
    /// 복제된 방어구 데이터입니다.
    /// 선택할 방어구가 없으면 null입니다.
    /// </returns>
    ArmorItemData RollRandomArmor(
        Define.ArmorType type)
    {
        List<ArmorItemData> pool =
            Managers.Data.GetAllItems().OfType<ArmorItemData>()
                .Where(armor => armor.armorType == type).ToList();

        if (pool.Count == 0) return null;

        pool = ApplyKarmaGearFilter(pool);

        ArmorItemData picked = pool[Random.Range(0, pool.Count)];

        return picked.ItemClone() as ArmorItemData;
    }

    /// <summary>
    /// 카르마에 따라 장비 선택 범위를 제한합니다.
    /// </summary>
    /// <typeparam name="T">아이템 데이터 타입입니다.</typeparam>
    /// <param name="pool">필터링할 장비 목록입니다.</param>
    /// <returns>카르마가 반영된 장비 목록입니다.</returns>
    static List<T> ApplyKarmaGearFilter<T>(List<T> pool) where T : ItemData
    {
        if (pool == null || pool.Count <= 1) return pool;

        List<T> sorted = pool.OrderBy(item => item.itemPrice).ToList();

        int allowedCount =
            Mathf.Clamp(Mathf.CeilToInt
            (sorted.Count * Mathf.Lerp(0.35f, 1f, RepRatio)), 1, sorted.Count);

        return sorted.Take(allowedCount).ToList();
    }
}