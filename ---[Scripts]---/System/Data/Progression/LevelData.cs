/// <summary>
/// 레벨별 경험치 마스터 데이터입니다.
/// </summary>
public sealed class LevelData
{
    /// <summary>
    /// 레벨 번호입니다.
    /// </summary>
    public int level
    {
        get;
    }

    /// <summary>
    /// 해당 레벨에 필요한 누적 경험치입니다.
    /// </summary>
    public int totalExp { get; }

    /// <summary>
    /// 레벨 데이터를 생성합니다.
    /// </summary>
    /// <param name="level">레벨 번호입니다.</param>
    /// <param name="totalExp">누적 경험치입니다.</param>
    public LevelData(int level, int totalExp)
    {
        this.level = level;

        this.totalExp = totalExp;
    }
}