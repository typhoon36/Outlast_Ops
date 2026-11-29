using UnityEngine;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_HealthPanel.cs
     * Desc : 플레이어 건강 상태 패널
     */
    public class UI_HealthPanel : MonoBehaviour
    {
        [SerializeField] UI_BodyPart[] _bodyParts;
        [SerializeField] float _refreshInterval = 0.5f;

        float _timer = 0f;

        void OnEnable() => RefreshAll();

        void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= _refreshInterval)
            {
                _timer = 0f;
                RefreshAll();
            }
        }

        public void RefreshAll()
        {
            if (Managers.Game == null || Managers.Game.Health == null) return;

            foreach (var partUI in _bodyParts)
            {
                if (partUI == null) continue;

                var bpData = Managers.Game.Health.GetPart(partUI.bodyPart);
                if (bpData != null)
                {
                    partUI.RefreshUI(bpData);
                }
            }
        }
    }
}
