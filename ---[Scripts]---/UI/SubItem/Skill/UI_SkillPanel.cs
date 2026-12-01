using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 * 스킬 슬롯과 캐릭터 레벨을 표시하는 패널.
 * 독립 팝업이 아니라 UI_InvenPopup의 CharacterPanelHost 아래에 생성되어 탭으로 전환된다.
 */
public class UI_SkillPanel : UI_Base
{

    enum Texts
    {
        CharacterLevelText,
        CurrentExpText,
        RemainingExpText,
    }

    enum Sliders
    {
        LevelExpFill,
    }

    [SerializeField] Transform _skillListRoot;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        //자식 객체 불러오기
        BindText(typeof(Texts));
        Bind<Slider>(typeof(Sliders));

        return true;
    }

    /// <summary>
    /// 탭이 열릴 때 인벤 팝업이 호출한다.
    /// </summary>
    public void Refresh() => RefreshSkillInfo();

    void RefreshSkillInfo()
    {
        RefreshCharacterLevel();
        RefreshSkillSlots();
    }

    /// <summary>
    /// 캐릭터 레벨과 경험치 정보를 갱신합니다.
    /// </summary>
    void RefreshCharacterLevel()
    {
        StatsService stats = Managers.Game.Stats;
        if (stats == null) return;

        float requiredExp = Mathf.Max(0f, stats.TotalExp);
        float currentExp = Mathf.Max(0f, stats.Exp);
        float remainingExp = Mathf.Max(0f, requiredExp - currentExp);

        TextMeshProUGUI levelText = GetText((int)Texts.CharacterLevelText);
        TextMeshProUGUI currentExpText = GetText((int)Texts.CurrentExpText);
        TextMeshProUGUI remainingExpText = GetText((int)Texts.RemainingExpText);
        Slider expSlider = Get<Slider>((int)Sliders.LevelExpFill);

        if (levelText != null)
        {
            levelText.text = stats.Level.ToString();
        }

        if (currentExpText != null)
        {
            currentExpText.text = Loc.Format("현재 경험치: {0}", currentExp.ToString("0.#"));
        }

        if (remainingExpText != null)
        {
            remainingExpText.text = Loc.Format("남은 경험치: {0}", remainingExp.ToString("0.#"));
        }

        if (expSlider != null)
        {
            expSlider.minValue = 0f;
            expSlider.maxValue = 1f;
            expSlider.value = requiredExp <= 0f ? 0f : Mathf.Clamp01(currentExp / requiredExp);
        }
    }

    /// <summary>
    /// 스킬 슬롯 설정
    /// </summary>
    void RefreshSkillSlots()
    {
        if (_skillListRoot.IsNull() == true)
        {
            Debug.LogError("Skill List Root가 연결되지 않았습니다.", this);
            return;
        }

        List<SkillData> skills
            = Managers.Data.Skill == null ? new List<SkillData>()
            : Managers.Data.Skill.Values.Where(skill => skill != null)
            .OrderBy(skill => skill.skillId).ToList();

        // Content의 자식 순서가 슬롯 인덱스(0, 1, 2...)가 됩니다.
        for (int i = 0; i < _skillListRoot.childCount; i++)
        {
            Transform row = _skillListRoot.GetChild(i);
            UI_SkillSlot slot = row.GetComponentInChildren<UI_SkillSlot>(true);

            bool hasSkill = i < skills.Count;
            row.gameObject.SetActive(hasSkill);

            if (hasSkill == false) continue;


            if (slot == null)
            {
                Debug.LogWarning($"[UI_SkillPanel] {i}번 자식에서 UI_SkillSlot을 찾을 수 없습니다.", row);
                continue;
            }

            SkillData skill = skills[i];

            GetSkillProgress(skill, out int level, out float exp, out string bonusText);

            slot.SetSkill(skill.skillName, skill.skillSprite, level, exp, bonusText);
        }

        if (_skillListRoot.childCount < skills.Count)
        {
            Debug.LogWarning($"스킬 데이터는 {skills.Count}개지만 미리 배치된 슬롯은 {_skillListRoot.childCount}개입니다.", this);
        }
    }

    /// <summary>
    /// 스킬 진행사항을 가져옵니다.
    /// </summary>
    void GetSkillProgress(SkillData skill, out int level, out float exp, out string bonusText)
    {
        bonusText = null;

        string name = skill.skillName ?? string.Empty;
        string normalizedName = name.ToLowerInvariant();

        // 전용 성장 데이터가 있는 스킬
        switch (skill.skillId)
        {
            case StatsService.SKILL_ID_ENDURANCE:
                {
                    level = Managers.Game.EnduranceSkillLevel;
                    exp = Managers.Game.EnduranceSkillExp;
                }
                return;

            case StatsService.SKILL_ID_STRENGTH:
                {
                    level = Managers.Game.StrSkillLevel;
                    exp = Managers.Game.StrSkillExp;
                }
                return;

            case StatsService.SKILL_ID_VITALITY:
                {
                    level = Managers.Game.VitalitySkillLevel;
                    exp = Managers.Game.VitalitySkillExp;
                }
                return;

            case StatsService.SKILL_ID_METABOLISM:
                {
                    level = Managers.Game.MetabolismSkillLevel;
                    exp = Managers.Game.MetabolismSkillExp;
                }
                return;

            case StatsService.SKILL_ID_ATTENTION:
                {
                    level = Managers.Game.AttentionSkillLevel;
                    exp = Managers.Game.AttentionSkillExp;
                    bonusText = Loc.Format("수색 속도 +{0}%", level * 2);
                }
                return;
        }

        // 신진대사와 주의력도 전용 성장 데이터를 사용합니다.
        if (name.Contains("신진대사") || normalizedName.Contains("metabolism"))
        {
            level = Managers.Game.MetabolismSkillLevel;
            exp = Managers.Game.MetabolismSkillExp;
            return;
        }

        if (name.Contains("주의력") || normalizedName.Contains("attention"))
        {
            level = Managers.Game.AttentionSkillLevel;
            exp = Managers.Game.AttentionSkillExp;
            bonusText = Loc.Format("수색 속도 +{0}%", level * 2);
            return;
        }

        // 나머지 스킬은 SkillProgress 데이터를 사용합니다.
        level = Managers.Game.SkillLevel(skill.skillId);
        exp = Managers.Game.Stats.SkillExp(skill.skillId);
    }

}