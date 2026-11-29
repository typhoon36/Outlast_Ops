using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

/*
 * UI_ConfirmPopup - 확인/취소  UI
 */
public class UI_ConfirmPopup : UI_Popup
{
    enum Gameobjects { Background, }
    enum Buttons { YesButton, NoButton, }

    [SerializeField] TextMeshProUGUI _Messagetext;

    //사운드
    [FormerlySerializedAs("_buttonSoundPrefix")]
    [SerializeField] string _buttonSoundPath = "UI/ButtonSfx";


    public override bool Init()
    {
        if (base.Init() == false) return false;

        // 자식 객체 불러오기
        BindObject(typeof(Gameobjects));
        BindButton(typeof(Buttons));

        // Order 설정
        GetObject((int)Gameobjects.Background).BindEvent((PointerEventData eventData) =>
        {
            Managers.UI.SetOrder(GetComponent<Canvas>());
        }, Define.UIEvent.Click);

        // 버튼 기능 설정
        GetButton((int)Buttons.YesButton).onClick.AddListener(OnClickYesButton);
        GetButton((int)Buttons.NoButton).onClick.AddListener(OnClickNoButton);

        return true;
    }

    /// <summary>
    /// 정보 설정
    /// </summary>
    /// <param name="onClickYesButton"></param>
    /// <param name="text"></param>
    Action _onClickYesButton;
    public void SetInfo(Action onClickYesButton, string text)
    {
        Managers.UI.SetOrder(GetComponent<Canvas>());

        _onClickYesButton = onClickYesButton;
        _Messagetext.text = text;
    }

    /// <summary>
    /// 확인 버튼
    /// </summary>
    void OnClickYesButton()
    {
        //확인버튼음 실행(사운드매니저 접근)
        Managers.Sound.Play(_buttonSoundPath, Define.Sound.UI);
        Managers.UI.ClosePopupUI(this);

        //Action Invoke 실행
        if (_onClickYesButton.IsNull() == false)
        {
            _onClickYesButton.Invoke();
        }
    }

    /// <summary>
    /// 취소 버튼
    /// </summary>
    void OnClickNoButton()
    {
        Managers.Sound.Play(_buttonSoundPath, Define.Sound.UI);
        Managers.UI.ClosePopupUI(this);
    }
}
