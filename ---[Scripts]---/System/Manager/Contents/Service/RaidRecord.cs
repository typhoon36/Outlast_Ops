using UnityEngine;
using System.Collections.Generic;
using System;
using Random = UnityEngine.Random;

/*
 * 레이드 결과 화면(UI_RaidDeathPopup)용 통계 집계. 
 */
public class RaidRecord
{
    // 킬수, 획득 경험치, 획득 골드
    public int KillCount { get; set; }
    public int ExpGained { get; set; }
    public int GoldGained { get; set; }

    // 전투/건강/파밍 통계
    public int DamageDealt { get; set; }
    public int DamageTaken { get; set; }
    public int AmmoFired { get; set; } 
    public int BleedEvents { get; set; }
    public int FractureEvents { get; set; }
    public float DistanceTraveled { get; set; }

    public struct KillRecord
    {
        public string location;
        public float raidTime;
        public string targetName;
        public string statusText;
        public string faction;
        public string weaponName;
    }

    readonly Func<bool> _canRecord; // 레이드 중인지 여부(Func로 쓴 이유는 의존성을 줄이기 위해서)

    public RaidRecord(Func<bool> canRecord) => _canRecord = canRecord ?? (() => true);


    public List<KillRecord> Kills { get; } = new List<KillRecord>();

    float _startTime;
    public float ElapsedTime => Mathf.Max(0f, Time.time - _startTime);

    // 이번 레이드에서 이미 사용된 몬스터 이름 집합.
    readonly HashSet<string> _usedNames = new HashSet<string>();

    // 배치 로딩이 끝나 맵 씬이 활성화된 시점에 시계만 다시 시작한다(통계는 유지).
    public void RestartClock() => _startTime = Time.time;

    public void Reset()
    {
        KillCount = 0;
        ExpGained = 0;
        GoldGained = 0;
        DamageDealt = 0;
        DamageTaken = 0;
        AmmoFired = 0;
        BleedEvents = 0;
        FractureEvents = 0;
        DistanceTraveled = 0f;
        _startTime = Time.time;
        _usedNames.Clear();
        Kills.Clear();
    }

    // 이름 풀에서 이번 레이드에 아직 안 쓰인 이름을 우선으로 뽑는다.
    public string PickUnusedName(string[] pool)
    {
        if (pool == null || pool.Length == 0) return null;

        List<string> candidates = new List<string>(pool.Length);
        foreach (string name in pool)
        {
            if (!_usedNames.Contains(name))
                candidates.Add(name);
        }

        string picked = candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : pool[Random.Range(0, pool.Length)];

        _usedNames.Add(picked);
        return picked;
    }

    // 레이드 종료 2페이지 테이블용 상세 기록.
    public void AddKill(string location, string targetName, string hpText, string faction, string weaponName)
    {
        if (!_canRecord()) return;
        KillCount++;

        Kills.Add(new KillRecord
        {
            location = location,
            raidTime = ElapsedTime,
            targetName = targetName,
            statusText = hpText,
            faction = faction,
            weaponName = weaponName,
        });
    }

    public void AddExp(int amount)
    {
        if (!_canRecord()) return;
        ExpGained += amount;
    }

    public void AddGold(int amount)
    {
        if (!_canRecord()) return;
        GoldGained += amount;
    }

    public void AddDamageDealt(int amount)
    {
        if (!_canRecord() || amount <= 0) return;
        DamageDealt += amount;
    }

    public void AddDamageTaken(int amount)
    {
        if (!_canRecord() || amount <= 0) return;
        DamageTaken += amount;
    }

    public void AddAmmoFired()
    {
        if (!_canRecord()) return;
        AmmoFired++;
    }

    public void AddBleedEvent()
    {
        if (!_canRecord()) return;
        BleedEvents++;
    }

    public void AddFractureEvent()
    {
        if (!_canRecord()) return;
        FractureEvents++;
    }

    public void AddDistance(float meters)
    {
        if (!_canRecord() || meters <= 0f) return;
        DistanceTraveled += meters;
    }
}