using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class Define : MonoBehaviour
{
    // DefaultPart - 기본 부위,커스텀 부위
    public enum DefaultPart
    {
        Head,
        Torso,
        Hips,
    }

    // BodyPart - 어디 맞는지 알려주기위한 타입
    public enum BodyPart
    {
        Head,
        Thorax,
        Stomach,
        LeftArm,
        RightArm,
        LeftLeg,
        RightLeg,
        MaxCount,
    }

    // BodyState - 상태이상(비트플래그)
    [System.Flags]
    public enum BodyState
    {
        None = 0,
        LightBleed = 1 << 0,
        HeavyBleed = 1 << 1,
        Fracture = 1 << 2,
        Pain = 1 << 3,
        Destroyed = 1 << 4,
    }

    public enum Popup
    {
        Unknown,
        Inventory,
        Equipment,
        SkillUI,
        Talk,
        Quest,
        Menu,
        Shop,
        Upgrade,
        Max,
    }

    public enum MonsterType
    {
        Normal,
        Named,
        Boss,
    }

    public enum QuestType
    {
        Unknown,
        Talk,
        Kill,
        Item,

    }

    public enum ShopType
    {
        Unknown,
        Used,
        Armor,
        Weapon,
        Accessory,
    }


    public enum WeaponType
    {
        Unknown,
        Pistol,
        Rifle,
        Shotgun,
        Smg,
        Sniper,
    }


    public enum ArmorType
    {
        Unknown = 0,
        Headwear = 1, //헬멧
        FaceCover = 2, //마스크
        Headset = 3, //헤드셋
        Chest = 4, // 방탄복
        Vest = 5, //조끼
        Backpack = 6, //배낭
        MaxCount,
    }


    public enum UseType
    {
        Unknown,
        Bandage = 1, //붕대   
        Hemostatic = 2, //지혈제
        Splint = 3, //부목
        MediKit = 4, // 구급상자
        Surgery = 5, //수술킷
        PainKiller = 6, //진통제
        Food = 7, //음식
        Drink = 8, //음료
        MaxCount,
    }

    public enum itemGrade
    {
        Common,
        Rare,
        Epic,
        Legendary,
    }

    public enum ItemType
    {
        Unknown,
        Use,
        Armor,
        Weapon,
        Ammo,
        ETC,
    }

    //캐릭터 상태(플레이어 , 몬스터)
    public enum State
    {
        Moving,
        Idle,
        Hit,
        Down,
        Die,
        Fire,
    }

   
    public enum WorldObject
    {
        Unknown,
        Player,
        Monster,
        Item,
    }

  
    public enum Layer
    {
        UIWorldSpace = 6,
        Monster = 8,
        Ground = 9,
        Block = 10,
        Npc = 11,
    }

   
    public enum Scene
    {
        Unknown,
        Title,
        PlayerCustom,
        Game,
        Dungeon,
        Boss,
    }

    //SoundType
    public enum Sound
    {
        Bgm,
        Effect,
        MaxCount,
    }

    public enum UIEvent
    {
        Enter,
        Exit,
        Click,
        BeginDrag,
        Drag,
        EndDrag,
        Drop,
    }

    public enum MouseEvent
    {
        LeftPress,
        RightPress,
        LeftDown,
        RightDown,
        LeftUp,
        RightUp,
        LeftClick,
        RightClick,
    }



    public const string StartNumber = "0";
    public const string LevelNumber = "1261459431";
    public const string SkillNumber = "2099257365";
    public const string UseItemNumber = "983755963";
    public const string WeaponItemNumber = "1300256822";
    public const string ArmorItemNumber = "1895335447";
    public const string AmmoItemNumber = "1880486925";
    public const string MagazineNumber = "2042608850";
    public const string DropItemNumber = "1919724035";
    public const string MonsterNumber = "1323278856";
    public const string ShopNumber = "1900261398";
    public const string TalkNumber = "1944679797";
    public const string QuestNumber = "1799461492";

    public const string ShopSaleMessage = "구매 하시겠습니까?";

    public const string LoadMessage1 = "";
    public const string LoadMessage2 = "";
    public const string LoadMessage3 = ".";

    public const string NameRegex = @"^[0-9a-zA-Z가-힣]{2,9}$";
}