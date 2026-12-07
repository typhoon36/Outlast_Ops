using Scripts.UI.SubItem;

/*
 * UI_CharacterTabBar 클릭 시 호출되는 라우터.
 * 정보/스킬/임무는 더 이상 독립 팝업이 아니라 UI_InvenPopup 안의 패널이므로,
 * 이 클래스는 "인벤 팝업을 열고 → 탭을 전환"하는 한 가지 일만 한다.
 * 스태시 씬과 인게임 양쪽에서 동일하게 동작한다.
 */
public static class CharacterHubRouter
{
    public static void OpenTab(UI_CharacterTabBar.Buttons tab)
    {
        UI_InvenPopup inven = OpenInven();
        if (inven == null) return;

        inven.ShowUI();
        inven.OpenCharacterTab(tab);
    }

    /// <summary>
    /// 팝업은 Init() 끝에서 스스로 ClosePopupUI 하는 경우가 있고, Init은 Start()(다음 프레임)에서 돈다.
    /// 그래서 방금 만든 팝업을 켜도 다음 프레임에 꺼져 첫 클릭이 먹통이 된다.
    /// 생성 직후 Init()을 직접 먼저 돌려 자체 닫힘을 끝낸 뒤 OnPopupUI로 정식 재오픈한다.
    /// Init()은 두 번째 호출부터 false로 즉시 반환되므로 Start()의 Init과 겹쳐도 안전하다.
    /// </summary>
    static UI_InvenPopup OpenInven()
    {
        UI_InvenPopup inven = Managers.UI.ShowPopupUI<UI_InvenPopup>(); // 이미 목록에 있으면 null

        if (inven.IsNull() == false)
        {
            inven.Init();
        }
        else
        {
            inven = UI_InvenPopup.Instance;
        }

        if (inven.IsNull() == false)
        {
            inven.ApplySceneState();   // 풀 재사용 시 이전 씬 상태가 남지 않게
            Managers.UI.OnPopupUI(inven);
        }

        return inven;
    }
}