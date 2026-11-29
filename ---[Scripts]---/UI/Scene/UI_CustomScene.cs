using UnityEngine;
using UnityEngine.UI;
using Scripts.UI.Popup;
using Scripts.UI.Scene;
using Scripts.UI.SubItem;
using Scripts.Contents;

/* 
 * File: UI_CustomScene.cs
 * Desc : 캐릭터 생성 Scene UI 
 */
public class UI_CustomScene : UI_Scene
{
    enum GameObjects { NicknameField, ApplyButton, PreviewImage, }
    enum Buttons { ExitButton, }

    UI_NicknameField _nicknameField;
    UI_ApplyButton _applyButton;
    bool _applying; // 더블클릭 중복 실행 방지

    public CharacterCustom custom;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        BindObject(typeof(GameObjects));
        BindButton(typeof(Buttons));

        GetObject((int)GameObjects.PreviewImage).GetComponent<RawImage>().texture = custom.PreviewRT;
        GetButton((int)Buttons.ExitButton).onClick.AddListener(OnClickExitButton);
        _nicknameField = GetObject((int)GameObjects.NicknameField).GetComponent<UI_NicknameField>();

        _applyButton = GetObject((int)GameObjects.ApplyButton).GetComponent<UI_ApplyButton>();
        _applyButton.SetInfo(OnClickApply);

        if (custom.IsNull() == true)
        {
            custom = GameObject.FindAnyObjectByType<CharacterCustom>();
        }

        return true;
    }

    void OnClickApply()
    {
        if (_applying) return;
        if (_nicknameField.ValidateForSubmit() == false) return;

        //ValidateForSubmit에 통과한후 저장
        custom.SaveCustom();
        Managers.Game.Name = _nicknameField.CurrentNickname;

        //팝업 생성
        _applying = true;
        LoadPopup();
    }

    // Scene을 로드할 Popup 생성
    void LoadPopup()
    {
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            _applying = false;
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("네트워크 연결이 필요합니다.", Color.red);
        }
        else if (Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork)
        {
            Managers.UI.ShowPopupUI<UI_LoadPopup>()?.SetInfo(Define.Scene.Title, 6);
        }
        else
        {
            Managers.UI.ShowPopupUI<UI_LoadPopup>()?.SetInfo(Define.Scene.Title, 7);
        }
    }

    void OnClickExitButton() => Managers.Scene.LoadScene(Define.Scene.Title);
}