using System;
using System.Collections.Generic;
using UnityEngine;
using Scripts.UI.Scene;

// 컨텐츠에서 사용될 매니저. partial class로 책임별 파일을 나눈다.
//  GameManager.cs           : 서비스 보관/조립, 맵, 스타터킷, 스폰, 생명주기 (이 파일)
//  GameManager/Player.cs    : 플레이어 정보, 피격/사망, 신체 상태
//  GameManager/Stats.cs     : 레벨/경험치/허기/갈증/스킬/통화 위임
//  GameManager/Inventory.cs : 장비/아이템 딕셔너리/탄창/무게 위임
//  GameManager/Trader.cs    : 상인/보험/평판 위임
//  GameManager/Quest.cs     : 퀘스트 위임
//  GameManager/SaveLoad.cs  : 저장/불러오기, 딕셔너리 직렬화 헬퍼
public partial class GameManager
{
    public GameManager()
    {
        // 레이드 시작 시 스킬 피로 초기화 (MissionManager가 알 필요 없음).
        // Stats는 로드 시 교체되므로 매번 현재 인스턴스를 본다.
        Raid.StateChanged += state => { if (state == RaidState.InRaid) Stats?.ResetSkillFatigue(); };
    }

    #region Data
    GameData _gameData = new GameData();

    public GameData SaveData { get { return _gameData; } set { _gameData = value; } }
    #endregion

    #region ============== Services =========================================================
    public InventoryService Inventory { get; set; }
    public StatsService Stats { get; set; }
    public HealthService Health { get; set; }
    public MedicalService Medical { get; set; }
    public MetabolismService Metabolism { get; set; }
    public TraderService Trader { get; set; }
    public InsuranceService Insurance { get; set; }
    public QuestService Quests { get; set; }
    public QuestMailService QuestMail { get; set; }
    public ScavService Scav { get; set; }

    /// <summary>인레이드 누적 통계</summary>
    public LifetimeStats LifetimeStats => _gameData.LifetimeStats;

    /// <summary>현재 레이드 상태/기록. 레이드 상태가 필요한 코드는 여기(또는 주입된 Func)를 본다.</summary>
    public RaidSession Raid { get; } = new RaidSession();

    /// <summary>설정/키 바인딩 Service</summary>
    public SettingService Setting { get; private set; } = new SettingService();
    public KeyBindingService KeyBinding { get; private set; } = new KeyBindingService();
    #endregion

    #region ======== 맵 관련 =========================================================
    public int SelectedMapId { get; set; } = -1; // 선택 맵 ID

    public bool IsNightRaid { get; set; } = false; // 야간인지

    /// <summary>선택한 맵/주야 설정의 레이드 시작 시각(시). 시트 값이 없거나 잘못되면 기본값(야간 3, 주간 15).</summary>
    public float RaidHour
    {
        get
        {
            float fallback = IsNightRaid ? 3f : 15f;

            if (Managers.Data.TryGetMap(SelectedMapId, out var map) == false || map == null)
                return fallback;

            string text = IsNightRaid ? map.nightStartTime : map.dayStartTime;
            return ClockTimeParser.TryParseHour(text, out float hour) ? hour : fallback;
        }
    }
    #endregion

    #region ================ 장비 지급 =========================================================
    public bool HasReceivedStarterKit
    {
        get { return _gameData.hasReceivedStarterKit; }
        set { _gameData.hasReceivedStarterKit = value; }
    }

    public void GrantStarterKitIfNeeded()
    {
        NormalizeWeaponSlots();   // 기존 세이브에서 권총이 주무기 칸에 들어간 경우 보정

        if (HasReceivedStarterKit == true) return;

        PistolWeapon = Managers.Data.CallItem(1) as WeaponItemData; //리볼버(권총칸)
        CurrentArmor[Define.ArmorType.Headwear] = Managers.Data.CallItem(3001) as ArmorItemData;        // 군모(검은색)
        CurrentArmor[Define.ArmorType.FaceCover] = Managers.Data.CallItem(3012) as ArmorItemData;       // 발라클라바(검은색)
        CurrentArmor[Define.ArmorType.Headset] = Managers.Data.CallItem(3013) as ArmorItemData;         // 헤드셋
        CurrentArmor[Define.ArmorType.Chest] = Managers.Data.CallItem(3015) as ArmorItemData;           // 경량 방탄복
        CurrentArmor[Define.ArmorType.Backpack] = Managers.Data.CallItem(3026) as ArmorItemData;        // 소형 배낭
        CurrentArmor[Define.ArmorType.SecureContainer] = Managers.Data.CallItem(3029) as ArmorItemData; // 보안 컨테이너(a형)

        HasReceivedStarterKit = true;
        SaveGame();
    }

    /// <summary>
    /// 권총이 주무기1/2 칸에, 비권총이 권총칸에 들어가 있으면 올바른 칸으로 옮긴다.
    /// 옮길 칸이 이미 차 있으면 그대로 둔다(아이템 소실 방지).
    /// </summary>
    public void NormalizeWeaponSlots()
    {
        if (CurrentWeapon != null && CurrentWeapon.weaponType == Define.WeaponType.Pistol && PistolWeapon == null)
        {
            PistolWeapon = CurrentWeapon;
            CurrentWeapon = null;
        }

        if (SecondaryWeapon != null && SecondaryWeapon.weaponType == Define.WeaponType.Pistol && PistolWeapon == null)
        {
            PistolWeapon = SecondaryWeapon;
            SecondaryWeapon = null;
        }
    }
    #endregion

    #region ================ 런타임 상태 =========================================================
    GameObject _player;

    bool _isSaveLoaded = false; // 세이브를 불러왔는지 (true면 StartData 적용 생략)

    public Vector3 defaultSpawn;

    public UI_PlayScene _playScene;

    public Dictionary<Define.Popup, bool> isPopups;

    public GameObject GetPlayer() { return _player; }

    bool _isInteract = false;
    public bool IsInteract
    {
        get { return _isInteract; }
        set
        {
            if (value == true)
            {
                isPopups[Define.Popup.SkillUI] = false;
                isPopups[Define.Popup.Quest] = false;
            }

            _isInteract = value;
        }
    }
    #endregion

    #region ================ 스폰 =========================================================
    // 캐릭터 소환(주소)
    public Action<Transform, int> OnSpawnEvent;
    public GameObject Spawn(Define.WorldObject type, string path, Transform parent = null)
    {
        GameObject go = Managers.Resource.Instantiate(path, parent);

        RegisterSpawned(type, go, parent);

        return go;
    }

    // 캐릭터 소환(객체)
    public GameObject Spawn(Define.WorldObject type, GameObject obj, Transform parent = null)
    {
        GameObject go = Managers.Resource.Instantiate(obj, parent);

        RegisterSpawned(type, go, parent);

        return go;
    }

    // 몬스터가 죽었을 때 스포너의 현재 몬스터 수를 1 줄인다 (스포너가 다시 채울 수 있게).
    // parent는 스폰 시 넘긴 스포너 Transform과 같아야 한다.
    public void ReleaseSpawnSlot(Transform parent)
    {
        if (parent == null) return;
        OnSpawnEvent?.Invoke(parent, -1);
    }

    // 생성된 오브젝트를 타입에 따라 등록한다 (플레이어 참조 / 몬스터 스폰 이벤트).
    void RegisterSpawned(Define.WorldObject type, GameObject go, Transform parent)
    {
        switch (type)
        {
            case Define.WorldObject.Monster:
                if (OnSpawnEvent.IsNull() == false)
                {
                    OnSpawnEvent.Invoke(parent, 1);
                }
                break;
            case Define.WorldObject.Player:
                _player = go;
                break;
            default:
                Debug.Log("GameManager : Null Type");
                break;
        }
    }
    #endregion

    #region ================ 생명주기 / 서비스 조립 =========================================================
    // 서비스는 두 부류로 나뉜다. 새 서비스를 추가할 때는 부류에 맞는 메서드에 한 줄만 넣으면 된다.
    //  1) GameData 참조를 들고 있어 GameData가 교체될 때마다 다시 만들어야 하는 서비스
    //  2) 세이브 목록을 넘겨받는 서비스(새 게임은 비어 있는 채로 시작, 로드 시에는 교체)

    // Inventory는 호출 전에 이전 인스턴스를 Dispose해야 한다(static 이벤트 누수 방지).
    void CreateDataBoundServices()
    {
        Inventory = new InventoryService(_gameData);
        Stats = new StatsService(_gameData);
        Stats.IsInRaid = () => Raid.IsInRaid;
        GuideNotificationPresenter.Bind(Stats); // 서비스 -> UI 알림 연결
        Health = new HealthService(_gameData);
        Quests = new QuestService(_gameData);
        Trader = new TraderService(_gameData);
    }

    void BindSaveBoundServices(bool replaceExisting)
    {
        if (replaceExisting || Insurance == null)
            Insurance = new InsuranceService(_gameData.InsuranceQueue, _gameData.InsuranceMailbox);

        if (replaceExisting || QuestMail == null)
            QuestMail = new QuestMailService(_gameData.QuestMailbox);

        if (replaceExisting || Scav == null)
            Scav = new ScavService(_gameData.ScavCooldownEndTicks);
    }

    public void Init()
    {
        Inventory?.Dispose();
        CreateDataBoundServices();
        Medical = new MedicalService();

        // 새 게임(세이브 없음)에서는 LoadGame()이 호출되지 않으므로 여기서 기본 서비스를 만든다.
        BindSaveBoundServices(replaceExisting: false);

        if (Metabolism.IsNull() == true)
        {
            Metabolism = new MetabolismService();
        }

        if (Setting.AvailableResolutions == null) Setting.Init();
        else Setting.Apply();

        Health.InitBodyParts();

        isPopups = new Dictionary<Define.Popup, bool>();
        for (int i = 1; i < (int)Define.Popup.Max; i++)
        {
            isPopups.Add((Define.Popup)i, false);
        }
    }

    public void ApplyStartData()
    {
        if (_isSaveLoaded == true)
            return;

        if (Managers.Data.Start.IsNull() == true)
        {
            Debug.LogWarning("GameManager.ApplyStartData: StartData가 아직 없습니다 (로드 실패)");
            Name = "NoName";
            return;
        }

        Stats.ApplyStartData(Managers.Data.Start);
    }

    public void OnUpdate()
    {
        Metabolism?.Tick(Time.deltaTime, Stats, Health);
        Trader?.Tick(Time.deltaTime);
        Medical?.Tick(Time.deltaTime);
        Insurance?.Tick();
        UpdateBodyStates(Time.deltaTime);
    }

    /// <summary>
    /// 초기화
    /// Managers.Clear에서 호출
    /// </summary>
    public void Clear()
    {
        OnSpawnEvent = null;
    }
    #endregion
}