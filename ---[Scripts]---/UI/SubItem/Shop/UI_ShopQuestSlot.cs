using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/*
 * File : UI_ShopQuestSlot.cs
 * Desc : 퀘스트 팝업 목록에 표시하는 단일 행입니다.
 */
public class UI_ShopQuestSlot : UI_Base
{
    enum Texts
    {
        QuestTitleText,
        StatusText,
    }

    // 프리팹에 LayoutElement가 없을 때 쓰는 기본 행 높이 (UI_ShopQuestSlot 프리팹의 원래 높이)
    const float DefaultRowHeight = 140f;

    QuestData _quest;
    Action<QuestData> _onSelected;
    TextMeshProUGUI _titleText;
    TextMeshProUGUI _statusText;
    Image _background;
    bool _isLocked;
    bool _isClear;
    bool _isAccept;
    bool _isSelected;

    public int QuestId => _quest != null ? _quest.id : -1;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        _background = GetComponent<Image>();
        if (_background == null)
        {
            _background = gameObject.AddComponent<Image>();
        }

        _background.raycastTarget = true;
        EnsureRowHeight();
        BindText(typeof(Texts));
        _titleText = GetText((int)Texts.QuestTitleText);
        _statusText = GetText((int)Texts.StatusText);

        if (_titleText == null || _statusText == null) return false;

        gameObject.BindEvent(OnClickSlot, Define.UIEvent.Click);
        return true;
    }

    /// <summary>
    /// 목록(VerticalLayoutGroup)이 행 높이를 계산할 수 있게 LayoutElement를 보장합니다.
    /// 프리팹에 이미 값이 있으면 그 값을 그대로 씁니다.
    /// </summary>
    void EnsureRowHeight()
    {
        LayoutElement element = GetComponent<LayoutElement>();
        if (element == null)
        {
            element = gameObject.AddComponent<LayoutElement>();
        }

        if (element.minHeight < 0f && element.preferredHeight < 0f)
        {
            element.minHeight = DefaultRowHeight;
            element.preferredHeight = DefaultRowHeight;
            element.flexibleHeight = 0f;
        }
    }

    /// <summary>
    /// 퀘스트 이름과 상태를 설정합니다.
    /// </summary>
    public void SetInfo(QuestData quest, Action<QuestData> onSelected, bool isLocked = false)
    {
        if (_init == false)
        {
            Init();
        }

        _quest = quest;
        _onSelected = onSelected;

        if (quest == null || _titleText == null || _statusText == null)
        {
            return;
        }

        _titleText.text = Loc.Get(quest.titleName);
        _isLocked = isLocked;
        _isClear = quest.isClear;
        _isAccept = quest.isAccept;

        // 잠김 / 완료 / 진행 중(수락함) / 수락 가능(아직 수락 전)
        _statusText.text
            = isLocked ? Loc.Get("잠김")
            : quest.isClear ? Loc.Get("완료")
            : quest.isAccept ? Loc.Get("진행 중")
            : Loc.Get("수락 가능");

        _statusText.color = GetStatusColor();

        RefreshVisualState();

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        canvasGroup.alpha = isLocked ? 0.65f : 1f;
        canvasGroup.interactable = !isLocked;
        canvasGroup.blocksRaycasts = true;
    }

    /// <summary>
    /// 행의 선택 상태에 맞춰 배경색을 갱신합니다.
    /// </summary>
    void RefreshVisualState()
    {
        _background.color
            = _isSelected ? new Color(0.66f, 0.65f, 0.57f)
            : _isLocked ? new Color(0.13f, 0.14f, 0.14f)
            : _isClear ? new Color(0.04f, 0.12f, 0.15f)
            : _isAccept ? new Color(0.18f, 0.13f, 0.07f)
            : new Color(0.07f, 0.14f, 0.09f);

        if (_isSelected)
        {
            _titleText.color = Color.black;
            _statusText.color = Color.black;
        }
        else
        {
            _titleText.color = Color.white;
            _statusText.color = GetStatusColor();
        }
    }

    /// <summary>
    /// 현재 상태(잠김/완료/진행 중/수락 가능)에 맞는 상태 글자색을 반환합니다.
    /// </summary>
    Color GetStatusColor()
    {
        return _isLocked ? new Color(0.55f, 0.55f, 0.55f)
            : _isClear ? new Color(0.25f, 0.72f, 0.88f)
            : _isAccept ? new Color(0.92f, 0.58f, 0.12f)
            : new Color(0.45f, 0.82f, 0.40f);
    }

    /// <summary>
    /// 행의 선택 여부를 설정합니다.
    /// </summary>
    public void SetSelected(bool selected)
    {
        _isSelected = selected;
        RefreshVisualState();
    }

    /// <summary>
    /// 행 클릭을 팝업의 선택 처리로 전달합니다.
    /// </summary>
    void OnClickSlot(PointerEventData eventData)
    {
        if (_quest != null)
        {
            _onSelected?.Invoke(_quest);
        }
    }
}