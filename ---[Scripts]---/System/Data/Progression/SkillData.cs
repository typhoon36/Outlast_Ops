using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스킬 마스터 데이터입니다.
/// </summary>
[Serializable]
public sealed class SkillData
{
    readonly List<Define.SkillEffect> _skillEffects;

    /// <summary>
    /// 스킬 ID입니다.
    /// </summary>
    public int skillId
    {
        get;
    }

    /// <summary>
    /// 스킬 이름입니다.
    /// </summary>
    public string skillName
    {
        get;
    }

    /// <summary>
    /// 스킬 설명입니다.
    /// </summary>
    public string discription
    {
        get;
    }

    /// <summary>
    /// 스킬 아이콘입니다.
    /// </summary>
    public Sprite skillSprite
    {
        get;
    }

    /// <summary>
    /// 스킬 효과 목록입니다.
    /// </summary>
    public IReadOnlyList<Define.SkillEffect> skillEffects
    {
        get
        {
            return _skillEffects;
        }
    }

    /// <summary>
    /// 스킬 데이터를 생성합니다.
    /// </summary>
    /// <param name="skillId">스킬 ID입니다.</param>
    /// <param name="skillName">스킬 이름입니다.</param>
    /// <param name="discription">스킬 설명입니다.</param>
    /// <param name="skillSprite">스킬 아이콘입니다.</param>
    /// <param name="skillEffects">스킬 효과 목록입니다.</param>
    public SkillData(
        int skillId,
        string skillName,
        string discription,
        Sprite skillSprite,
        IEnumerable<Define.SkillEffect> skillEffects)
    {
        this.skillId =
            skillId;

        this.skillName =
            skillName;

        this.discription =
            discription;

        this.skillSprite =
            skillSprite;

        _skillEffects =
            skillEffects == null
                ? new List<Define.SkillEffect>()
                : new List<Define.SkillEffect>(
                    skillEffects);
    }
}