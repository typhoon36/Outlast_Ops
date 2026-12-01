using System;

/*
 * 종합정보 탭(Ref: Info.png)용 영구 누적 통계.
 * RaidStats(레이드 1회성, static)와 역할이 다르다: RaidStats는 "이번 판", 이 클래스는 "지금까지 전부".
 * GameData에 인스턴스로 물려서 세이브에 같이 저장된다.
 *
 * 레이드 종료 사유 4종(생존/도주/KIA/MIA/중도포기 — 실제로는 5개 카운터, "도주"는 "생존"의 부분집합):
 *   - 생존(Survived)   : MissionManager.OnExtractSuccess() 도달 + 이번 레이드 킬 1회 이상
 *   - 도주(RanThrough) : MissionManager.OnExtractSuccess() 도달 + 이번 레이드 킬 0회 (교전 없이 빠져나감)
 *   - KIA              : MissionManager.OnPlayerDown(isTimeout: false) — 몬스터/기타 요인으로 사망
 *   - MIA              : MissionManager.OnPlayerDown(isTimeout: true) — 레이드 제한시간 초과로 강제 사망 처리
 *   - 중도포기(Abandoned) : MissionManager.OnAbandonRaid() — 플레이어가 탈출/사망 없이 스스로 레이드 이탈
 * (RaidCount = 위 5개 카운터의 합. 별도로 안 더해도 되게 RecordRaidEnd()에서 항상 같이 증가시킨다.)
 */
[Serializable]
public class LifetimeStats
{
    public enum RaidOutcome
    {
        Survived,
        RanThrough,
        Kia,
        Mia,
        Abandoned,
    }

    public int RaidCount;
    public int SurvivedCount;
    public int RanThroughCount;
    public int KiaCount;
    public int MiaCount;
    public int AbandonedCount;

    public float TotalPlaytimeSec; // 레이드 경과 시간(RaidStats.ElapsedTime) 누적. 스태시/메뉴 체류 시간은 미포함.

    public float SurvivedPlaytimeSec; // 생존/도주로 끝난 레이드의 경과 시간 누적 (평균 생존 시간 계산용)
    public int CurrentSurvivalStreak; // 현재 연속 생존 횟수
    public int MaxSurvivalStreak;     // 최다 연속 생존 횟수


    // DateTime은 JsonUtility가 못 직렬화해서 Ticks(long)로 저장 - 표시할 때 new DateTime(ticks)로 복원.
    public long CharacterCreatedTicks;
    public long LastPlayedTicks;

    public int KillCount; // 라이프타임 총 사살 수 (K/D 계산용)

    // 전투/건강/파밍 누적 통계 (RaidStats의 이번 레이드 값을 레이드 종료 시 여기로 흡수)
    public long TotalDamageDealt;
    public long TotalDamageTaken;
    public long TotalAmmoFired;
    public int TotalBleedEvents;
    public int TotalFractureEvents;
    public float TotalDistanceTraveled; // 미터 단위

    // 종합정보(InfoPanel) 표시용 누적 통계 - 해당 행동이 일어나는 지점에서 직접 더한다.
    public long TotalHealed;         // 의료품(메디킷)으로 회복한 체력 합계
    public long TotalFoodConsumed;   // 섭취한 음식량 합계(허기 회복 기준)
    public long TotalWaterConsumed;  // 섭취한 음료량 합계(갈증 회복 기준)
    public int TotalMedicalUsed;     // 사용한 의약품 횟수(붕대/지혈대/부목/메디킷/진통제/수술킷/스팀)
    public long TotalArmorAbsorbed;  // 방어구가 막아낸 피해량 합계
    public long TotalLootedExp;      // 아이템 획득(루팅)으로 얻은 경험치 합계

    public void RecordRaidEnd(RaidOutcome outcome, float raidElapsedSec, int raidKillCount)
    {
        RaidCount++;
        TotalPlaytimeSec += raidElapsedSec;
        KillCount += raidKillCount;

        switch (outcome)
        {
            case RaidOutcome.Survived:
                SurvivedCount++;
                RegisterSurvival(raidElapsedSec);
                break;
            case RaidOutcome.RanThrough:
                RanThroughCount++;
                RegisterSurvival(raidElapsedSec); // 도주도 "죽지 않고 나감" → 생존 취급(SurvivalRate와 동일 기준)
                break;
            case RaidOutcome.Kia:
                KiaCount++;
                CurrentSurvivalStreak = 0;
                break;
            case RaidOutcome.Mia:
                MiaCount++;
                CurrentSurvivalStreak = 0;
                break;
            case RaidOutcome.Abandoned:
                AbandonedCount++; // 중도포기는 연속 기록을 끊지 않음(죽은 게 아니므로 K/D 기준과 동일)
                break;
        }
    }

    // 전투/건강/파밍 통계는 RaidStats(이번 레이드 한정)에서 레이드 종료 시점에 한 번 흡수한다.
    // RecordRaidEnd()와 항상 같은 호출 지점(MissionManager)에서 함께 불러야 한다.
    public void AbsorbRaidStats()
    {
        TotalDamageDealt += RaidStats.DamageDealt;
        TotalDamageTaken += RaidStats.DamageTaken;
        TotalAmmoFired += RaidStats.AmmoFired;
        TotalBleedEvents += RaidStats.BleedEvents;
        TotalFractureEvents += RaidStats.FractureEvents;
        TotalDistanceTraveled += RaidStats.DistanceTraveled;
    }

    // 생존율 = (생존 + 도주) / 전체 레이드. 도주도 "죽지 않고 나갔다"는 의미라 생존에 포함.
    public float SurvivalRate => RaidCount > 0 ? (SurvivedCount + RanThroughCount) / (float)RaidCount : 0f;

    // K/D = 총 사살 / 총 사망(KIA+MIA). 중도포기는 "죽은 것"이 아니므로 분모에서 제외.
    public float KillDeathRatio
    {
        get
        {
            int deaths = KiaCount + MiaCount;
            return deaths > 0 ? KillCount / (float)deaths : KillCount;
        }
    }



    public void EnsureCreatedTimestamp()
    {
        if (CharacterCreatedTicks == 0)
            CharacterCreatedTicks = DateTime.Now.Ticks;
    }

    public void TouchLastPlayed()
    {
        LastPlayedTicks = DateTime.Now.Ticks;
    }

    void RegisterSurvival(float raidElapsedSec)
    {
        SurvivedPlaytimeSec += raidElapsedSec;
        CurrentSurvivalStreak++;
        if (CurrentSurvivalStreak > MaxSurvivalStreak)
            MaxSurvivalStreak = CurrentSurvivalStreak;
    }

    // 평균 생존 시간(초) = 생존+도주한 레이드들의 평균 경과 시간. 해당 레이드가 없으면 0.
    public float AverageSurvivalTimeSec
    {
        get
        {
            int survivedRaids = SurvivedCount + RanThroughCount;
            return survivedRaids > 0 ? SurvivedPlaytimeSec / survivedRaids : 0f;
        }
    }
}