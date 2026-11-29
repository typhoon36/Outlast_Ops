using System.Collections.Generic;

/// <summary>
/// 퀘스트 본체와 목표, 보상, 대화 분리 테이블을 연결합니다.
/// </summary>
public sealed class QuestDataLinker
{
    /// <summary>
    /// 분리된 퀘스트 테이블을 퀘스트 본체에 연결합니다.
    /// </summary>
    /// <param name="quests">퀘스트 본체 목록입니다.</param>
    /// <param name="targetsByQuest">퀘스트별 목표 목록입니다.</param>
    /// <param name="rewardsByQuest">퀘스트별 보상 목록입니다.</param>
    /// <param name="dialoguesByQuest">퀘스트별 대화 목록입니다.</param>
    public void Link(
        IReadOnlyDictionary<int, QuestData> quests,
        IReadOnlyDictionary<int, List<QuestTargetData>> targetsByQuest,
        IReadOnlyDictionary<int, List<QuestRewardData>> rewardsByQuest,
        IReadOnlyDictionary<int, List<QuestDialogueData>> dialoguesByQuest)
    {
        if (quests.IsNull() == true) return;

        foreach (KeyValuePair<int, QuestData> pair in quests)
        {
            QuestData quest = pair.Value;

            if (quest.IsNull() == true) continue;

            int questId = pair.Key;

            if (targetsByQuest != null  && targetsByQuest.TryGetValue(questId,
                    out List<QuestTargetData> targets))
            {
                quest.targets = targets;
            }


            if (rewardsByQuest != null && rewardsByQuest.TryGetValue(questId,
                    out List<QuestRewardData> rewards))
            {
                quest.rewardsExtended = rewards;
            }

            LinkDialogues(quest, dialoguesByQuest, questId);
        }
    }

    /// <summary>
    /// 퀘스트 대화 목록을 대화 유형별로 그룹화합니다.
    /// </summary>
    /// <param name="quest">대화를 연결할 퀘스트입니다.</param>
    /// <param name="dialoguesByQuest">퀘스트별 대화 목록입니다.</param>
    /// <param name="questId">퀘스트 ID입니다.</param>
    void LinkDialogues(QuestData quest,
        IReadOnlyDictionary<int, List<QuestDialogueData>> dialoguesByQuest, int questId)
    {
        if (dialoguesByQuest == null || dialoguesByQuest.TryGetValue(questId,
            out List<QuestDialogueData> dialogueRows) == false) return;

        if (dialogueRows.IsNull() == true) return;

        quest.dialogues = new Dictionary<string, List<string>>();

        foreach (QuestDialogueData dialogue in dialogueRows)
        {
            if (dialogue.IsNull() == true) continue;

            if (quest.dialogues.ContainsKey(dialogue.dialogueType) == false)
                quest.dialogues[dialogue.dialogueType] = new List<string>();

            quest.dialogues[dialogue.dialogueType].Add(dialogue.text);
        }
    }
}