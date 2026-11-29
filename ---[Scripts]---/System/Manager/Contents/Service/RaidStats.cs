using System.Collections.Generic;

/*
 * File : RaidStats.cs
 * Desc : 레이드 결과 통계(킬/경험치/피해량 등)와 경과 시간에 접근하는 정적 창구.
 * 
 * [Memo]
 * 실제 데이터와 시계는 Managers.Game.Raid.Record(RaidRecord) 한 곳에만 있고,
 * 이 클래스는 기존 호출처가 그대로 쓰도록 그쪽으로 위임만 한다.
 * (이전에는 RaidStats와 RaidRecord가 같은 값을 각자 따로 들고 있어서 초기화와 시계가 어긋날 수 있었다.)
 * 기록 가능 여부(레이드 중인지)는 RaidRecord가 판단한다.
 */
public static class RaidStats
{
    static RaidRecord Record => Managers.Game.Raid.Record;
    public static int KillCount => Record.KillCount;
    public static int ExpGained => Record.ExpGained;
    public static int GoldGained => Record.GoldGained;

    // 전투/건강/파밍 통계
    public static int DamageDealt => Record.DamageDealt;       // 몬스터에게 입힌 누적 피해량
    public static int DamageTaken => Record.DamageTaken;       // 플레이어가 받은 누적 피해량
    public static int AmmoFired => Record.AmmoFired;           // 발사한 총알 수
    public static int BleedEvents => Record.BleedEvents;       // 출혈(경상+중상) 발생 횟수
    public static int FractureEvents => Record.FractureEvents; // 골절 발생 횟수
    public static float DistanceTraveled => Record.DistanceTraveled; // 이동 거리(m)

    // 레이드 종료 화면 2페이지(킬 목록 테이블)용 - 한 번의 처치를 한 줄로 기록.
    public static IReadOnlyList<RaidRecord.KillRecord> Kills => Record.Kills;

    // 레이드 시작(배치 로딩 제외) 이후 경과 시간(초)
    public static float ElapsedTime => Record.ElapsedTime;

    // 이번 레이드에서 아직 안 쓰인 몬스터 이름을 우선으로 뽑는다.
    public static string PickUnusedName(string[] pool) => Record.PickUnusedName(pool);

    // location/targetName/faction/weaponName: 레이드 종료 2페이지 테이블용 상세 기록.
    // hpText는 알 수 없는 값이면 "?"로 넘기면 된다(레퍼런스 스샷도 대부분 "?" 처리).
    public static void AddKill(string location, string targetName, string hpText, string faction, string weaponName)
        => Record.AddKill(location, targetName, hpText, faction, weaponName);

    public static void AddExp(int amount) => Record.AddExp(amount);
    public static void AddGold(int amount) => Record.AddGold(amount);
    public static void AddDamageDealt(int amount) => Record.AddDamageDealt(amount);
    public static void AddDamageTaken(int amount) => Record.AddDamageTaken(amount);
    public static void AddAmmoFired() => Record.AddAmmoFired();
    public static void AddBleedEvent() => Record.AddBleedEvent();
    public static void AddFractureEvent() => Record.AddFractureEvent();
    public static void AddDistance(float meters) => Record.AddDistance(meters);
}
