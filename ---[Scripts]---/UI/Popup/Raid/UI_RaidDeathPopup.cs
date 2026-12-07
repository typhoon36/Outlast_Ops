using System;
using UnityEngine;
using UnityEngine.EventSystems;

/*
 * File: UI_RaidDeathPopup.cs
 * Desc: 공용 "레이드 종료" 팝업
 *      (사망 / 시간초과 / 탈출 성공 공통).
 */
public class UI_RaidDeathPopup : UI_Popup
{
    enum Buttons
    {
        //1페이지
        Page1NextButton,
        Page1MainMenuButton,

        //2페이지
        Page2NextButton,
        Page2BackButton,
    }

    enum Texts
    {
        ResultTitleText,
        SubTitleText,

        //1페이지
        StatusBannerText,
        CauseText,
        SurvivalTimeText,
        ExpGainedText,
        LossWarningText,

        // 2페이지
        EmptyKillListText,
    }

    enum Gameobjects
    {
        ResultPage,             // 1페이지 루트
        KillListPage,           // 2페이지 루트
        LossSummaryGroup,       // 사망/시간초과 전용 영역 
        KillListLayoutGroup,    // 킬 목록 row들이 쌓이는 곳
    }

    // const는 Loc.Get을 부를 수 없어 속성으로 바꿨다. 문장 전체가 하나의 번역 키다(줄바꿈 포함).
    static string LossWarningMessage
        => Loc.Get("소지하고 있던 모든 아이템을 잃었습니다." +
            "\n보험 든 아이템들은 누군가 가져가거나 사용하지 않았을 때 돌려받을 수 있습니다.");


    string _lastSubTitle = "";

    Action _onConfirm;
    bool _isDeathResult;   // 사망/실종이면 true, 탈출 성공이면 false

    public override bool Init()
    {
        if (base.Init() == false) return false;

        popupType = Define.Popup.RaidEnd;

        BindButton(typeof(Buttons));
        BindText(typeof(Texts));
        BindObject(typeof(Gameobjects));

        GetButton((int)Buttons.Page1NextButton).gameObject.BindEvent(OnPage1NextClicked);
        GetButton((int)Buttons.Page1MainMenuButton).gameObject.BindEvent(OnConfirmClicked);
        GetButton((int)Buttons.Page2NextButton).gameObject.BindEvent(OnPage2NextClicked);
        GetButton((int)Buttons.Page2BackButton).gameObject.BindEvent(OnPage2BackClicked);

        ShowPage(isKillListPage: false);

        return true;
    }


    public void SetInfoDeath(string playerName, string killerName,
        float elapsedSeconds, int expGained, Action onConfirm, bool isTimeout = false)
    {
        Init();   // 생성 직후엔 Start()(다음 프레임) 전이라 Bind가 안 끝나 SetText가 전부 무시된다.
        _onConfirm = onConfirm;
        _isDeathResult = true;

        ShowPage(isKillListPage: false);
        SetGroupActive(Gameobjects.LossSummaryGroup, true);

        SetText(Texts.ResultTitleText, Loc.Get("레이드 종료"));
        _lastSubTitle = isTimeout ? Loc.Get("이른 탈출") : Loc.Get("사망");

        SetText(Texts.StatusBannerText, isTimeout ? Loc.Get("실종") : Loc.Get("사망"));

        SetText(Texts.CauseText, isTimeout
                  ? Loc.Format("{0}\n작전 중 실종", playerName)
            : Loc.Format("{0}\n{1}에게 사망했습니다", playerName, killerName));
        SetSurvivalTime(elapsedSeconds);

        SetText(Texts.ExpGainedText, $"Exp : +{expGained}");
        SetText(Texts.LossWarningText, LossWarningMessage);

        FillKillListPage();
    }

    /// <summary>
    /// 탈출 성공 진입점.
    /// </summary>
    /// <param name="playerName"> 플레이어 닉네임 </param>
    /// <param name="elapsedSeconds"> 소요 시간 </param>
    /// <param name="expGained"> 획득 경험치 </param>
    /// <param name="onConfirm"> 확인 버튼 클릭 시 호출될 액션 </param>
    public void SetInfoExtracted(string playerName, float elapsedSeconds, int expGained, Action onConfirm)
    {
        Init();   // 위와 같은 이유. 안 하면 프리팹 기본값 "사망"이 그대로 보인다.
        _onConfirm = onConfirm;
        _isDeathResult = false;
        ShowPage(isKillListPage: false);

        SetGroupActive(Gameobjects.LossSummaryGroup, false);

        SetText(Texts.ResultTitleText, Loc.Get("레이드 종료"));
        _lastSubTitle = Loc.Get("탈출");
        SetText(Texts.StatusBannerText, Loc.Get("생존"));
        SetText(Texts.CauseText, playerName);
        SetSurvivalTime(elapsedSeconds);
        SetText(Texts.ExpGainedText, Loc.Format("획득 경험치: +{0}", expGained));

        FillKillListPage();
    }


    // RaidStats.Kills(이번 레이드 처치 기록)를 2페이지 테이블에 채운다.
    // SetInfoDeath/SetInfoExtracted 양쪽 다 호출 - 사망해도, 탈출해도 몇 명 죽였는지는 봐야 하므로.
    void FillKillListPage()
    {
        GameObject parent = GetObject((int)Gameobjects.KillListLayoutGroup);
        if (parent != null)
        {
            parent.transform.DestroyAllChildren();

            for (int i = 0; i < RaidStats.Kills.Count; i++)
            {
                UI_KillListRow row = Managers.UI.MakeSubItem<UI_KillListRow>(parent.transform);
                row.SetInfo(i + 1, RaidStats.Kills[i]);
            }
        }

        GameObject emptyText = GetText((int)Texts.EmptyKillListText)?.gameObject;
        if (emptyText != null)
            emptyText.SetActive(RaidStats.Kills.Count == 0);
    }


    void ShowPage(bool isKillListPage)
    {
        SetGroupActive(Gameobjects.ResultPage, !isKillListPage);
        SetGroupActive(Gameobjects.KillListPage, isKillListPage);

        SetText(Texts.SubTitleText, isKillListPage ? Loc.Get("사살 명단") : _lastSubTitle);
    }

    void SetSurvivalTime(float elapsedSeconds)
    {
        int hour = Mathf.FloorToInt(elapsedSeconds / 3600f);
        int min = Mathf.FloorToInt(elapsedSeconds / 60f) % 60;
        int sec = Mathf.FloorToInt(elapsedSeconds % 60f);
        SetText(Texts.SurvivalTimeText,
            Loc.Format("레이드 시간:{0}: {1}:{2}",
            hour.ToString("00"), min.ToString("00"),
            sec.ToString("00")));
    }

    void SetText(Texts t, string value)
    {
        var comp = GetText((int)t);
        if (comp != null) comp.text = value;
    }

    void SetGroupActive(Gameobjects group, bool active)
    {
        GameObject go = GetObject((int)group);
        if (go != null) go.SetActive(active);
    }

    void OnConfirmClicked(PointerEventData _ = null)
    {
        Action callback = _onConfirm;
        Managers.UI.ClosePopupUI(this);
        callback?.Invoke();
        Managers.Scene.LoadScene(Define.Scene.Title);
    }

    // 2페이지 다음 버튼: 치료할 것이 있으면 레이드 후 치료 화면을 열고, 없으면 바로 레이드 종료를 확정한다.
    void OnPage2NextClicked(PointerEventData _ = null)
    {
        if (TryOpenTreatment() == true) return;

        OnConfirmClicked();
    }

    // 치료 화면을 열었으면 true. 이 팝업은 닫지 않고 숨겨 두었다가 치료 화면의 이전 버튼으로 다시 보여 준다.
    bool TryOpenTreatment()
    {
        // Scav 레이드는 PMC 체력과 무관하므로 치료 화면이 없다.
        if (MissionManager.Mode == RaidMode.Scav) return false;

        TraderData healer = AfterRaidTreatmentService.FindHealer();

        if (healer.IsNull() == true) return false;

        // 사망/실종은 치료 화면을 열기 전에 체력을 30%로 맞춘다. (이전 -> 다음을 반복해도 한 번만 적용됨)
        if (_isDeathResult == true)
        {
            MissionManager.EnsurePostDeathHealth();
        }

        if (AfterRaidTreatmentService.BuildOptions(Managers.Game.Health, healer).Count == 0) return false;

        UI_AfterRaidTreatmentPopup popup = Managers.UI.ShowPopupUI<UI_AfterRaidTreatmentPopup>();

        if (popup.IsNull() == true) return false;

        HideUI();
        popup.SetInfo(healer, onBack: ShowUI, onNext: () => OnConfirmClicked());

        return true;
    }

    #region Back Button
    void OnPage1NextClicked(PointerEventData _ = null)
        => ShowPage(isKillListPage: true);
    void OnPage2BackClicked(PointerEventData _ = null)
        => ShowPage(isKillListPage: false);

    #endregion
}