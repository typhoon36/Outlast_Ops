using System;
using System.Collections.Generic;
using UnityEngine;

/*
 * 몬스터 마스터 데이터를 파싱하고 보관합니다.
 */
public sealed class MonsterDataLoader
{
    /// <summary>
    /// 몬스터 프리팹 목록입니다.
    /// </summary>
    public Dictionary<int, GameObject> Monsters { get; private set; }

    /// <summary>
    /// 몬스터 이름 풀 목록입니다.
    /// </summary>
    public Dictionary<int, string[]> MonsterNamePool { get; private set; }

    /// <summary>
    /// 몬스터 이름 목록입니다.
    /// </summary>
    public Dictionary<int, string> MonsterName { get; private set; }

    /// <summary>
    /// 몬스터 진영 타입 목록입니다.
    /// </summary>
    public Dictionary<int, Define.MonsterType> MonsterFactionType
    { get; private set; }

    /// <summary>
    /// 몬스터 최대 체력 목록입니다.
    /// </summary>
    public Dictionary<int, int> MonsterMaxHp { get; private set; }

    /// <summary>
    /// 몬스터 공격력 목록입니다.
    /// </summary>
    public Dictionary<int, int> MonsterAttack { get; private set; }

    /// <summary>
    /// 몬스터 이동 속도 목록입니다.
    /// </summary>
    public Dictionary<int, float> MonsterSpeed { get; private set; }

    /// <summary>
    /// 몬스터 드롭 경험치 목록입니다.
    /// </summary>
    public Dictionary<int, int> MonsterDropExp { get; private set; }

    /// <summary>
    /// 몬스터 드롭 골드 목록입니다.
    /// </summary>
    public Dictionary<int, int> MonsterDropGold { get; private set; }

    /// <summary>
    /// 몬스터 드롭 테이블 ID 목록입니다.
    /// </summary>
    public Dictionary<int, int> MonsterDropItemId { get; private set; }

    /// <summary>
    /// 몬스터 데이터를 초기화합니다.
    /// </summary>
    public MonsterDataLoader() => Reset();

    /// <summary>
    /// 모든 몬스터 데이터를 초기화합니다.
    /// </summary>
    public void Reset()
    {
        Monsters = new Dictionary<int, GameObject>();
        MonsterNamePool = new Dictionary<int, string[]>();
        MonsterName = new Dictionary<int, string>();
        MonsterFactionType = new Dictionary<int, Define.MonsterType>();
        MonsterMaxHp = new Dictionary<int, int>();
        MonsterAttack = new Dictionary<int, int>();
        MonsterSpeed = new Dictionary<int, float>();
        MonsterDropExp = new Dictionary<int, int>();
        MonsterDropGold = new Dictionary<int, int>();
        MonsterDropItemId = new Dictionary<int, int>();
    }

    /// <summary>
    /// 몬스터 시트를 처리합니다.
    /// </summary>
    public bool TryLoad(string dataNumber, string data)
    {
        if (dataNumber != Define.MonsterNumber) return false;

        LoadMonsters(data);
        return true;
    }

    /// <summary>
    /// 몬스터 시트를 파싱합니다.
    /// </summary>
    void LoadMonsters(string data)
    {
        List<string> lines = CsvParser.SplitLines(data);

        for (int rowIndex = 1; rowIndex < lines.Count; rowIndex++)
        {
            //try-catch문으로 안전하게 처리
            try
            {
                string[] row = CsvParser.ParseLine(lines[rowIndex]);

                if (row.Length == 0 || string.IsNullOrEmpty(row[0]))
                {
                    continue;
                }

                int id = CsvValueParser.ParseInt(row[0]);

                if (row.Length > 1 && string.IsNullOrEmpty(row[1]) == false)
                {
                    MonsterName[id] = row[1];
                }

                if (row.Length > 2 && string.IsNullOrEmpty(row[2]) == false)
                {
                    MonsterFactionType[id]
                        = (Define.MonsterType)CsvValueParser.ParseInt(row[2]);
                }

                if (row.Length > 3 && string.IsNullOrEmpty(row[3]) == false)
                {
                    MonsterMaxHp[id] = CsvValueParser.ParseInt(row[3]);
                }

                if (row.Length > 4 && string.IsNullOrEmpty(row[4]) == false)
                {
                    MonsterAttack[id] = CsvValueParser.ParseInt(row[4]);
                }

                if (row.Length > 5 && string.IsNullOrEmpty(row[5]) == false)
                {
                    MonsterSpeed[id] = CsvValueParser.ParseFloat(row[5]);
                }

                if (row.Length > 6 &&
                    string.IsNullOrEmpty(row[6]) == false)
                {
                    MonsterDropExp[id] = CsvValueParser.ParseInt(row[6]);
                }

                if (row.Length > 7 &&
                    string.IsNullOrEmpty(row[7]) == false)
                {
                    MonsterDropGold[id] =
                        CsvValueParser.ParseInt(row[7]);
                }

                if (row.Length > 8 &&
                    string.IsNullOrEmpty(row[8]) == false)
                {
                    MonsterDropItemId[id] =
                        CsvValueParser.ParseInt(row[8]);
                }

                if (row.Length > 9 &&
                    string.IsNullOrEmpty(row[9]) == false)
                {
                    GameObject monsterObject =
                        Managers.Resource.Load<GameObject>(
                            "Prefabs/Monster/" + row[9]);

                    if (monsterObject != null)
                        Monsters[id] = monsterObject;
                }

                if (row.Length > 10 && string.IsNullOrEmpty(row[10]) == false)
                {
                    string[] values = row[10].Split('|');
                    List<string> cleaned = new List<string>();

                    foreach (string value in values)
                    {
                        string name = value.Trim();

                        if (string.IsNullOrEmpty(name) == false)
                        {
                            cleaned.Add(name);
                        }
                    }

                    if (cleaned.Count > 0)
                    {
                        MonsterNamePool[id] = cleaned.ToArray();
                    }
                }

                if (row.Length > 11 && string.IsNullOrEmpty(row[11]) == false)
                {
                    string[] values = row[11].Split('|');
                    List<string> cleaned = new List<string>();

                    foreach (string value in values)
                    {
                        string weaponId = value.Trim();

                        if (string.IsNullOrEmpty(weaponId) == false)
                        {
                            cleaned.Add(weaponId);
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[MonsterDataLoader] row {rowIndex} 파싱 실패: {exception}");
            }
        }
    }
}