using System;
using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;



public class UI_InputPopup : UI_Popup
{
    enum Buttons
    {
        NoButton,
        YesButton,
    }

    [SerializeField] TMP_InputField _inputField;

    [SerializeField] TextMeshProUGUI _messageText;

     string _regex;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindButton(typeof(Buttons));

        GetButton((int)Buttons.YesButton).onClick.AddListener(OnClickYesButton);
        GetButton((int)Buttons.NoButton).onClick.AddListener(OnClickNoButton);

        return true;
    }

    Action<string> _onClickYesButton;
    Action _onClickNoButton;
    public void SetInfo(Action<string> onClickYesButton, string messageText, string placeholderText, string regex, Action onClickNoButton = null)
    {
        _onClickYesButton = onClickYesButton;
        _onClickNoButton = onClickNoButton;
        _messageText.text = messageText;
        _regex = regex;

        _inputField.placeholder.GetComponent<TextMeshProUGUI>().text = placeholderText;
        _inputField.Select();
    }

     void OnClickYesButton()
    {
        Regex regex = new Regex(_regex);
        if (regex.IsMatch(_inputField.text))
        {
            Managers.UI.ClosePopupUI(this);

            // 확인 기능 실행
            if (_onClickYesButton.IsNull() == false)
                _onClickYesButton.Invoke(_inputField.text);
        }
        else
        {
            // 경고문 생성
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("", Color.red);
        }
    }

     void OnClickNoButton()
    {
        Managers.UI.ClosePopupUI(this);


        if (_onClickNoButton.IsNull() == false) _onClickNoButton.Invoke();
    }
}
