using System.Collections.Generic;
using UnityEngine;

/*
 * 상태 전환 머신
 */
public sealed class MonsterStateMachine
{
    readonly Dictionary<MonsterDecisionType, IMonsterState> _states;

    IMonsterState _currentState;
    MonsterDecisionType _currentType;
    float _stateEnterTime;

    const float MinHoldSec = 0.4f; 

    public MonsterStateMachine(MonsterContext context, MonsterMemory memory)
    {
        MonsterMoveAction moveAction = new MonsterMoveAction(context);

        _states = new Dictionary<MonsterDecisionType, IMonsterState>
        {
            { MonsterDecisionType.Idle, new MonsterIdleState(context, moveAction) },
            { MonsterDecisionType.Patrol, new MonsterPatrolState(context, moveAction) },
            { MonsterDecisionType.Chase, new MonsterChaseState(context, memory, moveAction) },
            { MonsterDecisionType.Search, new MonsterSearchState(context, memory, moveAction) },
            { MonsterDecisionType.Attack, new MonsterAttackState(context, memory, moveAction) },
        };
    }

    public void Tick(MonsterDecisionType decision)
    {
        if (_currentState != null && decision != _currentType && Time.time - _stateEnterTime < MinHoldSec)
            decision = _currentType;

        if (_states.TryGetValue(decision, out IMonsterState nextState))
        {
            if (nextState != _currentState)
            {
                _currentType = decision;
                _stateEnterTime = Time.time;
            }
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
