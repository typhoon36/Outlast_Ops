using System.Collections.Generic;

/*
 * 퀘스트 진행도 이벤트 허브.
 * MonsterHealth.OnDeath(), MissionManager.OnExtractSuccess() 등 게임플레이 이벤트 발생 지점에서
 * 이 클래스의 Notify* 메서드를 호출하면, 현재 수락 중인 퀘스트(GameManager.CurrentQuest) 중
 * 해당 조건에 맞는 퀘스트의 targets 항목별 currentCount를 올려준다.
 *
 * HandOverItem / FindItem 타입은 여기서 다루지 않는다.
 * 그 두 타입은 QuestData.IsObjectiveComplete()에서 인벤토리를 실시간으로 조회해 판정하기 때문에
 * 별도의 진행도 카운팅이 필요 없다.
 */
public static class QuestManager
{

    static void TryIncrement(Define.QuestType type, int? matchTargetId = null, bool allowAnyElimination = false)
    {
        foreach (QuestData quest in Managers.Game.CurrentQuests)
        {
            if (quest == null ||
                quest.isClear ||
                quest.targets == null)
            {
                continue;
            }

            foreach (QuestTargetData target in quest.targets)
            {
                if (target == null)
                {
                    continue;
                }

                // 처치 이벤트에서만 TargetType 0을 "모든 몬스터"로 취급합니다.
                bool isAnyElimination = allowAnyElimination && target.targetType == Define.QuestType.Unknown;

                bool matchesType = target.targetType == type || isAnyElimination;

                bool matchesTargetId = isAnyElimination ||
                    matchTargetId == null || target.targetId == matchTargetId.Value;

                if (matchesType && matchesTargetId && target.currentCount < target.targetCount)
                {
                    target.currentCount++;
                }
            }
        }
    }

    // 몬스터 처치 시 호출 (MonsterHealth.OnDeath에서 호출)
    public static void NotifyMonsterKilled(int monsterId)
    {
        TryIncrement(
            Define.QuestType.Elimination,
            monsterId,
            allowAnyElimination: true);
    }

    // 레이드 탈출 성공 시 호출 (MissionManager.OnExtractSuccess에서 호출)
    public static void NotifyExtractSuccess()
        => TryIncrement(Define.QuestType.SurviveExtract);

    // 특정 위치(트리거) 방문 시 호출 (QuestVisitTrigger에서 호출)
    // locationTargetId는 QuestTargetData.targetId와 매칭되는 임의의 지점 식별자(레벨 디자이너가 부여).
    public static void NotifyLocationVisited(int locationTargetId)
        => TryIncrement(Define.QuestType.Visit, locationTargetId);

    // 아이템 배치(PlaceItem) 완료 시 호출 (QuestPlaceItemSpot에서 호출).
    // itemId는 QuestTargetData.targetId와 매칭되는 "배치해야 할 아이템"의 Id.
    // 실제 인벤토리 소모는 QuestPlaceItemSpot.Interact()에서 처리한 뒤 이 메서드를 호출한다.
    public static void NotifyItemPlaced(int itemId)
        => TryIncrement(Define.QuestType.PlaceItem, itemId);

    // 레이드 종료 시 호출 (MissionManager의 OnExtractSuccess / OnPlayerDown / OnAbandonRaid에서 호출).
    // 실패 조건에 걸린 퀘스트를 수락 목록에서 제거(=초기화)하고 메신저에 Fail 대사를 보낸다.
    public static void NotifyRaidEnded(RaidState endState)
    {
        List<QuestData> failed = null;

        foreach (QuestData quest in Managers.Game.CurrentQuests)
        {
            if (quest == null || quest.isClear) continue;
            if (quest.failCondition == Define.QuestFailCondition.None) continue;
            if (!quest.ShouldFailOnRaidEnd(endState)) continue;

            if (failed == null) failed = new List<QuestData>();
            failed.Add(quest);
        }

        if (failed == null) return;

        // 순회 중 목록을 바꾸지 않도록 모아 둔 뒤 처리
        foreach (QuestData quest in failed)
            Managers.Game.FailQuest(quest);
    }
}