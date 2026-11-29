using System;

/*
 * 스킬 하나(skillId)에 대한 진행도.
 * Str/Endurance 등 기존 사용량 기반 스킬과 동일한 방식으로,
 * "가지고 있다/없다"가 아니라 exp가 쌓이며 레벨이 오르는 구조.
 */
[Serializable]
public class SkillProgress
{
    public float exp;
    public int level;
}