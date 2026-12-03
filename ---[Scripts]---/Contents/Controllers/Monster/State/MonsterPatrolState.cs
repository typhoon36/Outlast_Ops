using UnityEngine;
using UnityEngine.AI;

/*
 * File : MonsterPatrolState.cs
 * Desc : 몬스터 배회(Patrol) 상태.
 *        스폰 지점 주변의 무작위 지점으로 천천히 걷다가(Moving) 도착하면 두리번거린다(Looking).
 *        추적 때보다 느린 속도(PatrolSpeedRatio)로 움직인다.
 */
public sealed class MonsterPatrolState : IMonsterState
{
    readonly MonsterContext _context;
    readonly MonsterMoveAction _moveAction;

    enum Phase { Moving, Looking }
    Phase _phase;

    Vector3 _lastPoint;
    float _lookEndTime;
    float _nextLookTurnTime;

    const int MaxSampleAttempts = 12;
    const float MinPointDistance = 2.5f;
    const float ArriveDistance = 0.5f;
    const float LookMinSec = 2f;
    const float LookMaxSec = 5f;
    const float LookTurnIntervalSec = 0.8f;
    const float PatrolSpeedRatio = 0.4f; // 배회는 느리게 걷고, 추적 때 전속력

    public MonsterPatrolState(MonsterContext context, MonsterMoveAction moveAction)
    {
        _context = context;
        _moveAction = moveAction;
    }

    public void Enter()
    {
        _lastPoint = _context.Transform.position;
        MoveToNewPatrolPoint();
    }

    public void Tick()
    {
        switch (_phase)
        {
            case Phase.Moving:
                TickMoving();
                break;
            case Phase.Looking:
                TickLooking();
                break;
        }
    }

    public void Exit()
    {
        _moveAction.Stop();
    }

    void TickMoving()
    {
        _context.Voice.TickAmbient();
        NavMeshAgent agent = _context.Agent;
        if (agent.pathPending) return;

        if (agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, ArriveDistance))
        {
            EnterLookPhase();
        }
    }

    void TickLooking()
    {
        _moveAction.Stop();


        if (Time.time >= _nextLookTurnTime)
        {
            float randomYaw = Random.Range(0f, 360f);
            Quaternion targetRot = Quaternion.Euler(0f, randomYaw, 0f);
            _context.Transform.rotation = Quaternion.Slerp(_context.Transform.rotation, targetRot, 0.5f);
            _nextLookTurnTime = Time.time + LookTurnIntervalSec;
        }

        if (Time.time >= _lookEndTime)
        {
            MoveToNewPatrolPoint();
        }
    }

    void EnterLookPhase()
    {
        _phase = Phase.Looking;
        _moveAction.Stop();
        _lookEndTime = Time.time + Random.Range(LookMinSec, LookMaxSec);
        _nextLookTurnTime = Time.time;
    }

    void MoveToNewPatrolPoint()
    {
        Vector3 anchor = _context.Monster.spawnPos;
        float radius = _context.Monster.PatrolRadius;

        if (TryPickPatrolPoint(anchor, radius, out Vector3 point))
        {
            _lastPoint = point;
            _phase = Phase.Moving;
            _moveAction.MoveTo(point, PatrolSpeedRatio);
        }
        else
        {
            EnterLookPhase();
        }
    }

    // NavMesh 상에서 anchor 기준 radius 안의 유효 이동 지점을 찾는다.
    bool TryPickPatrolPoint(Vector3 anchor, float radius, out Vector3 result)
    {
        for (int attempt = 0; attempt < MaxSampleAttempts; attempt++)
        {
            Vector2 randCircle = Random.insideUnitCircle * radius;
            Vector3 candidate = anchor + new Vector3(randCircle.x, 0f, randCircle.y);

            if ((candidate - _lastPoint).sqrMagnitude < MinPointDistance * MinPointDistance)
                continue; // 직전 지점과 너무 가까움 -> 재추첨

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                continue; // 이 후보 근처엔 NavMesh 자체가 없음

            NavMeshPath path = new NavMeshPath();
            if (_context.Agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                result = hit.position;
                return true;
            }
        }

        result = anchor;
        return false;
    }
}
