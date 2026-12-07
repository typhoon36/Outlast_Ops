using Scripts.UI.SubItem;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/*
 * 인게임/스태시 공용 팝업, 장비/인벤/루팅/스태시를 모두 포함한다. 
 */
public class UI_InvenPopup : UI_Popup
{
    public static UI_InvenPopup Instance { get; set; }

    // 정보/스킬/임무는 독립 팝업이 아니라 이 팝업의 자식 패널이다.
    // 패널은 Init에서 한 번 만들고, 탭 전환은 CanvasGroup 알파로만 한다
    // (SetActive(false)를 쓰면 그리드 초기화가 늦어지고 코루틴이 끊긴다).
    enum CharacterPanel { None, Info, Skill, Quest }
    InventoryGridPersistence _inventoryPersistence;

    [Header("Equipment Slots")]
    public UI_ArmorSlot[] _armorSlots;
    [SerializeField] UI_WeaponSlot _weaponPrimary;
    [SerializeField] UI_WeaponSlot _weaponSecondary;
    [SerializeField] UI_WeaponSlot _weaponPistol;

    [Header("Health Tab Overlay")]
    [SerializeField] GameObject _gearSlotsRoot;   // 장비 탭: EquipmentPanel
    [SerializeField] GameObject _healthPanelRoot; // 건강 탭: HealthPanel

    [Header("Container Grids")]
    [SerializeField] UI_GridContainer _rigGrid;
    [SerializeField] UI_GridContainer _backpackGrid;
    [SerializeField] UI_GridContainer _pocketGrid;
    [SerializeField] UI_GridContainer _pouchGrid;

    [Header("Loot Panel")]
    [SerializeField] GameObject _lootPanel;
    [SerializeField] UI_GridContainer _lootGridPanel;
    [SerializeField] TextMeshProUGUI _lootTargetName;

    [Header("Stash")]
    [SerializeField] GameObject _stashScrollView;
    [SerializeField] UI_GridContainer _playerStashGrid;
    // 스태시 스크롤뷰 바로 위, 골드/유로/달러 표시 바. _stashScrollView와 항상 같은 타이밍에
    // 켜고 꺼야 하므로 직접 SetActive하지 말고 반드시 SetStashScrollViewActive()를 통해서만 제어한다.
    [SerializeField] UI_StashCurrencyBar _stashCurrencyBar;

    [Header("Stash Toolbar")]
    [SerializeField] UI_StashGridToolbar _stashToolbar;

    // 현재 루팅 중인 대상(시체 스크롤 그리드 or 상자 고정 그리드)을 가리키는 런타임 참조.
    // 인스펙터에 직접 바인딩하지 않고 OpenLoot() 호출 시점에 isCorpse에 따라 결정된다.
    UI_GridContainer _lootGrid;

    // 인게임/스태시 공용 탭바(정보/장비/건강/스킬/임무).
    // 스태시 씬에서는 UI_StashScene 자체 탭바와 중복되므로
    // UI_CharacterTabBar.Create() 내부에서 자동으로 비활성화된다.
    UI_CharacterTabBar _tabBar;

    [Header("Background")]
    [SerializeField] Image _background;
    [SerializeField, Range(0f, 1f)] float _ingameBackgroundAlpha = 0.5f;

    [Header("Character Hub Panels (런타임 생성)")]
    [SerializeField] Color _panelHostColor = new Color(0.05f, 0.05f, 0.06f, 1f);
    [SerializeField] UI_HealthSummary[] _healthSummaries;
    public override bool Init()
    {
        if (base.Init() == false) return false;

        Instance = this;

        popupType = Define.Popup.Inventory;

        _lootPanel?.SetActive(false);
        // 스태시 스크롤뷰: 스태시 씬(장비 탭)에서는 상시 노출, 그 외(레이드 중)엔 루팅 시에만 같이 노출
        ApplySceneState();

        // 아이템 호버/우클릭 이벤트 구독
        GearPopupEvents.OnItemHover = OnItemHover;
        GearPopupEvents.OnItemRightClick = OnItemRightClick;

        _inventoryPersistence
            = new InventoryGridPersistence(_playerStashGrid, _pouchGrid, _rigGrid, _pocketGrid, _backpackGrid);

        _inventoryPersistence.RestoreStash();

        //  Rig/Backpack/Pouch 그리드는 장착된 장비 크기로 Resize()된 뒤에야
        // TryAdd가 성공한다. UI_ArmorSlot의 초기화 순서에 기대지 않고 여기서 저장된
        // CurrentArmor 기준으로 먼저 명시적으로 리사이즈한 다음 내용물을 복원한다.
        Managers.Game.CurrentArmor.TryGetValue(Define.ArmorType.Vest, out ArmorItemData savedRig);
        OnRigEquipped(savedRig);
        Managers.Game.CurrentArmor.TryGetValue(Define.ArmorType.Backpack, out ArmorItemData savedBackpack);
        OnBackpackEquipped(savedBackpack);
        Managers.Game.CurrentArmor.TryGetValue(Define.ArmorType.SecureContainer, out ArmorItemData savedContainer);
        OnSecureContainerEquipped(savedContainer);

        _inventoryPersistence.RestoreCarriedGrids();
        _stashToolbar?.Init();

        // 정보/스킬/임무 패널은 탭바보다 먼저 만들어 탭바가 항상 맨 위(마지막 형제)에 오게 한다.
        BuildCharacterPanels();

        _tabBar = UI_CharacterTabBar.Create(transform);
        _tabBar.transform.SetAsLastSibling();

        Managers.UI.ClosePopupUI(this);
        return true;
    }

    // 레이드 중 Tab 키로 인벤토리를 열고 닫는다. UI_PlayScene.Update()가 호출한다.
    // 이 팝업은 Init() 끝에서 스스로 닫혀 풀로 반납(비활성)되기 때문에, 팝업 자체의 Update()에서
    // Tab을 읽으면 한 번 닫힌 뒤로는 키 입력을 받을 수 없다.
    public static void ToggleFromHotkey()
    {
        // 스태시에서는 인벤이 허브 화면 자체이므로 Tab으로 닫히면 안 된다.
        if (Managers.Scene.CurrentScene != null && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash) return;

        // 열려 있으면 닫기
        if (Managers.Game.isPopups[Define.Popup.Inventory])
        {
            if (Instance.IsNull() == false) Instance.TogglePopup();
            return;
        }

        // 닫혀 있으면 열기. CharacterHubRouter.OpenInven()과 같은 순서:
        // 생성 직후라면 Init()을 먼저 돌려 자체 닫힘을 끝낸 뒤 정식으로 연다.
        UI_InvenPopup inven = Managers.UI.ShowPopupUI<UI_InvenPopup>();
        if (inven.IsNull() == false) inven.Init();
        else inven = Instance;

        if (inven.IsNull()) return;

        inven.TogglePopup();   // isPopups=true, OnPopupUI, 장비 탭부터 시작
    }

    /// <summary>
    /// 현재 그리드 내용을 Managers.Game 데이터에 저장한다. (상점 등 다른 UI가 데이터를 읽기 전에 호출)
    /// </summary>
    public void SaveAllToData()
    {
        _inventoryPersistence?.SaveAll();
    }

    /// <summary>
    /// 상점 등 다른 UI에서 스태시에 들어온 아이템을 이 팝업의 스태시 그리드에도 즉시 반영한다.
    /// 이 팝업은 닫혀 있어도(풀 반납) 그리드가 유지되고, 닫힐 때(OnDestroy) 그리드 내용으로 데이터를 덮어쓰므로
    /// 여기에 반영하지 않으면 구매한 아이템이 저장 데이터에서 사라진다.
    /// </summary>
    public void SyncStashAdd(ItemData item)
    {
        if (item == null || _playerStashGrid.IsNull()) return;
        if (_playerStashGrid.FindGridItem(item) != null) return;   // 이미 있으면 중복 추가 금지

        _playerStashGrid.TryAdd(item);
    }

    /// <summary>
    /// 상점에서 판매한 아이템을 이 팝업의 스태시 그리드에서도 즉시 제거한다. (판 아이템이 되살아나는 것 방지)
    /// </summary>
    public void SyncStashRemove(ItemData item)
    {
        if (item == null || _playerStashGrid.IsNull()) return;

        UI_GridItem gridItem = _playerStashGrid.FindGridItem(item);
        if (gridItem != null) _playerStashGrid.RemoveItem(gridItem);
    }

    /// <summary>
    /// 스태시 그리드를 Managers.Game.InvenItem 기준으로 다시 채운다.
    /// 상점에서 구매/판매한 결과가 팝업이 닫혀 있던 동안 이 그리드에 반영되지 않기 때문에 필요하다.
    /// </summary>
    public void RefreshStashItem(ItemData item)
    {
        if (item == null || _playerStashGrid.IsNull()) return;
        _playerStashGrid.FindGridItem(item)?.RefreshUI();
    }

    void OnDestroy()
    {
        _inventoryPersistence?.SaveAll();

        GearPopupEvents.OnItemHover = null;
        GearPopupEvents.OnItemRightClick = null;
    }

    bool _openingLoot;   // OpenLoot() 중에는 TogglePopup()이 방금 켠 루팅 패널을 끄지 않게 한다.
    void TogglePopup()
    {
        bool isOpen = Managers.Game.isPopups[Define.Popup.Inventory];
        Managers.Game.isPopups[Define.Popup.Inventory] = !isOpen;

        if (!isOpen)
        {
            Managers.UI.OnPopupUI(this);
            // 스태시 씬이 아니면: 루팅 패널/스태시 스크롤 OFF
            bool isStashScene = Managers.Scene.CurrentScene != null && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;
            if (!isStashScene)
            {
                if (!_openingLoot)
                {
                    _lootPanel?.SetActive(false);
                    SetStashScrollViewActive(false);
                }

                // 인게임에서 Tab으로 여는 경우: 항상 장비 탭부터 시작
                // (정보/스킬/임무 패널은 함께 숨겨진다).
                OpenCharacterTab(UI_CharacterTabBar.Buttons.EquipTab);
            }
        }
        else
        {
            Managers.UI.ClosePopupUI(this);
            UI_ItemTooltip.Hide();

            // 루팅이 끝났는데 IsInteract가 true로 남으면 이후 우클릭이 계속 "상호작용 이동"으로 처리된다.
            bool isStash = Managers.Scene.CurrentScene != null && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;
            if (!isStash) Managers.Game.IsInteract = false;
        }
    }

    void ApplyBackground(bool isStashScene)
    {
        if (_background.IsNull() == true) return;

        _background.gameObject.SetActive(!isStashScene);
        if (isStashScene) return;

        Color c = _background.color;
        c.a = _ingameBackgroundAlpha;
        _background.color = c;
    }


    #region ── 루팅 시작/종료 ────────────────────────────────────────
    /// <summary>
    /// 상자를 열 때 호출.
    /// isCorpse == true  : 시체 - 현재는 일단 없음
    /// isCorpse == false : 상자 - 컨테이너 1개 고정이라 스크롤 없는 고정 패널(_lootPanel/_lootGridPanel) 사용
    /// </summary>
    public void OpenLoot(string targetName, List<LootEquipSlotData> equipped, List<LootContainer> containers, bool isCorpse)
    {
        // 방금 만들어진 팝업은 Start()(다음 프레임)에서야 Init()이 돌고, Init()은 끝에서 스스로 닫는다.
        // 그 전에 패널을 켜면 나중에 같이 꺼지므로, 먼저 Init()을 끝내 둔다. (ToggleFromHotkey와 같은 순서)
        Init();

        // 정보/스킬/임무 패널이 떠 있으면 루팅 화면을 가리므로 먼저 장비 탭으로 되돌린다.
        OpenCharacterTab(UI_CharacterTabBar.Buttons.EquipTab);

        if (_lootPanel != null) _lootPanel.SetActive(!isCorpse);

        if (_lootTargetName.IsNull() == false)
        {
            _lootTargetName.text = targetName;
        }

        if (!isCorpse)
        {
            PopulateContainerLootGrid(containers);
        }

        if (!Managers.Game.isPopups[Define.Popup.Inventory])
        {
            _openingLoot = true;
            try { TogglePopup(); }
            finally { _openingLoot = false; }
        }
    }

    /// <summary>
    /// 재장전 때 탄약/탄창을 찾을 수 있는 휴대 그리드 (주머니, 조끼(리그), 배낭, 시큐어 컨테이너).
    /// 이 그리드들은 프리팹에서 IsCarriedByPlayer가 꺼져 있고, 인벤토리가 닫히면 비활성이라
    /// UI_GridContainer.PlayerCarriedContainers에 없으므로 직접 노출한다.
    /// </summary>
    public IEnumerable<UI_GridContainer> GetRaidCarriedGrids()
    {
        if (_pocketGrid != null)
            yield return _pocketGrid;
        if (_rigGrid != null)
            yield return _rigGrid;
        if (_backpackGrid != null)
            yield return _backpackGrid;
        if (_pouchGrid != null)
            yield return _pouchGrid;
    }

    /// <summary>
    /// 상자 컨테이너를 루팅 그리드에 배치하고 검색 완료 이벤트를 연결한다.
    /// </summary>
    void PopulateContainerLootGrid(List<LootContainer> containers)
    {
        _lootGrid = _lootGridPanel;
        if (_lootGrid == null) return;


        _lootGrid.ClearAll();   // 아이템만 제거, 셀/앵커는 유지

        foreach (LootContainer container in containers)
        {
            if (container.IsNull() == true || container.Items == null || container.Items.Count == 0) continue;

            var placeholder = new ContainerLootItem(container);
            if (!_lootGrid.TryAdd(placeholder)) continue;

            UI_GridItem gridItem = _lootGrid.FindGridItem(placeholder);
            if (gridItem == null) continue;

            float actualDuration = container.SearchDuration / Managers.Game.Stats.SearchSpeedMultiplier;
            gridItem.SetUnsearched(actualDuration, container.Name);
            gridItem.OnSearchCompleted = OnContainerSearched;
        }
    }

    void OnContainerSearched(UI_GridItem placeholderGridItem)
    {
        if (_lootGrid == null) return;
        if (!(placeholderGridItem?.Item is ContainerLootItem placeholder)) return;

        _lootGrid.RemoveItem(placeholderGridItem);

        Managers.Game.AddAttentionSkillExp(placeholder.SourceContainer.SearchDuration * 5f);

        foreach (ItemData item in placeholder.SourceContainer.Items)
        {
            if (TryAddQuestItemToRaidGrid(item))
                continue;

            // 일반 아이템 또는 퀘스트 그리드 배치 실패 시 루팅 그리드에 추가
            if (!_lootGrid.TryAdd(item))
            {
                Debug.Log($"[GearPopup] 루팅 그리드 공간 부족으로 배치 실패: {item.itemName}");
            }
        }
    }

    /// <summary>
    /// 레이드 중 퀘스트 아이템을 전용 그리드에 우선 배치한다.
    /// 전용 그리드가 없거나 배치할 수 없으면 false를 반환해 일반 루팅 처리를 이어가게 한다.
    /// </summary>
    bool TryAddQuestItemToRaidGrid(ItemData item)
    {
        if (!item.isQuestItem || MissionManager.State != RaidState.InRaid)
            return false;

        UI_GridContainer questRaidGrid = _questPanel != null
            ? _questPanel.GetQuestItemRaidGrid() : null;
        return questRaidGrid != null && questRaidGrid.TryAdd(item);
    }

    public void CloseLoot()
    {
        _lootPanel?.SetActive(false);

        bool isStashScene = Managers.Scene.CurrentScene != null && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;
        if (!isStashScene) SetStashScrollViewActive(false);
    }

    // 스태시 스크롤뷰와 그 위 재화 바(_stashCurrencyBar)를 항상 같은 타이밍에 켜고 끈다.
    // 재화 바는 UI_StashCurrencyBar.OnEnable()에서 자동으로 최신 골드/유로/달러 값을 갱신한다.
    void SetStashScrollViewActive(bool active)
    {
        _stashScrollView?.SetActive(active);
        _stashCurrencyBar?.gameObject.SetActive(active);
        _stashToolbar?.gameObject.SetActive(active);
    }

    // 씬 진입마다 호출 (풀 재사용 시 Init()이 즉시 false라 이전 씬 상태가 남는다)
    public void ApplySceneState()
    {
        bool isStash = IsStashScene();
        ApplyBackground(isStash);
        _lootPanel?.SetActive(false);
        SetStashScrollViewActive(isStash);
    }


    /// <summary>
    /// 스태시 그리드에 아이템을 넣는다. (스캐브 탈출 전리품 이관용, 자리 없으면 false)
    /// </summary>
    public bool TryAddToStash(ItemData item)
    {
        if (item == null || _playerStashGrid.IsNull()) return false;
        return _playerStashGrid.TryAdd(item);
    }

    /// <summary>
    /// 현재 데이터(Current*/Secondary/Pistol/Rig/Pocket/Backpack/Pouch)를 기준으로
    /// 장비 슬롯과 소지 그리드를 다시 그린다. 스캐브 로드아웃 교체/복구용.
    /// 주의: 여기서 SaveAll을 호출하면 이미 교체된 데이터를 그리드 내용으로 덮어쓰므로 호출하지 않는다.
    /// </summary>
    public void ReloadFromData()
    {
        foreach (UI_GridContainer g in new[] { _pouchGrid, _rigGrid, _pocketGrid, _backpackGrid })
            g?.ClearAll();

        if (_armorSlots != null)
            foreach (UI_ArmorSlot s in _armorSlots) s?.ReloadFromData();
        _weaponPrimary?.ReloadFromData();
        _weaponSecondary?.ReloadFromData();
        _weaponPistol?.ReloadFromData();

        // Init()과 같은 순서: 장비 크기로 리사이즈 → 내용물 복원
        Managers.Game.CurrentArmor.TryGetValue(Define.ArmorType.Vest, out ArmorItemData rig);
        OnRigEquipped(rig);
        Managers.Game.CurrentArmor.TryGetValue(Define.ArmorType.Backpack, out ArmorItemData bag);
        OnBackpackEquipped(bag);
        Managers.Game.CurrentArmor.TryGetValue(Define.ArmorType.SecureContainer, out ArmorItemData pouch);
        OnSecureContainerEquipped(pouch);

        // 보안 컨테이너가 없는 스캐브는 파우치 칸 자체를 없앤다. (기본 크기가 0이 아닐 수 있음)
        if (Managers.Game.Scav != null && Managers.Game.Scav.IsScavLoadoutActive)
            _pouchGrid?.Resize(0, 0);

        _inventoryPersistence?.RestoreCarriedGrids();
    }

    #endregion

    #region ── 장비 슬롯 연동 ─────────────────────────────────────────────────────────
    public void OnRigEquipped(ArmorItemData rig)
    {
        InventoryGridTransfer.ConfigureEquipmentGrid(
            _rigGrid, rig, ArmorItemData.DefaultRigCols, ArmorItemData.DefaultRigRows,
            _pocketGrid, _playerStashGrid);
    }

    public void OnBackpackEquipped(ArmorItemData backpack)
    {
        InventoryGridTransfer.ConfigureEquipmentGrid(
            _backpackGrid, backpack, ArmorItemData.DefaultBackpackCols, ArmorItemData.DefaultBackpackRows,
            _pocketGrid, _playerStashGrid);
    }

    public void OnSecureContainerEquipped(ArmorItemData container)
    {
        InventoryGridTransfer.ConfigureEquipmentGrid(
            _pouchGrid, container, ArmorItemData.DefaultSecureContainerCols, ArmorItemData.DefaultSecureContainerRows,
            _pocketGrid, _playerStashGrid);
    }

    public void OnArmorSlotChanged(Define.ArmorType armorType, ArmorItemData equipped)
    {
        switch (armorType)
        {
            case Define.ArmorType.Vest: OnRigEquipped(equipped); break;
            case Define.ArmorType.Backpack: OnBackpackEquipped(equipped); break;
            case Define.ArmorType.SecureContainer: OnSecureContainerEquipped(equipped); break;
        }
    }
    #endregion

    #region ── 아이템 호버 → 정보 표시 ───────────────────────────────────────────────
    void OnItemHover(ItemData item, RectTransform source)
    {
        UI_ItemTooltip slotTip = UI_ItemTooltip.Instance;

        if (slotTip == null) return;

        if (item == null)
        {
            slotTip.OnSlotTip(false);
            return;
        }

        slotTip.OnSlotTip(true);
        if (source != null) slotTip.background.position = source.position;
        slotTip.RefreshUI(item);
    }
    #endregion

    #region ── 우클릭 → 빠른 이동 ────────────────────────────────────────────────────
    void OnItemRightClick(ItemData item, UI_GridContainer sourceContainer)
    {
        if (Managers.Game.IsInteract == true)
        {
            Managers.Game.GetSlotInteract(item, sourceContainer);
            return;
        }

        InventoryGridTransfer.QuickMoveResult result = InventoryGridTransfer.HandleQuickMove(
            item,
            sourceContainer,
            _lootGrid,
            _playerStashGrid,
            EquipItem,
            TryUseItem,
            () => _inventoryPersistence?.SaveAll(),
            TryStoreToCarried);   // 레이드: 주머니→조끼→배낭 / 스태시 씬: 스태시

        if (result == InventoryGridTransfer.QuickMoveResult.StashFull)
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo(
                IsStashScene() ? "스태시 공간이 부족합니다!" : "공간이 부족합니다!", Color.red);
    }
    #endregion

    #region ── 캐릭터 허브 패널(정보/스킬/임무) ───────────────────────────────────────
    RectTransform _panelHost;
    Image _panelHostImage;
    UI_InfoPanel _infoPanel;
    UI_SkillPanel _skillPanel;
    UI_QuestTrackerPanel _questPanel;

    static bool IsStashScene()
    {
        return Managers.Scene.CurrentScene != null
            && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;
    }

    /// <summary>
    /// 캐릭터 허브 패널의 호스트와 각 탭 패널을 생성한다.
    /// </summary>
    void BuildCharacterPanels()
    {
        if (_panelHost != null) return;

        CreateCharacterPanelHost();
        _skillPanel = CreateHostedPanel<UI_SkillPanel>();
        _questPanel = CreateHostedPanel<UI_QuestTrackerPanel>();
        CreateInfoPanel();
    }

    /// <summary>
    /// 캐릭터 탭 패널의 부모 오브젝트와 배경 이미지를 초기화한다.
    /// </summary>
    void CreateCharacterPanelHost()
    {
        GameObject hostGo = new GameObject("CharacterPanelHost", typeof(RectTransform), typeof(Image));
        hostGo.layer = gameObject.layer;

        _panelHost = hostGo.transform as RectTransform;
        _panelHost.SetParent(transform, false);
        FitToParent(_panelHost);

        _panelHostImage = hostGo.GetComponent<Image>();
        _panelHostImage.color = _panelHostColor;
        _panelHostImage.raycastTarget = true;
        _panelHostImage.enabled = false; // 패널이 보일 때만 인벤 화면을 덮는다
    }

    /// <summary>
    /// 프리팹으로 구성된 정보 패널을 생성하고 초기 상태로 숨긴다.
    /// </summary>
    void CreateInfoPanel()
    {
        GameObject infoGo = Managers.Resource.Instantiate("UI/SubItem/UI_InfoPanel", _panelHost);
        if (infoGo == null)
        {
            Debug.LogError("[UI_InvenPopup] UI_InfoPanel 프리팹을 찾을 수 없습니다.", this);
            return;
        }

        _infoPanel = infoGo.GetComponent<UI_InfoPanel>();
        PreparePanelRect(infoGo.transform as RectTransform);
        SetPanelVisible(infoGo, false);
    }

    /// <summary>
    /// 지정한 타입의 캐릭터 탭 패널을 생성하고 초기화한다.
    /// </summary>
    T CreateHostedPanel<T>() where T : UI_Base
    {
        T panel = Managers.UI.MakeSubItem<T>(_panelHost);
        if (panel == null) return null;

        panel.Init(); // Start()를 기다리지 않고 Bind를 먼저 끝낸다 (임무 패널의 레이드 그리드 접근용)
        PreparePanelRect(panel.transform as RectTransform);
        SetPanelVisible(panel.gameObject, false);
        return panel;
    }

    static void PreparePanelRect(RectTransform rt)
    {
        if (rt != null) FitToParent(rt);
    }

    static void FitToParent(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.anchoredPosition = Vector2.zero;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SetPanelVisible(GameObject panel, bool visible)
    {
        if (panel == null) return;

        CanvasGroup group = panel.GetOrAddComponent<CanvasGroup>();
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    /// <summary>
    /// 호스트가 탭바 아래(스태시에서는 하단바 위)만 차지하도록 오프셋을 맞춘다.
    /// 풀링으로 씬을 오가며 재사용되므로 탭을 열 때마다 호출한다.
    /// </summary>
    void ApplyPanelHostLayout()
    {
        if (_panelHost == null) return;

        float top = (_tabBar != null && _tabBar.TopLayoutApplied) ? UI_CharacterTabBar.BarHeight : 0f;
        float bottom = IsStashScene() ? UI_Popup.BottomBarHeight : 0f;

        _panelHost.offsetMin = new Vector2(0f, bottom);
        _panelHost.offsetMax = new Vector2(0f, -top);
    }

    void ShowCharacterPanel(CharacterPanel panel)
    {
        bool any = panel != CharacterPanel.None;

        if (_panelHostImage != null) _panelHostImage.enabled = any;
        if (any) ApplyPanelHostLayout();

        SetPanelVisible(_infoPanel != null ? _infoPanel.gameObject : null, panel == CharacterPanel.Info);
        SetPanelVisible(_skillPanel != null ? _skillPanel.gameObject : null, panel == CharacterPanel.Skill);
        SetPanelVisible(_questPanel != null ? _questPanel.gameObject : null, panel == CharacterPanel.Quest);

        if (_tabBar != null) _tabBar.transform.SetAsLastSibling();
    }

    /// <summary>
    /// 캐릭터 허브 탭 전환의 단일 진입점 (탭바 → CharacterHubRouter → 여기).
    /// 정보/스킬/임무는 패널을 켜고, 장비/건강은 패널을 모두 숨긴 뒤 기존 장비/건강 전환을 쓴다.
    /// </summary>
    public void OpenCharacterTab(UI_CharacterTabBar.Buttons tab)
    {
        switch (tab)
        {
            case UI_CharacterTabBar.Buttons.InfoTab:
                ShowCharacterPanel(CharacterPanel.Info);
                _infoPanel?.RefreshAll();
                break;

            case UI_CharacterTabBar.Buttons.SkillTab:
                ShowCharacterPanel(CharacterPanel.Skill);
                _skillPanel?.Refresh();
                break;

            case UI_CharacterTabBar.Buttons.QuestTab:
                ShowCharacterPanel(CharacterPanel.Quest);
                _questPanel?.Refresh();
                break;

            case UI_CharacterTabBar.Buttons.HealthTab:
                ShowCharacterPanel(CharacterPanel.None);
                SetGearSlotsVisible(false);
                break;

            case UI_CharacterTabBar.Buttons.EquipTab:
            default:
                ShowCharacterPanel(CharacterPanel.None);
                SetGearSlotsVisible(true);
                break;
        }

        UI_ItemTooltip.Hide();
    }
    #endregion

    #region ── 스태시 허브 탭 전환용 (UI_StashScene.OnClickTab) ─────────────────────
    public void SetGearSlotsVisible(bool visible)
    {
        _gearSlotsRoot?.SetActive(visible);
        _healthPanelRoot?.SetActive(!visible);

        // 탭 전환 직후 타이머를 기다리지 않고 즉시 동기화
        if (_healthSummaries != null)
        {
            foreach (var s in _healthSummaries)
            {
                if (s != null && s.isActiveAndEnabled) s.Refresh();
            }
        }
    }
    #endregion

    #region ── 장착/해제 ─────────────────────────────────────────────────────────
    public void EquipItem(ItemData item, UI_GridContainer sourceContainer, UI_GridItem sourceGridItem)
    {
        if (item.IsNull() == true || sourceContainer.IsNull() == true || sourceGridItem.IsNull() == true) return;

        if (item is ArmorItemData armor)
        {
            EquipArmorItem(armor, sourceGridItem);
            return;
        }

        if (item is WeaponItemData weapon)
        {
            EquipWeaponItem(weapon, sourceGridItem);
            return;
        }

        Managers.UI.MakeSubItem<UI_Guide>().SetInfo("장착할 수 없는 아이템입니다.", Color.red);
    }

    /// <summary>
    /// 사용 가능한 무기 슬롯을 찾아 우선순위에 따라 아이템을 장착한다.
    /// </summary>
    void EquipWeaponItem(WeaponItemData weapon, UI_GridItem sourceGridItem)
    {
        UI_WeaponSlot slot = FindAvailableWeaponSlot(weapon);
        if (slot == null)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("장착 가능한 무기 슬롯이 없습니다.", Color.red);
            return;
        }

        slot.OnGridItemDropped(sourceGridItem);
    }

    /// <summary>
    /// 방어구 타입에 맞는 슬롯을 찾아 아이템을 장착한다.
    /// </summary>
    void EquipArmorItem(ArmorItemData armor, UI_GridItem sourceGridItem)
    {
        UI_ArmorSlot slot = System.Array.Find(_armorSlots, s => s != null && s.armorType == armor.armorType);
        if (slot.IsNull() == true)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("착용 가능한 부위가 없습니다.", Color.red);
            return;
        }

        slot.OnGridItemDropped(sourceGridItem);
    }

    /// <summary>
    /// 장착 가능한 권총 슬롯을 우선하고, 이후 빈 슬롯과 기존 슬롯 순서로 무기 슬롯을 찾는다.
    /// </summary>
    UI_WeaponSlot FindAvailableWeaponSlot(WeaponItemData weapon)
    {
        if (_weaponPistol != null && _weaponPistol.CanAccept(weapon))
            return _weaponPistol;

        if (_weaponPrimary != null && _weaponPrimary.CanAccept(weapon) && _weaponPrimary.IsEmpty)
            return _weaponPrimary;

        if (_weaponSecondary != null && _weaponSecondary.CanAccept(weapon) && _weaponSecondary.IsEmpty)
            return _weaponSecondary;

        if (_weaponPrimary != null && _weaponPrimary.CanAccept(weapon))
            return _weaponPrimary;

        if (_weaponSecondary != null && _weaponSecondary.CanAccept(weapon))
            return _weaponSecondary;

        return null;
    }

    /// <summary>
    /// 장착 아이템을 현재 씬에 맞는 보관 그리드로 옮긴 뒤 장착 슬롯을 비운다.
    /// 스태시 씬에서는 스태시 그리드로, 인게임에서는 플레이어 소지 인벤토리로 이동한다.
    /// </summary>
    public bool TryUnequipToCarried(ItemData item, UI_ArmorSlot armorSlot, UI_WeaponSlot weaponSlot)
    {
        if (!TryStoreToCarried(item)) return false;

        if (armorSlot != null) armorSlot.ClearSlot();
        else if (weaponSlot != null) weaponSlot.ClearSlot();

        return true;
    }

    /// <summary>
    /// 아이템을 현재 씬에 맞는 보관 그리드에 넣는다. (스태시 씬: 스태시, 인게임: 주머니 -> 조끼 -> 배낭)
    /// 장착 해제와 무기에서 분리한 탄창 보관에 함께 쓴다.
    /// </summary>
    public bool TryStoreToCarried(ItemData item)
    {
        bool isStashScene = Managers.Scene.CurrentScene != null
            && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;

        return isStashScene
            ? _playerStashGrid != null && _playerStashGrid.TryAdd(item)
            : InventoryGridTransfer.TryAddToFirstAvailable(item, _pocketGrid, _rigGrid, _backpackGrid);
    }

    public void TryUseItem(UseItemData useItem, UI_GridContainer sourceContainer)
    {
        bool started = Managers.Game.Medical.TryStartTreatment(useItem, result =>
        {
            if (result == UseItemData.UseResult.UsedDepleted)
                InventoryGridTransfer.RemoveFromContainer(sourceContainer, useItem);
            else if (result == UseItemData.UseResult.UsedRemaining)
                sourceContainer.FindGridItem(useItem)?.RefreshUI();
        });

        if (!started)
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("치료할 부위가 없거나 이미 사용 중입니다.", Color.red);
        }
    }
    #endregion

    #region ── 유틸 ──────────────────────────────────────────────────────────────────
    /// <summary>
    /// 창고 아이템을 카테고리별로 필터링합니다.
    /// </summary>
    public void FilterStashByCategory(Define.ItemType itemType)
    {
        _stashToolbar?.FilterByCategory(itemType);
    }

    /// <summary>
    /// 월드에 버려진 아이템 줍기 (팝업이 닫혀 있어도 그리드는 유지되므로 바로 배치 가능).
    /// 우선순위는 UI_InvenPopup.TryUnequipToCarried와 동일: 주머니 -> 조끼 -> 배낭.
    /// </summary>
    public static bool TryPickupWorldItem(ItemData item)
    {
        UI_InvenPopup inven = Instance;
        if (inven.IsNull() == true || item.IsNull() == true) return false;

        // 우선순위: 주머니 -> 조끼 -> 배낭
        if (!InventoryGridTransfer.TryAddToFirstAvailable(item, inven._pocketGrid, inven._rigGrid, inven._backpackGrid))
        {
            return false;
        }

        inven._inventoryPersistence?.SaveAll();
        return true;
    }
    #endregion
}


/* 버튼 카데고리 필터 구조체.*/
[Serializable]
public class CategoryFilterButton
{
    public Button button;
    public bool isAll;
    public Define.ItemType itemType;
}