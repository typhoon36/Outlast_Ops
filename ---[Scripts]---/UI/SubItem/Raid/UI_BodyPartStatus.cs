using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 * File : UI_BodyPartStatus.cs
 * Desc : 치료 화면 왼쪽의 부위 1칸.
 *        인벤토리 HealthPanel(UI_BodyPart)과 같은 표시 방식에서 지혈대(Tourniquet)만 뺀 것.
 *        - 부위 색(체력 비율, 파괴는 검정), 이름, 체력 막대, 현재/최대
 *        - 약한 출혈 / 과출혈 / 골절 아이콘
 *        - 그 밖의 부상은 "심각한 부상" 아이콘 하나로 표시 (파괴, 그리고 출혈이 아닌 체력 손실)
 *        Bind 대신 Inspector 연결을 쓴다 (부위 7개를 같은 구조로 복제하기 위함).
 */
public class UI_BodyPartStatus : MonoBehaviour
{
    [SerializeField] Define.BodyPart _part;

    [Header("UI Elements")]
    [SerializeField] Image _partImage;              // 부위 색칠용 (선택)
    [SerializeField] TextMeshProUGUI _nameText;
    [SerializeField] TextMeshProUGUI _hpText;
    [SerializeField] Image _hpFill;                 // Image Type = Filled, Fill Method = Horizontal
    [SerializeField] GameObject _lightBleedIcon;    // 약한 출혈
    [SerializeField] GameObject _heavyBleedIcon;    // 과출혈
    [SerializeField] GameObject _fractureIcon;      // 골절
    [SerializeField] GameObject _lethalIcon;        // 심각한 부상: 파괴 또는 체력 손실 (출혈 여부는 보지 않음)

    [Header("심각한 부상 아이콘 기준")]
    // 체력 비율이 이 값 미만이면 "그냥 부상"으로 보고 아이콘을 켠다.
    // 1 = 체력이 조금이라도 깎였으면 표시, 0.5 = 절반 아래로 떨어진 부위만 표시
    [SerializeField, Range(0f, 1f)] float _injuryRatio = 1f;

    [Header("Colors (UI_BodyPart와 같은 기준)")]
    [SerializeField] Color _colorHealthy = new Color(0.2f, 0.8f, 0.2f, 1f);
    [SerializeField] Color _colorDamaged = new Color(0.8f, 0.8f, 0.2f, 1f);
    [SerializeField] Color _colorCritical = new Color(0.8f, 0.2f, 0.2f, 1f);
    [SerializeField] Color _colorDestroyed = new Color(0.1f, 0.1f, 0.1f, 1f);

    const float HealthyRatio = 0.66f;
    const float DamagedRatio = 0.33f;

    public Define.BodyPart Part => _part;

    public void Refresh(BodyPartHealth bp)
    {
        if (bp == null) return;

        bool isDestroyed = bp.IsDestroyed;
        float ratio = bp.maxHp > 0 ? Mathf.Clamp01((float)bp.currentHp / bp.maxHp) : 0f;
        Color color = GetColor(ratio, isDestroyed);

        if (_partImage != null)
        {
            _partImage.color = color;
        }

        if (_nameText != null)
        {
            _nameText.text = AfterRaidTreatmentService.GetPartName(_part);
        }

        if (_hpText != null)
        {
            _hpText.text = isDestroyed ? "-" : $"{bp.currentHp}/{bp.maxHp}";
        }

        if (_hpFill != null)
        {
            // 파괴된 부위는 막대를 완전히 비운다 (인벤토리 HealthPanel과 같음)
            _hpFill.fillAmount = isDestroyed ? 0f : ratio;
            _hpFill.color = color;
        }

        SetActive(_lightBleedIcon, bp.HasState(Define.BodyState.LightBleed));
        SetActive(_heavyBleedIcon, bp.HasState(Define.BodyState.HeavyBleed));
        SetActive(_fractureIcon, bp.HasState(Define.BodyState.Fracture));

        // 심각한 부상: 파괴, 또는 출혈과 상관없이 체력이 기준 아래로 깎인 부위
        SetActive(_lethalIcon, isDestroyed || ratio < _injuryRatio);
    }

    Color GetColor(float ratio, bool isDestroyed)
    {
        if (isDestroyed) return _colorDestroyed;
        if (ratio > HealthyRatio) return _colorHealthy;
        if (ratio > DamagedRatio) return _colorDamaged;

        return _colorCritical;
    }

    void SetActive(GameObject target, bool active)
    {
        if (target != null)
        {
            target.SetActive(active);
        }
    }
}
