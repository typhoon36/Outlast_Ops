using Scripts.UI.Scene;
using Scripts.UI.SubItem;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scripts.UI.Popup
{
    /*
     * File: UI_TraderListPopup.cs
     * Desc : 거래소 팝업 UI
     */
    public class UI_TraderListPopup : UI_Popup
    {
        enum Gameobjects
        {
            Background,
            ExitButton,
            TraderLayoutGroup,
            TraderTabButton,
            FleaMarketTabButton,
        }

        public override bool Init()
        {
            if (base.Init() == false)
                return false;

            popupType = Define.Popup.TraderList;

            BindObject(typeof(Gameobjects));

            GetObject((int)Gameobjects.ExitButton).BindEvent((PointerEventData evt) => Managers.UI.ClosePopupUI(this));

            GameObject fleaBtn = GetObject((int)Gameobjects.FleaMarketTabButton);
            if (fleaBtn != null)
            {
                fleaBtn.BindEvent((PointerEventData evt) =>
                {
                    Managers.UI.MakeSubItem<UI_Guide>().SetInfo("준비 중입니다.", Color.yellow);
                }, Define.UIEvent.Click);
            }

            LoadTraders();
            UI_BottomMenuBar.Create(transform);

            return true;
        }

        void LoadTraders()
        {
            GameObject parent = GetObject((int)Gameobjects.TraderLayoutGroup);
            if (parent == null) return;

            var traders = Managers.Data.Traders;

            foreach (TraderData trader in traders)
            {
                UI_TraderSlot slot = Managers.UI.MakeSubItem<UI_TraderSlot>(parent.transform);
                slot.SetInfo(trader, this);
            }
        }
    }
}