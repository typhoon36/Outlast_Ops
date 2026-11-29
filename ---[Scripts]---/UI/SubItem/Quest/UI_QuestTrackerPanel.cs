using System.Collections.Generic;
using UnityEngine;
using Scripts.UI.SubItem;

/*
 * File : UI_QuestTrackerPanel.cs
 * Desc: 임무 추적 패널. UI_InvenPopup의 CharacterPanelHost 아래에 생성되어 탭으로 전환된다.
 *       인벤 팝업이 열릴 때 항상 함께 만들어지므로, 임무 탭을 열기 전에도
 *       퀘스트 전용 그리드(GetQuestItemRaidGrid)에 접근할 수 있다.
 */
public class UI_QuestTrackerPanel : UI_Base
{

    enum Gameobjects
    {
        QuestListContent,
        QuestItemRaidGrid,
        QuestItemStorageGrid,
    }

    enum Buttons
    {
        //일반 임무 버튼
        MissionViewButton,
        //StoryViewButton,//스토리는 스토리가 추가되면 추가 예정
        //DailyMissionViewButton,//일일 임무가 추가되면 추가 예정

        //퀘스트 아이템 전용 인벤토리로 이동,퀘스트 아이템 전용 창고으로 이동
        QuestItemRaidGridButton, //퀘스트 아이템 전용 인벤토리로 아이템들 모두 이동
        QuestItemStorageGridButton,//퀘스트 아이템 전용 창고로 아이템들 모두 이동
    }

    IReadOnlyList<TraderData> _allTraders;
    UI_QuestTrackerSlot _expandedSlot;
    UI_GridContainer _questStorageGrid;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindObject(typeof(Gameobjects));
        BindObject(typeof(Buttons));


        GetObject(typeof(Buttons), (int)Buttons.MissionViewButton)?.BindEvent(
            _ => FillTrackedQuestList(), Define.UIEvent.Click);
        GetObject(typeof(Buttons), (int)Buttons.QuestItemRaidGridButton)?.BindEvent(
            _ => TransferQuestStorageToRaidGrid(), Define.UIEvent.Click);
        GetObject(typeof(Buttons), (int)Buttons.QuestItemStorageGridButton)?.BindEvent(
            _ => TransferRaidGridToQuestStorage(), Define.UIEvent.Click);

        return true;
    }

    /// <summary>
    /// 임무 탭이 열릴 때 인벤 팝업이 호출한다.
    /// </summary>
    public void Refresh()
    {
        if (MissionManager.State == RaidState.InRaid) return;

        _allTraders = Managers.Data.Traders;

        FillTrackedQuestList();
        RestoreQuestStorageToGrid();
    }

    void OnDestroy()
    {
        SaveQuestStorageToManager();
    }

    #region Quest Storage
    /// <summary>
    /// 저장된 퀘스트 창고 아이템을 UI 그리드에 복원합니다.
    /// </summary>
    void RestoreQuestStorageToGrid()
    {
        GameObject storageObject =
            GetObject((int)Gameobjects.QuestItemStorageGrid);

        if (storageObject.IsNull() == true) return;

        _questStorageGrid =
            storageObject.GetComponent<UI_GridContainer>();

        if (_questStorageGrid == null)
        {
            return;
        }

        foreach (KeyValuePair<int, ItemData> pair in Managers.Game.QuestStorageItem)
        {
            if (pair.Value == null)
            {
                continue;
            }

            _questStorageGrid.TryAdd(pair.Value);
        }

        Managers.Game.QuestStorageItem.Clear();
    }

    /// <summary>
    /// UI 그리드의 퀘스트 창고 아이템을 GameManager에 저장합니다.
    /// </summary>
    void SaveQuestStorageToManager()
    {
        if (_questStorageGrid == null)
        {
            return;
        }

        Managers.Game.QuestStorageItem.Clear();

        int index = 0;

        foreach (Transform child in _questStorageGrid.transform)
        {
            UI_GridItem gridItem =
                child.GetComponent<UI_GridItem>();

            if (gridItem != null && gridItem.Item != null)
            {
                Managers.Game.QuestStorageItem[index++] =
                    gridItem.Item;
            }
        }
    }
    #endregion

    #region Quest Tracking
    /// <summary>
    /// 퀘스트를 발주한 상인을 찾습니다.
    /// </summary>
    TraderData FindOwnerTrader(int questId)
    {
        if (_allTraders == null)
        {
            return null;
        }

        foreach (TraderData trader in _allTraders)
        {
            if (trader.availableQuestIds != null &&
                trader.availableQuestIds.Contains(questId))
            {
                return trader;
            }
        }

        return null;
    }

    /// <summary>
    /// 진행 중인 런타임 퀘스트를 추적 목록에 표시합니다.
    /// </summary>
    void FillTrackedQuestList()
    {
        GameObject content = GetObject((int)Gameobjects.QuestListContent);

        if (content == null)
        {
            return;
        }

        // 기존 슬롯 제거 (Poolable 자식은 풀로 반납)
        content.transform.DestroyAllChildren(true);

        _expandedSlot = null;

        foreach (QuestData quest in Managers.Game.CurrentQuests)
        {
            AddQuestSlot(content.transform, quest);
        }
    }

    /// <summary>
    /// 런타임 퀘스트 하나를 추적 목록에 추가합니다.
    /// </summary>
    void AddQuestSlot(Transform parent, QuestData quest)
    {
        if (quest == null)
        {
            return;
        }

        TraderData owner = FindOwnerTrader(quest.id);

        UI_QuestTrackerSlot slot =
            Managers.UI.MakeSubItem<UI_QuestTrackerSlot>(
                parent: parent);

        slot.SetInfo(
            quest,
            owner,
            OnSlotClicked);
    }
    #endregion

    #region Event Handlers
    /// <summary>
    /// 선택된 퀘스트의 상세 영역을 열고 닫습니다.
    /// </summary>
    void OnSlotClicked(QuestData quest, UI_QuestTrackerSlot slot)
    {
        if (_expandedSlot == slot)
        {
            slot.SetExpanded(false);
            _expandedSlot = null;
            return;
        }

        if (_expandedSlot != null)
        {
            _expandedSlot.SetExpanded(false);
        }

        slot.SetExpanded(true);
        _expandedSlot = slot;
    }

    /// <summary>
    /// 창고에 보관 중인 퀘스트 아이템을 전용 인벤토리로 이동합니다.
    /// </summary>
    void TransferQuestStorageToRaidGrid()
    {
        UI_GridContainer raidGrid = GetQuestItemRaidGrid();
        TransferAll(_questStorageGrid, raidGrid);
    }

    /// <summary>
    /// 전용 인벤토리의 퀘스트 아이템을 창고로 이동합니다.
    /// </summary>
    void TransferRaidGridToQuestStorage()
    {
        UI_GridContainer raidGrid = GetQuestItemRaidGrid();
        TransferAll(raidGrid, _questStorageGrid);
    }

    /// <summary>
    /// 퀘스트 전용 인벤토리의 그리드 컴포넌트를 가져옵니다.
    /// </summary>
    public UI_GridContainer GetQuestItemRaidGrid()
    {
        GameObject raidGridObject =
            GetObject((int)Gameobjects.QuestItemRaidGrid);
        UI_GridContainer raidGrid =
            raidGridObject != null
                ? raidGridObject.GetComponent<UI_GridContainer>()
                : null;

        if (raidGrid == null)
        {
            Debug.LogError("퀘스트 전용 인벤토리 그리드를 찾을 수 없습니다.", this);
        }

        return raidGrid;
    }

    /// <summary>
    /// 원본 그리드의 아이템을 대상 그리드로 옮기고 창고 상태를 저장합니다.
    /// 공간이 부족한 아이템은 원본 그리드에 남깁니다.
    /// </summary>
    void TransferAll(UI_GridContainer source, UI_GridContainer destination)
    {
        if (source == null || destination == null)
        {
            Debug.LogError("퀘스트 아이템 이동에 필요한 그리드가 없습니다.", this);
            return;
        }

        List<ItemData> items = new List<ItemData>();

        foreach (UI_GridItem gridItem in source.GetPlacedItems())
        {
            if (gridItem?.Item != null)
            {
                items.Add(gridItem.Item);
            }
        }

        foreach (ItemData item in items)
        {
            if (!destination.TryAdd(item))
            {
                Debug.LogWarning(
                    $"퀘스트 아이템 이동 공간이 부족합니다: {item.itemName}", this);
                continue;
            }

            source.RemoveItem(source.FindGridItem(item));
        }

        SaveQuestStorageToManager();
    }

    #endregion
}