using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Scripts.UI.SubItem;

/*
 * 퀘스트 데이터
 */

[Serializable]
public class RewardItem
{
    public int ItemId;
    public int itemCount;
}

// ── 분리 테이블 전용 데이터 클래스 ────────────────────────────────
// QuestTarget/QuestReward/QuestDialogue 시트 1행 = 인스턴스 1개.
// QuestData.id 기준으로 DataManager.LinkQuestSubTables()가 그룹핑해서 QuestData에 붙여준다.
[Serializable]
public class QuestTargetData
{
    public int questId;
    public Define.QuestType targetType;
    public int targetId;
    public int targetCount;
    public string targetDescription;
    public Vector3 targetPos;
    public bool requireFoundInRaid;

    // 런타임 진행도 전용. QuestManager.TryIncrement가 이 값을 올린다.
    public int currentCount;
}

[Serializable]
public class QuestRewardData
{
    public int questId;
    public string rewardType; // 시트 원본 문자열 표시/디버깅용으로 보존
    // 로드 시점에 rewardType을 파싱해서 채워짐 (DataManager.QuestRewardRequest 참고).
    // 코드에서 보상 지급 로직을 짤 땐 문자열 비교(rewardType==) 대신 이 enum을 써야 오타에 안전하다.
    public Define.QuestRewardType type = Define.QuestRewardType.Unknown;
    // rewardType="BarterUnlock"일 때는 itemId를 BarterData.barterId로 재사용한다(itemCount/rewardGold/rewardExp 무시).
    public int itemId;
    public int itemCount;
    public int rewardGold;
    public int rewardExp;
}

[Serializable]
public class QuestDialogueData
{
    public int questId;
    public string dialogueType;
    public string text;
}

[Serializable]
public class QuestData
{
    public int id;
    public string titleName;
    public Define.QuestType questType;
    public string region = "아무 지역"; // 임무 발생 지역
    public int minLevel;
    public int traderId; // 이 임무를 발주한 상인 (TraderData.traderId와 매칭)
    public int requiredLoyaltyLevel = 1; // 1~3, 이 우호도 레벨 미만이면 잠김. 실제 우호도 수치는 GameManager.TraderLoyalty(런타임 세이브 상태)가 보관
    public float loyaltyGain = 0.1f; // 완료 시 Managers.Game.AddTraderLoyalty()로 가산되는 우호도 증가량
    public bool isDaily = false; // true면 "일일 임무" 탭, false면 "스토리" 탭 (Quest 시트 IsDaily 컬럼, Y/1이면 true)

    public Define.QuestFailCondition failCondition = Define.QuestFailCondition.None;
    public string questImageName; // 임무 삽화 파일명(확장자 제외). Resources/Art/UI/Quest/Image/ 아래. 비어 있으면 프리팹 기본 이미지 유지 (Quest 시트 QuestImage 컬럼)

    public List<RewardItem> gearGivenOnAccept; // "지급 장비" - 수락 시 착용용으로 지급되는 장비 (없으면 섹션 자동 숨김)
    public string description;

    // 선행 퀘스트 체인. 여기 담긴 모든 id가 GameManager.ClearQuest에 있어야 수주 가능해진다.
    // 비어있으면 선행 조건 없음.
    public List<int> preQuestIds = new List<int>();

    public bool isAccept = false;
    public bool isClear = false;

    // ── 분리 테이블 연동 (목표/보상/대사의 유일한 소스) ────────────────────
    // QuestTarget/QuestReward/QuestDialogue 시트에 이 퀘스트 id의 행이 없으면 빈 리스트로 남는다.
    // 이 경우 목표 0개 = IsObjectiveComplete()가 항상 true를 반환하므로, 반드시 QuestTarget
    // 시트에 최소 1행은 채워야 한다(에디터 가이드 참고).
    public List<QuestTargetData> targets = new List<QuestTargetData>();
    public List<QuestRewardData> rewardsExtended = new List<QuestRewardData>();

    // [Save 주의] JsonUtility는 Dictionary를 직렬화 못 한다(WalletData 등과 동일한 제약).
    // targets/rewardsExtended는 List라서 세이브 파일에 그대로 들어가지만(currentCount 포함),
    // dialogues는 여기서 제외하고 GameManager.LoadGame()이 RelinkStaticData()로 DataManager
    // 원본에서 다시 채워 넣는다 - 대사는 플레이어별 상태가 아니라 정적 데이터이므로 세이브 불필요.
    [System.NonSerialized]
    public Dictionary<string, List<string>> dialogues = new Dictionary<string, List<string>>();
    /// <summary>
    /// 정적 퀘스트 데이터를 런타임 전용 퀘스트 데이터로 복사합니다.
    /// </summary>
    /// <returns>런타임에서 사용할 독립적인 퀘스트 데이터입니다.</returns>
    public QuestData CreateRuntimeCopy()
    {
        QuestData runtimeQuest = new QuestData
        {
            id = id,
            titleName = titleName,
            questType = questType,
            region = region,
            minLevel = minLevel,
            traderId = traderId,
            requiredLoyaltyLevel = requiredLoyaltyLevel,
            loyaltyGain = loyaltyGain,
            isDaily = isDaily,
            failCondition = failCondition,
            questImageName = questImageName,
            description = description,
            isAccept = false,
            isClear = false,
            preQuestIds = CopyPreQuestIds(),
            gearGivenOnAccept = CopyGearGivenOnAccept(),
            targets = CopyTargets(false),
            rewardsExtended = CopyRewards(),
            dialogues = CopyDialogues()
        };

        return runtimeQuest;
    }

    /// <summary>
    /// 저장 데이터를 불러온 런타임 퀘스트에 정적 대사 데이터를 다시 연결합니다.
    /// </summary>
    public void RelinkStaticData()
    {
        if (Managers.Data.Quest == null) return;
        if (!Managers.Data.Quest.TryGetValue(id, out QuestData source)) return;

        dialogues = source.CopyDialogues();

        // 시트(정적 데이터) 값이므로 세이브에 저장된 값 대신 마스터 값으로 다시 맞춘다.
        // (FailCondition 컬럼을 추가하기 전에 수락한 퀘스트도 실패 조건이 적용되게 함)
        failCondition = source.failCondition;
        questImageName = source.questImageName;
    }

    /// <summary>
    /// 선행 퀘스트 ID 목록을 복사합니다.
    /// </summary>
    List<int> CopyPreQuestIds()
    {
        return preQuestIds == null ? new List<int>() : new List<int>(preQuestIds);
    }

    /// <summary>
    /// 수락 시 지급 장비 목록을 복사합니다.
    /// </summary>
    List<RewardItem> CopyGearGivenOnAccept()
    {
        List<RewardItem> copiedItems = new List<RewardItem>();

        if (gearGivenOnAccept == null) return copiedItems;

        foreach (RewardItem item in gearGivenOnAccept)
        {
            if (item == null) continue;

            copiedItems.Add(new RewardItem
            {
                ItemId = item.ItemId,
                itemCount = item.itemCount
            });
        }

        return copiedItems;
    }

    /// <summary>
    /// 퀘스트 목표 목록을 복사합니다.
    /// </summary>
    /// <param name="copyProgress">현재 진행도를 함께 복사할지 여부입니다.</param>
    List<QuestTargetData> CopyTargets(bool copyProgress)
    {
        List<QuestTargetData> copiedTargets = new List<QuestTargetData>();

        if (targets == null) return copiedTargets;

        foreach (QuestTargetData target in targets)
        {
            if (target == null) continue;

            copiedTargets.Add(new QuestTargetData
            {
                questId = target.questId,
                targetType = target.targetType,
                targetId = target.targetId,
                targetCount = target.targetCount,
                targetDescription = target.targetDescription,
                targetPos = target.targetPos,
                requireFoundInRaid = target.requireFoundInRaid,
                currentCount = copyProgress ? target.currentCount : 0
            });
        }

        return copiedTargets;
    }

    /// <summary>
    /// 퀘스트 보상 목록을 복사합니다.
    /// </summary>
    List<QuestRewardData> CopyRewards()
    {
        List<QuestRewardData> copiedRewards = new List<QuestRewardData>();

        if (rewardsExtended == null) return copiedRewards;

        foreach (QuestRewardData reward in rewardsExtended)
        {
            if (reward == null) continue;

            copiedRewards.Add(new QuestRewardData
            {
                questId = reward.questId,
                rewardType = reward.rewardType,
                type = reward.type,
                itemId = reward.itemId,
                itemCount = reward.itemCount,
                rewardGold = reward.rewardGold,
                rewardExp = reward.rewardExp
            });
        }

        return copiedRewards;
    }

    /// <summary>
    /// 퀘스트 대화 데이터를 복사합니다.
    /// </summary>
    Dictionary<string, List<string>> CopyDialogues()
    {
        Dictionary<string, List<string>> copiedDialogues =
            new Dictionary<string, List<string>>();

        if (dialogues == null) return copiedDialogues;

        foreach (KeyValuePair<string, List<string>> pair in dialogues)
        {
            copiedDialogues[pair.Key] = pair.Value == null ? new List<string>()
                : new List<string>(pair.Value);
        }

        return copiedDialogues;
    }

    // dialogueType에 해당하는 대사 목록에서 첫 줄 반환. 없으면 null.
    public string GetDialogue(string dialogueType)
    {
        if (dialogues != null && dialogues.TryGetValue(dialogueType, out var list) && list.Count > 0)
            return list[0];
        return null;
    }

    // dialogueType에 해당하는 전체 대사 리스트 (순차 출력용). 없으면 빈 리스트.
    public List<string> GetDialogueLines(string dialogueType)
    {
        if (dialogues != null && dialogues.TryGetValue(dialogueType, out var list))
            return list;
        return new List<string>();
    }

    // ── 진행도 판정 ─────────────────────────────────────────────────────────
    static int DisplayProgressCountFor(Define.QuestType type, int tId, int tCount, bool fir, int current)
    {
        if (type == Define.QuestType.HandOverItem || type == Define.QuestType.FindItem)
            return Mathf.Min(tCount, Managers.Game.Inventory.CountItemAcrossPlayer(tId, fir));

        // Standing/Skill도 HandOverItem/FindItem과 같은 "라이브 조회형"
        // - currentCount를 올릴 이벤트가 없고, GameManager의 현재 상태를 그때그때 읽어서 진행률을 계산한다.
        if (type == Define.QuestType.Standing)
            return Mathf.Min(tCount, Managers.Game.GetTraderLoyaltyLevel(tId));

        if (type == Define.QuestType.Skill)
            return Mathf.Min(tCount, Managers.Game.SkillLevel(tId));

        return current;
    }

    static bool IsObjectiveCompleteFor(Define.QuestType type, int tId, int tCount, bool fir, int current)
    {
        switch (type)
        {
            case Define.QuestType.HandOverItem:
            case Define.QuestType.FindItem:
                return Managers.Game.Inventory.CountItemAcrossPlayer(tId, fir) >= tCount;

            // targetId=traderId, targetCount=요구 로열티 레벨(1~3). 예: "정비상인과 로열티 2 달성".
            case Define.QuestType.Standing:
                return Managers.Game.GetTraderLoyaltyLevel(tId) >= tCount;

            // targetId=SkillData.skillId, targetCount=요구 스킬 레벨.
            case Define.QuestType.Skill:
                return Managers.Game.SkillLevel(tId) >= tCount;

            case Define.QuestType.Unknown:
            case Define.QuestType.Elimination:
            case Define.QuestType.Visit:
            case Define.QuestType.SurviveExtract:
            case Define.QuestType.PlaceItem:
            case Define.QuestType.Mark:
                return current >= tCount;

            default:
                return false;
        }
    }

    /// <summary>
    /// 모든 퀘스트 목표가 완료되었는지 확인합니다.
    /// </summary>
    public bool IsObjectiveComplete()
    {
        if (targets == null ||
            targets.Count == 0)
        {
            return true;
        }

        foreach (QuestTargetData target in targets)
        {
            if (target == null)
            {
                continue;
            }

            if (!IsObjectiveCompleteFor(
                    target.targetType,
                    target.targetId,
                    target.targetCount,
                    target.requireFoundInRaid,
                    target.currentCount))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// 퀘스트의 골드 및 경험치 보상 합계를 반환합니다.
    /// </summary>
    public (int gold, int exp) DisplayTotalReward()
    {
        int gold = 0;
        int exp = 0;

        if (rewardsExtended == null)
        {
            return (gold, exp);
        }

        foreach (QuestRewardData reward in rewardsExtended)
        {
            if (reward == null)
            {
                continue;
            }

            if (reward.type == Define.QuestRewardType.Gold)
            {
                gold += reward.rewardGold;
            }
            else if (reward.type == Define.QuestRewardType.Exp)
            {
                exp += reward.rewardExp;
            }
        }

        return (gold, exp);
    }

    /// <summary>
    /// 퀘스트의 아이템 보상 목록을 반환합니다.
    /// </summary>
    public List<RewardItem> DisplayRewardItems()
    {
        List<RewardItem> items = new List<RewardItem>();

        if (rewardsExtended == null)
        {
            return items;
        }

        foreach (QuestRewardData reward in rewardsExtended)
        {
            if (reward == null ||
                reward.type != Define.QuestRewardType.Item)
            {
                continue;
            }

            items.Add(new RewardItem
            {
                ItemId = reward.itemId,
                itemCount = reward.itemCount
            });
        }

        return items;
    }

    /// <summary>
    /// 퀘스트 목표별 현재 진행률을 반환합니다.
    /// </summary>
    public List<(int current, int count, string desc, bool fir)> DisplayProgressList()
    {
        List<(int, int, string, bool)> progress =
            new List<(int, int, string, bool)>();

        if (targets == null)
        {
            return progress;
        }

        foreach (QuestTargetData target in targets)
        {
            if (target == null)
            {
                continue;
            }

            int display =
                DisplayProgressCountFor(
                    target.targetType,
                    target.targetId,
                    target.targetCount,
                    target.requireFoundInRaid,
                    target.currentCount);

            progress.Add(
                (
                    display,
                    target.targetCount,
                    target.targetDescription,
                    target.requireFoundInRaid
                ));
        }

        return progress;
    }

    /// <summary>
    /// 레이드 종료 상태에서 이 퀘스트가 실패해야 하는지 판정합니다.
    /// </summary>
    public bool ShouldFailOnRaidEnd(RaidState endState)
    {
        switch (failCondition)
        {
            case Define.QuestFailCondition.OnDeath:
                return endState == RaidState.Failed || endState == RaidState.Mia;
            case Define.QuestFailCondition.SingleRaid:
                return !IsObjectiveComplete();
            default:
                return false;
        }
    }

    // 완료(제출) 버튼을 눌러도 되는 상태인지. 레이드 중에는 상인 UI 자체가 열리지 않는 게
    // 정상이지만, 방어적으로 한 번 더 막는다.
    public bool CanComplete()
    {
        if (!isAccept || isClear) return false;
        if (MissionManager.State == RaidState.InRaid) return false;
        return IsObjectiveComplete();
    }
    /// <summary>
    /// 모든 선행 퀘스트가 완료되었는지 확인합니다.
    /// </summary>
    public bool ArePrerequisitesCleared()
    {
        if (preQuestIds == null || preQuestIds.Count == 0)
        {
            return true;
        }

        foreach (int preId in preQuestIds)
        {
            if (!Managers.Game.IsQuestCleared(preId))
            {
                return false;
            }
        }

        return true;
    }

    // 레벨/상인 우호도/선행퀘스트 조건을 한 곳에서 통합 판정.
    public bool IsLocked()
    {
        return Managers.Game.Level < minLevel
            || Managers.Game.GetTraderLoyaltyLevel(traderId) < requiredLoyaltyLevel
            || !ArePrerequisitesCleared();
    }

    // 퀘스트 성공 처리. HandOverItem 타입은 인벤토리에서 실제로 아이템을 차감한 뒤에만 성공 처리한다.
    // targets 리스트를 순회하므로 목표가 1개든 N개든 동일한 루프 하나로 처리된다.
    /// <summary>
    /// 퀘스트 제출 조건을 확인하고 필요한 아이템을 차감합니다.
    /// </summary>
    public bool TryQuestClear()
    {
        if (!CanComplete())
        {
            return false;
        }

        if (!Managers.Game.Inventory.TryConsumeQuestItems(targets))
        {
            return false;
        }

        QuestClear();
        return true;
    }

    // 퀘스트 성공. 골드/EXP/아이템은 즉시 지급하지 않고 메신저 우편함(QuestMailService)으로 보내
    // 보험 반환과 동일하게 플레이어가 직접 "받기"를 눌러야 지급되도록 한다(타르코프 방식).
    // 우호도는 협상/잠금해제에 즉시 영향을 주는 값이라 예외적으로 즉시 반영한다.
    void QuestClear()
    {
        isClear = true;
        Managers.Game.AddTraderLoyalty(traderId, loyaltyGain);

        // 수락 목록(CurrentQuest)에서 완료 목록(ClearQuest)으로 옮긴다.
        // 이 이동이 없으면 선행 퀘스트 해금과 IsQuestCleared 검사가 계속 실패한다.
        Managers.Game.RefreshQuest();

        string clearLine = GetDialogue("Clear");
        Managers.Game.QuestMail?.Enqueue(this, clearLine);
    }

    /// <summary>
    /// 아이템을 제외한 퀘스트 보상을 지급합니다.
    /// </summary>
    public void GrantNonItemRewards()
    {
        if (rewardsExtended == null)
        {
            return;
        }

        foreach (QuestRewardData reward in rewardsExtended)
        {
            if (reward == null)
            {
                continue;
            }

            switch (reward.type)
            {
                case Define.QuestRewardType.Gold:
                    Managers.Game.Gold += reward.rewardGold;
                    RaidStats.AddGold(reward.rewardGold);
                    break;

                case Define.QuestRewardType.Exp:
                    Managers.Game.Exp += reward.rewardExp;
                    RaidStats.AddExp(reward.rewardExp);
                    break;

                case Define.QuestRewardType.Item:
                    break;

                default:
                    Debug.LogWarning(
                        $"[QuestData] 알 수 없는 RewardType: " +
                        $"'{reward.rewardType}' (QuestId={id})");
                    break;
            }
        }
    }

    /// <summary>
    /// 아이템 보상 인스턴스를 생성합니다.
    /// </summary>
    public List<ItemData> BuildItemRewardInstances()
    {
        List<ItemData> items =
            new List<ItemData>();

        if (rewardsExtended == null)
        {
            return items;
        }

        foreach (QuestRewardData reward in rewardsExtended)
        {
            if (reward == null ||
                reward.type != Define.QuestRewardType.Item)
            {
                continue;
            }

            for (int i = 0; i < reward.itemCount; i++)
            {
                ItemData item =
                    Managers.Data.CallItem(reward.itemId);

                if (item != null)
                {
                    items.Add(item);
                }
            }
        }

        return items;
    }

}