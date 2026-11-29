using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_MapSlot.cs
     * Desc : UI_MapSelectScene 목록에서 맵 하나를 보여주는 카드.
     *        에디터에서 직접 배치하고 _mapId로 MapData와 연결한다.
     */
    public class UI_MapSlot : UI_Base
    {
        enum Gameobjects { SelectedHighlight, }

        enum Texts { MapNameText, }

        [SerializeField] int _mapId;

        MapData _mapData;
        Action<MapData> _onClick;

        public int MapId => _mapId;
        public MapData MapData => _mapData;

        public override bool Init()
        {
            if (base.Init() == false) return false;

            BindObject(typeof(Gameobjects));
            BindText(typeof(Texts));

            gameObject.BindEvent(OnClickSlot);

            SetSelected(false);

            return true;
        }

        public void SetInfo(MapData mapData, Action<MapData> onClick)
        {
            if (mapData == null) return;

            _mapData = mapData;
            _onClick = onClick;

            if (GetText((int)Texts.MapNameText) != null)
                GetText((int)Texts.MapNameText).text = Loc.Get(mapData.mapName);
        }

        public void SetSelected(bool selected)
        {
            GameObject highlight = GetObject((int)Gameobjects.SelectedHighlight);
            if (highlight.IsNull() == false) highlight.SetActive(selected);

            // 선택된 상태에 따라 텍스트 색상 변경
            if (selected) GetText((int)Texts.MapNameText).color = new Color(0.1137255f, 0.1137255f, 0.09803922f);
            else GetText((int)Texts.MapNameText).color = new Color(0.7411765f, 0.7372549f, 0.6745098f);
        }

        void OnClickSlot(PointerEventData evt) => _onClick?.Invoke(_mapData);
    }
}