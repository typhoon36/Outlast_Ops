using UnityEngine;


/*
 *  몬스터 메모리 
 * - 몬스터가 플레이어를 본 마지막 위치와 시간, 타겟을 기억
 * - 플레이어를 보지 못할 때, 마지막으로 본 위치를 기억하고 추적할 수 있도록 함
 * - 플레이어를 본 이후 일정 시간 동안만 기억하도록 설정 가능
 */
public sealed class MonsterMemory
{
    public Transform CurrentTarget { get;  set; }

    public Vector3 LastKnownPosition { get;  set; }

    public float LastSeenTime { get;  set; }

    public bool HasTarget => CurrentTarget != null;

    public bool HasLastKnownPosition { get;  set; }

    // 플레이어를 본 이후 일정 시간 동안만 기억하도록 설정 
    public void UpdateFromPerception(MonsterPerception perception)
    {
        if (perception.HasVisibleTarget)
        {
            CurrentTarget = perception.VisibleTarget;

            LastKnownPosition = CurrentTarget.position;

            LastSeenTime = Time.time;

            HasLastKnownPosition = true;

            return;
        }

        CurrentTarget = null;
    }

    // 타겟 제거
    public void ClearTarget()
    {
        CurrentTarget = null;
    }

    //초기화
    public void ClearMemory()
    {
        CurrentTarget = null;
        HasLastKnownPosition = false;
        LastKnownPosition = Vector3.zero;
        LastSeenTime = 0f;
    }
}