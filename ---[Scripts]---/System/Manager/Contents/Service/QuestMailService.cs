using System;
using System.Collections.Generic;
using UnityEngine;
using Scripts.UI.SubItem;

public enum QuestMailKind { Clear = 0, Accept = 1, Fail = 2 }
// 퀘스트 완료 시 즉시 지급하지 않고 메신저 우편함에 쌓아두는 항목.
// InsuranceEntry와 달리 "반환 대기(Queue)" 개념이 없다 - 완료 즉시 도착(Mailbox)한다.
[Serializable]
public class QuestMailEntry
{
    public QuestData quest;        // rewardsExtended/traderId/titleName 소스로 그대로 재사용
    public QuestMailKind kind = QuestMailKind.Clear;  // 기존 세이브는 0(Clear)로 읽혀 그대로 동작
    public bool isRead;                               // 메시지 전용 항목의 읽음 표시

    public bool IsRewardMail => kind == QuestMailKind.Clear;

    public string dialogueText;    // QuestDialogue "Clear" 대사. 없으면 빈 문자열.
    public long arrivalTimeTicks;  // 표시용(정렬/추후 만료 등에 대비)

    // "받기" 클릭 시점에 골드/EXP/바터를 이미 지급했는지.
    // 한 번만 true로 바뀌고, 같은 항목을 다시 열어도 중복 지급되지 않도록 막는 가드.
    public bool nonItemRewardsGranted;

    // 아직 플레이어 인벤토리로 안 들어간 Item 타입 보상 실물.
    // ItemData는 abstract라 [SerializeReference]가 없으면 JsonUtility가 하위 타입 정보를
    // 잃을 수 있으므로 다형성 직렬화를 명시한다.
    [SerializeReference]
    public List<ItemData> pendingItems = new List<ItemData>();
}

// 퀘스트 보상 우편함 서비스. 아이템은 실제로 인벤토리에 들어갈 때까지 지급하지 않는다.
// 골드/EXP/바터언락은 즉시 확정 보상이라 "받기"를 누른 시점에 바로 지급한다.
public class QuestMailService
{
    List<QuestMailEntry> _mailbox;

    public QuestMailService(List<QuestMailEntry> saved)
    {
        _mailbox = saved ?? new List<QuestMailEntry>();
    }

    public List<QuestMailEntry> Mailbox => _mailbox;

    /// <summary>
    /// 완료된 퀘스트를 우편함에 추가합니다.
    /// 같은 퀘스트의 미수령 우편이 이미 있으면 추가하지 않습니다.
    /// </summary>
    public void Enqueue(
        QuestData quest,
        string dialogueText)
    {
        if (quest == null)
        {
            return;
        }

        if (_mailbox == null)
        {
            _mailbox = new List<QuestMailEntry>();
        }

        foreach (QuestMailEntry existing in _mailbox)
        {
            if (existing != null
                && existing.IsRewardMail && existing.quest != null
                && existing.quest.id == quest.id && !existing.nonItemRewardsGranted)
            {
                return;
            }
        }

        _mailbox.Add(
            new QuestMailEntry
            {
                quest = quest,
                dialogueText = dialogueText ?? string.Empty,
                arrivalTimeTicks = DateTime.UtcNow.Ticks,
                nonItemRewardsGranted = false,
                pendingItems = new List<ItemData>()
            });

        Managers.Game.SaveGame();
    }

    /// <summary>
    /// 퀘스트 우편의 보상을 수령합니다.
    /// </summary>
    public List<ItemData> Collect(QuestMailEntry entry)
    {
        if (entry == null ||
            !entry.IsRewardMail ||
            entry.quest == null ||
            _mailbox == null ||
            !_mailbox.Contains(entry))
        {
            return null;
        }

        if (entry.pendingItems == null)
        {
            entry.pendingItems = new List<ItemData>();
        }

        if (!entry.nonItemRewardsGranted)
        {
            entry.quest.GrantNonItemRewards();

            entry.pendingItems =
                entry.quest.BuildItemRewardInstances();

            entry.nonItemRewardsGranted = true;

            if (entry.pendingItems == null)
            {
                entry.pendingItems = new List<ItemData>();
            }

            if (entry.pendingItems.Count == 0)
            {
                _mailbox.Remove(entry);
            }

            Managers.Game.SaveGame();
        }

        return entry.pendingItems;
    }

    /// <summary>
    /// 수령한 아이템을 우편에서 제거합니다.
    /// </summary>
    public void ConfirmItemCollected(
        QuestMailEntry entry,
        ItemData item)
    {
        if (entry == null ||
            item == null ||
            entry.pendingItems == null ||
            _mailbox == null)
        {
            return;
        }

        if (!_mailbox.Contains(entry))
        {
            return;
        }

        entry.pendingItems.Remove(item);

        if (entry.pendingItems.Count == 0 &&
            entry.nonItemRewardsGranted)
        {
            _mailbox.Remove(entry);
        }

        Managers.Game.SaveGame();
    }

    /// <summary>
    /// 보상 없는 대사 메시지(수락/실패)를 줄마다 한 건씩 추가합니다.
    /// 대사가 없으면 기본 문구 한 줄을 보냅니다. 저장은 다음 SaveGame 시점에 반영됩니다.
    /// </summary>
    public void EnqueueMessages(QuestData quest, QuestMailKind kind, List<string> lines)
    {
        if (quest == null || kind == QuestMailKind.Clear) return;
        if (_mailbox == null) _mailbox = new List<QuestMailEntry>();

        if (lines == null || lines.Count == 0)
        {
            // 기본 문구는 세이브에 박지 않는다. 빈 문자열만 저장하고,
            // 메신저 화면(UI_MessengerRow)이 종류(kind)와 퀘스트 제목으로 현재 언어에 맞게 만든다.
            lines = new List<string> { string.Empty };
        }

        foreach (string line in lines)
        {
            _mailbox.Add(new QuestMailEntry
            {
                quest = quest,
                kind = kind,
                dialogueText = line ?? string.Empty,
                arrivalTimeTicks = DateTime.UtcNow.Ticks,
                nonItemRewardsGranted = true,   // 지급할 보상 없음
                pendingItems = new List<ItemData>()
            });
        }
    }

    public void MarkRead(QuestMailEntry entry)
    {
        if (entry != null && !entry.IsRewardMail) entry.isRead = true;
    }

    /// <summary>읽은 메시지를 정리합니다. 메신저를 열 때 호출합니다.</summary>
    public void PruneReadMessages()
    {
        _mailbox?.RemoveAll(e => e != null && !e.IsRewardMail && e.isRead);
    }
}