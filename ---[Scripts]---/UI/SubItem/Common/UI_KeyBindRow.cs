using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_KeyBindRow.cs
     * Desc : 조작 탭의 리바인드 목록 한 줄.
     */
    public class UI_KeyBindRow : UI_Base
    {
        enum Gameobjects
        {
            ActionNameText,
            BindingButton,
            BindingText,
        }

        InputAction _action;
        int _bindingIndex;
        KeyBindingService _keyBinding;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(Gameobjects));

            GetObject((int)Gameobjects.BindingButton).GetComponent<Button>()
                .onClick.AddListener(OnClickRebind);

            return true;
        }

        public void SetInfo(InputAction action, int bindingIndex, KeyBindingService keyBinding)
        {
            _action = action;
            _bindingIndex = bindingIndex;
            _keyBinding = keyBinding;

            GetObject((int)Gameobjects.ActionNameText).GetComponent<TextMeshProUGUI>().text = action.name;
            RefreshBindingText();
        }

        void RefreshBindingText()
        {
            var text = GetObject((int)Gameobjects.BindingText).GetComponent<TextMeshProUGUI>();
            text.text = _keyBinding.GetBindingDisplayString(_action, _bindingIndex);
        }

        void OnClickRebind()
        {
            var text = GetObject((int)Gameobjects.BindingText).GetComponent<TextMeshProUGUI>();
            text.text = "키 입력 대기중...";

            _keyBinding.StartRebind(
                _action,
                _bindingIndex,
                onComplete: RefreshBindingText,
                onCancel: RefreshBindingText
            );
        }
    }
}