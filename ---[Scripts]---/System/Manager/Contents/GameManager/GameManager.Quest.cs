using System.Collections.Generic;

// 퀘스트. 실제 로직은 QuestService에 있고 여기선 위임만 한다.
public partial class GameManager
{
    public List<QuestData> CurrentQuest
    {
        get { return Quests.CurrentQuest; }
        set { Quests.CurrentQuest = value; }
    }

    public List<QuestData> ClearQuest
    {
        get { return Quests.ClearQuest; }
        set { Quests.ClearQuest = value; }
    }

    // 외부에서는 읽기 전용으로 접근합니다.
    public IReadOnlyList<QuestData> CurrentQuests => Quests.CurrentQuest;
    public IReadOnlyList<QuestData> ClearedQuests => Quests.ClearQuest;

    public void RefreshQuest() => Quests.Refresh();
    public bool AcceptQuest(QuestData quest) => Quests.Accept(quest);
    public bool FailQuest(QuestData quest) => Quests.Fail(quest);
    public bool TryGetRuntimeQuest(int questId, out QuestData quest) => Quests.TryGetRuntime(questId, out quest);
    public bool IsQuestCleared(int questId) => Quests.IsCleared(questId);
}
