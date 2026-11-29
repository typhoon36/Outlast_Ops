using UnityEngine;

/*
 * 몬스터 공격 상태 (근접 좀비 / 폭발 좀비)
 * 실제 공격 동작은 MonsterController 서브클래스(Zombie/Exploder)의 AttackTick이 담당한다.
 */
public sealed class MonsterAttackState : IMonsterState
{
    readonly MonsterContext _context;
    readonly MonsterMemory _memory;
    readonly MonsterMoveAction _moveAction;

    float _nextAttackTime;

    public MonsterAttackState(MonsterContext context, MonsterMemory memory, MonsterMoveAction moveAction)
    {
        _context = context;
        _memory = memory;
        _moveAction = moveAction;
    }

    public void Enter()
    {
        _moveAction.Stop();

        // 공격 전에 소리로 먼저 알린다 (쿨다운이 있어 Chase 진입 때와 중복 재생되지 않음)
        _context.Voice.OnSpotted();

        // 반응 시간: 인지한 시점부터 일정 시간이 지나야 첫 공격/점화를 한다.
        // 이미 오래 추적하다 도달한 경우엔 남은 시간만 기다린다.
        var monster = _context.Monster;
        float reaction = Random.Range(monster.ReactionDelayMin, monster.ReactionDelayMax);
        float alreadyElapsed = Time.time - _memory.TargetAcquiredTime;
        _nextAttackTime = Time.time + Mathf.Max(0f, reaction - alreadyElapsed);

        monster.AttackReset();
    }

    public void Tick()
    {
        if (!_memory.HasTarget) return;

        Vector3 dir = _memory.CurrentTarget.position - _context.Transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude > 0.001f)
        {
            _context.Transform.rotation = Quaternion.Slerp(_context.Transform.rotation, Quaternion.LookRotation(dir), 0.2f);
        }

        _context.Monster.AttackTick(ref _nextAttackTime);
    }

    public void Exit() { _context.Monster.AttackReset(); }
}