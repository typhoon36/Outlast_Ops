using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



public class UI_PlayScene : UI_Scene
{
    enum Gameobjects
    {
        ItemBar,
    }

    enum Sliders
    {
        HpBar,
        ExpBar,
    }



    public UI_InvenPopup _inventory;   
    public UI_SkillPopup _skill;  //Only Passive Skill Popup       
    public UI_SlotTipPopup _slotTip;       
    public UI_ShopPopup _shop;         
     
     
    public UI_MenuPopup _menu;         

    public List<UI_UseItemSlot> UseItemBarList; // 아이템 퀵슬롯 바 List

    public override bool Init()
    {
        if (base.Init() == false) return false;

        UseItemBarList = new List<UI_UseItemSlot>();

        // 자식 객체 불러오기
        BindObject(typeof(Gameobjects));
        Bind<Slider>(typeof(Sliders));


        // 팝업 초기화
        Managers.UI.CloseAllPopupUI();

        // 기능 팝업 생성
        _inventory = Managers.UI.ShowPopupUI<UI_InvenPopup>();

        _skill = Managers.UI.ShowPopupUI<UI_SkillPopup>();
        _slotTip = Managers.UI.ShowPopupUI<UI_SlotTipPopup>();
        _shop = Managers.UI.ShowPopupUI<UI_ShopPopup>();

        
        _menu = Managers.UI.ShowPopupUI<UI_MenuPopup>();
        DontDestroyOnLoad(Managers.Resource.Instantiate($"UI/SubItem/UI_DragSlot"));

        // 세이브를 불러온게 아니라면
        if (Managers.Game.isSaveLoad == false)
        {
            Managers.Game.CurrentWeapon = Managers.Data.CallItem(1) as WeaponItemData;
            Managers.Game.CurrentArmor.Add(Define.ArmorType.Vest, Managers.Data.CallItem(2) as ArmorItemData);
        }

        return true;
    }

}