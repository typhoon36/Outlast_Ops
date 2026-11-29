using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_MessengerSenderRow.cs
     * Desc : UI_MessengerPopup 좌측 PendingScrollView(발신자 목록)의 한 줄.
     *        상인(대화 상대) 1명 = 1행. 클릭하면 우측 ItemLayoutGroup에 그 상인의 항목만 펼쳐 보여준다.
     */
    public class UI_MessengerSenderRow : UI_Base
    {
        enum Images { TraderIconImage, }
        enum Texts { TraderNameText, PreviewText, DateText, NewBadgeText }
        enum Gameobjects { SelectedHighlight, }
        int _traderId;
        System.Action<int> _onClick;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindImage(typeof(Images));
            BindText(typeof(Texts));
            BindObject(typeof(Gameobjects));

            gameObject.BindEvent(OnClickRow);

            return true;
        }


        public void SetInfo(int traderId, string traderName, Sprite traderIcon, string previewText, string dateText, bool hasUnclaimed, bool isSelected, System.Action<int> onClick)
        {
            _traderId = traderId;
            _onClick = onClick;

            Image icon = GetImage((int)Images.TraderIconImage);
            if (icon != null && traderIcon != null)
                icon.sprite = traderIcon;

            TextMeshProUGUI nameText = GetText((int)Texts.TraderNameText);
            if (nameText != null)
                nameText.text = traderName;

            TextMeshProUGUI preview = GetText((int)Texts.PreviewText);
            if (preview != null)
            {
                // 한 줄 고정, 줄바꿈 비활성, ellipsis(말줄임) 사용
                preview.textWrappingMode = TextWrappingModes.NoWrap;
                preview.overflowMode = TextOverflowModes.Ellipsis;
                preview.maxVisibleLines = 1;

                preview.text = previewText ?? string.Empty;

                // 레이아웃 재계산해서 ellipsis가 즉시 적용되게 함
                Canvas.ForceUpdateCanvases();
                var parentRect = preview.rectTransform.parent as RectTransform;
                if (parentRect != null)
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
            }

            TextMeshProUGUI date = GetText((int)Texts.DateText);
            if (date != null)
                date.text = dateText;

            // [추가] 미확인(도착한 보험/퀘스트 보상이 있는) 상인 줄에 "NEW" 텍스트 배지 표시.
            TextMeshProUGUI newBadge = GetText((int)Texts.NewBadgeText);
            if (newBadge != null)
            {
                newBadge.gameObject.SetActive(hasUnclaimed);
                if (hasUnclaimed)
                    newBadge.text = "NEW";
            }

            SetSelected(isSelected);
        }

        public void SetSelected(bool selected)
        {
            GameObject highlight = GetObject((int)Gameobjects.SelectedHighlight);
            if (highlight != null)
                highlight.SetActive(selected);
        }

        void OnClickRow(PointerEventData _ = null)
        {
            _onClick?.Invoke(_traderId);
        }
    }
}