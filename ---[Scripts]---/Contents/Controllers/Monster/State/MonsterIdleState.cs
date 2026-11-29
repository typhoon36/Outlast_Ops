/*
 *  몬스터 Idle 상태
 */

public sealed class MonsterIdleState : IMonsterState
{
    readonly MonsterContext _context;
    readonly MonsterMoveAction _moveAction;

    public MonsterIdleState(MonsterContext context, MonsterMoveAction moveAction)
    {
        _context = context;
        _moveAction = moveAction;
    }

    public void Enter()
    {
        _moveAction.Stop();
    }

    public void Tick() { _context.Voice.TickAmbient(); }

    public void Exit() { }
}