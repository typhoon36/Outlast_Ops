using Scripts.Controller.Player;
using System;
using System.Collections.Generic;
using UnityEngine;



[Serializable]
public class DataDictionary<TKey, TValue>
{
    public TKey Key;
    public TValue Value;
}

[Serializable]
public class GameData
{
    public int saveVersion = SaveManager.CURRENT_SAVE_VERSION;

    public string Name;

    public float Exp;
    public float TotalExp;

    public int Level;
    public int Hp;
    public int MaxHp;

    public int STR;
    public int MoveSpeed;

    public int Thirst;
    public int MaxThirst;
    public int Hunger;
    public int MaxHunger;

    #region Stamina
    public int Stamina;
    public int MaxStamina;
    public int AimStamina;
    public int MaxAimStamina;
    #endregion

    public int Gold;        // 골드 (게임 재화)

    public Vector3 CurrentPos = Vector3.zero;

    [NonSerialized]
    public Dictionary<Define.BodyPart, BodyPartHealth> BodyParts = new Dictionary<Define.BodyPart, BodyPartHealth>();
    public List<DataDictionary<Define.BodyPart, BodyPartHealth>> BodyPartsData = new List<DataDictionary<Define.BodyPart, BodyPartHealth>>();

    // 캐릭터 기본 부위
    [NonSerialized]
    public Dictionary<Define.DefaultPart, SkinnedData> DefaultPart = new Dictionary<Define.DefaultPart, SkinnedData>();

    // Scene 스킬바에 등록된 리스트
    //public Dictionary<Define.KeySkill, SkillData> SkillBarList = new Dictionary<Define.KeySkill, SkillData>();

    // Scene 소비아이템바에 등록된 리스트
    [NonSerialized]
    public Dictionary<int, UseItemData> UseItemBarList = new Dictionary<int, UseItemData>();

    // 현재 장착한 장비
    [NonSerialized]
    public Dictionary<Define.ArmorType, ArmorItemData> CurrentArmor = new Dictionary<Define.ArmorType, ArmorItemData>();

    // 현재 인벤토리 아이템
    [NonSerialized]
    public Dictionary<int, ItemData> InvenItem = new Dictionary<int, ItemData>();

    // 인벤 Save 용도 
    [NonSerialized]
    public Dictionary<int, UseItemData> InvenUseItem = new Dictionary<int, UseItemData>();
    [NonSerialized]
    public Dictionary<int, WeaponItemData> InvenWeaponItem = new Dictionary<int, WeaponItemData>();
    [NonSerialized]
    public Dictionary<int, ArmorItemData> InvenArmorItem = new Dictionary<int, ArmorItemData>();

    // Dictionary 세이브
    public List<DataDictionary<Define.DefaultPart, SkinnedData>> DefaultPartData = new List<DataDictionary<Define.DefaultPart, SkinnedData>>();
    //public List<DataDictionary<Define.KeySkill, SkillData>> SkillBarListData = new List<DataDictionary<Define.KeySkill, SkillData>>();
    public List<DataDictionary<int, UseItemData>> UseItemBarListData = new List<DataDictionary<int, UseItemData>>();
    public List<DataDictionary<Define.ArmorType, ArmorItemData>> CurrentArmorData = new List<DataDictionary<Define.ArmorType, ArmorItemData>>();
    public List<DataDictionary<int, UseItemData>> InvenUseItemData = new List<DataDictionary<int, UseItemData>>();
    public List<DataDictionary<int, WeaponItemData>> InvenWeaponItemData = new List<DataDictionary<int, WeaponItemData>>();
    public List<DataDictionary<int, ArmorItemData>> InvenArmorItemData = new List<DataDictionary<int, ArmorItemData>>();

    // 현재 무기
    public WeaponItemData CurrentWeapon;

    // 현재 흭득한 스킬
    public List<SkillData> CurrentSkill = new List<SkillData>();

    // 현재 퀘스트
    public List<QuestData> CurrentQuest = new List<QuestData>();

    // 클리어한 퀘스트
    public List<QuestData> ClearQuest = new List<QuestData>();
}

// 컨텐츠에서 사용될 매니저 (플레이어, 몬스터 등..)
public class GameManager
{
     GameData _gameData = new GameData();

    public InventoryService Inventory { get;  set; }
    public StatsService Stats { get;  set; }
    public HealthService Health { get;  set; }
    public GameData SaveData { get { return _gameData; } set { _gameData = value; } }

     GameObject _player;
     HashSet<GameObject> _monsters = new HashSet<GameObject>();

    public bool isSaveLoad = false;     // 세이브 불러왔는지 여부

    public Vector3 defualtSpawn;           // 기본 스폰 장소

    public UI_PlayScene _playScene;             // 게임 플레이 Scene UI

    public Dictionary<Define.Popup, bool> isPopups;     // 팝업 bool 관리

    // NPC와 상호작용 여부
     bool isInteract = false;
    public bool IsInteract
    {
        get { return isInteract; }
        set
        {
            // NPC와 상호작용하면 플레이어만의 Popup창 끄기
            if (value == true)
            {
                // 장비창, 인벤창, 스킬창, 퀘스트창 False
                isPopups[Define.Popup.Inventory] = false;
                isPopups[Define.Popup.SkillUI] = false;
                isPopups[Define.Popup.Quest] = false;
            }

            isInteract = value;
        }
    }

    public GameObject GetPlayer() { return _player; }

    public void StopPlayer()
    {
        if (_player.IsNull() == true)
            return;

        PlayerController player = _player.GetComponent<PlayerController>();
        // player._state = Define.State.Idle;
    }

    public string Name
    {
        get { return _gameData.Name; }
        set { _gameData.Name = value; }
    }

    public float Exp
    {
        get { return Stats.Exp; }
        set { Stats.Exp = value; }
    }

    public float TotalExp
    {
        get { return Stats.TotalExp; }
        set { Stats.TotalExp = value; }
    }

    public int Level
    {
        get { return Stats.Level; }
        set { Stats.Level = value; }
    }

    public BodyPartHealth GetPart(Define.BodyPart p) => Health.GetPart(p);

    // 전체 합산 (UI 표시용)
    public int TotalHp => Health.TotalHp;

    public int TotalMaxHp => Health.TotalMaxHp;

    // 사망 조건
    public bool IsDead => Health.IsDead;

    public int Thirst
    {
        get { return Stats.Thirst; }
        set { Stats.Thirst = value; }
    }
    public int MaxThirst
    {
        get { return Stats.MaxThirst; }
        set { Stats.MaxThirst = value; }
    }

    public int Hunger
    {
        get { return Stats.Hunger; }
        set { Stats.Hunger = value; }
    }

    public int MaxHunger
    {
        get { return Stats.MaxHunger; }
        set { Stats.MaxHunger = value; }
    }

    public int Stamina
    {
        get { return Stats.Stamina; }
        set { Stats.Stamina = value; }
    }

    public int MaxStamina
    {
        get { return Stats.MaxStamina; }
        set { Stats.MaxStamina = value; }
    }

    public int AimStamina
    {
        get { return Stats.AimStamina; }
        set { Stats.AimStamina = value; }
    }

    public int MaxAimStamina
    {
        get { return Stats.MaxAimStamina; }
        set { Stats.MaxAimStamina = value; }
    }



    public int Attack
    {
        get
        {
            // 무기가 있으면 ( 무기 공격력 + 무기 추가 공격력 )
            // STR(Stats)과 CurrentWeapon(Inventory)을 둘 다 참조해야 해서
            // 어느 한쪽 서비스에도 넣지 않고 오케스트레이터인 여기 남겨뒀다.
            if (CurrentWeapon.IsNull() == false)
                return (int)(Stats.STR * 0.5) + CurrentWeapon.attack + CurrentWeapon.addAttack;

            return (int)(Stats.STR * 0.5);
        }
         set { }
    }

    // NOTE: 예전엔 defnece를 전부 더한 스칼라 "방어력" 하나였는데, 타르코프식
    // armorClass는 부위별로 다르고 더해지는 값이 아니라서(관통 여부 판정용
    // 등급) 전체 합산이 의미가 없어졌습니다. 대신 부위별로 조회하는 방식으로
    // 바꿨습니다 - 피격 판정(DamageInfo 처리) 쪽에서 이 값과 무기의
    // penetration을 비교하면 됩니다.
    public int GetArmorClass(Define.BodyPart part)
    {
        return Inventory.GetArmorClass(part);
    }

    public int STR
    {
        get { return Stats.STR; }
        set { Stats.STR = value; }
    }

    public int MoveSpeed
    {
        get { return Stats.MoveSpeed + Inventory.addMoveSpeed; }
        set { Stats.MoveSpeed = value; }
    }



    public int Gold
    {
        get { return Stats.Gold; }
        set { Stats.Gold = value; }
    }


    public Vector3 CurrentPos
    {
        get { return _gameData.CurrentPos; }
        set { _gameData.CurrentPos = value; }
    }

    public Dictionary<Define.DefaultPart, SkinnedData> DefaultPart
    {
        get { return _gameData.DefaultPart; }
        set { _gameData.DefaultPart = value; }
    }

    //public Dictionary<Define.KeySkill, SkillData> SkillBarList
    //{
    //    get { return _gameData.SkillBarList; }
    //    set { _gameData.SkillBarList = value; }
    //}

    public Dictionary<int, UseItemData> UseItemBarList
    {
        get { return Inventory.UseItemBarList; }
        set { Inventory.UseItemBarList = value; }
    }

    public Dictionary<Define.ArmorType, ArmorItemData> CurrentArmor
    {
        get { return Inventory.CurrentArmor; }
        set { Inventory.CurrentArmor = value; }
    }

    public Dictionary<int, ItemData> InvenItem
    {
        get { return Inventory.InvenItem; }
        set { Inventory.InvenItem = value; }
    }

    public WeaponItemData CurrentWeapon
    {
        get { return Inventory.CurrentWeapon; }
        set { Inventory.CurrentWeapon = value; }
    }

    public List<SkillData> CurrentSkill
    {
        get { return _gameData.CurrentSkill; }
        set { _gameData.CurrentSkill = value; }
    }

    public List<QuestData> CurrentQuest
    {
        get { return _gameData.CurrentQuest; }
        set { _gameData.CurrentQuest = value; }
    }

    public List<QuestData> ClearQuest
    {
        get { return _gameData.ClearQuest; }
        set { _gameData.ClearQuest = value; }
    }

    // 추가 스탯
    public int addHp = 0;
    public int addMp = 0;

    public void OnUpdate()
    {

    }

    // Exp 증가시 레벨업 확인
    public void RefreshExp()
    {
        Stats.RefreshExp();
    }

    // 레벨 스탯 가져오기
    public void RefreshStat(int level)
    {
        Stats.RefreshStat(level);
    }

    // 클리어한 퀘스트가 있는지 확인
    public void RefreshQuest()
    {
        for (int i = 0; i < CurrentQuest.Count; i++)
        {
            if (CurrentQuest[i].isClear == true)
            {
                ClearQuest.Add(CurrentQuest[i]);
                CurrentQuest.RemoveAt(i);
            }
        }
    }

    // 전체 장비 스탯 적용
    public void RefreshAllEquipment()
    {
        Inventory.RefreshAllEquipment();
    }

    // 장비 스탯 적용
    public void RefreshArmor(ArmorItemData armorItem, bool isStat)
    {
        Inventory.RefreshArmor(armorItem, isStat);
    }

    // 플레이어가 NPC와 상호작용할 때 슬롯 기능을 각각에 맞게 수행
    public Action<UI_InvenSlot> _getSlotInteract
    {
        get { return Inventory._getSlotInteract; }
        set { Inventory._getSlotInteract = value; }
    }
    public void GetSlotInteract(UI_InvenSlot invenSlot)
    {
        Inventory.GetSlotInteract(invenSlot);
    }

    // 공격 받을때
    //public void OnAttacked(MonsterStat attacker, int addDamge = 0)
    //{
    //    OnAttacked(attacker.Attack + addDamge);
    //}

    public void OnAttacked(DamageInfo info, int armorClass = 0)
    {
        bool isDead = Health.OnAttacked(info, armorClass);

        if (isDead)
            OnDead();
    }

    public void OnDead()
    {
        if (_player.GetComponent<PlayerController>().State != Define.State.Die)
        {
            _player.GetComponent<PlayerController>().State = Define.State.Die;
            Managers.UI.ShowPopupUI<UI_DiePopup>();
        }
    }

    public void UpdateBodyStates(float deltaTime)
    {
        bool isDead = Health.UpdateBodyStates(deltaTime);

        if (isDead)
            OnDead();
    }

    // 골절 시 이동속도 페널티 (PlayerMotor에서 조회)
    public float MoveSpeedModifier => Health.MoveSpeedModifier;


    public void Init()
    {
        Inventory = new InventoryService(_gameData);
        Stats = new StatsService(_gameData);
        Health = new HealthService(_gameData);

        Health.InitBodyParts();

        isPopups = new Dictionary<Define.Popup, bool>();
        for (int i = 1; i < (int)Define.Popup.Max; i++)
            isPopups.Add((Define.Popup)i, false);
    }


    public void ApplyStartData()
    {
        if (isSaveLoad == true)
            return;

        if (Managers.Data.Start.IsNull() == true)
        {
            Debug.LogWarning("GameManager.ApplyStartData: StartData가 아직 없습니다 (로드 실패?)");
            Name = "NoName";
            return;
        }

        StartData data = Managers.Data.Start;

        TotalExp = data.totalExp;
        Exp = data.exp;
        Level = data.level;
        MoveSpeed = data.moveSpeed;
        Gold = data.gold;

        _gameData.MaxHp = data.maxHp;
        _gameData.Hp = data.maxHp;

        MaxHunger = data.maxHunger;
        Hunger = data.maxHunger;

        MaxThirst = data.maxThirst;
        Thirst = data.maxThirst;
    }

    // InitBodyParts()는 HealthService로 옮겼다 (Health.InitBodyParts()).

    public Action<Transform, int> OnSpawnEvent;
    public GameObject Spawn(Define.WorldObject type, string path, Transform parent = null)
    {
        GameObject go = Managers.Resource.Instantiate(path, parent);

        switch (type)
        {
            case Define.WorldObject.Monster:
                _monsters.Add(go);
                if (OnSpawnEvent.IsNull() == false)
                    OnSpawnEvent.Invoke(parent, 1);
                break;
            case Define.WorldObject.Player:
                _player = go;
                break;
            default:
                Debug.Log("GameManager : Null Type");
                break;
        }

        return go;
    }


    public GameObject Spawn(Define.WorldObject type, GameObject obj, Transform parent = null)
    {
        GameObject go = Managers.Resource.Instantiate(obj, parent);

        switch (type)
        {
            case Define.WorldObject.Monster:
                _monsters.Add(go);
                if (OnSpawnEvent.IsNull() == false)
                    OnSpawnEvent.Invoke(parent, 1);
                break;
            case Define.WorldObject.Player:
                _player = go;
                break;
            default:
                Debug.Log("GameManager : Null Type");
                break;
        }

        return go;
    }


    #region Save & Load	
     SaveManager _saveManager = new SaveManager();

    public void InitSaveManager()
    {
        _saveManager.Init();
    }

    public bool IsSaveLoad()
    {
        return _saveManager.HasSaveFile;
    }

    public SaveLoadResult SaveGame()
    {
        if (Managers.Scene.CurrentScene.SceneType == Define.Scene.Game)
            CurrentPos = _player.transform.position;

        _gameData.DefaultPartData = ToDictionary<Define.DefaultPart, SkinnedData>(DefaultPart);
        _gameData.UseItemBarListData = ToDictionary<int, UseItemData>(UseItemBarList);
        _gameData.CurrentArmorData = ToDictionary<Define.ArmorType, ArmorItemData>(CurrentArmor);
        _gameData.BodyPartsData = ToDictionary<Define.BodyPart, BodyPartHealth>(_gameData.BodyParts);

        Inventory.ToInvenItem();

        SaveLoadResult result = _saveManager.Save(_gameData);

        if (result != SaveLoadResult.Success)
            Debug.LogError($"[GameManager] 저장 실패: {result}");

        return result;
    }

    // Coroutine wrapper for async save. Call via StartCoroutine(Managers.Game.SaveGameCoroutine(callback)).
    public System.Collections.IEnumerator SaveGameCoroutine(Action<SaveLoadResult> onComplete)
    {
        if (Managers.Scene.CurrentScene.SceneType == Define.Scene.Game)
            CurrentPos = _player.transform.position;

        _gameData.DefaultPartData = ToDictionary<Define.DefaultPart, SkinnedData>(DefaultPart);
        _gameData.UseItemBarListData = ToDictionary<int, UseItemData>(UseItemBarList);
        _gameData.CurrentArmorData = ToDictionary<Define.ArmorType, ArmorItemData>(CurrentArmor);
        _gameData.BodyPartsData = ToDictionary<Define.BodyPart, BodyPartHealth>(_gameData.BodyParts);

        Inventory.ToInvenItem();

        yield return _saveManager.SaveAsync(_gameData, onComplete);
    }

    public SaveLoadResult LoadGame()
    {
        SaveLoadResult result = _saveManager.Load(out GameData data);

        if (result != SaveLoadResult.Success && result != SaveLoadResult.RestoredFromBackup)
        {
            return result;
        }

        data.DefaultPart = FromDictionary<Define.DefaultPart, SkinnedData>(data.DefaultPartData);
        data.UseItemBarList = FromDictionary<int, UseItemData>(data.UseItemBarListData);
        data.CurrentArmor = FromDictionary<Define.ArmorType, ArmorItemData>(data.CurrentArmorData);
        data.BodyParts = FromDictionary<Define.BodyPart, BodyPartHealth>(data.BodyPartsData);

        Inventory.FromInvenItem<UseItemData>(data.InvenUseItemData, data);
        Inventory.FromInvenItem<ArmorItemData>(data.InvenArmorItemData, data);
        Inventory.FromInvenItem<WeaponItemData>(data.InvenWeaponItemData, data);

        // NOTE: SaveData 세터가 _gameData 참조 자체를 새 객체로 바꾼다.
        // Inventory/Stats/Health는 생성 시점의 _gameData를 캡처해서 들고
        // 있으므로, 여기서 다시 만들어주지 않으면 로드 후에도 계속 예전
        // 데이터를 보게 되는 조용한 버그가 생긴다.
        Managers.Game.SaveData = data;
        Inventory = new InventoryService(_gameData);
        Stats = new StatsService(_gameData);
        Health = new HealthService(_gameData);

        // 옛날 세이브 파일은 BodyPartsData가 비어있을 수 있다(이번에 처음
        // 저장/로드에 연결했으므로). 비어있으면 기본값으로 채운다.
        if (_gameData.BodyParts == null || _gameData.BodyParts.Count == 0)
            Health.InitBodyParts();

        if (result == SaveLoadResult.RestoredFromBackup)
            Debug.LogWarning("[GameManager] 메인 세이브가 손상되어 백업에서 복구했습니다.");

        isSaveLoad = true;
        return result;
    }

    #region Save Inven Dictionary
    // ToInvenItem()/FromInvenItem<T>()는 InventoryService로 옮겼다.
    // GameManager.SaveGame()/LoadGame()에서 Inventory.ToInvenItem() /
    // Inventory.FromInvenItem<T>()로 호출한다.
    #endregion

    #region Save Dictionary

    public static List<DataDictionary<TKey, TValue>> ToDictionary<TKey, TValue>(Dictionary<TKey, TValue> dicData)
    {
        List<DataDictionary<TKey, TValue>> dataList = new List<DataDictionary<TKey, TValue>>();
        DataDictionary<TKey, TValue> dictionaryData;
        foreach (TKey key in dicData.Keys)
        {
            if (dicData[key].IsNull() == true)
                continue;

            dictionaryData = new DataDictionary<TKey, TValue>();
            dictionaryData.Key = key;
            dictionaryData.Value = dicData[key];
            dataList.Add(dictionaryData);
        }

        return dataList;
    }

    public static Dictionary<TKey, TValue> FromDictionary<TKey, TValue>(List<DataDictionary<TKey, TValue>> dataList)
    {
        Dictionary<TKey, TValue> returnDictionary = new Dictionary<TKey, TValue>();

        for (int i = 0; i < dataList.Count; i++)
        {
            DataDictionary<TKey, TValue> dictionaryData = dataList[i];
            returnDictionary[dictionaryData.Key] = dictionaryData.Value;
        }

        return returnDictionary;
    }

    #endregion

    #endregion

    public void Clear()
    {
        _monsters.Clear();
        OnSpawnEvent = null;
    }
}