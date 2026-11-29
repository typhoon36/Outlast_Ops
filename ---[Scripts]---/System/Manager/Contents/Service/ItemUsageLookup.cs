using System.Collections.Generic;


public static class ItemUsageLookup
{
    public static List<string> GetUsageLines(int itemId)
    {
        List<string> lines = new List<string>();


        if (Managers.Data.Quest != null)
        {
            foreach (QuestData quest in Managers.Data.Quest.Values)
            {
                foreach (QuestTargetData t in quest.targets)
                {
                    if (t.targetId != itemId) continue;
                    if (t.targetType != Define.QuestType.HandOverItem
                        && t.targetType != Define.QuestType.FindItem
                        && t.targetType != Define.QuestType.PlaceItem) continue;

                    lines.Add($"퀘스트 · {quest.titleName} ({t.targetCount}개)");
                    break; 
                }
            }
        }


        return lines;
    }
}