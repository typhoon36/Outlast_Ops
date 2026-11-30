using TMPro;
using UnityEngine;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_InsuranceGearSlot.cs
     * 
     * Desc : 보험 화면 왼쪽 "현재 장착 장비" 미리보기 전용 슬롯.
     * 
     * [Memo]
     * UI_ArmorSlot / UI_WeaponSlot과 달리 드래그&드롭, 장착/해제, Managers.Game 상태 변경을
     * 전혀 하지 않는다 - 순수하게 아이콘만 보여주는 읽기 전용 뷰.
     * (UI_ArmorSlot.AddItem()을 그대로 쓰면 실제로 방어구가 재장착되어 스탯이 다시 적용되는
     *  부작용이 있어서 미리보기 용도로는 부적합함)
     */
    public class UI_InsuranceGearSlot : UI_Slot
    {
        // 비어있을 때 표시할 투명도. 완전히 투명(0)으로 하면 빈 슬롯 테두리까지 안 보일 수 있어
        // 살짝 남겨둔다. 필요 없으면 0으로 바꿔도 됨.
        const float EMPTY_ALPHA = 60f / 255f;

        // 슬롯 상단(또는 원하는 자리) 아이템 이름 - 모든 슬롯 공통.
        // 무기 슬롯만 구경("9x19PARA") 같은 보조 정보를 SubText에 추가로 표시.
        // 프리팹에 이름이 정확히 일치하는 TMP_Text가 없으면 그냥 무시됨(없어도 에러 안 남).
        // BindText()는 못 찾으면 LogError를 남기므로 쓰지 않고, 이름으로 직접 찾는다.
        const string CountTextName = "CountText";
        const string NameTextName = "NameText";
        const string SubTextName = "SubText";
        TextMeshProUGUI _countText;
        TextMeshProUGUI _nameText;
        TextMeshProUGUI _subText;

        public override void SetInfo()
        {
            base.SetInfo();

            _countText = FindOptionalText(CountTextName);
            _nameText = FindOptionalText(NameTextName);
            _subText = FindOptionalText(SubTextName);
        }

        // 없어도 되는 텍스트. 못 찾으면 에러 로그 없이 null을 돌려준다.
        TextMeshProUGUI FindOptionalText(string childName)
        {
            return ComponentUtil.FindChild<TextMeshProUGUI>(gameObject, childName, true);
        }

        // countText: 방어구 내구도 / 무기에 결합된 탄창 잔탄. subText: 무기 구경 등 보조 정보.
        // 둘 다 null/빈 문자열이면 해당 텍스트는 숨김.
        public void SetItem(ItemData item, string countText = null, string subText = null)
        {
            if (item.IsNull())
            {
                icon.sprite = null;
                SetColor(EMPTY_ALPHA);
                SetCountText(null);
                SetOptionalText(_nameText, null);
                SetOptionalText(_subText, null);
                return;
            }

            if (item.itemIcon.IsFakeNull() && Managers.Data.Item.TryGetValue(item.id, out ItemData master))
                item.itemIcon = master.itemIcon;

            icon.sprite = item.itemIcon;
            SetColor(1f);
            SetCountText(countText);
            SetOptionalText(_nameText, Loc.Get(item.itemName));
            SetOptionalText(_subText, subText);
        }

        void SetCountText(string text) => SetOptionalText(_countText, text);

        void SetOptionalText(TextMeshProUGUI text, string content)
        {
            if (text == null) return; // 프리팹에 해당 텍스트를 아직 안 만들었어도 에러 없이 그냥 무시됨

            if (string.IsNullOrEmpty(content))
            {
                text.enabled = false;
                return;
            }

            text.text = content;
            text.enabled = true;
        }
    }
}