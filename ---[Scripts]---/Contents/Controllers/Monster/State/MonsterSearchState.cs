using UnityEngine;

/*
 * 몬스터 탐색 상태: 마지막으로 본/들은 위치로 가서 잠시 머문 뒤 배회로 복귀
 */
public sealed class MonsterSearchState : IMonsterState
{
    readonly MonsterContext _context;
    readonly MonsterMemory _memory;
    readonly MonsterMoveAction _moveAction;

    const float ArriveDistance = 1f;
    const float LingerSec = 4f;     // 도착 후 머무는 시간
    const float MaxSearchSec = 20f; // 도달 불가 지점 대비 상한

    float _enterTime;
    float _arriveTime;

    public MonsterSearchState(MonsterContext context, MonsterMemory memory, MonsterMoveAction moveAction)
    {
        _context = context;
        _memory = memory;
        _moveAction = moveAction;
    }

    public void Enter()
    {
        _context.Voice.OnLostTarget();
        _enterTime = Time.time;
        _arriveTime = 0f;
    }

    public void Tick()
    {
        if (!_memory.HasLastKnownPosition) return;

        _moveAction.MoveTo(_memory.LastKnownPosition);

        var agent = _context.Agent;
        bool arrived = !agent.pathPending && agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, ArriveDistance);
        if (arrived && _arriveTime <= 0f) _arriveTime = Time.time;

        bool lingered = _arriveTime > 0f && Time.time - _arriveTime >= LingerSec;
        if (lingered || Time.time - _enterTime >= MaxSearchSec)
            _memory.ForgetLastKnownPosition();
    }

    public void Exit() { }
}
