using UnityEngine;
using UnityEngine.UI;
using Scripts.UI.SubItem;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_MapSelectScene.Map.cs
     * Desc : UI_MapSelectScene의 맵 목록, 맵 설명, 낮/밤 선택, 다음 버튼
     */
    public partial class UI_MapSelectScene
    {
        const string NoTimeLabel = "--:--:--";

        /// <summary>
        /// 맵 선택 화면의 NextButton("다음/레이드 시작") 클릭 처리
        /// </summary>
        void OnClickMapNext()
        {
            if (_selectedMap == null)
            {
                ShowGuide(Loc.Get("맵을 선택해주세요."), Color.yellow);
                return;
            }

            if (!Managers.Scene.IsSceneInBuildSettings(_selectedMap.sceneName))
            {
                ShowGuide(Loc.Get("선택한 맵의 씬 이름을 확인하고 Build Settings에 등록해주세요."), Color.yellow);
                return;
            }

            Managers.Game.SelectedMapId = _selectedMap.id;

            // PMC만 보험 화면을 거친다. 스캐브런은 애초에 보험이 없으므로 바로 레이드 시작.
            if (_goingAsScav)
                OnClickStartRaid();
            else
                ShowInsurancePanel();
        }

        // 에디터에서 MapLayoutGroup 아래에 직접 배치한 UI_MapSlot 카드에 MapId로 데이터를 연결한다.
        // (카드를 생성/삭제하지 않으므로 위치는 에디터에서 지정한 그대로 유지됨)
        void LoadMapList()
        {
            GameObject parent = GetObject((int)Gameobjects.MapLayoutGroup);
            if (parent == null) return;

            _slots.Clear();

            foreach (UI_MapSlot slot in parent.GetComponentsInChildren<UI_MapSlot>(true))
            {
                slot.Init(); // Start() 전이라도 Bind 완료 보장 (이미 Init이면 무시됨)

                if (Managers.Data.TryGetMap(slot.MapId, out MapData map) == false)
                {
                    slot.gameObject.SetActive(false); // 데이터 없는 카드는 숨김
                    continue;
                }

                slot.SetInfo(map, OnSelectMap);
                _slots.Add(slot);
            }

            if (_slots.Count == 0)
            {
                ShowGuide(Loc.Get("맵 데이터가 없습니다. MapData 시트와 카드의 Map Id를 확인해주세요."), Color.yellow);
                return;
            }

            RestoreSelectedMap();
        }

        /// <summary>
        /// 이전 선택, 저장된 맵 ID, 첫 번째 맵 순서로 선택 상태를 복원한다.
        /// </summary>
        void RestoreSelectedMap()
        {
            MapData restored = _selectedMap;

            if (restored == null && Managers.Game.SelectedMapId >= 0)
                Managers.Data.TryGetMap(Managers.Game.SelectedMapId, out restored);

            if (restored == null && _slots.Count > 0)
                restored = _slots[0].MapData;

            if (restored != null)
                OnSelectMap(restored);
        }

        void OnSelectMap(MapData map)
        {
            _selectedMap = map;
            foreach (UI_MapSlot slot in _slots)
                slot.SetSelected(slot.MapData == map);

            RefreshMapDesc(map);
            RefreshTimeButtonLabels();
        }

        // 우측 설명 패널 갱신 (원작: 맵 이미지/이름/설명)
        void RefreshMapDesc(MapData map)
        {
            if (map == null) return;

            Image img = GetObject((int)Gameobjects.DescMapImage)?.GetComponent<Image>();
            if (img != null && map.mapIcon != null) img.sprite = map.mapIcon;

            SetText(Texts.DescMapNameText, Loc.Get(map.mapName));
            SetText(Texts.DescMapDescText, Loc.Get(map.description));
            SetText(Texts.DescRecommendedLevelText, Loc.Format("권장 Lv.{0}", map.recommendedLevel));
        }

        void OnSelectTime(bool isNight)
        {
            Managers.Game.IsNightRaid = isNight;
            RefreshTimeSelection();
        }

        void RefreshTimeSelection()
        {
            GetObject((int)Gameobjects.DaySelectedHighlight)?.SetActive(!Managers.Game.IsNightRaid);
            GetObject((int)Gameobjects.NightSelectedHighlight)?.SetActive(Managers.Game.IsNightRaid);
        }

        // 선택된 맵의 dayStartTime/nightStartTime을 버튼 안 텍스트에 채운다. 맵이 바뀔 때마다 다시 호출됨.
        // 맵이 아직 없거나 값이 비어 있으면 "--:--:--"로 폴백.
        void RefreshTimeButtonLabels()
        {
            SetText(Texts.DayTimeText, TimeLabelOrDefault(_selectedMap?.dayStartTime));
            SetText(Texts.NightTimeText, TimeLabelOrDefault(_selectedMap?.nightStartTime));
        }

        static string TimeLabelOrDefault(string time)
            => string.IsNullOrEmpty(time) ? NoTimeLabel : time;
    }
}