/* 
 * File: Define.cs
 * Desc : 
 * - 프로젝트 전반에서 사용하는 상수, 열거형(Enums) 등을 정의하는 유틸리티 클래스입니다.
 * - 게임의 전역 정의(진영, 부위, 아이템/스킬 타입, 시트 GID, 메시지 등)를 중앙에서 관리합니다.
*/
public static class Define
{
    /// <summary>진영 구분</summary>
    public enum Faction
    {
        Netural,
        VIPER, //메인 플레이어 진영
        Drone, //스캐브
    }

    /// <summary>커스터마이징의 기본 파츠</summary>
    public enum DefaultPart
    {
        Head,
    }

    /// <summary>플레이어가 피격된 신체 부위</summary>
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

    /// <summary>신체 상태(비트 플래그)</summary>
    /// <remarks>비트 연산으로 여러 상태를 동시에 표현할 수 있습니다.</remarks>
    [System.Flags]
    public enum BodyState
    {
        None = 0,
        LightBleed = 1 << 0, // 약한 출혈
        HeavyBleed = 1 << 1, // 과출혈
        Fracture = 1 << 2,    // 골절
        Pain = 1 << 3,       // 고통
        Destroyed = 1 << 4,  // 수술 필요
        TourniquetApplied = 1 << 5, // 지혈대 적용 중
    }

    /// <summary>팝업 UI 타입</summary>
    public enum Popup
    {
        Unknown, RaidEnd,
        Inventory, Info,
        SkillUI, Menu,
        TraderList, Shop,
        Quest, QuestTracker,
        ItemDetail, ItemContext,
        WeaponMod, Messenger,
        RewardReceived, Repair,
        Insurance, Treatment, Max,

    }

    /// <summary> 몬스터 타입 </summary>
    public enum MonsterType
    {
        CommonInfected = 0,     // 기본 근접 좀비
        Exploder = 1,   // 폭발 좀비
    }

    /// <summary>패시브 스킬 효과 타입</summary>
    public enum SkillEffect
    {
        None,
        MoveSpeedUp,
        Strength,
        Vitality,
        Immunity,
        Health,
    }

    /// <summary>퀘스트(임무) 타입</summary>
    public enum QuestType
    {
        Unknown,
        Elimination = 1,
        HandOverItem = 2,
        FindItem = 3,
        Visit = 4,
        SurviveExtract = 5,
        PlaceItem = 6,
        Mark = 7, // 사용 안 함: 표식은 PlaceItem(6)으로 통합. 시트 숫자 호환용으로 값만 유지
        Standing = 8,
        Skill = 9,
    }

    /// <summary>퀘스트 실패 조건 (Quest 시트 FailCondition 컬럼, 숫자)</summary>
    public enum QuestFailCondition
    {
        None = 0,
        OnDeath = 1,     // 사망/MIA로 레이드가 끝나면 실패
        SingleRaid = 2,  // 레이드가 끝날 때 목표가 미완료면 실패 (한 레이드 안에 끝내야 함)
    }

    /// <summary>퀘스트 보상 타입</summary>
    public enum QuestRewardType
    {
        Unknown,
        Item,
        Gold,
        Exp,
    }

    /// <summary>통화 타입</summary>
    public enum Currency
    {
        Credit,
        TetherCoin,
        ChronoChip,
    }


    #region ItemTypes

    /// <summary>아이템 기본 타입</summary>
    public enum ItemType
    {
        Unknown,
        Use,
        Armor,
        Weapon,
        Ammo,
        Magazine,
        Key,
        Junk,
    }

    /// <summary>무기 카테고리(권총/소총 등)</summary>
    /// <remarks>무기 아이템의 WeaponType 속성에 사용됩니다.</remarks>
    public enum WeaponType
    {
        Unknown,
        Pistol,
        SMG,
        AssultRifle,
        Shotgun,
        MarksmanRifle,
        SniperRifle,
        LMG,
    }

    /// <summary>방어구 슬롯 타입</summary>
    public enum ArmorType
    {
        Unknown = 0,
        Headwear = 1,
        FaceCover = 2,
        Headset = 3,
        Eyewear = 4,
        Chest = 5, //방탄복
        Vest = 6, //방탄 조끼,리그
        Backpack = 7,
        SecureContainer = 8,
        MaxCount,
    }

    /// <summary>방탄복 소재 종류</summary>
    /// <remarks>소재에 따라 방어력/파괴율이 달라집니다.</remarks>
    public enum ArmorMaterial
    {
        Unknown = 0,
        Fabric = 1,     // 패브릭/나일론 (방어력 없는 파츠용)
        Aramid = 2,     // 아라미드(케블라류) - 경갑
        UHMWPE = 3,     // 초고분자량 폴리에틸렌 - 경갑, 파괴율 낮음
        Ceramic = 4,    // 세라믹 - 방어력은 높지만 파괴율 큼
        Combined = 5,   // 복합소재
        Steel = 6,      // 강철 - 중갑
        Titanium = 7,   // 티타늄 - 중갑, 파괴율 가장 낮음
    }

    /// <summary>소비/치료류 등 사용 아이템 타입</summary>
    public enum UseType
    {
        Unknown,
        Bandage = 1,    // 붕대
        Tourniquet = 2, // 지혈대
        Splint = 3,     // 부목
        MediKit = 4,    // 구급상자
        PainKiller = 5, // 진통제
        SurgeryKit = 6, // 수술킷 (파괴된 사지 복구)
        Food = 7,       // 음식
        Drink = 8,      // 음료
        Stim = 9,       // 스팀 (버프 후 부작용)
        MaxCount,
    }
    #endregion

    /// <summary>캐릭터 상태</summary>
    /// <remarks>이 상태는 몬스터/캐릭터의 애니메이션과 행동을 결정하는데 사용됩니다.</remarks>
    public enum State
    {
        Moving,
        Idle,
        Hit,
        Die,
    }

    /// <summary>월드 오브젝트 타입</summary>
    public enum WorldObject
    {
        Unknown,
        Player,
        Monster,
        Item,
    }

    /// <summary>레이어 정의 (프로젝트에서 사용하는 레이어 인덱스)</summary>
    public enum Layer
    {
        UIWorldSpace = 6,
        Monster = 8,
        Ground = 9,
        Block = 10,
        Npc = 11,
        Item = 12,
        DeadBody = 13,//파밍가능한 레이어
    }

    /// <summary>씬 식별자</summary>
    public enum Scene
    {
        Unknown,
        PlayerCustom,
        Title,
        Stash,
        TraderList,
        Shop,
        MapSelect,
        Game,
    }

    /// <summary>사운드 채널</summary>
    public enum Sound
    {
        Bgm,
        Effect,
        UI,
        MaxCount,
    }

    /// <summary>UI 이벤트 타입</summary>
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

    #region --시트 GID 숫자 (데이터 시트 식별자)---
    /// <summary>시작 시트 GID</summary>
    public const string StartNumber = "0";
    public const string LevelNumber = "1261459431";
    public const string SkillNumber = "2099257365";

    //---------------아이템------------------------
    public const string UseItemNumber = "983755963";
    public const string WeaponItemNumber = "1300256822";
    public const string ArmorItemNumber = "1895335447";
    public const string AmmoItemNumber = "1880486925";
    public const string MagazineNumber = "2042608850";
    public const string DropItemNumber = "1919724035";
    public const string JunkItemNumber = "1934902538";
    public const string KeyItemNumber = "2006895358";


    //-----------상점--------------------------------
    public const string ShopNumber = "1900261398";

    public const string MapNumber = "291766262";

    public const string MonsterNumber = "1323278856";

    // 퀘스트 관련 시트
    public const string QuestNumber = "1799461492";
    public const string QuestTargetNumber = "176690412";
    public const string QuestRewardNumber = "1074844699";
    public const string QuestDialogueNumber = "293903134";
    #endregion

    // UI / 시스템 메시지
    public const string LoadMessage1 = "사건 이후 시공간이 뒤죽박죽이 되었습니다.";
    public const string LoadMessage2 = "대피장소 바로 아래인 지상은 폭발의 영향으로 좀비로 가득합니다.";
    public const string LoadMessage3 = "사람들은 지구를 버리고 정거장을 만들거나, `약탈자`가 되어 머무르는 경우가 있습니다.";
    public const string LoadMessage4 = "상인들은 정거장에서 영향력 있는 인물들이니,지구를 '정상'으로 돌리는 방법을 알지 모릅니다.";
}