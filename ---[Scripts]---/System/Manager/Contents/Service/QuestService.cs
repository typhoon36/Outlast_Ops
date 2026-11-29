using System.Collections.Generic;

/// <summary>
/// 수락 중/완료한 퀘스트 목록과 그 조회, 수락, 완료 이동을 관리합니다.
/// 세이브 대상 목록은 GameData가 소유하고, 이 서비스는 그 목록을 다룹니다.
/// </summary>
public class QuestService
{
    readonly GameData _gameData;

    public QuestService(GameData gameData)
    {
        _gameData = gameData;
    }

    /// <summary>
    /// 현재 수락 중인 런타임 퀘스트 목록입니다.
    /// </summary>
    public List<QuestData> CurrentQuest
    {
        get
        {
            if (_gameData.CurrentQuest == null)
            {
                _gameData.CurrentQuest = new List<QuestData>();
            }

            return _gameData.CurrentQuest;
        }
        set { _gameData.CurrentQuest = value; }
    }

    /// <summary>
    /// 완료한 런타임 퀘스트 목록입니다.
    /// </summary>
    public List<QuestData> ClearQuest
    {
        get
        {
            if (_gameData.ClearQuest == null)
            {
                _gameData.ClearQuest = new List<QuestData>();
            }

            return _gameData.ClearQuest;
        }
        set { _gameData.ClearQuest = value; }
    }

    /// <summary>
    /// 클리어한 퀘스트를 수락 목록에서 완료 목록으로 옮깁니다.
    /// (역순 순회 - 정순회 + RemoveAt은 연속으로 클리어된 항목을 건너뛰는 버그가 있었음)
    /// </summary>
    public void Refresh()
    {
        List<QuestData> current = CurrentQuest;
        List<QuestData> cleared = ClearQuest;

        for (int i = current.Count - 1; i >= 0; i--)
        {
            if (current[i].isClear == true)
            {
                cleared.Add(current[i]);
                current.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// 상인 등으로부터 퀘스트를 수주합니다.
    /// 마스터 QuestData를 직접 변경하지 않고 런타임 복사본을 CurrentQuest에 추가합니다.
    /// </summary>
    public bool Accept(QuestData quest)
    {
        if (quest == null) return false;
        if (quest.isAccept || quest.isClear) return false;
        if (quest.IsLocked()) return false;

        if (ContainsQuest(CurrentQuest, quest.id))
        {
            return false;
        }

        if (ContainsQuest(ClearQuest, quest.id))
        {
            return false;
        }

        QuestData runtimeQuest = quest.CreateRuntimeCopy();
        runtimeQuest.isAccept = true;
        CurrentQuest.Add(runtimeQuest);

        Managers.Game.QuestMail?.EnqueueMessages(
            runtimeQuest,
            QuestMailKind.Accept,
            runtimeQuest.GetDialogueLines("Accept"));

        return true;
    }

    /// <summary>
    /// 수락 중인 퀘스트를 실패 처리합니다.
    /// 런타임 복사본을 버리면 진행도(currentCount)도 함께 사라지고,
    /// 재수락 시 마스터에서 새 복사본을 만들므로 처음부터 다시 시작합니다.
    /// </summary>
    public bool Fail(QuestData quest)
    {
        if (quest == null) return false;
        if (!CurrentQuest.Remove(quest)) return false;

        Managers.Game.QuestMail?.EnqueueMessages(
            quest,
            QuestMailKind.Fail,
            quest.GetDialogueLines("Fail"));

        return true;
    }

    /// <summary>
    /// 수락 중인 런타임 퀘스트를 ID로 조회합니다.
    /// </summary>
    public bool TryGetCurrent(int questId, out QuestData quest)
    {
        return TryFind(CurrentQuest, questId, out quest);
    }

    /// <summary>
    /// 완료된 런타임 퀘스트를 ID로 조회합니다.
    /// </summary>
    public bool TryGetClear(int questId, out QuestData quest)
    {
        return TryFind(ClearQuest, questId, out quest);
    }

    /// <summary>
    /// 수락 중이거나 완료된 런타임 퀘스트를 ID로 조회합니다.
    /// </summary>
    public bool TryGetRuntime(int questId, out QuestData quest)
    {
        if (TryGetCurrent(questId, out quest))
        {
            return true;
        }

        return TryGetClear(questId, out quest);
    }

    /// <summary>
    /// 해당 ID의 퀘스트를 완료했는지 확인합니다.
    /// </summary>
    public bool IsCleared(int questId)
    {
        return ContainsQuest(ClearQuest, questId);
    }

    static bool ContainsQuest(List<QuestData> quests, int questId)
    {
        return TryFind(quests, questId, out _);
    }

    static bool TryFind(List<QuestData> quests, int questId, out QuestData found)
    {
        found = null;

        if (quests == null)
        {
            return false;
        }

        foreach (QuestData quest in quests)
        {
            if (quest != null && quest.id == questId)
            {
                found = quest;
                return true;
            }
        }

        return false;
    }
}