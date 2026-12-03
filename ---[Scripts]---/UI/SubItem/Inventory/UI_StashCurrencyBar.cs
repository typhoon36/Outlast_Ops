using TMPro;
using UnityEngine;

namespace Scripts.UI.SubItem
{
    /*
     * File: UI_StashCurrencyBar.cs
     * Desc : 스태시 씬의 스태시 스크롤뷰 상단에 배치되는 재화(골드/유로/달러) 표시 바.
     * 
     * [Memo]
     *  UI_InfoPanel과 동일하게 OnEnable() 시점에 자동 갱신되므로, 
     *  상위(UI_InvenPopup)에서는 _stashScrollView와 동일한 SetActive 타이밍에 이 오브젝트도 같이 켜고 꺼주기만 하면 된다.
     *  (스태시 씬이 아닐 때는 _stashScrollView가 꺼져 있으므로 이 바도 함께 꺼진 상태 = 자동으로 안 보임)
     */

    public class UI_StashCurrencyBar : MonoBehaviour
    {
        [SerializeField] TextMeshProUGUI _creditText;
        [SerializeField] TextMeshProUGUI _tetherText;
        [SerializeField] TextMeshProUGUI _chronoText;

        void OnEnable() => Refresh();

        public void Refresh()
        {
            if (Managers.Game.IsNull() == true) return;

            StatsService stats = Managers.Game.Stats;
            if (stats == null) return;

            // 재화 표시 갱신
            if (_creditText != null)
                _creditText.text = $"C : {stats.GetCurrency(Define.Currency.Credit).ToString("N0")}";

            if (_tetherText != null)
                _tetherText.text = $"T : {stats.GetCurrency(Define.Currency.TetherCoin).ToString("N0")}";

            if (_chronoText != null)
                _chronoText.text = $"CP : {stats.GetCurrency(Define.Currency.ChronoChip).ToString("N0")}";
        }
    }
}