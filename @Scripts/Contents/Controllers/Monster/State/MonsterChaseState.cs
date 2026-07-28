

/*
 * 몬스터 추적 상태
 * - 몬스터가 목표를 추적하는 상태
 * - 목표 위치로 이동하여 추적
 */

public sealed class MonsterChaseState : IMonsterState
{
     readonly MonsterMemory _memory;

     readonly MonsterMoveAction _moveAction;

    public MonsterChaseState(MonsterMemory memory, MonsterMoveAction moveAction)
    {
        _memory = memory;
        _moveAction = moveAction;
    }

    public void Enter()
    {
    }

    public void Tick()
    {
        if (!_memory.HasTarget) return;

        // 목표 위치로 이동
        _moveAction.MoveTo(_memory.CurrentTarget.position);
    }

    public void Exit()
    {
    }
}