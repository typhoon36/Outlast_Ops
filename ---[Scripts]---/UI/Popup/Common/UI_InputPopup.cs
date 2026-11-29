using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

/*
 * 입력이 필요할 때 Popup UI (닉네임 입력 등..)
 */
public class UI_InputPopup : UI_Popup
{
    enum Buttons { NoButton, YesButton, }

    enum Gameobjects { Background, }

    [SerializeField] TMP_InputField _inputField;

    [SerializeField] TextMeshProUGUI _messageText;

    [FormerlySerializedAs("_buttonSoundPrefix")]
    [SerializeField] string _buttonSoundPath = "UI/ButtonSfx";

    //정규식
    string _regex;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        // 자식 객체 불러오기
        BindButton(typeof(Buttons));

        //버튼 기능 등록
        GetButton((int)Buttons.YesButton).onClick.AddListener(OnClickYesButton);
        GetButton((int)Buttons.NoButton).onClick.AddListener(OnClickNoButton);

        return true;
    }

    /// <summary>
    /// 기능 설정
    /// </summary>
    Action<string> _onClickYesButton;
    Action _onClickNoButton;
    public void SetInfo(Action<string> onClickYesButton, string messageText,
        string placeholderText, string regex, Action onClickNoButton = null)
    {
        _onClickYesButton = onClickYesButton;
        _onClickNoButton = onClickNoButton;
        _messageText.text = messageText;
        _regex = regex;

        _inputField.placeholder.GetComponent<TextMeshProUGUI>().text = placeholderText;
        _inputField.Select();
    }

    void Update()
    {
        //Enter키 입력시 확인기능 실행
        if (Input.GetKeyDown(KeyCode.Return)
            && EventSystem.current.currentSelectedGameObject == _inputField.gameObject)
        {
            _onClickYesButton.Invoke(_inputField.text);
        }
    }

    void OnClickYesButton()
    {
        //확인버튼음 실행(사운드매니저 접근)
        Managers.Sound.Play(_buttonSoundPath, Define.Sound.UI);

        Regex regex = new Regex(_regex);
        if (regex.IsMatch(_inputField.text))
        {
            Managers.UI.ClosePopupUI(this);

            //확인 기능 실행
            if (_onClickYesButton.IsNull() == false)
            {
                _onClickYesButton.Invoke(_inputField.text);
            }
        }
        else
        {
            //경고문 생성
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("한글|영문|숫자 (은)는 2글자에서 8글자 이하여야합니다!", Color.red);
        }
    }

    void OnClickNoButton()
    {
        //확인버튼음 실행(사운드매니저 접근)
        Managers.Sound.Play(_buttonSoundPath, Define.Sound.UI);
        Managers.UI.ClosePopupUI(this);

        if (_onClickNoButton.IsNull() == false)
        {
            _onClickNoButton.Invoke();
        }
    }
}
