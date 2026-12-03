using UnityEngine;
using UnityEngine.UI;

/*
 * File : UI_FactionButton.cs
 * Desc : 진영 선택 카드(VIPER / ODA).
 *        UI_CustomScene의 Panel_Faction 하위에 좌/우 2개 고정 배치되어 클릭 시 선택 콜백을 호출한다.
 *        전신 캐릭터는 정적 이미지가 아니라 CharacterCustom이 상시 렌더 중인 RenderTexture를 RawImage로 그대로 표시한다.
 */
namespace Scripts.UI.SubItem
{
    public class UI_FactionButton : UI_Base
    {
        enum GameObjects
        {
            SelectedFrame, // 선택됨 표시 테두리 - 선택 전엔 꺼둔다
            DimOverlay,    // 선택 안 된 쪽을 어둡게 덮는 오버레이 
        }

        enum Buttons
        {
            SelectButton,
        }

        enum Texts
        {
            FactionNameText, // 카드 하단 명패 텍스트 ("BEAR" / "USEC")
        }

        enum Images
        {
            BodyRawImage, // 신규: 전신 실시간 렌더 표시 (RawImage 컴포넌트가 붙어 있어야 함)
        }

        [SerializeField] Define.Faction faction;

        // 인스펙터에서 지정한 값을 외부(UI_CustomScene)가 읽기 전용으로 참조할 수 있도록 노출.
        public Define.Faction Faction => faction;

        System.Action<Define.Faction> _onSelected;

        public override bool Init()
        {
            if (base.Init() == false)
                return false;

            BindObject(typeof(GameObjects));
            BindButton(typeof(Buttons));
            BindText(typeof(Texts));
            Bind<RawImage>(typeof(Images));

            GetButton((int)Buttons.SelectButton).onClick.AddListener(() => _onSelected?.Invoke(faction));

            SetSelected(false);

            return true;
        }

        RawImage GetRawImage(int idx) => Get<RawImage>(idx);

        public void SetInfo(Define.Faction f, string name, System.Action<Define.Faction> onSelected)
        {
            faction = f;
            _onSelected = onSelected;

            GetText((int)Texts.FactionNameText).text = name;
        }

        public void SetBodyRenderTexture(RenderTexture rt)
        {
            RawImage bodyImage = GetRawImage((int)Images.BodyRawImage);
            if (bodyImage.IsNull() == true || rt.IsNull() == true)
                return;

            bodyImage.texture = rt;
        }

        public void SetSelected(bool selected)
        {
            GetObject((int)GameObjects.SelectedFrame).SetActive(selected);

            GameObject dim = GetObject((int)GameObjects.DimOverlay);
            if (dim.IsNull() == false)
                dim.SetActive(!selected);
        }
    }
}