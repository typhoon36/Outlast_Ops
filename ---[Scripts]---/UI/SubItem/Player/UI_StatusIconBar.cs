using UnityEngine;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_StatusIconBar.cs
     * Desc : 플레이어 상태 아이콘 바 (UI_HealthPanel 하단)
     */
    public class UI_StatusIconBar : MonoBehaviour
    {
        [Header("Icons")]
        [SerializeField] GameObject _hungerWarningIcon;
        [SerializeField] GameObject _thirstWarningIcon; 
        [SerializeField] GameObject _painKillerIcon;
        [SerializeField] GameObject _bleedSummaryIcon;
        [SerializeField] GameObject _fractureSummaryIcon;
        [SerializeField] GameObject _tourniquetSummaryIcon;
        [SerializeField] GameObject _stimBuffIcon;
        [SerializeField] GameObject _stimSideEffectIcon;
        [SerializeField] GameObject _concussionIcon;

        [Header("Thresholds")]
        [SerializeField, Range(0f, 1f)] float _hungerWarningRatio = 0.3f;
        [SerializeField, Range(0f, 1f)] float _thirstWarningRatio = 0.3f;

        [SerializeField] float _refreshInterval = 0.5f; // UI_HealthPanel과 동일한 갱신 주기 관례를 따름
        float _timer;

        void OnEnable() => Refresh();

        void Update()
        {
            _timer += Time.deltaTime;

            if (_timer < _refreshInterval) return;

            _timer = 0f;

            Refresh();
        }

        void Refresh()
        {
            if (Managers.Game == null || Managers.Game.Stats == null || Managers.Game.Health == null) return;

            var stats = Managers.Game.Stats;
            var health = Managers.Game.Health;

            SetActive(_hungerWarningIcon, stats.MaxHunger > 0 && (float)stats.Hunger / stats.MaxHunger <= _hungerWarningRatio);
            SetActive(_thirstWarningIcon, stats.MaxThirst > 0 && (float)stats.Thirst / stats.MaxThirst <= _thirstWarningRatio);
            SetActive(_painKillerIcon, health.IsPainKillerActive);
            SetActive(_stimBuffIcon, health.IsStimBuffActive);
            SetActive(_stimSideEffectIcon, health.IsStimSideEffectActive);
            SetActive(_concussionIcon, health.IsConcussed);

            bool anyBleed = false;
            bool anyFracture = false;
            bool anyTourniquet = false;

            for (Define.BodyPart p = 0; p < Define.BodyPart.MaxCount; p++)
            {
                var part = health.GetPart(p);
                if (part == null) continue;

                if (part.HasState(Define.BodyState.LightBleed) || part.HasState(Define.BodyState.HeavyBleed))
                    anyBleed = true;
                if (part.HasState(Define.BodyState.Fracture))
                    anyFracture = true;
                if (part.HasState(Define.BodyState.TourniquetApplied))
                    anyTourniquet = true;
            }

            SetActive(_bleedSummaryIcon, anyBleed);
            SetActive(_fractureSummaryIcon, anyFracture);
            SetActive(_tourniquetSummaryIcon, anyTourniquet);
        }

        void SetActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }
    }
}