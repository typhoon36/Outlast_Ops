using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Scripts.UI.SubItem;

namespace Scripts.UI.Scene
{
    /*
     * File: UI_MapSelectScene.Faction.cs
     * Desc : UI_MapSelectScene의 캐릭터(PMC/SCAV) 선택
     */
    public partial class UI_MapSelectScene
    {
        void OnSelectFaction(bool scav)
        {
            if (scav && !IsScavAvailable())
            {
                int remainMin = Mathf.CeilToInt(GetScavRemainSec() / 60f);
                ShowGuide(Loc.Format("{0}분 남음", remainMin), Color.yellow);
                return;
            }

            _goingAsScav = scav;
            RefreshFactionSelection();
        }

        void RefreshFactionSelection()
        {
            // 스캐브런은 쿨다운 중이면 애초에 선택 불가 - PMC로 강제 되돌림.
            bool scavAvailable = IsScavAvailable();
            _goingAsScav = scavAvailable && _goingAsScav;

            GetObject((int)Gameobjects.PmcSelectedHighlight)?.SetActive(!_goingAsScav);
            GetObject((int)Gameobjects.ScavSelectedHighlight)?.SetActive(_goingAsScav);

            RefreshScavCooldownText();


            SetText(Texts.FactionDescText, _goingAsScav
                ? Loc.Get("무작위로 배정된 스캐빈저로 레이드를 시작합니다.")
                : Loc.Get("당신의 메인 캐릭터, 전직 요원으로 레이드를 시작합니다. 어떠한 수를 써서라도 무사히 탈출하십시오."));
        }

        // 스캐브 쿨타임: 남은 초만 표시하고, 0이 되면 텍스트를 비운다.
        bool _scavWasAvailable = true;

        void RefreshScavCooldownText()
        {
            float remain = GetScavRemainSec();
            SetText(Texts.ScavCooldownText, remain > 0f ? Mathf.CeilToInt(remain).ToString() : string.Empty);
        }

        void Update()
        {
            RefreshScavCooldownText();

            // 쿨타임이 끝나는 순간 선택 상태/하이라이트를 한 번 갱신한다.
            bool available = IsScavAvailable();
            if (available && !_scavWasAvailable) RefreshFactionSelection();
            _scavWasAvailable = available;
        }

        static bool IsScavAvailable()
            => Managers.Game.Scav != null && Managers.Game.Scav.IsAvailable;

        static float GetScavRemainSec() => Managers.Game.Scav?.RemainingCooldownSec ?? 0f;
    }
}