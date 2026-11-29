using UnityEngine;
using TMPro;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_MessengerDateSeparator.cs
     * Desc : UI_MessengerPopup의 Content에 항목별로 반복 생성되는 "날짜 구분선" 한 줄.
     *        (대화 내역이 날짜별로 구분되어 표시되도록 하기 위함)
     */
    public class UI_MessengerDateSeparator : UI_Base
    {
        enum Texts { DateText }

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindText(typeof(Texts));
            return true;
        }

        public void SetDate(System.DateTime dt)
        {
            var t = GetText((int)Texts.DateText);

            if (t != null) t.text = dt.ToString("dd/MM/yyyy");
        }
    }
}