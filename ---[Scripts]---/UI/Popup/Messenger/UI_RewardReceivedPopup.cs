using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scripts.UI.Popup
{
    /*
     * File : UI_RewardReceivedPopup.cs
     * Desc : 메신저 "받기"/"모두 받기" 클릭 시 뜨는 실제 수령 화면
     *
     * [Memo]
     * 여기 뜨는 아이템은 이 팝업이 열리는 시점엔 "아직 플레이어 인벤토리에 안 들어간" 상태. 
     * 플레이어가 직접 처리해야 지급 확정이 된다.
     *   1) _internalGrid 안에서 아이템을 직접 드래그해서 자기 장비(조끼/배낭 등) 그리드로 옮기거나
     *   2) "모두 받기" 버튼으로 남은 걸 한 번에 자동 배치하거나
     *   3) "수락" 버튼으로 그냥 닫기 - 이 경우 못 옮긴 아이템은 사라지지 않고 우편함에 그대로 남아
     *      다음에 메신저를 다시 열면 또 뜬다(잃어버리지 않음).
     *
     * 실제 지급 확정 시점은 "이 아이템이 UI_GridContainer.PlayerCarriedContainers 중 하나에
     * 들어가는 순간" 단 한 곳으로 통일했다(드래그든 "모두 받기"의 TryAdd든 전부 이 이벤트를 탄다).
     */
    public class UI_RewardReceivedPopup : UI_Popup
    {
        enum Buttons
        {
            CollectAllButton,
            AcceptButton,
        }

        [Tooltip("받은 아이템을 직접 드래그로 옮길 수 있는 실물 그리드")]
        [SerializeField] UI_GridContainer _internalGrid;

        // item -> "이 아이템이 실제로 플레이어 인벤토리에 들어갔을 때" 호출할 콜백.
        // (InsuranceService.ConfirmCollected / QuestMailService.ConfirmItemCollected 등
        //  실제 우편함 데이터에서 지우는 역할은 전부 호출부가 넘겨준 델리게이트가 담당한다.)
        readonly Dictionary<ItemData, Action> _onConfirm = new Dictionary<ItemData, Action>();

        public override bool Init()
        {
            if (base.Init() == false) return false;

            popupType = Define.Popup.RewardReceived;

            BindButton(typeof(Buttons));

            GetButton((int)Buttons.CollectAllButton).gameObject.BindEvent(OnCollectAllClicked);
            GetButton((int)Buttons.AcceptButton).gameObject.BindEvent(OnAcceptClicked);

            return true;
        }

        void OnEnable()
        {
            UI_GridContainer.OnItemAddedGlobal += OnAnyItemAddedGlobal;
        }

        void OnDisable()
        {
            UI_GridContainer.OnItemAddedGlobal -= OnAnyItemAddedGlobal;
        }

        // pairs: (아직 미지급 상태의 실물 ItemData, 그 아이템이 실제로 플레이어 인벤토리에
        // 들어갔을 때 호출할 콜백). 콜백은 항목별로 다른 소스(InsuranceEntry/QuestMailEntry)를
        // 참조하므로 호출부(UI_MessengerPopup)에서 클로저로 만들어 넘긴다.
        public void SetInfo(List<(ItemData item, Action onConfirmed)> pairs)
        {
            _onConfirm.Clear();

            if (_internalGrid == null)
            {
                Debug.LogWarning("[UI_RewardReceivedPopup] _internalGrid 미배정 - 에디터에서 UI_GridContainer를 연결하세요.");
                return;
            }

            _internalGrid.ClearAll();

            foreach (var (item, onConfirmed) in pairs)
            {
                if (item == null) continue;
                _onConfirm[item] = onConfirmed;

                if (!_internalGrid.TryAdd(item))
                    Debug.LogWarning($"[UI_RewardReceivedPopup] 받은 아이템 그리드 공간 부족: {item.itemName} (그리드 크기를 늘리세요)");
            }
        }

        // 드래그로 옮기든 "모두 받기"(TryAdd 직접 호출)로 옮기든, "플레이어가 소지한 컨테이너에
        // 아이템이 실제로 들어감"은 전부 이 전역 이벤트 하나로 관측된다. 여기서만 확정 처리한다.
        void OnAnyItemAddedGlobal(ItemData item, UI_GridContainer container)
        {
            if (!_onConfirm.TryGetValue(item, out Action onConfirmed)) return;
            if (!UI_GridContainer.PlayerCarriedContainers.Contains(container)) return;

            _onConfirm.Remove(item);
            onConfirmed?.Invoke();

            // 드래그 경로는 UI_GridContainer.OnDrop이 원본(_internalGrid)에서 이미 제거한 뒤라
            // FindGridItem이 null을 반환해 아무 일도 안 한다(안전). "모두 받기" 경로는 TryAdd를
            // 목적지 컨테이너에 직접 호출했을 뿐 _internalGrid의 시각적 사본은 안 지워졌으므로
            // 여기서 마저 정리한다.
            UI_GridItem leftover = _internalGrid?.FindGridItem(item);
            if (leftover != null) _internalGrid.RemoveItem(leftover);
        }

        // "모두 받기": 아직 안 옮긴 아이템들을 플레이어가 소지한 컨테이너 중 빈 곳에 자동 배치.
        // 실제 확정 처리는 TryAdd가 발생시키는 OnItemAddedGlobal -> OnAnyItemAddedGlobal에서 일괄 처리된다.
        void OnCollectAllClicked(PointerEventData _ = null)
        {
            bool anyFailed = false;

            // 순회 도중 OnAnyItemAddedGlobal이 _onConfirm에서 항목을 지우므로 스냅샷을 떠서 순회한다.
            foreach (ItemData item in _onConfirm.Keys.ToList())
            {
                bool placed = false;
                foreach (UI_GridContainer container in UI_GridContainer.PlayerCarriedContainers)
                {
                    if (container.TryAdd(item)) { placed = true; break; }
                }
                if (!placed) anyFailed = true;
            }

            if (anyFailed)
                Managers.UI.MakeSubItem<UI_Guide>().SetInfo("인벤토리 공간이 부족합니다.", Color.red);
        }

        // "수락": 그냥 닫기. 못 옮긴 아이템이 남아있어도 우편함 쪽 데이터는 그대로라
        // 사라지지 않고, 메신저를 다시 열면 동일하게 다시 뜬다.
        void OnAcceptClicked(PointerEventData _ = null)
        {
            Managers.UI.ClosePopupUI(this);
        }
    }
}
