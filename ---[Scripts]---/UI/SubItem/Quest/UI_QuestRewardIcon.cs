using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Scripts.UI.SubItem
{
    /* 
     * File: UI_QuestRewardIcon.cs
     * Desc : 임무 상세 패널의 지급 장비 / 보상 섹션에서 재사용하는 아이콘 한 칸
     */
    public class UI_QuestRewardIcon : UI_Base
    {
        enum Images
        {
            ItemIconImage,
        }
        enum Texts
        {
            ItemNameText,
            ItemCountText,
        }

        // 프리팹에 설정된 아이콘 기본 크기 (크기를 따로 지정하지 않는 보상에 사용)
        Vector2 _defaultIconSize;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindImage(typeof(Images));
            BindText(typeof(Texts));

            Image iconImage = GetImage((int)Images.ItemIconImage);
            if (iconImage != null) _defaultIconSize = iconImage.rectTransform.sizeDelta;

            return true;
        }


        public void SetInfo(int itemId, int count)
        {
            // MakeSubItem 직후에는 Start()(→Init)가 아직 실행되지 않아 바인딩이 비어 있다. 직접 초기화한다.
            if (_init == false) Init();

            ItemData item = Managers.Data.CallItem(itemId);
            if (item.IsNull() == true) return;

            Image icon = GetImage((int)Images.ItemIconImage);
            if (icon.IsNull() == false && item.IsNull() == false)
            {
                icon.sprite = item.itemIcon;
            }

            TextMeshProUGUI nameText = GetText((int)Texts.ItemNameText);

            if (nameText.IsNull() == false)
            {
                nameText.text = Loc.Get(item.itemName);
            }

            // 1개면 개수 안 보여주고, 2개 이상일 때만 "x2" 표시
            TextMeshProUGUI countText = GetText((int)Texts.ItemCountText);

            if (countText.IsNull() == false)
            {
                countText.text = count > 1 ? $"x {count}" : "";
            }
        }

        /// <summary>
        /// EXP/골드처럼 아이템이 아닌 특수 보상 표시용 오버로드
        /// </summary>
        /// <param name="icon"></param>
        /// <param name="label"></param>
        /// <param name="iconSize">null이면 프리팹 기본 크기를 사용합니다.</param>
        public void SetInfo(Sprite icon, string label, Vector2? iconSize = null)
        {
            if (_init == false) Init();

            Image iconImage = GetImage((int)Images.ItemIconImage);
            if (iconImage != null && icon != null)
            {
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;   // 가로로 긴 이미지(EXP)가 찌그러지지 않게
                iconImage.rectTransform.sizeDelta = iconSize ?? _defaultIconSize;
            }

            TextMeshProUGUI nameText = GetText((int)Texts.ItemNameText);
            if (nameText.IsNull() == false)
            {
                nameText.text = label;
            }

            TextMeshProUGUI countText = GetText((int)Texts.ItemCountText);
            if (countText.IsNull() == false)
            {
                countText.text = "";
            }
        }
    }
}