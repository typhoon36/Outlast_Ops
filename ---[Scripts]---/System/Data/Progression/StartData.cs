/// <summary>
/// 게임 시작 시 적용되는 기본 데이터입니다.
/// </summary>
public sealed class StartData
{
    /// <summary>
    /// 시작 데이터 ID입니다.
    /// </summary>
    public int Id { get; }

    /// <summary>
    /// 시작 시 필요한 전체 경험치입니다.
    /// </summary>
    public int totalExp { get; }

    /// <summary>
    /// 시작 경험치입니다.
    /// </summary>
    public int exp { get; }

    /// <summary>
    /// 시작 레벨입니다.
    /// </summary>
    public int level { get; }

    /// <summary>
    /// 시작 최대 체력입니다.
    /// </summary>
    public int maxHp { get; }

    /// <summary>
    /// 시작 최대 허기 수치입니다.
    /// </summary>
    public int maxHunger { get; }

    /// <summary>
    /// 시작 최대 갈증 수치입니다.
    /// </summary>
    public int maxThirst { get; }

    /// <summary>
    /// 시작 이동 속도입니다.
    /// </summary>
    public int moveSpeed { get; }

    /// <summary>
    /// 시작 근력 수치입니다.
    /// </summary>
    public int strength { get; }

    /// <summary>
    /// 시작 골드 수량입니다.
    /// </summary>
    public int gold { get; }

    /// <summary>
    /// 시작 TetherCoin 수량입니다.
    /// </summary>
    public int startEUR { get; }

    /// <summary>
    /// 시작 ChronoChip 수량입니다.
    /// </summary>
    public int startUSD { get; }

    /// <summary>
    /// 시작 기본 데이터를 생성합니다.
    /// </summary>
    /// <param name="id">시작 데이터 ID입니다.</param>
    /// <param name="totalExp">시작 전체 경험치입니다.</param>
    /// <param name="exp">시작 경험치입니다.</param>
    /// <param name="level">시작 레벨입니다.</param>
    /// <param name="maxHp">시작 최대 체력입니다.</param>
    /// <param name="maxHunger">시작 최대 허기 수치입니다.</param>
    /// <param name="maxThirst">시작 최대 갈증 수치입니다.</param>
    /// <param name="moveSpeed">시작 이동 속도입니다.</param>
    /// <param name="strength">시작 근력 수치입니다.</param>
    /// <param name="gold">시작 RUB 수량입니다.</param>
    /// <param name="startEUR">시작 TetherCoin 수량입니다.</param>
    /// <param name="startUSD">시작 ChronoChip 수량입니다.</param>
    public StartData(int id, int totalExp, int exp, int level,
        int maxHp, int maxHunger, int maxThirst,
        int moveSpeed, int strength, int gold,
        int startEUR, int startUSD)
    {
        Id = id;
        this.totalExp = totalExp;
        this.exp = exp;
        this.level = level;
        this.maxHp = maxHp;
        this.maxHunger = maxHunger;
        this.maxThirst = maxThirst;
        this.moveSpeed = moveSpeed;
        this.strength = strength;
        this.gold = gold;
        this.startEUR = startEUR;
        this.startUSD = startUSD;
    }
}