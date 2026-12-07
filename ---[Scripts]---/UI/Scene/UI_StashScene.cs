using Scripts.UI.SubItem;
using UnityEngine;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_StashScene.cs
     * Desc : 스태시 씬 UI
     *        뒤로가기(ESC / 탭바 나가기 버튼): 위에 열린 창이 있으면 하나씩 닫고, 없으면 메인메뉴로 이동.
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

        void Update()
        {
            // 레이드의 ESC 처리는 UI_PlayScene이 맡는다. 스태시에는 그런 처리가 없어서 여기서 직접 읽는다.
            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack();
        }

        /// <summary>
        /// 스태시의 "뒤로가기". ESC와 탭바의 나가기 버튼이 같이 쓴다.
        /// 1) 위에 열린 창(설정/메신저/상세 등)이 있으면 가장 위의 창 하나만 닫는다. (스태시 기본 화면인 인벤은 닫히지 않음)
        /// 2) 닫을 창이 없으면 메인메뉴(타이틀)로 돌아간다.
        /// </summary>
        public static void HandleBack()
        {
            // 키 리바인드 중 ESC는 리바인드 취소용이므로 뒤로가기로 쓰지 않는다.
            if (Managers.Game.KeyBinding.IsRebindActiveOrJustEnded) return;

            if (Managers.UI.CloseTopPopupUI()) return;

            UI_InvenPopup.Instance?.SaveAllToData(); // 그리드 → Managers.Game 딕셔너리 동기화 (보험/저장이 읽기 전에)
            Managers.Game.SaveGame(); // 스태시 변경사항(실린더 장전 등) 보존
            Managers.Scene.LoadScene(Define.Scene.Title);
        }
    }
}