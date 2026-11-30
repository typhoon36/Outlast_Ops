using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_SourceCreditItem.cs
     * Desc : UI_SourcePopup의 Content에 항목별로 반복 생성되는 "이미지 + 출처 텍스트" 한 줄.
     *        (에셋 크레딧이 여러 개일 때, 텍스트 하나에 다 몰아넣지 않고 항목 단위로 관리하기 위함)
     */
    public class UI_SourceCreditItem : UI_Base
    {
        enum Images { PreviewImage, }
        enum Texts { SourceText, }

        public override bool Init()
        {
            if (base.Init() == false)
                return false;

            BindImage(typeof(Images));
            BindText(typeof(Texts));

            return true;
        }

        public void SetInfo(Sprite preview, string sourceText)
        {
            // MakeSubItem 직후에는 Start()(→Init)가 아직 실행되지 않아 바인딩이 비어 있다. 직접 초기화한다.
            if (_init == false) Init();

            Image previewImage = GetImage((int)Images.PreviewImage);
            if (previewImage != null)
            {
                // 이미지가 없는 순수 텍스트 출처(예: 폰트, 코드 라이브러리 크레딧)도 있을 수 있어
                // sprite가 null이면 이미지 영역 자체를 꺼둔다.
                previewImage.sprite = preview;
                previewImage.gameObject.SetActive(preview != null);
            }

            TextMeshProUGUI text = GetText((int)Texts.SourceText);
            if (text != null)
                text.text = sourceText;
        }
    }
}