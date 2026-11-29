using UnityEngine;
using UnityEngine.UI;

/*
 * File :   UI_DragSlot.cs
 * Desc :   마우스로 슬롯이 옮겨지는 과정을 보여주기 위한 슬롯
 */

public class UI_DragSlot : MonoBehaviour
{
    static UI_DragSlot _instance;

    // 없으면 스스로 생성 (PlayScene 외 씬에서도 드래그 가능)
    public static UI_DragSlot instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = Managers.Resource.Instantiate("UI/SubItem/UI_DragSlot");
                _instance = go.GetComponent<UI_DragSlot>();
            }
            return _instance;
        }
    }

    public UI_Slot dragSlotItem;   // 슬롯 담는 변수
    public Image icon;           // 아이템 이미지

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // 드래그 할 경우 활성화
    public void DragSetImage(Image _icon)
    {
        Managers.UI.SetOrder(GetComponent<Canvas>());
        icon.sprite = _icon.sprite;
        SetColor(1);
    }

    public void SetColor(float _alpha)
    {
        Color color = icon.color;
        color.a = _alpha;
        icon.color = color;
    }
}