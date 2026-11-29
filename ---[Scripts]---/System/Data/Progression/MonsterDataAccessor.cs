using UnityEngine;

/// <summary>
/// 몬스터 마스터 데이터 조회를 담당합니다.
/// </summary>
public sealed class MonsterDataAccessor
{
    readonly MonsterDataLoader _loader;

    /// <summary>
    /// 몬스터 데이터 조회 객체를 생성합니다.
    /// </summary>
    /// <param name="loader">몬스터 데이터를 보관하는 Loader입니다.</param>
    public MonsterDataAccessor(MonsterDataLoader loader)
    {
        _loader = loader;
    }

    /// <summary>
    /// 몬스터 프리팹을 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="monsterObject">조회된 몬스터 프리팹입니다.</param>
    /// <returns>몬스터 프리팹이 존재하면 true를 반환합니다.</returns>
    public bool TryGetMonster(int monsterId, out GameObject monsterObject)
    {
        monsterObject = null;

        if (_loader == null || _loader.Monsters == null)
        {
            return false;
        }

        return _loader.Monsters.TryGetValue(monsterId, out monsterObject)
            && monsterObject != null;
    }

    /// <summary>
    /// 몬스터 이름을 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="name">조회된 몬스터 이름입니다.</param>
    /// <returns>이름이 존재하면 true를 반환합니다.</returns>
    public bool TryGetName(int monsterId, out string name)
    {
        name = null;

        if (_loader == null || _loader.MonsterName == null)
        {
            return false;
        }

        return _loader.MonsterName.TryGetValue(monsterId, out name) &&
            string.IsNullOrEmpty(name) == false;
    }

    /// <summary>
    /// 몬스터 이름 풀을 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="namePool">조회된 이름 풀입니다.</param>
    /// <returns>이름 풀이 존재하면 true를 반환합니다.</returns>
    public bool TryGetNamePool(
        int monsterId,
        out string[] namePool)
    {
        namePool = null;

        if (_loader == null ||
            _loader.MonsterNamePool == null)
        {
            return false;
        }

        return _loader.MonsterNamePool.TryGetValue(
            monsterId,
            out namePool) &&
            namePool != null &&
            namePool.Length > 0;
    }

    /// <summary>
    /// 몬스터 진영 타입을 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="monsterType">조회된 몬스터 타입입니다.</param>
    /// <returns>몬스터 타입이 존재하면 true를 반환합니다.</returns>
    public bool TryGetFactionType(
        int monsterId,
        out Define.MonsterType monsterType)
    {
        monsterType = default;

        if (_loader == null ||
            _loader.MonsterFactionType == null)
        {
            return false;
        }

        return _loader.MonsterFactionType.TryGetValue(
            monsterId,
            out monsterType);
    }

    /// <summary>
    /// 몬스터 최대 체력을 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="maxHp">조회된 최대 체력입니다.</param>
    /// <returns>최대 체력이 존재하면 true를 반환합니다.</returns>
    public bool TryGetMaxHp(int monsterId, out int maxHp)
    {
        maxHp = 0;

        if (_loader == null || _loader.MonsterMaxHp == null)
        {
            return false;
        }

        return _loader.MonsterMaxHp.TryGetValue(
            monsterId,
            out maxHp);
    }

    /// <summary>
    /// 몬스터 공격력을 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="attackDamage">조회된 공격력입니다.</param>
    /// <returns>공격력이 존재하면 true를 반환합니다.</returns>
    public bool TryGetAttack(
        int monsterId,
        out int attackDamage)
    {
        attackDamage = 0;

        if (_loader == null ||
            _loader.MonsterAttack == null)
        {
            return false;
        }

        return _loader.MonsterAttack.TryGetValue(
            monsterId,
            out attackDamage);
    }

    /// <summary>
    /// 몬스터 이동 속도를 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="moveSpeed">조회된 이동 속도입니다.</param>
    /// <returns>이동 속도가 존재하면 true를 반환합니다.</returns>
    public bool TryGetSpeed(
        int monsterId,
        out float moveSpeed)
    {
        moveSpeed = 0f;

        if (_loader == null ||
            _loader.MonsterSpeed == null)
        {
            return false;
        }

        return _loader.MonsterSpeed.TryGetValue(
            monsterId,
            out moveSpeed);
    }

    /// <summary>
    /// 몬스터 드롭 경험치를 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="dropExp">조회된 드롭 경험치입니다.</param>
    /// <returns>드롭 경험치가 존재하면 true를 반환합니다.</returns>
    public bool TryGetDropExp(
        int monsterId,
        out int dropExp)
    {
        dropExp = 0;

        if (_loader == null ||
            _loader.MonsterDropExp == null)
        {
            return false;
        }

        return _loader.MonsterDropExp.TryGetValue(
            monsterId,
            out dropExp);
    }

    /// <summary>
    /// 몬스터 드롭 골드를 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="dropGold">조회된 드롭 골드입니다.</param>
    /// <returns>드롭 골드가 존재하면 true를 반환합니다.</returns>
    public bool TryGetDropGold(
        int monsterId,
        out int dropGold)
    {
        dropGold = 0;

        if (_loader == null ||
            _loader.MonsterDropGold == null)
        {
            return false;
        }

        return _loader.MonsterDropGold.TryGetValue(
            monsterId,
            out dropGold);
    }

    /// <summary>
    /// 몬스터 드롭 테이블 ID를 조회합니다.
    /// </summary>
    /// <param name="monsterId">조회할 몬스터 ID입니다.</param>
    /// <param name="dropItemId">조회된 드롭 테이블 ID입니다.</param>
    /// <returns>드롭 테이블 ID가 존재하면 true를 반환합니다.</returns>
    public bool TryGetDropItemId(
        int monsterId,
        out int dropItemId)
    {
        dropItemId = 0;

        if (_loader == null ||
            _loader.MonsterDropItemId == null)
        {
            return false;
        }

        return _loader.MonsterDropItemId.TryGetValue(
            monsterId,
            out dropItemId);
    }
}