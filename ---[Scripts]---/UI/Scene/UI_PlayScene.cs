using System.Collections;
using System.Collections.Generic;
using Scripts.Contents.Controllers.Player.Weapon;
using Scripts.UI.SubItem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace Scripts.UI.Scene
{
    /*
     * File: UI_PlayScene.cs
     * Desc : 플레이 Scene UI
     */
    public class UI_PlayScene : UI_Scene
    {
        enum Gameobjects
        {
            QuickSlotBar,
            HealthGroup,
            StatusIconBar,
            InteractDot,
            InteractSinglePanel,
            InteractMultiPanel,
            ExtractListPanel,
            ExtractionPanel,
        }

        enum Texts
        {
            InteractSingleLabelText,
            InteractTargetNameText,
            RaidTimerText,
            AmmoCounterText,
            AutoText,
            ExtractionCountText,
        }

        enum Sliders
        {
            StaminaBar,
        }


        public UI_InvenPopup _inventory;
        public UI_ItemDetailPopup _itemDetail;
        public UI_MenuPopup _menu;

        // 매 프레임 GetComponent 재조회 방지용 캐시 (플레이어는 씬 중 안 바뀜)
        Scripts.Controller.Player.PlayerController _cachedPlayer;
        WeaponController _cachedWeapon;
        int _lastAmmoInClip = int.MinValue;
        int _lastAmmoMax = int.MinValue;
        int _lastTimerSec = int.MinValue;
        string _lastFireModeKey; // 마지막으로 표시한 발사 모드 (null = 표시 없음)

        // 탄창 확인 결과 표시용 임시 텍스트 (탄약 카운터 텍스트를 복제해 바로 위에 띄운다)
        const float MagCheckShowSeconds = 2.5f;
        const float MagCheckFadeSeconds = 0.5f;
        TextMeshProUGUI _magCheckText;
        Coroutine _magCheckRoutine;

        // 스태미나 바: 가득 차 있으면 숨기고, 줄어들면 나타난다.
        Slider _staminaBar;
        bool _staminaBarVisible = true; // 프리팹에는 활성 상태로 들어 있음
        float _lastStaminaRatio = -1f;

        [Header("탈출구 목록 (O 두 번 탭)")]
        [SerializeField] float _extractListShowSeconds = 5f;

        readonly List<UI_ExtractListRow> _extractRows = new List<UI_ExtractListRow>();
        readonly List<ExtractionPoint> _extractSorted = new List<ExtractionPoint>();
        bool _extractListVisible;
        float _extractListHideAt;

        // 아이템 퀵슬롯 바 List
        public List<UI_QuickSlot> QuickBarList;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            QuickBarList = new List<UI_QuickSlot>();

            // 자식 객체 불러오기
            BindObject(typeof(Gameobjects));
            BindText(typeof(Texts));
            Bind<Slider>(typeof(Sliders));

            SetupStaminaBar();

            // HealthGroup(미니 신체 실루엣, 색상 전용)과 StatusIconBar(통합 상태 아이콘)는
            // 레이드 진입 시 항상 켜져 있어야 함 — 프리팹에 비활성 상태로 들어와도 강제 On
            GetObject((int)Gameobjects.HealthGroup)?.SetActive(true);
            GetObject((int)Gameobjects.StatusIconBar)?.SetActive(true);

            QuickBarList.AddRange(GetObject((int)Gameobjects.QuickSlotBar).GetComponentsInChildren<UI_QuickSlot>(true));

            // 재입장 등으로 이미 QuickSlotList에 등록된 아이템이 있으면 아이콘 복원 
            if (Managers.Game.QuickSlotList != null)
            {
                foreach (var slot in QuickBarList)
                {
                    if (Managers.Game.QuickSlotList.TryGetValue(slot.key, out ItemData saved))
                    {
                        slot.SetUseItem(saved);
                    }
                }
            }


            _interactOptionRows = new List<UI_InteractOptionRow>();

            if (GetObject((int)Gameobjects.InteractDot) != null)
                GetObject((int)Gameobjects.InteractDot).SetActive(false);

            if (GetObject((int)Gameobjects.InteractSinglePanel) != null)
                GetObject((int)Gameobjects.InteractSinglePanel).SetActive(false);

            if (GetObject((int)Gameobjects.InteractMultiPanel) != null)
            {
                EnsureInteractMultiLayout(GetObject((int)Gameobjects.InteractMultiPanel));
                GetObject((int)Gameobjects.InteractMultiPanel).SetActive(false);
            }

            EnsureExtractListLayout(GetObject((int)Gameobjects.ExtractListPanel));
            GetObject((int)Gameobjects.ExtractListPanel)?.SetActive(false);
            PlayerInputHandler.OnExtractListRequested += ToggleExtractList;

            // 탈출 카운트다운 표시 (프리팹의 ExtractionPanel/ExtractionCountText)
            GetObject((int)Gameobjects.ExtractionPanel)?.SetActive(false);
            ExtractionPoint.OnExtractCountdown += OnExtractCountdown;
            ExtractionPoint.OnExtractCountdownEnd += OnExtractCountdownEnd;

            Scripts.Controller.Player.PlayerController.OnInteractNear += OnInteractNear;
            Scripts.Controller.Player.PlayerController.OnInteractFocusSingle += OnInteractFocusSingle;
            Scripts.Controller.Player.PlayerController.OnInteractFocusMulti += OnInteractFocusMulti;
            Scripts.Controller.Player.PlayerController.OnInteractUnfocus += OnInteractUnfocus;

            // 퀵슬롯바 1~ N번 무기 슬롯 표시 - 활성 무기가 바뀔 때마다 아이콘/이름/테두리 갱신
            Scripts.Controller.Player.PlayerController.OnActiveWeaponChanged += RefreshWeaponSlots;
            {
                var player = Managers.Game.GetPlayer()?.GetComponent<Scripts.Controller.Player.PlayerController>();
                if (player != null) RefreshWeaponSlots(player.ActiveWeaponIndex);
            }

            // 기능 팝업 생성
            _inventory = Managers.UI.ShowPopupUI<UI_InvenPopup>();

            // 레이드 진입 시 인벤은 절대 열려 있으면 안 된다.
            // 풀에서 재사용된 팝업은 Init()이 즉시 false라 열린 채(스태시 노출 상태)로 나오므로
            // 씬 상태를 맞추고 항상 닫아 둔다.
            if (_inventory != null)
            {
                _inventory.Init();
                _inventory.ApplySceneState();
                if (_inventory.gameObject.activeSelf) Managers.UI.ClosePopupUI(_inventory);
            }

            Managers.Game.isPopups[Define.Popup.Inventory] = false;

            _itemDetail = ShowClosed<UI_ItemDetailPopup>();
            _menu = ShowClosed<UI_MenuPopup>();
            _ = UI_DragSlot.instance; // 생성 보장

            // 설정(게임 탭)의 HUD 표시 옵션 반영
            SettingService.OnGameUIChanged += ApplyGameUISettings;
            ApplyGameUISettings();

            return true;
        }

        // 풀에서 재사용된 팝업은 열린 채로 나오므로 항상 닫힌 상태로 만들어 돌려준다.
        static T ShowClosed<T>() where T : UI_Popup
        {
            T p = Managers.UI.ShowPopupUI<T>();
            if (p == null) return null;
            p.Init();
            if (p.gameObject.activeSelf) Managers.UI.ClosePopupUI(p);
            return p;
        }


        // 남은 시간이 이 값(초) 이하가 되면 타이머를 빨강으로 표시 (10분)
        const float TIMER_WARNING_SEC = 600f;

        void Update()
        {
            if (MissionManager.State != RaidState.InRaid) return;

            HandlePopupHotkeys();

            // 탈출구 목록 자동 숨김
            if (_extractListVisible && Time.unscaledTime >= _extractListHideAt)
            {
                HideExtractList();
            }

            var timerText = GetText((int)Texts.RaidTimerText);
            if (timerText != null)
            {
                float remaining = MissionManager.TimeRemaining;
                int totalSec = Mathf.FloorToInt(remaining);
                if (totalSec != _lastTimerSec) // 초 단위로 안 바뀌면 문자열 재생성/GC 스킵
                {
                    _lastTimerSec = totalSec;
                    int minutes = totalSec / 60;
                    int seconds = totalSec % 60;
                    timerText.text = $"{minutes:00}:{seconds:00}";
                    timerText.color = remaining <= TIMER_WARNING_SEC ? Color.red : Color.white;


                    if (_extractListVisible) RefreshExtractList();
                }
            }

            //레이드 시간 초과 시 처리
            if (MissionManager.IsTimeExpired) Managers.Game.OnRaidTimeout();

            RefreshAmmoCounter();
            RefreshAutoUI();

            RefreshStaminaBar();
        }

        // Tab(인벤토리)/ESC(메뉴)는 팝업 안의 Update()가 아니라 여기서 처리한다.
        // 팝업은 Init() 끝에서 스스로 닫혀 풀로 반납(비활성)되기 때문에, 팝업 안의 Update()는
        // 닫힌 뒤로 더 이상 실행되지 않아 키로 다시 열 수 없었다. (PlayScene은 레이드 내내 활성)
        void HandlePopupHotkeys()
        {
            if (Managers.Game.IsDead) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
                UI_InvenPopup.ToggleFromHotkey();

            if (Input.GetKeyDown(KeyCode.Escape) && _menu.IsNull() == false)
                _menu.HandleEscape();
        }

        // 다중 상호작용 패널에는 레이아웃 그룹이 없어서 행(1000x200)이 전부 같은 자리에 겹쳐 그려졌다.
        // 프리팹에 레이아웃이 없으면 세로 배치 그룹을 붙여 행들이 패널 안에서 위아래로 나눠 차지하게 한다.
        static void EnsureInteractMultiLayout(GameObject panel)
        {
            if (panel == null || panel.GetComponent<LayoutGroup>() != null) return;

            VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 8f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
        }

        // 설정의 HUD 표시 옵션을 반영한다. SetActive 대신 CanvasGroup 알파로 숨겨서
        // 내부 스크립트(퀵슬롯 갱신, 상태 아이콘 등)가 계속 동작하게 한다.
        void ApplyGameUISettings()
        {
            SettingService s = Managers.Game.Setting;

            SetHudVisible(GetObject((int)Gameobjects.QuickSlotBar), s.ShowQuickSlot);
            SetHudVisible(GetObject((int)Gameobjects.HealthGroup), s.ShowHealth);
            SetHudVisible(GetObject((int)Gameobjects.StatusIconBar), s.ShowHealth);
            RefreshStaminaBar();
        }

        static void SetHudVisible(GameObject go, bool visible)
        {
            if (go == null) return;

            CanvasGroup group = go.GetOrAddComponent<CanvasGroup>();
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }

        void SetupStaminaBar()
        {
            _staminaBar = Get<Slider>((int)Sliders.StaminaBar);
            if (_staminaBar == null) return;

            _staminaBar.interactable = false; // 마우스 커서가 풀려 있어도 바를 드래그할 수 없게
            _staminaBar.minValue = 0f;
            _staminaBar.maxValue = 1f;

            RefreshStaminaBar(); // 첫 프레임에 가득 찬 바가 잠깐 보이지 않도록 바로 정리
        }

        // 스태미나 비율을 바에 반영한다. 가득 차 있으면(또는 최대치가 없으면) 바를 숨긴다.
        void RefreshStaminaBar()
        {
            if (_staminaBar == null) return;

            // 설정에서 스태미나 표시를 끈 경우 항상 숨김
            if (!Managers.Game.Setting.ShowStamina)
            {
                if (_staminaBarVisible)
                {
                    _staminaBar.gameObject.SetActive(false);
                    _staminaBarVisible = false;
                }
                return;
            }

            var stats = Managers.Game.Stats;
            int max = stats != null ? stats.MaxStamina : 0;
            bool full = max <= 0 || stats.Stamina >= max;

            if (full)
            {
                if (_staminaBarVisible)
                {
                    _staminaBar.gameObject.SetActive(false);
                    _staminaBarVisible = false;
                }
                return;
            }

            if (!_staminaBarVisible)
            {
                _staminaBar.gameObject.SetActive(true);
                _staminaBarVisible = true;
            }

            float ratio = (float)stats.Stamina / max;
            if (!Mathf.Approximately(ratio, _lastStaminaRatio)) // 값이 안 바뀌면 갱신 스킵
            {
                _staminaBar.value = ratio;
                _lastStaminaRatio = ratio;
            }
        }

        // 현재 활성 무기의 약실+탄창 잔탄 / 최대장탄수 표시 (예: "28 / 30")
        void RefreshAmmoCounter()
        {
            var ammoText = GetText((int)Texts.AmmoCounterText);
            if (ammoText == null) return;

            if (_cachedPlayer == null) // 최초 1회만 GetComponent, 이후 프레임은 캐시 재사용
                _cachedPlayer = Managers.Game.GetPlayer()?.GetComponent<Scripts.Controller.Player.PlayerController>();

            var weapon = _cachedPlayer?.GetActiveWeaponOrNull();

            if (weapon == null)
            {
                if (_lastAmmoInClip != -1) { ammoText.text = string.Empty; _lastAmmoInClip = -1; }
                return;
            }

            int current = weapon.GetActiveAmmo();
            int max = weapon.GetMaxAmmo();
            if (current != _lastAmmoInClip || max != _lastAmmoMax) // 값 안 바뀌면 문자열 재생성 스킵
            {
                _lastAmmoInClip = current;
                _lastAmmoMax = max;
                ammoText.text = $"{current} / {max}";
            }
        }

        // 현재 활성 무기의 발사 모드를 한글로 표시 (연발 / 점사 / 단발)
        // 발사 모드는 인게임에서 키로 바뀌므로 매 프레임 확인하되, 값이 바뀔 때만 문자열을 갱신한다.
        void RefreshAutoUI()
        {
            // 현재 활성 무기의 발사 모드가 자동인지 여부를 표시
            var autoText = GetText((int)Texts.AutoText);

            if (autoText == null) return;

            if (_cachedPlayer == null)
                _cachedPlayer = Managers.Game.GetPlayer()?.GetComponent<Scripts.Controller.Player.PlayerController>();

            var weapon = _cachedPlayer?.GetActiveWeaponOrNull();

            if (weapon == null) // 맨손/무기 없음: 표시 비우기
            {
                if (_lastFireModeKey != null) { autoText.text = string.Empty; _lastFireModeKey = null; }
                return;
            }

            string key = weapon.FireMode.ToString();
            if (key == _lastFireModeKey) return;

            _lastFireModeKey = key;
            switch (key)
            {
                case "Auto": autoText.text = Loc.Get("연발"); break;
                case "Burst": autoText.text = Loc.Get("점사"); break;
                default: autoText.text = Loc.Get("단발"); break; // Semi
            }
        }

        // 탄창 확인 결과를 탄약 카운터 옆에 잠깐 표시한다 (WeaponController.DoMagCheck가 호출).
        public void ShowMagCheck(string message, Color color)
        {
            if (EnsureMagCheckText() == false)
            {
                // 탄약 카운터가 없는 HUD 프리팹이면 기존 안내 문구로 대신한다.
                Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, color);
                return;
            }

            // 연속으로 확인하면 이전 표시를 끊고 새로 시작한다.
            if (_magCheckRoutine != null) StopCoroutine(_magCheckRoutine);
            _magCheckRoutine = StartCoroutine(CoShowMagCheck(message, color));
        }

        // 프리팹에 별도 오브젝트를 만들지 않아도 같은 폰트/크기로 동작하도록 탄약 카운터를 복제해 쓴다.
        bool EnsureMagCheckText()
        {
            if (_magCheckText != null) return true;

            var ammoText = GetText((int)Texts.AmmoCounterText);
            if (ammoText == null) return false;

            _magCheckText = Instantiate(ammoText, ammoText.transform.parent);
            _magCheckText.name = "MagCheckText";
            _magCheckText.raycastTarget = false;
            _magCheckText.overflowMode = TextOverflowModes.Overflow;
            _magCheckText.text = string.Empty;

            RectTransform rect = _magCheckText.rectTransform;
            RectTransform ammoRect = ammoText.rectTransform;
            rect.anchoredPosition = ammoRect.anchoredPosition + Vector2.up * (ammoRect.rect.height + 6f);

            _magCheckText.gameObject.SetActive(false);
            return true;
        }

        IEnumerator CoShowMagCheck(string message, Color color)
        {
            color.a = 1f;
            _magCheckText.text = message;
            _magCheckText.color = color;
            _magCheckText.gameObject.SetActive(true);

            yield return new WaitForSeconds(MagCheckShowSeconds);

            for (float t = 0f; t < MagCheckFadeSeconds; t += Time.deltaTime)
            {
                Color faded = color;
                faded.a = 1f - t / MagCheckFadeSeconds;
                _magCheckText.color = faded;
                yield return null;
            }

            _magCheckText.gameObject.SetActive(false);
            _magCheckRoutine = null;
        }

        void OnDestroy()
        {
            Scripts.Controller.Player.PlayerController.OnInteractNear -= OnInteractNear;
            Scripts.Controller.Player.PlayerController.OnInteractFocusSingle -= OnInteractFocusSingle;
            Scripts.Controller.Player.PlayerController.OnInteractFocusMulti -= OnInteractFocusMulti;
            Scripts.Controller.Player.PlayerController.OnInteractUnfocus -= OnInteractUnfocus;
            Scripts.Controller.Player.PlayerController.OnActiveWeaponChanged -= RefreshWeaponSlots;
            PlayerInputHandler.OnExtractListRequested -= ToggleExtractList;
            ExtractionPoint.OnExtractCountdown -= OnExtractCountdown;
            ExtractionPoint.OnExtractCountdownEnd -= OnExtractCountdownEnd;
            SettingService.OnGameUIChanged -= ApplyGameUISettings;
            UI_QuickSlot.SetActiveWeaponKey(0);   // 레이드가 끝나면 선택 표시 해제
        }

        //퀵슬롯에 있는 아이템 사용
        public void UseQuickSlotItem(int key)
        {
            if (Managers.Game.QuickSlotList != null && Managers.Game.QuickSlotList.TryGetValue(key, out ItemData item) && item is UseItemData useItem)
            {
                Managers.Game.Medical.TryStartTreatment(useItem);
                return;
            }

            //무기 슬롯 선택 시 무기 변경
            Scripts.Controller.Player.PlayerController player = Managers.Game.GetPlayer()?.GetComponent<Scripts.Controller.Player.PlayerController>();
            player?.SelectWeaponSlot(key - 1);   // 1/2/3번 = 주무기1/주무기2/권총 (장착한 무기만)
        }

        // 상호작용 UI 관련
        List<UI_InteractOptionRow> _interactOptionRows;
        void OnInteractNear(bool isNear)
        {
            // 상호작용 가능 범위 내에 들어오면 점(dot) 표시, 범위 벗어나면 점 숨김
            GameObject dot = GetObject((int)Gameobjects.InteractDot);
            if (dot.IsNull() == true) return;

            // 단일 상호작용 패널 또는 다중 상호작용 패널이 활성화되어 있으면 점(dot) 표시하지 않음
            bool singleActive = GetObject((int)Gameobjects.InteractSinglePanel).IsValid();
            bool multiActive = GetObject((int)Gameobjects.InteractMultiPanel).IsValid();

            dot.SetActive(isNear && !singleActive && !multiActive);
        }

        // 단일 상호작용 UI 표시
        void OnInteractFocusSingle(string verb, string targetName)
        {
            GetObject((int)Gameobjects.InteractMultiPanel)?.SetActive(false);
            GetObject((int)Gameobjects.InteractDot)?.SetActive(false);

            GameObject panel = GetObject((int)Gameobjects.InteractSinglePanel);
            if (panel == null) return;

            panel.SetActive(true);

            if (GetText((int)Texts.InteractSingleLabelText) != null)
            {
                GetText((int)Texts.InteractSingleLabelText).text = verb;
            }

            var targetNameText = GetText((int)Texts.InteractTargetNameText);
            if (targetNameText != null)
            {
                bool hasTargetName = !string.IsNullOrEmpty(targetName);
                targetNameText.gameObject.SetActive(hasTargetName);
                if (hasTargetName == true)
                    targetNameText.text = targetName;
                else
                    targetNameText.text = string.Empty;
            }
        }

        // 다중 상호작용 UI 표시
        void OnInteractFocusMulti(IReadOnlyList<string> labels, int selectedIndex)
        {
            GetObject((int)Gameobjects.InteractSinglePanel)?.SetActive(false);
            GetObject((int)Gameobjects.InteractDot)?.SetActive(false);
            HideInteractTargetName();

            GameObject panel = GetObject((int)Gameobjects.InteractMultiPanel);
            if (panel == null) return;

            panel.SetActive(true);

            RefreshInteractOptionRows(panel.transform, labels, selectedIndex);
        }

        /// <summary>
        /// 필요한 만큼 선택지 행을 재사용하고 현재 선택 상태를 반영한다.
        /// </summary>
        void RefreshInteractOptionRows(Transform parent, IReadOnlyList<string> labels, int selectedIndex)
        {
            while (_interactOptionRows.Count < labels.Count)
            {
                _interactOptionRows.Add(Managers.UI.MakeSubItem<UI_InteractOptionRow>(parent));
            }

            for (int i = 0; i < _interactOptionRows.Count; i++)
            {
                bool isUsed = i < labels.Count;
                _interactOptionRows[i].gameObject.SetActive(isUsed);
                if (isUsed)
                    _interactOptionRows[i].SetInfo(labels[i], i == selectedIndex);
            }
        }

        // 상호작용하지않을때 UI 숨김
        void OnInteractUnfocus()
        {
            GetObject((int)Gameobjects.InteractSinglePanel)?.SetActive(false);
            GetObject((int)Gameobjects.InteractMultiPanel)?.SetActive(false);
            HideInteractTargetName();
        }

        // InteractTargetNameText는 프리팹에서 InteractSinglePanel의 자식이 아니라 형제 오브젝트다.
        // 그래서 패널을 꺼도 같이 꺼지지 않으므로 직접 비우고 숨긴다.
        void HideInteractTargetName()
        {
            var targetNameText = GetText((int)Texts.InteractTargetNameText);
            if (targetNameText == null) return;

            targetNameText.text = string.Empty;
            targetNameText.gameObject.SetActive(false);
        }

        // 탈출 카운트다운 표시 (ExtractionPoint가 1초마다 남은 초를 보낸다)
        void OnExtractCountdown(int remainSeconds)
        {
            GameObject panel = GetObject((int)Gameobjects.ExtractionPanel);
            if (panel == null) return;

            panel.SetActive(true);

            var countText = GetText((int)Texts.ExtractionCountText);
            if (countText != null)
                countText.text = $"{Loc.Get("탈출 중...")} {remainSeconds}";
        }

        void OnExtractCountdownEnd()
        {
            GetObject((int)Gameobjects.ExtractionPanel)?.SetActive(false);
        }

        // 무기 슬롯 UI 갱신: 어떤 무기를 들고 있는지(선택 표시)만 퀵슬롯에 알린다.
        // 아이콘/이름은 UI_QuickSlot이 장착 데이터(Managers.Game)에서 직접 읽으므로
        // 이 이벤트가 오지 않는 스태시/인벤 화면에서도 장착한 무기가 자동으로 보인다.
        void RefreshWeaponSlots(int activeIndex)
        {
            var player = Managers.Game.GetPlayer()?.GetComponent<Scripts.Controller.Player.PlayerController>();
            if (player == null || player.Weapons == null) return;

            int activeKey = 0;   // 1/2/3 = 주무기1/주무기2/권총, 0 = 맨손
            for (int slotIndex = 0; slotIndex < Scripts.Controller.Player.PlayerController.WeaponSlotCount; slotIndex++)
            {
                int weaponIndex = player.FindWeaponIndexForSlot(slotIndex);
                if (weaponIndex >= 0 && weaponIndex == activeIndex)
                {
                    activeKey = slotIndex + 1;
                    break;
                }
            }

            UI_QuickSlot.SetActiveWeaponKey(activeKey);
        }

        // 탈출구 목록 (O 두 번 탭)
        void ToggleExtractList()
        {
            if (MissionManager.State != RaidState.InRaid) return;

            if (_extractListVisible) HideExtractList();
            else ShowExtractList();
        }

        // 탈출구 목록 패널엔 레이아웃이 없어 행(1000x300)이 한 자리에 겹쳐 그려졌다. 세로 배치 그룹을 붙인다.
        static void EnsureExtractListLayout(GameObject panel)
        {
            if (panel == null || panel.GetComponent<LayoutGroup>() != null) return;

            VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 6f;
            layout.padding = new RectOffset(12, 12, 12, 12);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        void ShowExtractList()
        {
            GameObject panel = GetObject((int)Gameobjects.ExtractListPanel);
            if (panel == null) return;

            _extractListVisible = true;
            _extractListHideAt = Time.unscaledTime + _extractListShowSeconds;
            panel.SetActive(true);
            RefreshExtractList();
        }

        void HideExtractList()
        {
            _extractListVisible = false;
            GetObject((int)Gameobjects.ExtractListPanel)?.SetActive(false);
        }

        void RefreshExtractList()
        {
            GameObject panel = GetObject((int)Gameobjects.ExtractListPanel);
            if (panel == null) return;

            _extractSorted.Clear();
            foreach (var point in ExtractionPoint.Active)
            {
                if (point.IsListedThisRaid) _extractSorted.Add(point);
            }
            // OnEnable 순서는 불확정이라 이름순으로 고정
            _extractSorted.Sort((a, b) => string.CompareOrdinal(a.extractName, b.extractName));

            while (_extractRows.Count < _extractSorted.Count)
            {
                UI_ExtractListRow row = Managers.UI.MakeSubItem<UI_ExtractListRow>(panel.transform);
                // 레이아웃 그룹이 높이를 0으로 만들지 않도록 행 높이를 지정한다.
                LayoutElement le = row.gameObject.GetOrAddComponent<LayoutElement>();
                le.minHeight = 80f;
                le.preferredHeight = 80f;
                _extractRows.Add(row);
            }

            for (int i = 0; i < _extractRows.Count; i++)
            {
                bool used = i < _extractSorted.Count;
                _extractRows[i].gameObject.SetActive(used);
                if (used)
                    _extractRows[i].SetInfo(_extractSorted[i].extractName, _extractSorted[i].CanExtractNow);
            }
        }
    }
}