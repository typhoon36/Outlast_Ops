using UnityEngine;
using UnityEngine.AI;

/*
 * 몬스터 이동 액션
 */
public sealed class MonsterMoveAction
{
    readonly MonsterContext _context;

    public MonsterMoveAction(MonsterContext context)
    {
        _context = context;
    }

    /// <summary> 사망/파괴 후 호출돼도 에러가 나지 않도록 Agent 상태를 먼저 확인</summary>
    static bool Usable(NavMeshAgent agent) => agent != null && agent.enabled && agent.isOnNavMesh;

    public void MoveTo(Vector3 position, float speedRatio = 1f)
    {
        NavMeshAgent agent = _context.Agent;
        if (!Usable(agent)) return;

        agent.speed = _context.Monster.BaseSpeed * speedRatio;
        agent.isStopped = false;
        agent.SetDestination(position);
    }

    public void Stop()
    {
        NavMeshAgent agent = _context.Agent;
        if (Usable(agent)) agent.isStopped = true;
    }
}
