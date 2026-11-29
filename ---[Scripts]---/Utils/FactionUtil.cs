/*
 * File : FactionUtil.cs
 * Desc : MonsterType <-> Faction 매핑 및 진영 간 적대 관계 판정을 한 곳에서 관리.
 * 
 * [Memo]
 * - 추후 서로 적대적인 적들도 추가 예정.
 * 예시 : 좀비(A) <-> 생존자(B) <-> 중립(C)
 */
public static class FactionUtil
{
    public static Define.Faction ToFaction(Define.MonsterType type) => Define.Faction.Netural;

    /// 두 진영이 서로 적대적인지 판정
    public static bool IsHostile(Define.Faction a, Define.Faction b) => a != b;
}