using UnityEngine;
using UnityEngine.EventSystems;

/*
 * File : UI_QuestPopup.Actions.cs
 * Desc: UI_QuestPopup의 수락/완료 버튼 처리
 */
public partial class UI_QuestPopup
{
    #region === Quest Actions ===
    /// <summary>
    /// 퀘스트 수락 버튼을 처리합니다.
    /// </summary>
    void OnClickAcceptButton(PointerEventData eventData)
    {
        if (_selectedQuest.IsNull() == true) return;

        QuestData masterQuest
            = Managers.Data.TryGetQuest(_selectedQuest.id, out QuestData quest) ? quest : null;

        if (masterQuest.IsNull() == true) return;

        if (Managers.Game.AcceptQuest(masterQuest))
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo(Loc.Format("임무 수락: {0}",
                Loc.Get(masterQuest.titleName)),
                Color.green);

            RefreshQuestList();
        }
    }

    /// <summary>
    /// 퀘스트 완료 버튼을 처리합니다.
    /// </summary>
    void OnClickCompleteButton(PointerEventData eventData)
    {
        if (_selectedQuest.IsNull() == true) return;

        // 한 버튼을 재사용: 아직 수락 전이면 수락 처리
        QuestData display = GetDisplayQuest(_selectedQuest);

        // 완료한/잠긴 임무: UI_EventHandler는 Button.interactable과 무관하게 클릭을 받으므로 여기서도 차단
        if (display == null || display.isClear || _selectedQuest.IsLocked()) return;

        if (!display.isAccept)
        {
            OnClickAcceptButton(eventData);
            return;
        }

        QuestData runtimeQuest = FindRuntimeQuest(_selectedQuest.id);

        if (runtimeQuest == null) return;

        if (runtimeQuest.TryQuestClear())
        {
            Managers.UI.MakeSubItem<UI_Guide>().
                SetInfo(Loc.Format("임무 완료",
                Loc.Get(runtimeQuest.titleName)), Color.green);

            RefreshQuestList();
        }
        else
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("아직 완료 조건을 달성하지 못했습니다.", Color.red);
        }
    }
    #endregion
}