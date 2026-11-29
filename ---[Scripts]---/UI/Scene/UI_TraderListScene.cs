using UnityEngine;
using Scripts.UI.SubItem;
using UnityEngine.UI;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_TraderListScene.cs
     * Desc : 거래소 UI 씬
     */
    public class UI_TraderListScene : UI_Scene
    {
        enum Gameobjects {  TraderLayoutGroup,  }
        enum Buttons { ExitButton, }

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(Gameobjects));
            BindButton(typeof(Buttons));

            GetButton((int)Buttons.ExitButton).GetComponent<Button>().onClick.AddListener(() =>
            {
                Managers.UI.ClosePopupUI();
                UnityEngine.SceneManagement.SceneManager.LoadScene("Title");
            });

            LoadTraders();

            return true;
        }

        void LoadTraders()
        {
            GameObject traderGroup = GetObject((int)Gameobjects.TraderLayoutGroup);

            if (traderGroup == null) return;

            var traders = Managers.Data.Traders;

            foreach (TraderData trader in traders)
            {
                UI_TraderSlot slot = Managers.UI.MakeSubItem<UI_TraderSlot>(traderGroup.transform);
                slot.SetInfo(trader);
            }
        }
    }
}
