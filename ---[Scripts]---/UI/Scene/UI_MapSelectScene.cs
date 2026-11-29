using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Scripts.UI.SubItem;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_MapSelectScene.cs
     * Desc : 맵 선택 Scene UI
     *
     * 이 클래스는 책임별 partial class로 나뉘어 있습니다. (폴더: UI_MapSelectScene/)
     *   UI_MapSelectScene.cs           : 바인딩 enum, 상태 필드, Init, 패널 전환, 헬퍼
     *   UI_MapSelectScene.Faction.cs   : 캐릭터(PMC/SCAV) 선택
     *   UI_MapSelectScene.Map.cs       : 맵 목록, 맵 설명, 낮/밤 선택, 다음 버튼
     *   UI_MapSelectScene.Insurance.cs : 보험 화면 (PMC 전용)
     *   UI_MapSelectScene.Deploy.cs    : 레이드 시작, 배치(로딩) 화면
     */
    public partial class UI_MapSelectScene : UI_Scene
    {
        enum Gameobjects
        {
            // 1) 캐릭터 선택
            FactionPanel,
            PmcToggleButton,
            ScavToggleButton,
            PmcSelectedHighlight,
            ScavSelectedHighlight,
            FactionNextButton,
            FactionBackButton,

            // 2) 맵 선택
            SelectionPanel,
            MapLayoutGroup,
            DescMapImage,
            DayClockButton,
            NightClockButton,
            DaySelectedHighlight,
            NightSelectedHighlight,
            NextButton, // PMC: 보험 화면으로 / SCAV: 바로 레이드 시작
            BackButton,

            // 3) 보험 (PMC 전용)
            InsurancePanel,
            InsuranceTabInsuredButton,   // "보험된 물품" 탭
            InsuranceTabSelectButton,    // "보험들 물품 선택" 탭
            InsuredItemsPanel,           // 탭1 내용 - 이미 가입된 물품 읽기전용 목록
            InsuredItemsLayoutGroup,
            InsuranceSelectPanel,        // 탭2 내용 - 아래 전부
            InsuranceTraderIcon,
            InsuranceTraderDropdown,
            InsuranceItemLayoutGroup,
            InsuranceSelectAllToggle,
            InsuranceBuyButton,
            InsuranceBackButton,
            InsuranceStartRaidButton,

            //배치
            DeployPanel,
            DeployProgressBar,

            // 보험 화면 왼쪽 - 현재 장착 장비 미리보기가 붙을 자리(빈 컨테이너 오브젝트)
            InsuranceEquipmentPreviewRoot,
        }

        enum Texts
        {
            FactionDescText,
            DeployMapNameText,
            DeployPercentText,
            ScavCooldownText,
            InsuranceTotalCostText,
            InsuranceSelectedCountText,
            InsuranceReturnTimeText,
            InsuranceCollectSpeedText,
            InsuranceWalletText,
            InsuranceTraderLevelText,   // 보험업자 우호도 레벨(1~3) 배지
            InsuranceTraderLoyaltyText, // 보험업자 우호도 누적 수치
            InsuredItemsCountText,      // "보험된 물품" 탭 상단 "N개의 물품 보험 가입됨" (원작 "28 items insured")

            // 시간대 선택 버튼 안에 표시되는 시각 텍스트
            DayTimeText,
            NightTimeText,

            // 우측 설명 패널
            DescMapNameText,
            DescMapDescText,
            DescRecommendedLevelText,
        }

        List<UI_MapSlot> _slots = new List<UI_MapSlot>();
        MapData _selectedMap;
        bool _goingAsScav; // 캐릭터 선택 화면에서의 선택. 확정은 StartRaid 누른 시점에만.

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(Gameobjects));
            BindText(typeof(Texts));

            // 1) 캐릭터 선택
            GetObject((int)Gameobjects.PmcToggleButton)?.BindEvent((PointerEventData e) => OnSelectFaction(false), Define.UIEvent.Click);
            GetObject((int)Gameobjects.ScavToggleButton)?.BindEvent((PointerEventData e) => OnSelectFaction(true), Define.UIEvent.Click);
            GetObject((int)Gameobjects.FactionNextButton)?.BindEvent((PointerEventData e) => ShowSelectionPanel(), Define.UIEvent.Click);
            GetObject((int)Gameobjects.FactionBackButton)?.BindEvent((PointerEventData e) => Managers.Scene.LoadScene(Define.Scene.Title), Define.UIEvent.Click);

            // 2) 맵 선택 → PMC는 보험 화면으로, SCAV는 바로 레이드 시작
            GetObject((int)Gameobjects.NextButton)?.BindEvent((PointerEventData e) => OnClickMapNext(), Define.UIEvent.Click);
            GetObject((int)Gameobjects.BackButton)?.BindEvent((PointerEventData e) => ShowFactionPanel(), Define.UIEvent.Click);
            GetObject((int)Gameobjects.DayClockButton)?.BindEvent((PointerEventData e) => OnSelectTime(false), Define.UIEvent.Click);
            GetObject((int)Gameobjects.NightClockButton)?.BindEvent((PointerEventData e) => OnSelectTime(true), Define.UIEvent.Click);

            // 3) 보험 (PMC 전용)
            GetObject((int)Gameobjects.InsuranceBackButton)?.BindEvent((PointerEventData e) => ShowSelectionPanel(), Define.UIEvent.Click);
            GetObject((int)Gameobjects.InsuranceStartRaidButton)?.BindEvent((PointerEventData e) => OnClickStartRaid(), Define.UIEvent.Click);
            GetObject((int)Gameobjects.InsuranceBuyButton)?.BindEvent((PointerEventData e) => OnClickBuyInsurance(), Define.UIEvent.Click);
            GetObject((int)Gameobjects.InsuranceTabInsuredButton)?.BindEvent((PointerEventData e) => ShowInsuranceTab(true), Define.UIEvent.Click);
            GetObject((int)Gameobjects.InsuranceTabSelectButton)?.BindEvent((PointerEventData e) => ShowInsuranceTab(false), Define.UIEvent.Click);

            TMP_Dropdown traderDropdown = GetObject((int)Gameobjects.InsuranceTraderDropdown)?.GetComponent<TMP_Dropdown>();
            traderDropdown?.onValueChanged.AddListener(OnChangeInsuranceTrader);

            Toggle selectAllToggle = GetObject((int)Gameobjects.InsuranceSelectAllToggle)?.GetComponent<Toggle>();
            selectAllToggle?.onValueChanged.AddListener(OnClickSelectAllInsurance);

            LoadMapList();
            RefreshTimeSelection();
            RefreshFactionSelection();
            ShowFactionPanel();

            return true;
        }

        #region === Panel Switching ===
        void ShowFactionPanel() => ShowPanel(Gameobjects.FactionPanel);
        void ShowSelectionPanel() => ShowPanel(Gameobjects.SelectionPanel);

        /// <summary>
        /// 4개의 화면 패널 중 active로 지정한 것만 켠다.
        /// </summary>
        void ShowPanel(Gameobjects active)
        {
            GetObject((int)Gameobjects.FactionPanel)?.SetActive(active == Gameobjects.FactionPanel);
            GetObject((int)Gameobjects.SelectionPanel)?.SetActive(active == Gameobjects.SelectionPanel);
            GetObject((int)Gameobjects.InsurancePanel)?.SetActive(active == Gameobjects.InsurancePanel);
            GetObject((int)Gameobjects.DeployPanel)?.SetActive(active == Gameobjects.DeployPanel);
        }
        #endregion

        /// <summary>
        /// 바인딩된 텍스트가 있을 때만 문자열을 대입한다. (프리팹에 없는 텍스트는 건너뜀)
        /// </summary>
        void SetText(Texts key, string value)
        {
            TextMeshProUGUI text = GetText((int)key);
            if (text != null) text.text = value;
        }

        void ShowGuide(string message, Color color)
            => Managers.UI.MakeSubItem<UI_Guide>().SetInfo(message, color);
    }
}
