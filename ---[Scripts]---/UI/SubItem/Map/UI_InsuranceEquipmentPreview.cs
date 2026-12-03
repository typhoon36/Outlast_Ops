using Scripts.Contents.Controllers.Player.Weapon;
using Scripts.Controller.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_InsuranceEquipmentPreview.cs
     * Desc : 보험 화면 왼쪽에 붙는 "현재 장착 장비" 읽기 전용 미리보기.
     */
    public class UI_InsuranceEquipmentPreview : UI_Base
    {
        enum Gameobjects
        {
            HeadwearSlot,
            FaceCoverSlot,
            HeadsetSlot,
            EyewearSlot,
            ChestSlot,
            VestSlot,
            BackpackSlot,
            PouchSlot,
            PrimaryWeaponSlot,
            SecondaryWeaponSlot,
            PistolSlot,

            // 실제 내용물을 칸별로 가로로 펼쳐서 보여주는 행들.
            RigContentRow,
            BackpackContentRow,
            PocketContentRow,
            PouchContentRow,
        }

        UI_InsuranceGearSlot[] _slots;
        Transform _rigContentRow;
        Transform _backpackContentRow;
        Transform _pocketContentRow;
        Transform _pouchContentRow;

        const float ContentCellSize = 48f; // 컨텐츠 칸 하나의 픽셀 크기
        const int PocketSlotCount = 4; // 주머니는 항상 1x4(4칸) 고정

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(Gameobjects));

            _slots = new UI_InsuranceGearSlot[System.Enum.GetValues(typeof(Gameobjects)).Length];
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = GetObject(i)?.GetComponent<UI_InsuranceGearSlot>();

                // 슬롯의 Init()(아이콘 바인딩)도 Start()를 기다리지 않고 여기서 먼저 실행한다.
                // 패널이 방금 활성화된 프레임에는 슬롯의 Start()가 아직 안 돌아서 icon이 null이다.
                // Init()은 중복 호출돼도 두 번째부터는 무시된다.
                _slots[i]?.Init();
            }

            _rigContentRow = GetObject((int)Gameobjects.RigContentRow)?.transform;
            _backpackContentRow = GetObject((int)Gameobjects.BackpackContentRow)?.transform;
            _pocketContentRow = GetObject((int)Gameobjects.PocketContentRow)?.transform;
            _pouchContentRow = GetObject((int)Gameobjects.PouchContentRow)?.transform;

            Refresh();
            return true;
        }

        public void Refresh()
        {
            // 비활성이던 패널을 켠 같은 프레임에 호출되면 Start()(=Init)가 아직 실행 전이라 _slots가 null이다.
            // 이때는 Init()을 먼저 실행한다. Init() 끝에서 Refresh()를 다시 호출하므로 여기서는 바로 반환.
            if (_init == false)
            {
                Init();
                return;
            }

            SetArmor(Gameobjects.HeadwearSlot, Define.ArmorType.Headwear);
            SetArmor(Gameobjects.FaceCoverSlot, Define.ArmorType.FaceCover);
            SetArmor(Gameobjects.HeadsetSlot, Define.ArmorType.Headset);
            SetArmor(Gameobjects.EyewearSlot, Define.ArmorType.Eyewear);
            SetArmor(Gameobjects.ChestSlot, Define.ArmorType.Chest);
            SetArmor(Gameobjects.VestSlot, Define.ArmorType.Vest);
            SetArmor(Gameobjects.BackpackSlot, Define.ArmorType.Backpack);
            SetArmor(Gameobjects.PouchSlot, Define.ArmorType.SecureContainer);

            UI_InsuranceGearSlot primarySlot = _slots[(int)Gameobjects.PrimaryWeaponSlot];
            primarySlot?.SetItem(Managers.Game.CurrentWeapon, GetLoadedAmmoText(Managers.Game.CurrentWeapon), Managers.Game.CurrentWeapon?.caliber);

            UI_InsuranceGearSlot secondarySlot = _slots[(int)Gameobjects.SecondaryWeaponSlot];
            secondarySlot?.SetItem(Managers.Game.SecondaryWeapon, GetLoadedAmmoText(Managers.Game.SecondaryWeapon), Managers.Game.SecondaryWeapon?.caliber);

            UI_InsuranceGearSlot pistolSlot = _slots[(int)Gameobjects.PistolSlot];
            pistolSlot?.SetItem(Managers.Game.PistolWeapon, GetLoadedAmmoText(Managers.Game.PistolWeapon), Managers.Game.PistolWeapon?.caliber);

            // 내용물 행은 인벤토리와 같은 UI_GridContainer를 읽기전용으로 재사용한다.
            // 장착한 기어가 있을 때만 켜고, 기어의 containerCols/Rows(없으면 기본값)로 Resize 후 TryAdd.
            RefreshGearGrid(_rigContentRow, Define.ArmorType.Vest, Managers.Game.RigItem,
                ArmorItemData.DefaultRigCols, ArmorItemData.DefaultRigRows);
            RefreshGearGrid(_backpackContentRow, Define.ArmorType.Backpack, Managers.Game.BackpackItem,
                ArmorItemData.DefaultBackpackCols, ArmorItemData.DefaultBackpackRows);
            RefreshGearGrid(_pouchContentRow, Define.ArmorType.SecureContainer, Managers.Game.PouchItem,
                ArmorItemData.DefaultSecureContainerCols, ArmorItemData.DefaultSecureContainerRows);

            // 주머니는 신체 고정 슬롯 - 항상 표시, 4x1 고정.
            FillGrid(_pocketContentRow, Managers.Game.PocketItem, PocketSlotCount, 1);
        }

        void RefreshGearGrid(Transform row, Define.ArmorType type, System.Collections.Generic.Dictionary<int, ItemData> items,
                             int defaultCols, int defaultRows)
        {
            if (row == null) return;

            Managers.Game.Inventory.CurrentArmor.TryGetValue(type, out ArmorItemData gear);
            bool equipped = gear != null && !gear.IsNull() && gear.id != 0;
            row.gameObject.SetActive(equipped);
            if (!equipped) return;

            int cols = gear.containerCols > 0 ? gear.containerCols : defaultCols;
            int rows = gear.containerRows > 0 ? gear.containerRows : defaultRows;
            FillGrid(row, items, cols, rows);
        }

        // row의 UI_GridContainer를 cols x rows로 다시 만들고 items를 First-Fit으로 채운다(인벤토리 복원과 동일 방식).
        void FillGrid(Transform row, System.Collections.Generic.Dictionary<int, ItemData> items, int cols, int rows)
        {
            if (row == null) return;

            row.gameObject.SetActive(true); // Resize 전에 먼저 켜서 Awake/OnEnable 선행
            UI_GridContainer grid = row.GetComponent<UI_GridContainer>();
            if (grid == null)
            {
                Debug.LogError($"[{name}] {row.name}에 UI_GridContainer가 없습니다.");
                return;
            }

            // 읽기전용: 드래그/클릭/드롭 차단
            CanvasGroup cg = row.GetComponent<CanvasGroup>();
            if (cg == null) cg = row.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;

            grid.Resize(cols, rows);
            if (items == null) return;

            foreach (ItemData item in items.Values)
            {
                if (item == null || item.IsNull() || item.id == 0) continue;
                grid.TryAdd(item);
            }
        }

        void SetArmor(Gameobjects slotKey, Define.ArmorType type)
        {
            UI_InsuranceGearSlot slot = _slots[(int)slotKey];
            if (slot == null) return;

            Managers.Game.Inventory.CurrentArmor.TryGetValue(type, out ArmorItemData armor);

            // 현재 내구도 / 최대 내구도 표시.
            // 부위별 내구도가 갈릴 수 있어 가장 닳은 파츠 기준(MinPartDurability)으로 요약
            // maxDurability <= 0 이면 내구도 시스템이 없는 아이템(모자/가방 등)이라 "0/0" 대신 숨김(null).
            string durabilityText
                = (armor != null && !armor.IsNull() && armor.maxDurability > 0)
                    ? $"{armor.MinPartDurability()}/{armor.maxDurability}" : null;

            slot.SetItem(armor, durabilityText);
        }

        // 리볼버 실린더 / 샷건 튜브 / 꽂힌 탄창의 "현재/최대". 무기 데이터에서 직접 읽으므로 플레이어가 없는 화면에서도 동작.
        string GetLoadedAmmoText(WeaponItemData weapon)
            => weapon == null || weapon.IsNull() || weapon.id == 0 ? null : weapon.AmmoDisplayText();
    }
}