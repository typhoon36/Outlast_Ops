using System.Collections.Generic;


/*
 * 몬스터 상태 머신
 * - 몬스터의 상태를 관리하고 전환하는 클래스
 * - 각 상태는 IMonsterState 인터페이스를 구현하며, 상태 전환 시 Enter, Exit 메서드를 호출
 * - Tick 메서드를 통해 현재 상태의 행동을 수행
 * - 상태 전환은 ChangeState 메서드를 통해 이루어지며, 현재 상태와 다음 상태가 다를 경우에만 전환
 */
public sealed class MonsterStateMachine
{
     readonly Dictionary<MonsterDecisionType, IMonsterState> _states;

     IMonsterState _currentState;

    //TODO : Dictionary hardcoding -> Method
    public MonsterStateMachine(MonsterContext context, MonsterMemory memory)
    {
        MonsterMoveAction moveAction = new MonsterMoveAction(context);

        _states =
            new Dictionary<MonsterDecisionType, IMonsterState>
            {
                {
                    MonsterDecisionType.Idle,
                    new MonsterIdleState(moveAction )
                },
                {
                    MonsterDecisionType.Chase,
                    new MonsterChaseState( memory, moveAction )
                },
                {
                    MonsterDecisionType.Search,
                    new MonsterSearchState( memory, moveAction )
                }
            };
    }

    public void Tick(MonsterDecisionType decision)
    {
        if (_states.TryGetValue(decision, out IMonsterState nextState))
        {
            ChangeState(nextState);
        }

        _currentState?.Tick();
    }

     void ChangeState(IMonsterState nextState)
    {
        if (_currentState == nextState) return;

        _currentState?.Exit();

        _currentState = nextState;

        _currentState.Enter();
    }

    public void Dispose()
    {
        _currentState?.Exit();

        _currentState = null;

        _states.Clear();
    }
}