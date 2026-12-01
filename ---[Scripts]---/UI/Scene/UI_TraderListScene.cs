using UnityEngine;
using UnityEngine.EventSystems;
using Scripts.UI.SubItem;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_TraderListScene.cs
     * Desc : 거래소(상인 목록) 씬 UI
     */
    public class UI_TraderListScene : UI_Scene
    {
        enum Gameobjects
        {
            TraderLayoutGroup,
        }
        enum Buttons { ExitButton }

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(Gameobjects));
            BindButton(typeof(Buttons));

            GetButton((int)Buttons.ExitButton).onClick.AddListener(() => Managers.Scene.LoadScene(Define.Scene.Title));
            LoadTraders();
            UI_BottomMenuBar.Create(transform);

            return true;
        }

        void LoadTraders()
        {
            GameObject traderGroup = GetObject((int)Gameobjects.TraderLayoutGroup);
            if (traderGroup == null) return;

            foreach (TraderData trader in Managers.Data.Traders)
            {
                UI_TraderSlot slot = Managers.UI.MakeSubItem<UI_TraderSlot>(traderGroup.transform);
                slot.SetInfo(trader);
            }
        }
    }
}