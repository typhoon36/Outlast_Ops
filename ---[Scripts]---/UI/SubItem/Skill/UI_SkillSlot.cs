using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 * File : UI_SkillSlot.cs
 * Desc : 스킬 목록의 한 행을 표시합니다.
 */
public class UI_SkillSlot : MonoBehaviour
{
    [SerializeField] Image _skillIcon;
    [SerializeField] TextMeshProUGUI _skillNameText;
    [SerializeField] TextMeshProUGUI _levelText;
    [SerializeField] TextMeshProUGUI _expText;
    [SerializeField] Slider _expSlider;

    public void SetSkill(string skillName, Sprite icon, int level, float exp, string bonusText = null)
    {
        if (_skillIcon.IsNull() == false)
        {
            _skillIcon.sprite = icon;
            _skillIcon.enabled = icon != null;
        }

        _skillNameText.text = Loc.Get(skillName);
        _levelText.text = Loc.Format("레벨 {0}", level);

        float requiredExp = StatsService.ExpRequiredForLevel(level + 1);
        bool isMaxLevel = level >= StatsService.MAX_SKILL_LEVEL;

        if (_expText != null)
        {
            _expText.text = isMaxLevel ? Loc.Get("최대 레벨") : $"{exp:0.##}/{requiredExp:0.##}";

            if (string.IsNullOrEmpty(bonusText) == false)
            {
                _expText.text += $"  {bonusText}";
            }
        }

        if (_expSlider != null)
        {
            _expSlider.minValue = 0f;
            _expSlider.maxValue = 1f;
            _expSlider.value = isMaxLevel || requiredExp <= 0f ? 1f : Mathf.Clamp01(exp / requiredExp);
        }
    }
}