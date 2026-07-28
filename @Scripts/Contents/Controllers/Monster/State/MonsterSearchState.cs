

/*
 * 몬스터 탐색 상태
 * - 몬스터가 마지막으로 알고 있는 위치를 향해 이동
 * - 몬스터가 마지막으로 알고 있는 위치에 도달하면, 플레이어를 찾지 못한 경우 Idle 상태로 전환
 * - Tick(): 마지막으로 알고 있는 위치로 이동
 * - Exit(): 이동을 멈춤
 */
public sealed class MonsterSearchState : IMonsterState
{
     readonly MonsterMemory _memory;

     readonly MonsterMoveAction _moveAction;

    public MonsterSearchState(MonsterMemory memory, MonsterMoveAction moveAction)
    {
        _memory = memory;
        _moveAction = moveAction;
    }

    public void Enter()
    {
    }

    public void Tick()
    {
        if (!_memory.HasLastKnownPosition) return;

        
        _moveAction.MoveTo(_memory.LastKnownPosition);
    }

    public void Exit()
    {
    }
}