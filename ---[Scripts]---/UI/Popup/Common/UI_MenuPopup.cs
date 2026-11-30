using UnityEngine;

/*
 * Esc Menu Popup UI
 */
public class UI_MenuPopup : UI_Popup
{
    enum Buttons
    {
        ContinueButton,
        SettingButton,
        AppExitButton,
    }

    public override bool Init()
    {
        if (base.Init() == false) return false;

        popupType = Define.Popup.Menu;

        // 자식 객체 불러오기
        BindButton(typeof(Buttons));

        // 버튼 기능 등록
        GetButton((int)Buttons.ContinueButton).onClick.AddListener(OnClickContinueButton);
        GetButton((int)Buttons.SettingButton).onClick.AddListener(OnClickSettingButton);
        GetButton((int)Buttons.AppExitButton).onClick.AddListener(OnClickAppExitButton);

        Managers.UI.ClosePopupUI(this);

        return true;
    }

    void Update()
    {
        OnMenuPopup();
    }

    // 메뉴 활성화
    void OnMenuPopup()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // 메뉴 위에 다른 창(설정 등)이 열려 있으면 메뉴가 아니라 그 창부터 닫는다. (마지막에 연 창부터)
            if (Managers.Game.isPopups[Define.Popup.Menu] && Managers.UI.IsTopPopup(this) == false)
            {
                Managers.UI.CloseTopPopupUI();
                return;
            }

            Managers.Game.isPopups[Define.Popup.Menu] = !Managers.Game.isPopups[Define.Popup.Menu];

            // 메뉴 Popup On/Off
            if (Managers.Game.isPopups[Define.Popup.Menu])
            {
                OnMenu();
            }
            else
            {
                Exit();
            }
        }
    }

    void OnMenu()
    {
        // 마지막에 연 창 하나를 닫고, 닫을 창이 없을 때만 메뉴를 연다 (타르코프의 ESC 동작)
        if (Managers.UI.CloseTopPopupUI() == false)
        {
            // 메뉴 활성화
            // 메뉴를 열어도 시간은 멈추지 않는다 (레이드 시간이 계속 흘러야 하고 멀티플레이를 대비).
            // 메뉴 중 플레이어 조작은 PlayerController가 InputBlockedByMenu로 막는다.
            Managers.UI.OnPopupUI(this);
        }
        else
        {
            // 메뉴 끄기
            Managers.Game.isPopups[Define.Popup.Menu] = false;
            Managers.Game._playScene._slotTip.OnSlotTip(false);
        }
    }

    ///<summary>
    /// 게임 진행 버튼
    /// </summary>
    void OnClickContinueButton() { Exit(); }

    void OnClickSettingButton() { Managers.UI.ShowPopupUI<UI_SettingPopup>(); }

    ///<summary>
    /// 게임 나가기 버튼
    /// </summary>
    void OnClickAppExitButton()
    {
        Managers.Game.SaveGame();
        Exit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_STANDALONE
            Managers.Game.SaveGame();
            Application.Quit();
#endif
    }

    // 초기화
    void Exit()
    {
        Managers.UI.ClosePopupUI(this);
    }
}