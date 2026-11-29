using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 * File : UI_QuestPopup.Layout.cs
 * Desc: UI_QuestPopup 상세 패널을 코드로 배치하는 부분.
 *       TODO(구조): 앵커 값이 코드에 고정되어 있다. 프리팹으로 옮기면 이 파일의 대부분을 없앨 수 있다.
 */
public partial class UI_QuestPopup
{

    #region === Detail UI Construction ===
    /// <summary>
    /// 상세 패널의 이미지, 텍스트, 목표 및 보상 영역을 배치합니다.
    /// </summary>
    void ConfigureDetailPanel()
    {
        GameObject panel = GetObject((int)Gameobjects.QuestDetailPanel);
        if (panel == null)
        {
            return;
        }

        TextMeshProUGUI title = GetText((int)Texts.DetailTitleText);
        TextMeshProUGUI description = GetText((int)Texts.DetailDescText);
        TextMeshProUGUI objectiveHeader = GetText((int)Texts.DetailObjectiveText);
        TextMeshProUGUI rewardHeader = GetText((int)Texts.DetailRewardText);
        TextMeshProUGUI region = GetText((int)Texts.RegionText);
        TextMeshProUGUI completed = GetText((int)Texts.CompleteText);
        GameObject rewardContent = GetObject((int)Gameobjects.RewardListContent);
        Transform descriptionPanel = panel.transform.Find("DescPanel");
        // 목표 영역: ObjectivePanel(배경) 안에 DetailObjectiveText가 들어 있고, ObjectiveTitleText는 그 위의 "목표" 제목이다.
        Transform objectivePanel = panel.transform.Find("ObjectivePanel");
        Transform objectiveTitle = panel.transform.Find("ObjectiveTitleText");
        Transform previewImageObject = descriptionPanel != null
            ? descriptionPanel.Find("Image")
            : null;
        _questPreviewImage = previewImageObject != null
            ? previewImageObject.GetComponent<Image>()
            : null;
        List<Transform> retained = new List<Transform>();

        if (descriptionPanel != null)
        {
            retained.Add(descriptionPanel);
        }
        else
        {
            Debug.LogWarning("[UI_QuestPopup] QuestDetailPanel/DescPanel을 찾을 수 없습니다.");
        }

        if (_questPreviewImage == null)
        {
            Debug.LogWarning("[UI_QuestPopup] QuestDetailPanel/DescPanel/Image의 Image 컴포넌트를 찾을 수 없습니다.");
        }

        if (objectivePanel != null)
        {
            retained.Add(objectivePanel);
        }
        else
        {
            Debug.LogWarning("[UI_QuestPopup] QuestDetailPanel/ObjectivePanel을 찾을 수 없습니다.");
        }

        if (objectiveTitle != null)
        {
            retained.Add(objectiveTitle);
        }
        else
        {
            Debug.LogWarning("[UI_QuestPopup] QuestDetailPanel/ObjectiveTitleText를 찾을 수 없습니다.");
        }

        AddToDetailPanel(title != null ? title.transform : null, panel.transform, retained);
        AddToDetailPanel(region != null ? region.transform : null, panel.transform, retained);
        AddToDetailPanel(completed != null ? completed.transform : null, panel.transform, retained);
        AddToDetailPanel(description != null ? description.transform : null, panel.transform, retained);
        // DetailObjectiveText는 ObjectivePanel의 자식으로 그대로 둔다. (패널 배경 위에 글자가 보이도록)
        AddToDetailPanel(rewardHeader != null ? rewardHeader.transform : null, panel.transform, retained);
        AddToDetailPanel(rewardContent != null ? rewardContent.transform : null, panel.transform, retained);

        for (int i = panel.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = panel.transform.GetChild(i);
            if (!retained.Contains(child))
            {
                child.gameObject.SetActive(false);
            }
        }

        SetDetailRect(title != null ? title.rectTransform : null,
            new Vector2(0.02f, 0.91f), new Vector2(0.60f, 0.99f));
        SetDetailRect(region != null ? region.rectTransform : null,
            new Vector2(0.62f, 0.91f), new Vector2(0.84f, 0.99f));
        SetDetailRect(completed != null ? completed.rectTransform : null,
            new Vector2(0.86f, 0.91f), new Vector2(0.98f, 0.99f));
        SetDetailRect(description != null ? description.rectTransform : null,
            new Vector2(0.40f, 0.59f), new Vector2(0.98f, 0.89f));
        // "목표" 제목은 ObjectiveTitleText가, 목표 줄들은 ObjectivePanel 안의 DetailObjectiveText가 표시한다.
        SetDetailRect(objectiveTitle != null ? objectiveTitle.GetComponent<RectTransform>() : null,
            new Vector2(0.02f, 0.47f), new Vector2(0.60f, 0.56f));
        SetDetailRect(objectivePanel != null ? objectivePanel.GetComponent<RectTransform>() : null,
            new Vector2(0.02f, 0.22f), new Vector2(0.98f, 0.46f));
        // 패널 안쪽 여백 20px로 꽉 채운다.
        SetDetailRect(objectiveHeader != null ? objectiveHeader.rectTransform : null,
            Vector2.zero, Vector2.one, 20f);
        SetDetailRect(rewardHeader != null ? rewardHeader.rectTransform : null,
            new Vector2(0.02f, 0.14f), new Vector2(0.98f, 0.21f));
        SetDetailRect(rewardContent != null ? rewardContent.GetComponent<RectTransform>() : null,
            new Vector2(0.20f, 0.02f), new Vector2(0.98f, 0.13f));

        if (description != null)
        {
            description.alignment = TextAlignmentOptions.TopLeft;
        }

        if (objectiveHeader != null)
        {
            objectiveHeader.alignment = TextAlignmentOptions.TopLeft;
            objectiveHeader.richText = true;
            objectiveHeader.textWrappingMode = TextWrappingModes.Normal;
            objectiveHeader.enableAutoSizing = true; // 목표 줄 수가 많아도 영역 안에 맞춘다.
            objectiveHeader.fontSizeMax = 38;
            objectiveHeader.fontSizeMin = 18;
        }

        if (objectiveTitle != null)
        {
            TextMeshProUGUI objectiveTitleText = objectiveTitle.GetComponent<TextMeshProUGUI>();
            if (objectiveTitleText != null)
            {
                objectiveTitleText.alignment = TextAlignmentOptions.MidlineLeft;
                objectiveTitleText.enableAutoSizing = true;
                objectiveTitleText.fontSizeMax = 55;
                objectiveTitleText.fontSizeMin = 18;
            }
        }

        if (rewardHeader != null)
        {
            rewardHeader.alignment = TextAlignmentOptions.MidlineLeft;
        }
    }

    /// <summary>
    /// 상세 UI 항목을 패널 바로 아래로 이동하고 보존 목록에 등록합니다.
    /// </summary>
    static void AddToDetailPanel(Transform item, Transform panel, List<Transform> retained)
    {
        if (item == null)
        {
            return;
        }

        item.SetParent(panel, false);
        retained.Add(item);
    }

    /// <summary>
    /// RectTransform을 패널 비율에 맞춰 배치합니다.
    /// </summary>
    static void SetDetailRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, float inset = 0f)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }
    #endregion
}