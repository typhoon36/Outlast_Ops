using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using Scripts.Contents.Controllers.Monster;



public class DataManager
{
    const string URL = "https://docs.google.com/spreadsheets/d/1I7u1f7YLJqOOs64nFAcMCHi13i6ftMJWezchUslbjPg/export?format=csv&gid=";

    public bool isData = false;

    public StartData Start { get;  set; }
    public Dictionary<int, LevelData> Level { get;  set; }
    public Dictionary<int, SkillData> Skill { get;  set; }
    public Dictionary<int, ItemData> Item { get;  set; }
    public Dictionary<int, List<DropItemData>> DropItem { get;  set; }
    public Dictionary<int, GameObject> Monster { get;  set; }
    public Dictionary<int, List<int>> Shop { get;  set; }
    public Dictionary<int, QuestData> Quest { get;  set; }
    public Dictionary<int, TalkData> Talk { get;  set; }
    public Dictionary<int, List<SkinnedData>> Skinned { get;  set; }



    public ItemData CallItem(int itemId)
    {
        if (Item.ContainsKey(itemId) == false)
        {
            Debug.Log("CallItem Failed : " + itemId);
            return null;
        }

        return Item[itemId].ItemClone();
    }

    public void Init()
    {
        Item = new Dictionary<int, ItemData>();
        // Try load centralized settings asset
        DataLoadSettings settings = Resources.Load<DataLoadSettings>("DataLoadSettings");
        if (settings != null)
        {
            ConfigureLoad(settings.maxAttempts, settings.timeoutSeconds, settings.backoffSeconds);
        }
    }


    // 로드해야 할 시트 전체 목록. 순서는 의미 없음 - 전부 병렬로 돈다.
     static readonly string[] AllSheetIds = new string[]
    {
        Define.StartNumber, Define.LevelNumber, Define.SkillNumber, Define.UseItemNumber,
        Define.WeaponItemNumber, Define.ArmorItemNumber, Define.AmmoItemNumber,
        Define.DropItemNumber, Define.MonsterNumber, Define.ShopNumber,
        Define.TalkNumber, Define.QuestNumber,
    };

    public bool IsLoaded { get;  set; }

    // Load configuration (can be tuned at runtime if needed)
     int _maxAttempts = 2;
     int _timeoutSeconds = 12;
     float _baseBackoffSeconds = 1.0f;

    public void ConfigureLoad(int maxAttempts, int timeoutSeconds, float baseBackoffSeconds)
    {
        _maxAttempts = Mathf.Max(1, maxAttempts);
        _timeoutSeconds = Mathf.Max(1, timeoutSeconds);
        _baseBackoffSeconds = Mathf.Max(0f, baseBackoffSeconds);
    }

    // 11개 코루틴을 그냥 던지고 안 기다리던 예전 방식 대신, 전부 끝날 때까지
    // 이 IEnumerator 자체가 안 끝난다. DataManager는 순수 C# 클래스라
    // StartCoroutine이 없어서, 서브 코루틴들을 직접 MoveNext()로 펌핑하며
    // 완료를 추적한다 - 여전히 병렬로 도는 건 동일하고(각 UnityWebRequest는
    // 자기 스텝에서만 대기), "끝난 걸 안다"는 보장이 추가된 것.
    //
    // 네트워크 실패 시: 마지막으로 성공했던 응답을 로컬에 캐시해뒀다가 대신 쓴다.
    // 그래도 없으면 그 시트만 실패 목록에 넣고 나머지는 계속 진행한다
    // (시트 하나 때문에 게임 전체가 못 뜨는 것보단 낫다).
    // onComplete: called with list of failed sheet ids when finished (may be empty)
    // overallTimeoutSeconds: if >0, maximum seconds to wait before aborting remaining loads
    // onProgress: optional callback(progress 0..1)
    public IEnumerator LoadAll(System.Action<List<string>> onComplete, float overallTimeoutSeconds = 0f, System.Action<float> onProgress = null)
    {
        List<string> failedSheets = new List<string>();
        List<IEnumerator> routines = new List<IEnumerator>();
        List<string> sheetIds = new List<string>(AllSheetIds);
        HashSet<string> completedSheets = new HashSet<string>();

        for (int i = 0; i < sheetIds.Count; i++)
            routines.Add(RequestOne(sheetIds[i], failedSheets, completedSheets));

        float startTime = Time.realtimeSinceStartup;
        bool anyRunning = true;
        while (anyRunning)
        {
            anyRunning = false;
            for (int i = 0; i < routines.Count; i++)
            {
                IEnumerator routine = routines[i];
                if (routine == null) continue;
                if (routine.MoveNext())
                    anyRunning = true;
            }

            // progress callback
            onProgress?.Invoke((float)completedSheets.Count / (float)sheetIds.Count);

            // overall timeout check
            if (overallTimeoutSeconds > 0f && (Time.realtimeSinceStartup - startTime) >= overallTimeoutSeconds)
            {
                // mark remaining as failed
                foreach (string id in sheetIds)
                {
                    if (!completedSheets.Contains(id) && !failedSheets.Contains(id))
                        failedSheets.Add(id);
                }
                Debug.LogWarning($"[DataManager] LoadAll 전체 타임아웃({overallTimeoutSeconds}s) 발생 - 미완료 시트를 실패 목록에 추가합니다.");
                break;
            }

            yield return null;
        }

        IsLoaded = true;
        isData = true;

        if (failedSheets.Count > 0)
            Debug.LogWarning($"[DataManager] 로드 실패한 시트: {string.Join(", ", failedSheets)}");

        onComplete?.Invoke(failedSheets);
    }

     IEnumerator RequestOne(string dataNumber, List<string> failedSheets, HashSet<string> completedSheets)
    {
        string data = null;
        bool succeeded = false;

        for (int attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            using (UnityWebRequest www = UnityWebRequest.Get(URL + dataNumber))
            {
#if UNITY_2020_1_OR_NEWER
                www.timeout = _timeoutSeconds;
#endif
                yield return www.SendWebRequest();

                bool ok;
#if UNITY_2020_1_OR_NEWER
                ok = www.result == UnityWebRequest.Result.Success;
#else
                ok = !(www.isNetworkError || www.isHttpError);
#endif

                if (ok)
                {
                    data = www.downloadHandler.text;
                    SaveCachedCsv(dataNumber, data);
                    succeeded = true;
                    break;
                }
                else
                {
                    Debug.LogWarning($"[DataManager] {dataNumber} 요청 실패 ({www.error}) - 시도 {attempt}/{_maxAttempts}");
                    if (attempt < _maxAttempts)
                        yield return new WaitForSeconds(_baseBackoffSeconds * Mathf.Pow(2, attempt - 1));
                }
            }
        }

        if (!succeeded)
        {
            Debug.LogWarning($"[DataManager] {dataNumber} 모든 시도 실패 - 로컬 캐시 확인");
            data = LoadCachedCsv(dataNumber);

            if (data == null)
            {
                Debug.LogError($"[DataManager] {dataNumber}: 캐시도 없음 - 이 시트는 빈 상태로 진행됩니다.");
                failedSheets.Add(dataNumber);
                try { completedSheets.Add(dataNumber); } catch { }
                yield break;
            }
        }

        try
        {
            ParseSheet(dataNumber, data);
            try { completedSheets.Add(dataNumber); } catch { }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[DataManager] {dataNumber} 파싱 중 예외 발생: {e}");
            failedSheets.Add(dataNumber);
            try { completedSheets.Add(dataNumber); } catch { }
        }
    }

     void ParseSheet(string dataNumber, string data)
    {
        switch (dataNumber)
        {
            case Define.StartNumber:
                StartRequest(data);
                break;
            case Define.LevelNumber:
                LevelRequest(data);
                break;
            case Define.SkillNumber:
                SkillRequest(data);
                break;
            case Define.UseItemNumber:
                UseItemRequest(data);
                break;
            case Define.WeaponItemNumber:
                WeaponItemRequest(data);
                break;
            case Define.ArmorItemNumber:
                ArmorItemRequest(data);
                break;
            case Define.AmmoItemNumber:
                AmmoItemRequest(data);
                break;
            case Define.DropItemNumber:
                DropItemRequest(data);
                break;

            case Define.MonsterNumber:
                MonsterRequest(data);
                break;
            case Define.ShopNumber:
                ShopRequest(data);
                break;
            case Define.TalkNumber:
                TalkRequest(data);
                break;
            case Define.QuestNumber:
                QuestRequest(data);
                break;
        }
    }

     string CacheDir => System.IO.Path.Combine(Application.persistentDataPath, "DataCache");
     string CachePath(string dataNumber) => System.IO.Path.Combine(CacheDir, dataNumber + ".csv");

     void SaveCachedCsv(string dataNumber, string data)
    {
        try
        {
            System.IO.Directory.CreateDirectory(CacheDir);
            System.IO.File.WriteAllText(CachePath(dataNumber), data);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[DataManager] {dataNumber} 캐시 저장 실패: {e}");
        }
    }

     string LoadCachedCsv(string dataNumber)
    {
        string path = CachePath(dataNumber);
        if (System.IO.File.Exists(path) == false)
            return null;

        try
        {
            return System.IO.File.ReadAllText(path);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[DataManager] {dataNumber} 캐시 읽기 실패: {e}");
            return null;
        }
    }

    #region CSV Parsing
     static readonly Regex CsvSplitRegex =
        new Regex(",(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)", RegexOptions.Compiled);

    // Splits raw CSV text into logical lines, respecting quoted fields that may contain newlines.
     static List<string> SplitCsvLines(string data)
    {
        List<string> lines = new List<string>();
        if (string.IsNullOrEmpty(data))
            return lines;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < data.Length; i++)
        {
            char c = data[i];

            if (c == '"')
            {
                // Handle escaped quotes "" inside quoted field
                if (inQuotes && i + 1 < data.Length && data[i + 1] == '"')
                {
                    sb.Append('"');
                    i++; // skip next quote
                }
                else
                {
                    inQuotes = !inQuotes;
                    sb.Append(c);
                }
            }
            else if (c == '\n' || c == '\r')
            {
                if (!inQuotes)
                {
                    string line = sb.ToString().TrimEnd('\r');
                    lines.Add(line);
                    sb.Length = 0;
                    // If CRLF, skip the LF after CR
                    if (c == '\r' && i + 1 < data.Length && data[i + 1] == '\n')
                        i++;
                }
                else
                {
                    sb.Append(c);
                }
            }
            else
            {
                sb.Append(c);
            }
        }

        if (sb.Length > 0)
            lines.Add(sb.ToString().TrimEnd('\r'));

        return lines;
    }

     static string[] ParseCsvLine(string line)
    {
        string[] fields = CsvSplitRegex.Split(line);

        for (int i = 0; i < fields.Length; i++)
        {
            string field = fields[i].Trim();

            //field 
            if (field.Length >= 2 && field[0] == '"' && field[field.Length - 1] == '"')
            {
                field = field.Substring(1, field.Length - 2).Replace("\"\"", "\"");
            }

            fields[i] = field;
        }

        return fields;
    }


     static int ParseIntSafe(string field)
    {
        if (string.IsNullOrEmpty(field))
            return 0;
        int v;
        if (int.TryParse(field.Replace(",", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
            return v;
        return 0;
    }

     static float ParseFloatSafe(string field)
    {
        if (string.IsNullOrEmpty(field))
            return 0f;
        float v;
        if (float.TryParse(field.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            return v;
        return 0f;
    }

    #endregion

    #region 데이터 파싱

    void StartRequest(string data)
    {
        string[] lines = SplitCsvLines(data).ToArray();
        if (lines.Length <= 1)
        {
            Debug.LogError("[DataManager] StartRequest: 데이터가 비었습니다.");
            return;
        }

        try
        {
            string[] row = ParseCsvLine(lines[1].Replace("\r", ""));

            Start = new StartData()
            {
                Id = ParseIntSafe(row.Length > 0 ? row[0] : "0"),
                totalExp = ParseIntSafe(row.Length > 1 ? row[1] : "0"),
                exp = ParseIntSafe(row.Length > 2 ? row[2] : "0"),
                level = ParseIntSafe(row.Length > 3 ? row[3] : "0"),
                maxHp = ParseIntSafe(row.Length > 4 ? row[4] : "0"),
                maxHunger = ParseIntSafe(row.Length > 5 ? row[5] : "0"),
                maxThirst = ParseIntSafe(row.Length > 6 ? row[6] : "0"),
                moveSpeed = ParseIntSafe(row.Length > 7 ? row[7] : "0"),
                gold = ParseIntSafe(row.Length > 8 ? row[8] : "0"),
            };
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[DataManager] StartRequest 파싱 실패: {e}");
        }
    }

    void LevelRequest(string data)
    {
        Level = new Dictionary<int, LevelData>();

        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0) continue;
                if (string.IsNullOrEmpty(row[0])) continue;

                LevelData levelData = new LevelData()
                {
                    level = ParseIntSafe(row[0]),
                    totalExp = ParseIntSafe(row.Length > 1 ? row[1] : "0"),
                };

                Level.Add(levelData.level, levelData);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] LevelRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    void SkillRequest(string data)
    {
        Skill = new Dictionary<int, SkillData>();

        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));

                if (row.Length == 0)
                    continue;
                if (string.IsNullOrEmpty(row[0]))
                    continue;

                // 스킬 정보 1~6
                SkillData skillData = new SkillData()
                {
                    skillId = ParseIntSafe(row[0]),
                    skillName = row.Length > 1 ? row[1] : string.Empty,
                    skillCoolDown = ParseIntSafe(row.Length > 2 ? row[2] : "0"),
                    discription = row.Length > 3 ? row[3] : string.Empty,
                };

                // Sprite 6
                if (row.Length > 6)
                    skillData.skillSprite = Managers.Resource.Load<Sprite>("Art/UI/Skill/" + row[6]);

                Skill.Add(skillData.skillId, skillData);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] SkillRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    void UseItemRequest(string data)
    {
        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0) continue;
                if (string.IsNullOrEmpty(row[0])) continue;

                UseItemData useItem = new UseItemData()
                {
                    id = ParseIntSafe(row[0]),
                    itemName = row.Length > 1 ? row[1] : string.Empty,
                    useType = (Define.UseType)ParseIntSafe(row.Length > 2 ? row[2] : "0"),
                    itemGrade = (Define.itemGrade)ParseIntSafe(row.Length > 3 ? row[3] : "0"),
                    useValue = ParseIntSafe(row.Length > 4 ? row[4] : "0"),
                    itemPrice = ParseIntSafe(row.Length > 5 ? row[5] : "0"),
                    itemDesc = row.Length > 6 ? row[6] : string.Empty,
                    itemMaxCount = 99,
                    itemIcon = row.Length > 7 ? Managers.Resource.Load<Sprite>("Art/UI/Item/Use/" + row[7]) : null,
                    itemObject = row.Length > 8 ? Managers.Resource.Load<GameObject>("Prefabs/Object/Use/" + row[8]) : null,
                    itemType = Define.ItemType.Use,
                };

                Item.Add(useItem.id, useItem);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] UseItemRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    void WeaponItemRequest(string data)
    {
        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0)
                    continue;
                if (string.IsNullOrEmpty(row[0]))
                    continue;

                // If the row is shorter than expected, warn but attempt defensive parsing.
                if (row.Length < 11)
                {
                    Debug.LogWarning($"WeaponItemData row {row[0]}: 컬럼이 {row.Length}개뿐입니다 (11개 필요). 시트를 채워주세요.");
                }

                WeaponItemData weaponItem = new WeaponItemData()
                {
                    id = ParseIntSafe(row.Length > 0 ? row[0] : "0"),
                    itemName = row.Length > 1 ? row[1] : string.Empty,
                    weaponType = (Define.WeaponType)ParseIntSafe(row.Length > 2 ? row[2] : "0"),
                    itemGrade = (Define.itemGrade)ParseIntSafe(row.Length > 3 ? row[3] : "0"),
                    minLevel = ParseIntSafe(row.Length > 4 ? row[4] : "0"),
                    attack = ParseIntSafe(row.Length > 5 ? row[5] : "0"),
                    upgradeValue = ParseIntSafe(row.Length > 6 ? row[6] : "0"),
                    itemPrice = ParseIntSafe(row.Length > 7 ? row[7] : "0"),
                    itemDesc = row.Length > 8 ? row[8] : string.Empty,
                    itemMaxCount = 1,
                    itemIcon = row.Length > 9 ? Managers.Resource.Load<Sprite>("Art/UI/Item/Weapon/" + row[9]) : null,
                    itemObject = row.Length > 10 ? Managers.Resource.Load<GameObject>("Prefabs/Object/Weapon/" + row[10]) : null,
                    itemType = Define.ItemType.Weapon,
                };

                Item.Add(weaponItem.id, weaponItem);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] WeaponItemRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    // 시트 컬럼(제안): AmmoId,Name,Caliber,Grade,Damage,Penetration,ArmorDamage,
    //                  BleedChance,HeavyBleedChance,Price,Description,ItemIcon,ItemObject
    // 실제 시트에 이미 있는 컬럼 순서가 다르면 알려주세요 - Define.AmmoItemNumber
    // gid는 이미 있는데 실제 탭 내용을 아직 못 봐서 이 순서는 제 제안입니다.
    void AmmoItemRequest(string data)
    {
        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0) continue;
                if (string.IsNullOrEmpty(row[0])) continue;

                AmmoItemData ammo = new AmmoItemData()
                {
                    id = ParseIntSafe(row[0]),
                    itemName = row.Length > 1 ? row[1] : string.Empty,
                    caliber = row.Length > 2 ? row[2] : string.Empty,
                    itemGrade = (Define.itemGrade)ParseIntSafe(row.Length > 3 ? row[3] : "0"),
                    damage = ParseIntSafe(row.Length > 4 ? row[4] : "0"),
                    penetration = ParseIntSafe(row.Length > 5 ? row[5] : "0"),
                    armorDamage = ParseIntSafe(row.Length > 6 ? row[6] : "0"),
                    bleedChance = ParseFloatSafe(row.Length > 7 ? row[7] : "0"),
                    heavyBleedChance = ParseFloatSafe(row.Length > 8 ? row[8] : "0"),
                    itemPrice = ParseIntSafe(row.Length > 9 ? row[9] : "0"),
                    itemDesc = row.Length > 10 ? row[10] : string.Empty,
                    itemMaxCount = 99,
                    itemIcon = row.Length > 11 ? Managers.Resource.Load<Sprite>("Art/UI/Item/Ammo/" + row[11]) : null,
                    itemObject = row.Length > 12 ? Managers.Resource.Load<GameObject>("Prefabs/Object/Ammo/" + row[12]) : null,
                    itemType = Define.ItemType.Ammo,
                };

                Item.Add(ammo.id, ammo);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] AmmoItemRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    void ArmorItemRequest(string data)
    {
        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0) continue;
                if (string.IsNullOrEmpty(row[0])) continue;

                if (row.Length < 16)
                {
                    Debug.LogWarning($"ArmorData row {row[0]}: 컬럼이 {row.Length}개뿐입니다 (16개 권장). 가능한 값들만 채워 파싱합니다.");
                }

                int id = ParseIntSafe(row[0]);

                ArmorItemData armor = Item.ContainsKey(id) ? Item[id] as ArmorItemData ?? new ArmorItemData() : new ArmorItemData();

                armor.id = id;
                armor.itemName = row.Length > 1 ? row[1] : string.Empty;
                armor.armorType = (Define.ArmorType)ParseIntSafe(row.Length > 2 ? row[2] : "0");
                armor.itemGrade = (Define.itemGrade)ParseIntSafe(row.Length > 3 ? row[3] : "0");
                armor.minLevel = ParseIntSafe(row.Length > 4 ? row[4] : "0");
                armor.upgradeValue = ParseIntSafe(row.Length > 5 ? row[5] : "0");
                armor.itemPrice = ParseIntSafe(row.Length > 6 ? row[6] : "0");
                armor.armorClass = ParseIntSafe(row.Length > 7 ? row[7] : "0");  // 시트의 "Defence" 컬럼을 "ArmorClass"(1~6)로 재정의해서 사용
                armor.moveSpeed = ParseIntSafe(row.Length > 8 ? row[8] : "0");
                armor.itemDesc = row.Length > 9 ? row[9] : string.Empty;

                armor.itemMaxCount = 1;
                armor.itemIcon = row.Length > 12 && !string.IsNullOrEmpty(row[12]) ? Managers.Resource.Load<Sprite>("Art/UI/Item/Armor/" + row[12]) : null;
                armor.itemObject = row.Length > 13 && !string.IsNullOrEmpty(row[13]) ? Managers.Resource.Load<GameObject>("Prefabs/Object/Armor/" + row[13]) : null;
                armor.durability = ParseIntSafe(row.Length > 14 ? row[14] : "0");
                armor.maxDurability = ParseIntSafe(row.Length > 14 ? row[14] : "0");
                armor.weight = row.Length > 15 ? ParseFloatSafe(row[15]) : 0f;
                armor.itemType = Define.ItemType.Armor;

                if (Item.ContainsKey(id) == false)
                    Item.Add(armor.id, armor);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] ArmorItemRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }


    void DropItemRequest(string data)
    {
        DropItem = new Dictionary<int, List<DropItemData>>();

        string[] lines = SplitCsvLines(data).ToArray();

        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));

                if (row.Length == 0) continue;
                if (string.IsNullOrEmpty(row[0])) continue;

                DropItemData entry = new DropItemData()
                {
                    dropTableId = ParseIntSafe(row[0]),
                    itemId = ParseIntSafe(row.Length > 1 ? row[1] : "0"),
                    chance = ParseFloatSafe(row.Length > 2 ? row[2] : "0"),
                    minCount = ParseIntSafe(row.Length > 3 ? row[3] : "0"),
                    maxCount = ParseIntSafe(row.Length > 4 ? row[4] : "0"),
                };

                if (!DropItem.ContainsKey(entry.dropTableId))
                    DropItem.Add(entry.dropTableId, new List<DropItemData>());

                DropItem[entry.dropTableId].Add(entry);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] DropItemRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }


    public List<(int itemId, int count)> RollDrop(int dropTableId)
    {
        List<(int itemId, int count)> result = new List<(int itemId, int count)>();

        if (DropItem.TryGetValue(dropTableId, out List<DropItemData> table) == false)
            return result;

        foreach (DropItemData entry in table)
        {
            float roll = UnityEngine.Random.Range(0f, 100f);
            if (roll > entry.chance)
                continue;

            int count = UnityEngine.Random.Range(entry.minCount, entry.maxCount + 1);
            if (count <= 0)
                continue;

            result.Add((entry.itemId, count));
        }

        return result;
    }

    void MonsterRequest(string data)
    {
        Monster = new Dictionary<int, GameObject>();

        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0)
                    continue;
                if (string.IsNullOrEmpty(row[0]))
                    continue;

                int id = ParseIntSafe(row[0]);
                GameObject monsterObject = (row.Length > 9 && !string.IsNullOrEmpty(row[9])) ? Managers.Resource.Load<GameObject>("Prefabs/Monster/" + row[9]) : null;

                if (monsterObject != null)
                {
                    if (!Monster.ContainsKey(id))
                        Monster.Add(id, monsterObject);
                    else
                        Monster[id] = monsterObject;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] MonsterRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    void ShopRequest(string data)
    {
        Shop = new Dictionary<int, List<int>>();

        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0)
                    continue;
                if (string.IsNullOrEmpty(row[0]))
                    continue;

                int shopId = ParseIntSafe(row[0]);

                List<int> shopDatas = new List<int>();
                if (row.Length > 1 && !string.IsNullOrEmpty(row[1]))
                {
                    foreach (string itemdata in row[1].Split("|"))
                    {
                        if (string.IsNullOrEmpty(itemdata)) continue;
                        shopDatas.Add(ParseIntSafe(itemdata));
                    }
                }

                if (!Shop.ContainsKey(shopId))
                    Shop.Add(shopId, shopDatas);
                else
                    Shop[shopId] = shopDatas;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] ShopRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    void QuestRequest(string data)
    {
        Quest = new Dictionary<int, QuestData>();

        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0) continue;
                if (string.IsNullOrEmpty(row[0])) continue;

                QuestData questData = new QuestData()
                {
                    id = ParseIntSafe(row[0]),
                    titleName = row.Length > 1 ? row[1] : string.Empty,
                    questType = (Define.QuestType)ParseIntSafe(row.Length > 2 ? row[2] : "0"),
                    minLevel = ParseIntSafe(row.Length > 3 ? row[3] : "0"),
                    targetId = ParseIntSafe(row.Length > 4 ? row[4] : "0"),
                    targetCount = ParseIntSafe(row.Length > 5 ? row[5] : "0"),
                    rewardGold = ParseIntSafe(row.Length > 6 ? row[6] : "0"),
                    rewardExp = ParseIntSafe(row.Length > 7 ? row[7] : "0"),
                    description = row.Length > 10 ? row[10] : string.Empty,
                    targetDescription = row.Length > 11 ? row[11] : string.Empty
                };

                // 아이템 보상
                questData.rewardItems = new List<RewardItem>();
                if (row.Length > 8 && !string.IsNullOrEmpty(row[8]))
                {
                    foreach (string itemId in row[8].Split("|"))
                        questData.rewardItems.Add(new RewardItem() { ItemId = ParseIntSafe(itemId) });
                }

                if (row.Length > 9 && !string.IsNullOrEmpty(row[9]))
                {
                    int i = 0;
                    foreach (string itemCount in row[9].Split("|"))
                    {
                        if (i >= questData.rewardItems.Count) break;
                        questData.rewardItems[i].itemCount = ParseIntSafe(itemCount);
                        i++;
                    }
                }

                if (row.Length > 12 && !string.IsNullOrEmpty(row[12]))
                {
                    string[] targetPos = row[12].Split("|");
                    float x = targetPos.Length > 0 ? ParseFloatSafe(targetPos[0]) : 0f;
                    float yPos = targetPos.Length > 1 ? ParseFloatSafe(targetPos[1]) : 0f;
                    float z = targetPos.Length > 2 ? ParseFloatSafe(targetPos[2]) : 0f;
                    questData.targetPos = new Vector3(x, yPos, z);
                }
                else
                {
                    questData.targetPos = Vector3.zero;
                }

                Quest.Add(questData.id, questData);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] QuestRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    void TalkRequest(string data)
    {
        Talk = new Dictionary<int, TalkData>();

        string[] lines = SplitCsvLines(data).ToArray();
        for (int y = 1; y < lines.Length; y++)
        {
            try
            {
                string[] row = ParseCsvLine(lines[y].Replace("\r", ""));
                if (row.Length == 0) continue;
                if (string.IsNullOrEmpty(row[0])) continue;

                TalkData talkData = new TalkData()
                {
                    id = ParseIntSafe(row[0]),
                    basicsTalk = row.Length > 1 ? row[1] : string.Empty,
                    acceptTalk = row.Length > 3 ? row[3] : string.Empty,
                    refusalTalk = row.Length > 4 ? row[4] : string.Empty,
                    procTalk = row.Length > 5 ? row[5] : string.Empty,
                    clearTalk = row.Length > 6 ? row[6] : string.Empty
                };

                talkData.questStartTalk = new List<string>();
                if (row.Length > 2 && !string.IsNullOrEmpty(row[2]))
                {
                    foreach (string startTalk in row[2].Split("|"))
                        talkData.questStartTalk.Add(startTalk);
                }

                Talk.Add(talkData.id, talkData);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DataManager] TalkRequest: row {y} 파싱 실패: {e}");
                continue;
            }
        }
    }

    #endregion
}