using UnityEngine;

/*
 * 몬스터 이동 액션
 * - 몬스터의 이동을 제어하는 클래스
 * - NavMeshAgent를 사용하여 목표 위치로 이동
 * - 이동 중지 기능 제공
 */
public sealed class MonsterMoveAction
{
     readonly MonsterContext _context;

    public MonsterMoveAction(MonsterContext context)
    {
        _context = context;
    }


    public void MoveTo(Vector3 position)
    {
        _context.Agent.isStopped = false;

        _context.Agent.SetDestination(position);
    }


    public void Stop()
    {
        _context.Agent.isStopped = true;
    }
}