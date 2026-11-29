using Scripts.UI.SubItem;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 * File : UI_QuestPopup.Detail.cs
 * Desc: UI_QuestPopup의 퀘스트 선택, 상세 표시, 목표 행, 보상 아이콘
 */
public partial class UI_QuestPopup
{
    // 목표 텍스트 색 (rich text)
    const string ObjectiveCompleteHex = "35D8FF";
    const string ObjectiveFirHex = "FFA500";

    // 보상 아이콘 경로
    const string GoldIconPath = "Art/UI/Cyberpunk RPG GUI Pack/Icons5/Icon_Money1";
    const string ExpIconPath = "Art/UI/Cyberpunk RPG GUI Pack/14Victory/EXP_";
    const string QuestImagePath = "Art/UI/Quest/Image/";

    // 보상 아이콘 크기. EXP 아이콘만 따로 지정한다. (골드는 프리팹 기본 크기 사용)
    static readonly Vector2 ExpIconSize = new Vector2(170f, 90f);

    #region === Quest Selection & Detail ===
    /// <summary>
    /// 퀘스트를 선택합니다.
    /// </summary>
    void OnQuestSelected(QuestData quest)
    {
        _selectedQuest = quest;
        SetSelectedQuestRow(quest.id);
        ShowQuestDetail(quest);
    }

    /// <summary>
    /// 선택한 퀘스트 행만 강조 표시합니다.
    /// </summary>
    void SetSelectedQuestRow(int questId)
    {
        GameObject content = GetObject((int)Gameobjects.QuestListContent);
        if (content == null) return;

        foreach (Transform child in content.transform)
        {
            UI_ShopQuestSlot slot = child.GetComponent<UI_ShopQuestSlot>();
            slot?.SetSelected(slot.QuestId == questId);
        }
    }

    /// <summary>
    /// 선택한 퀘스트의 제목, 삽화, 목표와 보상을 표시합니다.
    /// </summary>
    void ShowQuestDetail(QuestData quest)
    {
        if (quest == null) return;

        QuestData displayQuest = GetDisplayQuest(quest);
        if (displayQuest == null) return;

        GetObject((int)Gameobjects.QuestDetailPanel)?.SetActive(true);

        SetText(Texts.DetailTitleText, Loc.Get(displayQuest.titleName));
        SetText(Texts.RegionText, Loc.Get(displayQuest.region));

        TextMeshProUGUI completeText = GetText((int)Texts.CompleteText);
        if (completeText != null)
        {
            completeText.text = Loc.Get("완료함");
            completeText.gameObject.SetActive(displayQuest.isClear);
        }

        SetText(Texts.DetailDescText, Loc.Get(displayQuest.description));

        if (_questPreviewImage != null)
        {
            Sprite questImage = string.IsNullOrEmpty(displayQuest.questImageName)
                ? null : Managers.Resource.Load<Sprite>(QuestImagePath + displayQuest.questImageName);
            _questPreviewImage.sprite = questImage;
            _questPreviewImage.gameObject.SetActive(questImage != null);
        }

        SetText(Texts.DetailObjectiveText, BuildObjectiveText(displayQuest));

        SetText(Texts.DetailRewardText,
            displayQuest.isClear
            ? Loc.Get("보상 (수령함)")
            : Loc.Get("보상"));

        FillRewardIcons(displayQuest);

        bool isLocked = quest.IsLocked();
        bool canAccept = !isLocked && !displayQuest.isClear && !displayQuest.isAccept;
        bool canComplete = !isLocked && !displayQuest.isClear && displayQuest.isAccept;

        // CompleteButton 하나를 상태별로 재사용: 미수락 → "임무 수락", 수락 중 → "임무 완료"
        GameObject actionButton = GetObject(typeof(Buttons), (int)Buttons.CompleteButton);
        if (actionButton != null)
        {
            actionButton.SetActive(true); // 숨기지 않고 상태에 따라 interactable만 전환 (미수락 임무를 다시 선택하면 재활성화)
            Button button = actionButton.GetComponent<Button>();
            if (button != null) button.interactable = canAccept || canComplete;
            TextMeshProUGUI label = actionButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = Loc.Get(canAccept ? "임무 수락" : "임무 완료");
        }
    }
    #endregion

    #region === Detail Content ===
    /// <summary>
    /// QuestTarget 시트의 TargetDescription을 한 줄씩 이어 붙여
    /// 프리팹의 DetailObjectiveText 하나에 표시할 문자열을 만든다.
    /// ("목표" 제목은 프리팹의 ObjectiveTitleText가 따로 표시한다.)
    /// </summary>
    static string BuildObjectiveText(QuestData quest)
    {
        StringBuilder sb = new StringBuilder();

        foreach (var target in quest.DisplayProgressList())
        {
            bool isComplete = target.count > 0 && target.current >= target.count;
            string line = $"{Loc.Get(target.desc)}  {target.current}/{target.count}";
            if (target.fir) line += $" <color=#{ObjectiveFirHex}>({Loc.Get("FIR 전용")})</color>";
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(line);
        }

        return sb.ToString();
    }

    /// <summary>
    /// 퀘스트 보상 아이콘을 표시합니다.
    /// </summary>
    void FillRewardIcons(QuestData quest)
    {
        GameObject content = GetObject((int)Gameobjects.RewardListContent);
        if (content == null || quest == null)
        {
            return;
        }

        content.transform.DestroyAllChildren(true);

        (int totalGold, int totalExp) = quest.DisplayTotalReward();
        if (totalGold > 0)
        {
            AddSpecialRewardIcon(content.transform, GoldIconPath, Loc.Format("골드\n+{0}", totalGold.ToString("N0")));
        }

        if (totalExp > 0)
        {
            AddSpecialRewardIcon(content.transform, ExpIconPath, Loc.Format("경험치\n+{0}", totalExp.ToString("N0")), ExpIconSize);
        }

        List<RewardItem> items = quest.DisplayRewardItems();
        if (items == null)
        {
            return;
        }

        foreach (RewardItem reward in items)
        {
            if (reward == null)
            {
                continue;
            }

            UI_QuestRewardIcon iconSlot =
                Managers.UI.MakeSubItem<UI_QuestRewardIcon>(content.transform);
            iconSlot.SetInfo(reward.ItemId, reward.itemCount);
        }
    }

    /// <summary>
    /// 아이템이 아닌 보상(골드·경험치)을 아이콘과 텍스트로 표시합니다.
    /// </summary>
    void AddSpecialRewardIcon(Transform parent, string iconPath, string label, Vector2? iconSize = null)
    {
        Sprite icon = Managers.Resource.Load<Sprite>(iconPath);
        if (icon == null)
        {
            Debug.LogWarning($"[UI_QuestPopup] 보상 아이콘을 불러오지 못했습니다: {iconPath}");
            return;
        }

        UI_QuestRewardIcon iconSlot =
            Managers.UI.MakeSubItem<UI_QuestRewardIcon>(parent);
        iconSlot.SetInfo(icon, label, iconSize);
    }
    #endregion
}