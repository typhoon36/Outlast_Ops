using TMPro;
using UnityEngine;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_InteractOptionRow.cs
     * Desc : 상호작용 선택지(문 열기/발로 차기 등) 목록의 한 줄.
     * UI_PlayScene이 옵션 수만큼 생성/재사용한다.
     */
    public class UI_InteractOptionRow : UI_Base
    {
        enum Gameobjects
        {
            SelectedHighlight, // 현재 선택된 옵션일 때만 켜지는 배경 (스크린샷의 흰 박스)
        }

        enum Texts
        {
            LabelText,
        }

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(Gameobjects));
            BindText(typeof(Texts));

            return true;
        }

        public void SetInfo(string label, bool isSelected)
        {
            var labelText = GetText((int)Texts.LabelText);
            if (labelText != null) labelText.text = label;

            var highlight = GetObject((int)Gameobjects.SelectedHighlight);
            if (highlight != null) highlight.SetActive(isSelected);
        }
    }
}
