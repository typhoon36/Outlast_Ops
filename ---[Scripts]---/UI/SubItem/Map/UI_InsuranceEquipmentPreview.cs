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

            // 리그/배낭 내용물 칸은 "그 슬롯에 아이템이 장착돼 있을 때만" 옆에 표시한다.
            Managers.Game.Inventory.CurrentArmor.TryGetValue(Define.ArmorType.Vest, out ArmorItemData rigGear);
            bool rigEquipped = rigGear != null && !rigGear.IsNull() && rigGear.id != 0;
            SetRowActive(_rigContentRow, rigEquipped);
            if (rigEquipped) BuildContentRow(_rigContentRow, Managers.Game.RigItem);

            Managers.Game.Inventory.CurrentArmor.TryGetValue(Define.ArmorType.Backpack, out ArmorItemData backpackGear);
            bool backpackEquipped = backpackGear != null && !backpackGear.IsNull() && backpackGear.id != 0;
            SetRowActive(_backpackContentRow, backpackEquipped);
            if (backpackEquipped) BuildContentRow(_backpackContentRow, Managers.Game.BackpackItem);

            Managers.Game.Inventory.CurrentArmor.TryGetValue(Define.ArmorType.SecureContainer, out ArmorItemData pouchGear);
            bool pouchEquipped = pouchGear != null && !pouchGear.IsNull() && pouchGear.id != 0;
            SetRowActive(_pouchContentRow, pouchEquipped);
            if (pouchEquipped) BuildContentRow(_pouchContentRow, Managers.Game.PouchItem);

            // 주머니(Pocket)는 신체 고정 슬롯이라 장착 여부와 무관하게 항상 표시하고,
            // 칸 개수도 항상 1x4(4칸) 고정 - 비어있는 칸도 빈 칸으로 그린다(원작과 동일).
            SetRowActive(_pocketContentRow, true);
            BuildFixedContentRow(_pocketContentRow, Managers.Game.PocketItem, PocketSlotCount);
        }

        void SetRowActive(Transform row, bool active)
        {
            if (row == null) return;
            row.gameObject.SetActive(active);
            if (!active)
                foreach (Transform child in row) Destroy(child.gameObject);
        }

        // row 하위를 비우고, items에 든 아이템 수만큼 [아이콘+무게] 읽기전용 셀을 새로 만들어 채운다.
        // 리그/배낭/파우치처럼 "용량이 장착한 기어에 따라 달라지는" 컨테이너용 - 채워진 칸만 그림.
        // 실제 그리드(UI_GridContainer)를 통째로 재사용하지 않는 이유: 이 미리보기는 드래그/드롭이
        // 필요 없는 읽기전용 스냅샷이라 UI_GridItem의 드래그 로직까지 끌고 올 필요가 없음.
        void BuildContentRow(Transform row, System.Collections.Generic.Dictionary<int, ItemData> items)
        {
            if (row == null) return;

            foreach (Transform child in row) Destroy(child.gameObject);
            if (items == null) return;

            foreach (ItemData item in items.Values)
            {
                if (item == null) continue;
                CreateContentCell(row, item);
            }
        }

        // 주머니 전용 - 칸 개수가 캐릭터 몸에 고정된(1x4) 컨테이너용. 채워진 칸/빈 칸 상관없이
        // 항상 slotCount개의 셀을 index 0..slotCount-1 순서대로 그린다(원작처럼 빈 주머니도 칸이 보임).
        void BuildFixedContentRow(Transform row, System.Collections.Generic.Dictionary<int, ItemData> items, int slotCount)
        {
            if (row == null) return;

            foreach (Transform child in row) Destroy(child.gameObject);

            for (int i = 0; i < slotCount; i++)
            {
                ItemData item = (items != null && items.TryGetValue(i, out ItemData found)) ? found : null;
                if (item != null) CreateContentCell(row, item);
                else CreateEmptyContentCell(row);
            }
        }

        void CreateEmptyContentCell(Transform parent)
        {
            GameObject cell = new GameObject("ContentCell_Empty", typeof(RectTransform));
            cell.transform.SetParent(parent, false);

            LayoutElement le = cell.AddComponent<LayoutElement>();
            le.preferredWidth = ContentCellSize;
            le.preferredHeight = ContentCellSize;

            Image bg = cell.AddComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.06f); // CreateContentCell의 빈 배경과 동일 톤 - 채워진 칸과 옅게 구분
        }

        void CreateContentCell(Transform parent, ItemData item)
        {
            GameObject cell = new GameObject("ContentCell", typeof(RectTransform));
            cell.transform.SetParent(parent, false);

            LayoutElement le = cell.AddComponent<LayoutElement>();
            le.preferredWidth = ContentCellSize;
            le.preferredHeight = ContentCellSize;

            Image bg = cell.AddComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.06f); // 빈 슬롯과 구분되는 옅은 배경

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(cell.transform, false);
            RectTransform irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(2f, 2f);
            irt.offsetMax = new Vector2(-2f, -2f);
            Image icon = iconGo.AddComponent<Image>();
            icon.sprite = item.itemIcon;
            icon.color = item.itemIcon != null ? Color.white : Color.clear;
            icon.preserveAspect = true;

            if (item.weight > 0f)
            {
                GameObject weightGo = new GameObject("Weight", typeof(RectTransform));
                weightGo.transform.SetParent(cell.transform, false);
                RectTransform wrt = weightGo.GetComponent<RectTransform>();
                wrt.anchorMin = new Vector2(0f, 0f);
                wrt.anchorMax = new Vector2(1f, 0f);
                wrt.pivot = new Vector2(0.5f, 0f);
                wrt.sizeDelta = new Vector2(0f, 12f);
                TextMeshProUGUI weightText = weightGo.AddComponent<TextMeshProUGUI>();
                weightText.text = $"{item.weight:0.#}";
                weightText.fontSize = 9f;
                weightText.alignment = TextAlignmentOptions.Center;
                weightText.color = Color.white;
            }
        }

        void SetArmor(Gameobjects slotKey, Define.ArmorType type)
        {
            UI_InsuranceGearSlot slot = _slots[(int)slotKey];
            if (slot == null) return;

            Managers.Game.Inventory.CurrentArmor.TryGetValue(type, out ArmorItemData armor);

            // 현재 내구도 / 최대 내구도 표시.
            // 부위별 내구도가 갈릴 수 있어 가장 닳은 파츠 기준(MinPartDurability)으로 요약
            string durabilityText
                = (armor != null && !armor.IsNull()) ? $"{armor.MinPartDurability()}/{armor.maxDurability}" : null;

            slot.SetItem(armor, durabilityText);
        }

        // 탄창이 결합된 상태라면 그 탄창의 "현재 잔탄/용량"을 표시.
        // 탄창이 없거나(빈 총) 무기 자체가 비어있으면 숨김(null 반환).
        string GetLoadedAmmoText(WeaponItemData weapon)
        {
            if (weapon.IsNull() == true || weapon.id == 0) return null;

            PlayerController player = Managers.Game.GetPlayer()?.GetComponent<PlayerController>();
            if (player == null) return null;

            foreach (WeaponController controller in player.Weapons)
            {
                if (controller.IsNull() == true || controller.WeaponItemId != weapon.id) continue;

                // 무기는 있지만 탄창 미결합  
                MagazineItemData mag = controller.LoadedMagazine;
                if (mag == null) return null; //숫자 자체를 안 보여줌

                return $"{mag.currentAmmoCount}/{mag.capacity}";
            }

            return null;
        }
    }
}