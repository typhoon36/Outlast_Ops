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
            SelectedHighlight, // 현재 선택된 옵션일 때만 켜지는 배경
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
            // MakeSubItem 직후에는 Start()(=Init)가 아직 실행 전이라 텍스트가 바인딩되지 않았다.
            // 먼저 Init()을 실행하지 않으면 첫 표시에서 라벨이 기본값("New Text" 등)으로 남는다.
            // (Init()은 두 번째 호출부터 무시되므로 Start()와 겹쳐도 안전하다)
            Init();

            var labelText = GetText((int)Texts.LabelText);
            if (labelText != null) labelText.text = label;

            var highlight = GetObject((int)Gameobjects.SelectedHighlight);
            if (highlight != null) highlight.SetActive(isSelected);
        }
    }
}