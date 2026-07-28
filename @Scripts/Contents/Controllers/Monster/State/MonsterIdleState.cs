

/*
 *  몬스터 Idle 상태
 *  - 몬스터가 아무 행동도 하지 않고 대기하는 상태
 *  - Enter: 몬스터 이동을 멈춤
 *  
 */

public sealed class MonsterIdleState : IMonsterState
{
     readonly MonsterMoveAction _moveAction;

    public MonsterIdleState(MonsterMoveAction moveAction)
    {
        _moveAction = moveAction;
    }

    public void Enter()
    {
        _moveAction.Stop();
    }

    public void Tick()
    {
    }

    public void Exit()
    {
    }
}