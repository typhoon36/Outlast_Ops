using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 퀘스트 관련 마스터 데이터를 파싱하고 보관합니다.
/// </summary>
public sealed class QuestDataLoader
{
    /// <summary>
    /// 퀘스트 목록입니다.
    /// </summary>
    public Dictionary<int, QuestData> Quests { get; private set; }

    /// <summary>
    /// 퀘스트별 목표 목록입니다.
    /// </summary>
    public Dictionary<int, List<QuestTargetData>> TargetsByQuest
    {
        get;
        private set;
    }

    /// <summary>
    /// 퀘스트별 보상 목록입니다.
    /// </summary>
    public Dictionary<int, List<QuestRewardData>> RewardsByQuest
    {
        get;
        private set;
    }

    /// <summary>
    /// 퀘스트별 대화 목록입니다.
    /// </summary>
    public Dictionary<int, List<QuestDialogueData>> DialoguesByQuest
    {
        get;
        private set;
    }

    /// <summary>
    /// 퀘스트 데이터를 초기화합니다.
    /// </summary>
    public QuestDataLoader()
    {
        Reset();
    }

    /// <summary>
    /// 모든 퀘스트 데이터를 초기화합니다.
    /// </summary>
    public void Reset()
    {
        Quests = new Dictionary<int, QuestData>();
        TargetsByQuest =
            new Dictionary<int, List<QuestTargetData>>();
        RewardsByQuest =
            new Dictionary<int, List<QuestRewardData>>();
        DialoguesByQuest =
            new Dictionary<int, List<QuestDialogueData>>();
    }

    /// <summary>
    /// 퀘스트 관련 시트를 처리합니다.
    /// </summary>
    public bool TryLoad(string dataNumber, string data)
    {
        switch (dataNumber)
        {
            case Define.QuestNumber:
                LoadQuests(data);
                return true;

            case Define.QuestTargetNumber:
                LoadTargets(data);
                return true;

            case Define.QuestRewardNumber:
                LoadRewards(data);
                return true;

            case Define.QuestDialogueNumber:
                LoadDialogues(data);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// 헤더 기반 CSV 행을 반환합니다.
    /// </summary>
    List<Dictionary<string, string>> ParseRowsByHeader(
        string data)
    {
        List<Dictionary<string, string>> rows =
            new List<Dictionary<string, string>>();

        List<string> lines =
            CsvParser.SplitLines(data);

        if (lines.Count == 0)
            return rows;

        string[] headers =
            CsvParser.ParseLine(lines[0]);

        for (int rowIndex = 1;
             rowIndex < lines.Count;
             rowIndex++)
        {
            try
            {
                string[] values =
                    CsvParser.ParseLine(lines[rowIndex]);

                if (values.Length == 0 ||
                    string.IsNullOrEmpty(values[0]))
                {
                    continue;
                }

                Dictionary<string, string> row =
                    new Dictionary<string, string>();

                for (int column = 0;
                     column < headers.Length;
                     column++)
                {
                    string header = headers[column].Trim();

                    row[header] =
                        column < values.Length
                            ? values[column]
                            : string.Empty;
                }

                rows.Add(row);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[QuestDataLoader] row {rowIndex} 헤더 파싱 실패: " +
                    $"{exception}");
            }
        }

        return rows;
    }

    /// <summary>
    /// 헤더 이름으로 값을 가져옵니다.
    /// </summary>
    string GetColumn(
        Dictionary<string, string> row,
        string key)
    {
        return row.TryGetValue(key, out string value)
            ? value
            : string.Empty;
    }

    /// <summary>
    /// 퀘스트 기본 데이터를 로드합니다.
    /// </summary>
    void LoadQuests(string data)
    {
        Quests =
            new Dictionary<int, QuestData>();

        foreach (Dictionary<string, string> row
                 in ParseRowsByHeader(data))
        {
            try
            {
                QuestData quest = new QuestData
                {
                    id = CsvValueParser.ParseInt(
                        GetColumn(row, "QuestId")),
                    titleName =
                        GetColumn(row, "TitleName"),
                    questType =
                        QuestTypeCompat.Normalize(CsvValueParser.ParseInt(
                            GetColumn(row, "QuestType"))),
                    minLevel =
                        CsvValueParser.ParseInt(
                            GetColumn(row, "MinLevel")),
                    description =
                        GetColumn(row, "Description"),
                };

                string region =
                    GetColumn(row, "Region");

                if (string.IsNullOrEmpty(region) == false)
                    quest.region = region;

                string traderId =
                    GetColumn(row, "TraderId");

                if (string.IsNullOrEmpty(traderId) == false)
                {
                    quest.traderId =
                        CsvValueParser.ParseInt(traderId);
                }

                string loyaltyLevel =
                    GetColumn(row, "RequiredLoyaltyLevel");

                if (string.IsNullOrEmpty(loyaltyLevel) == false)
                {
                    quest.requiredLoyaltyLevel =
                        CsvValueParser.ParseInt(loyaltyLevel);
                }

                string loyaltyGain =
                    GetColumn(row, "LoyaltyGain");

                if (string.IsNullOrEmpty(loyaltyGain) == false)
                {
                    quest.loyaltyGain =
                        CsvValueParser.ParseFloat(loyaltyGain);
                }

                string failCondition = GetColumn(row, "FailCondition");

                if (string.IsNullOrEmpty(failCondition) == false)
                {
                    quest.failCondition =
                        (Define.QuestFailCondition)CsvValueParser.ParseInt(failCondition);
                }

                string isDaily = GetColumn(row, "IsDaily");

                if (string.IsNullOrEmpty(isDaily) == false)
                {
                    string value =
                        isDaily.Trim().ToLowerInvariant();

                    quest.isDaily =
                        value == "y" ||
                        value == "1" ||
                        value == "true";
                }

                string questImage = GetColumn(row, "QuestImage");
                if (string.IsNullOrEmpty(questImage) == false && questImage.Trim() != "0")
                {
                    quest.questImageName = questImage.Trim();
                }

                quest.preQuestIds
                    = ParseIntList(GetColumn(row, "PreQuestIds"));

                quest.gearGivenOnAccept
                    = ParseRewardItems(GetColumn(row, "GearGivenOnAccept"));

                Quests.Add(quest.id, quest);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[QuestDataLoader] Quest 파싱 실패: {exception}");
            }
        }
    }

    /// <summary>
    /// 문자열 형태의 ID 목록을 파싱합니다.
    /// </summary>
    List<int> ParseIntList(string value)
    {
        List<int> result = new List<int>();

        if (string.IsNullOrEmpty(value))
            return result;

        foreach (string part in value.Split('|'))
        {
            if (string.IsNullOrEmpty(part))
                continue;

            result.Add(
                CsvValueParser.ParseInt(part));
        }

        return result;
    }

    /// <summary>
    /// 지급 아이템 목록을 파싱합니다.
    /// </summary>
    List<RewardItem> ParseRewardItems(string value)
    {
        List<RewardItem> result =
            new List<RewardItem>();

        if (string.IsNullOrEmpty(value))
            return result;

        foreach (string part in value.Split('|'))
        {
            if (string.IsNullOrEmpty(part))
                continue;

            result.Add(
                new RewardItem
                {
                    ItemId = CsvValueParser.ParseInt(part),
                    itemCount = 1,
                });
        }

        return result;
    }

    /// <summary>
    /// 퀘스트 목표 데이터를 로드합니다.
    /// </summary>
    void LoadTargets(string data)
    {
        TargetsByQuest =
            new Dictionary<int, List<QuestTargetData>>();

        foreach (Dictionary<string, string> row
                 in ParseRowsByHeader(data))
        {
            try
            {
                int questId =
                    CsvValueParser.ParseInt(
                        GetColumn(row, "QuestId"));

                QuestTargetData target =
                    new QuestTargetData
                    {
                        questId = questId,
                        targetType =
                            QuestTypeCompat.Normalize(
                            CsvValueParser.ParseInt(
                                GetColumn(row, "TargetType"))),
                        targetId =
                            CsvValueParser.ParseInt(
                                GetColumn(row, "TargetId")),
                        targetCount =
                            CsvValueParser.ParseInt(
                                GetColumn(row, "TargetCount")),
                        targetDescription =
                            GetColumn(row, "TargetDescription"),
                    };

                string requireFoundInRaid =
                    GetColumn(row, "RequireFoundInRaid")
                    .Trim()
                    .ToLowerInvariant();

                target.requireFoundInRaid =
                    requireFoundInRaid == "1" ||
                    requireFoundInRaid == "true";

                string targetPosition =
                    GetColumn(row, "TargetPos");

                if (string.IsNullOrEmpty(targetPosition) == false)
                {
                    string[] values =
                        targetPosition.Split('|');

                    target.targetPos =
                        new Vector3(
                            values.Length > 0
                                ? CsvValueParser.ParseFloat(values[0])
                                : 0f,
                            values.Length > 1
                                ? CsvValueParser.ParseFloat(values[1])
                                : 0f,
                            values.Length > 2
                                ? CsvValueParser.ParseFloat(values[2])
                                : 0f);
                }

                if (TargetsByQuest.ContainsKey(questId) == false)
                {
                    TargetsByQuest[questId] =
                        new List<QuestTargetData>();
                }

                TargetsByQuest[questId].Add(target);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[QuestDataLoader] QuestTarget 파싱 실패: " +
                    $"{exception}");
            }
        }
    }

    /// <summary>
    /// 퀘스트 보상 데이터를 로드합니다.
    /// </summary>
    void LoadRewards(string data)
    {
        RewardsByQuest =
            new Dictionary<int, List<QuestRewardData>>();

        foreach (Dictionary<string, string> row
                 in ParseRowsByHeader(data))
        {
            try
            {
                int questId =
                    CsvValueParser.ParseInt(
                        GetColumn(row, "QuestId"));

                string rewardType =
                    GetColumn(row, "RewardType");

                QuestRewardData reward =
                    new QuestRewardData
                    {
                        questId = questId,
                        rewardType = rewardType,
                        itemId =
                            CsvValueParser.ParseInt(
                                GetColumn(row, "ItemId")),
                        itemCount =
                            CsvValueParser.ParseInt(
                                GetColumn(row, "ItemCount")),
                        rewardGold =
                            CsvValueParser.ParseInt(
                                GetColumn(row, "RewardGold")),
                        rewardExp =
                            CsvValueParser.ParseInt(
                                GetColumn(row, "RewardExp")),
                    };

                if (Enum.TryParse(
                    rewardType.Trim(),
                    true,
                    out Define.QuestRewardType parsedType))
                {
                    reward.type = parsedType;
                }
                else
                {
                    Debug.LogWarning(
                        $"[QuestDataLoader] 알 수 없는 RewardType: " +
                        $"{rewardType}, QuestId={questId}");
                }

                if (RewardsByQuest.ContainsKey(questId) == false)
                {
                    RewardsByQuest[questId] =
                        new List<QuestRewardData>();
                }

                RewardsByQuest[questId].Add(reward);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[QuestDataLoader] QuestReward 파싱 실패: " +
                    $"{exception}");
            }
        }
    }

    /// <summary>
    /// 퀘스트 대화 데이터를 로드합니다.
    /// </summary>
    void LoadDialogues(string data)
    {
        DialoguesByQuest =
            new Dictionary<int, List<QuestDialogueData>>();

        foreach (Dictionary<string, string> row
                 in ParseRowsByHeader(data))
        {
            try
            {
                int questId = CsvValueParser.ParseInt(GetColumn(row, "QuestId"));

                QuestDialogueData dialogue =
                    new QuestDialogueData
                    {
                        questId = questId,
                        dialogueType =
                            GetColumn(row, "DialogueType"),
                        text =
                            GetColumn(row, "Text"),
                    };

                if (DialoguesByQuest.ContainsKey(questId) == false)
                {
                    DialoguesByQuest[questId] =
                        new List<QuestDialogueData>();
                }

                DialoguesByQuest[questId].Add(dialogue);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"[QuestDataLoader] QuestDialogue 파싱 실패: " +
                    $"{exception}");
            }
        }
    }
}