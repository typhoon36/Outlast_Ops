using System;
using UnityEngine.UI;

/*
 * File: UI_ApplyButton.cs
 *  Desc :  그리드/썸네일 선택 로직은 제거, 
 *          단순 클릭 콜백만 수행하는 범용 버튼으로 축소.
 */

namespace Scripts.UI.SubItem
{
    public class UI_ApplyButton : UI_Base
    {
        Action _onClick;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            Button button = GetComponent<Button>();
            if (button.IsNull() == false)
            {
                button.onClick.AddListener(() => _onClick?.Invoke());
            }

            return true;
        }

        public void SetInfo(Action onClick)
        {
            _onClick = onClick;
        }
    }
}