using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;




[Serializable]
public class UseItemData : ItemData
{
    public Define.UseType useType = Define.UseType.Unknown;
    public int useValue = 0;
    public int maxuseValue = 0; 
    public int itemCount = 0;

    // 아이템 사용 
    public bool UseItem(ItemData item, Define.BodyPart? targetPart)
    {
        if ((item is UseItemData) == false) return false;

        var useItem = item as UseItemData;

        // 아이템 사용 시 타입에 따라 로직 수행
        switch (useItem.useType)
        {
            //붕대
            case Define.UseType.Bandage:
                {
                    if (targetPart == null) return false;
                    Managers.Game.GetPart(targetPart.Value).RemoveState(Define.BodyState.LightBleed);
                }
                return true;

            //지혈제
            case Define.UseType.Hemostatic:
                {
                    if (targetPart == null) return false;
                    var bdp = Managers.Game.GetPart(targetPart.Value);
                    bdp.RemoveState(Define.BodyState.HeavyBleed);
                }
                return true;
            //부목
            case Define.UseType.Splint:
                {
                    Managers.Game.GetPart(targetPart.Value).RemoveState(Define.BodyState.Fracture);
                }
                return true;

            //메디킷
            case Define.UseType.MediKit:
                {
                    Managers.Game.GetPart(targetPart.Value).Heal(useItem.useValue);



                }
                return true;

            //수술킷
            case Define.UseType.Surgery:
                {
                    var target = Managers.Game.GetPart(targetPart.Value);
                    target.RemoveState(Define.BodyState.Destroyed);
                    target.Heal(target.maxHp / 2); 
                }
                return true;

            //진통제
            case Define.UseType.PainKiller:
                {

                }
                return true;

            //음식
            case Define.UseType.Food:
                {
                    Managers.Game.Hunger += useItem.useValue;
                    if (maxuseValue <= useValue) 
                    {
                  
                        return false; 
                    }
                }
                return true;

            //음료
            case Define.UseType.Drink:
                {
                    Managers.Game.Thirst += useItem.useValue;
                    if (maxuseValue <= useValue)
                    {
                        return false;
                    } 
                }
                return true;
        }

        return false;
    }

    public UseItemData UseClone()
    {
        UseItemData useItem = new UseItemData();
        useItem.useType = this.useType;
        useItem.useValue = this.useValue;
        useItem.itemCount = this.itemCount;
        useItem.maxuseValue = this.maxuseValue;

        return useItem;
    }
}
