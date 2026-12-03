using System;
using UnityEngine.UI;

/* 
 * File : UI_ApplyButton.cs
 * Desc : 단순 클릭 콜백만 수행하는 범용 버튼.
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