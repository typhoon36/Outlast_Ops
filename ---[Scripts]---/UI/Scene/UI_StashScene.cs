using Scripts.UI.SubItem;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_StashScene.cs
     * Desc : 스태시 씬 UI
     */
    public class UI_StashScene : UI_Scene
    {
        public override bool Init()
        {
            if (base.Init() == false) return false;

            // 처음 게임 시작시 아이템 제공
            Managers.Game.GrantStarterKitIfNeeded();

            // 스태시 씬은 캐릭터 허브의 "장비" 탭이 기본으로 열리도록 한다.
            CharacterHubRouter.OpenTab(UI_CharacterTabBar.Buttons.EquipTab);
            UI_BottomMenuBar.Create(transform);

            return true;
        }
    }
}