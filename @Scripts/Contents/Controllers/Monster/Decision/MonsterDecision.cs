
/*
 * 몬스터 행동 결정 시스템
 * - 몬스터의 현재 상태와 메모리를 기반으로 행동을 결정
 * - Evaluate 메서드를 통해 우선순위에 따라 행동 결정
 */
public sealed class MonsterDecision
{
     readonly MonsterMemory _memory;

    public MonsterDecisionType CurrentDecision { get;  set; }

    public MonsterDecision(MonsterMemory memory)
    {
        _memory = memory;
    }

    public void Tick() { CurrentDecision = Evaluate(); }
    
     MonsterDecisionType Evaluate()
    {
        // 우선순위: 공격 > 추적 > 수색 > 대기
        if (_memory.HasTarget)
        {
            return MonsterDecisionType.Chase;
        }

        // 공격할 수 있는 대상이 없고, 마지막으로 알려진 위치가 있다면 수색 상태로 전환
        if (_memory.HasLastKnownPosition)
        {
            return MonsterDecisionType.Search;
        }

        // 기본적으로 대기 상태
        return MonsterDecisionType.Idle;
    }
}