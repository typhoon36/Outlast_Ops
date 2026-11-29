using UnityEngine;
using TMPro;

namespace Scripts.UI.SubItem
{

    /*
     * File: UI_HealthSummary.cs
     * Desc : UI_HealthPanel 하위에 배치되는 "건강상태 요약" 텍스트 표시 컴포넌트
     *  
     *  [Memo]
     *  UI_HealthPanel(부위별 전담)과 책임을 섞지 않기 위해 UI_StatusIconBar와 동일한 원칙으로
     *  독립된 컴포넌트로 분리했다: 자체 타이머로 Managers.Game을 직접 구독하며,
     *  UI_InvenPopup이나 UI_HealthPanel이 이 컴포넌트를 몰라도 동작한다.
     *  배치: UI_HealthPanel과 같은 "건강상태 탭" 영역(HealthPanel_Detail) 하위에 형제 오브젝트로
     *  두면, _gearSlotsRoot 토글과 별개로 해당 영역이 열리고 닫힐 때 자동으로 같이 켜지고 꺼진다.
     */

    public class UI_HealthSummary : MonoBehaviour
    {
        [Header("Summary Text")]
        [SerializeField] TextMeshProUGUI _totalHpText;
        [SerializeField] TextMeshProUGUI _hungerText;
        [SerializeField] TextMeshProUGUI _thirstText;
        [SerializeField] TextMeshProUGUI _weightText;

        [Header("Low-value Warning Colors")]
        [SerializeField] Color _normalColor = Color.white;
        [SerializeField] Color _warningColor = new Color(0.9f, 0.7f, 0.1f, 1f);
        [SerializeField] Color _criticalColor = new Color(0.85f, 0.2f, 0.2f, 1f);
        [SerializeField, Range(0f, 1f)] float _warningRatio = 0.3f;   // UI_StatusIconBar의 경고 임계치와 동일하게 맞춤
        [SerializeField, Range(0f, 1f)] float _criticalRatio = 0.15f;

        [SerializeField] float _refreshInterval = 0.5f;
        float _timer;

        void OnEnable() => Refresh();

        void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < _refreshInterval) return;

            _timer = 0f;
            Refresh();
        }

        public void Refresh()
        {
            if (Managers.Game == null) return;

            var game = Managers.Game;

            SetText(_totalHpText, game.TotalHp, game.TotalMaxHp);
            SetText(_hungerText, game.Hunger, game.MaxHunger);
            SetText(_thirstText, game.Thirst, game.MaxThirst);
            SetWeightText(game.TotalCarryWeight, game.MaxCarryWeight);
        }
        void SetWeightText(float current, float max)
        {
            if (_weightText == null) return;
            _weightText.text = $"{current:N1} / {max:N1} kg";

            if (max <= 0f) { _weightText.color = _normalColor; return; }

            float ratio = current / max;
            _weightText.color = ratio >= 1f ? _criticalColor
                               : ratio >= 1f - _warningRatio ? _warningColor
                               : _normalColor;
        }
        void SetText(TextMeshProUGUI text, int current, int max)
        {
            if (text == null) return;

            text.text = $"{current} / {max}";

            if (max <= 0)
            {
                text.color = _normalColor;
                return;
            }

            float ratio = (float)current / max;
            if (ratio <= _criticalRatio)
                text.color = _criticalColor;
            else if (ratio <= _warningRatio)
                text.color = _warningColor;
            else
                text.color = _normalColor;
        }
    }
}