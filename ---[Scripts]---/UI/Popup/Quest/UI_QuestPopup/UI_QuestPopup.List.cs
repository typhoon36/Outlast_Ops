using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/*
 * File : UI_QuestPopup.List.cs
 * Desc: UI_QuestPopup의 표시용 퀘스트 조회, 목록 구성, 필터
 */
public partial class UI_QuestPopup
{
    #region === Quest Data ===
    /// <summary>
    /// 현재 수락 중이거나 완료된 런타임 퀘스트를 조회합니다.
    /// </summary>
    QuestData FindRuntimeQuest(int questId)
    {
        return Managers.Game.TryGetRuntimeQuest(questId, out QuestData quest) ? quest : null;
    }

    /// <summary>
    /// 화면에 표시할 퀘스트 데이터를 반환합니다.
    /// 수락 전에는 마스터 데이터를 반환하고, 수락 후에는 런타임 데이터를 반환합니다.
    /// </summary>
    QuestData GetDisplayQuest(QuestData masterQuest)
    {
        if (masterQuest.IsNull() == true) return null;

        return FindRuntimeQuest(masterQuest.id) ?? masterQuest;
    }
    #endregion

    #region === Quest List & Filter ===
    /// <summary>
    /// 토글 상태를 반환합니다.
    /// </summary>
    bool GetToggleValue(Gameobjects gameObjectType)
    {
        GameObject target = GetObject((int)gameObjectType);

        if (target.IsNull() == true) return false;

        Toggle toggle = target.GetComponent<Toggle>();

        return toggle != null && toggle.isOn;
    }

    /// <summary>
    /// 퀘스트 목록을 다시 구성합니다.
    /// </summary>
    void FillQuestList(List<int> questIds)
    {
        GameObject content = GetObject((int)Gameobjects.QuestListContent);

        if (content == null) return;

        // 기존 목록 제거 (Poolable 자식은 풀로 반납)
        content.transform.DestroyAllChildren(true);
        ConfigureQuestListLayout(content);

        if (questIds == null) return;

        bool showCleared
            = GetToggleValue(Gameobjects.ShowClearedToggle);

        bool showLocked
            = GetToggleValue(Gameobjects.ShowLockedToggle);

        QuestData firstDisplayedQuest = null;

        foreach (int questId in questIds)
        {
            QuestData displayedQuest = TryAddQuestSlot(content.transform, questId, showCleared, showLocked);
            if (firstDisplayedQuest == null && displayedQuest != null)
                firstDisplayedQuest = displayedQuest;
        }

        _selectedQuest = firstDisplayedQuest;
        if (_selectedQuest != null)
        {
            SetSelectedQuestRow(_selectedQuest.id);
            ShowQuestDetail(_selectedQuest);
        }
        else
        {
            HideDetailPanel();
        }
    }

    /// <summary>
    /// 조건에 맞는 퀘스트 슬롯을 생성하고 표시할 퀘스트 데이터를 반환합니다.
    /// </summary>
    QuestData TryAddQuestSlot(Transform parent, int questId, bool showCleared, bool showLocked)
    {
        if (Managers.Data.TryGetQuest(questId, out QuestData masterQuest) == false)
        {
            return null;
        }

        QuestData displayQuest = GetDisplayQuest(masterQuest);
        bool isLocked = masterQuest.IsLocked();

        if (displayQuest.isClear && showCleared == false) return null;
        if (isLocked && showLocked == false) return null;

        UI_ShopQuestSlot questSlot = Managers.UI.MakeSubItem<UI_ShopQuestSlot>(parent);
        RectTransform slotRect = questSlot.GetComponent<RectTransform>();
        slotRect.localScale = Vector3.one;
        slotRect.anchoredPosition = Vector2.zero;
        questSlot.SetInfo(displayQuest, OnQuestSelected, displayQuest.IsLocked());

        return displayQuest;
    }

    /// <summary>
    /// 완료 및 잠금 필터 변경을 처리합니다.
    /// </summary>
    void OnFilterToggleChanged(bool _)
    {
        RefreshQuestList();
    }

    /// <summary>
    /// 퀘스트 목록을 한 행씩 세로로 배치합니다.
    /// </summary>
    static void ConfigureQuestListLayout(GameObject content)
    {
        // LayoutGroup은 오브젝트당 1개만 붙을 수 있어서, enabled=false로는 VerticalLayoutGroup을
        // 추가할 수 없다. Grid가 남아 있으면 제거한다. (프리팹을 고치면 이 분기는 실행되지 않음)
        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            UnityEngine.Object.DestroyImmediate(grid);
        }

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout == null)
        {
            layout = content.AddComponent<VerticalLayoutGroup>();
        }

        if (layout == null) return;   // 방어: 추가 실패해도 목록 생성이 끊기지 않게

        layout.spacing = 8;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = content.AddComponent<ContentSizeFitter>();
        }

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }
    #endregion
}