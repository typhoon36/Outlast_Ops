using UnityEngine;
using Scripts.UI.Popup;

namespace Scripts.UI.Scene
{
    /*
     *  File: UI_TitleScene.cs
     *  Desc : 타이틀 Scene UI
     */
    public class UI_TitleScene : UI_Scene
    {
        enum GameObjects
        {
            Background, // 추후 비디오로 대체
        }
        enum Buttons
        {
            StartButton,
            ExitButton,
            ShopButton,
            CharacterButton,
            SourceButton,
        }


        public override bool Init()
        {
            if (base.Init() == false) return false;

            //게임을 처음켜면 바로 커스텀으로
            if (Managers.Game.IsSaveLoad() == false)
            {
                Managers.Scene.LoadScene(Define.Scene.PlayerCustom);
                return true;
            }

            // 이미 로드했다면 재로드 금지: 스태시에서 바꾼 상태(실린더 탄 등)가 디스크 구버전으로 덮이는 것을 방지
            if (Managers.Game.IsSaveLoaded == false)
            {
                SaveLoadResult result = Managers.Game.LoadGame();
                if (result == SaveLoadResult.Corrupted || result == SaveLoadResult.IOError)
                {
                    Managers.UI.MakeSubItem<UI_Guide>().SetInfo("저장 파일을 불러올 수 없습니다.", Color.red);
                }
                else if (result == SaveLoadResult.RestoredFromBackup)
                {
                    Managers.UI.MakeSubItem<UI_Guide>().SetInfo("최근 저장이 손상되어 이전 백업을 불러왔습니다.", Color.yellow);
                }
            }

            BindObject(typeof(GameObjects));
            BindButton(typeof(Buttons));

            GetButton((int)Buttons.StartButton).onClick.AddListener(OnClickStartButton);
            GetButton((int)Buttons.ExitButton).onClick.AddListener(OnClickExitButton);
            GetButton((int)Buttons.ShopButton).onClick.AddListener(OnClickShopButton);
            GetButton((int)Buttons.CharacterButton).onClick.AddListener(OnClickCharacterButton);
            GetButton((int)Buttons.SourceButton).onClick.AddListener(OnClickSourceButton); //출처

            Managers.UI.CloseAllPopupUI();
            UI_BottomMenuBar.Create(transform);

            return true;
        }

        // 시작 버튼(게임으로 들어가기전 맵 선택)
        void OnClickStartButton() => Managers.Scene.LoadScene(Define.Scene.MapSelect);

        // 나가기 버튼
        void OnClickExitButton()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
            Application.Quit();
        }


        // 거래(상인 목록) 버튼
        void OnClickShopButton() => Managers.Scene.LoadScene(Define.Scene.TraderList);

        // 스태시 버튼
        void OnClickCharacterButton() => Managers.Scene.LoadScene(Define.Scene.Stash);

        // 출처 버튼
        void OnClickSourceButton() => Managers.UI.ShowPopupUI<UI_SourcePopup>();

    }
}