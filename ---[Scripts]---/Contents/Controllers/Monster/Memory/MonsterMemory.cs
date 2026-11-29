using UnityEngine;


/*
 *   몬스터가 플레이어를 본 마지막 위치와 시간, 타겟을 기억
 */
public sealed class MonsterMemory
{
    public Transform CurrentTarget { get; set; }

    public Vector3 LastKnownPosition { get; set; }

    public float LastSeenTime { get; set; } = -999f;

    // 교전 시작(타겟을 인지한) 시각. 반응 지연과 명중률 상승 곡선의 기준.
    // 타겟을 놓친 뒤 ReacquireResetSec 이상 지나서 다시 발견하면 새 교전으로 본다.
    public float TargetAcquiredTime { get; private set; } = -999f;
    const float ReacquireResetSec = 3f;

    public bool HasTarget => CurrentTarget != null;

    public bool HasLastKnownPosition { get; set; }

    public float DamagedMemorySec { get; set; } = 2.5f;
    float _lastDamagedTime = -999f;
    public bool WasRecentlyDamaged => Time.time - _lastDamagedTime < DamagedMemorySec;

    public bool IsProvoked { get; private set; }

    public void NotifyDamaged()
    {
        _lastDamagedTime = Time.time;
        IsProvoked = true;
    }

    /// <summary>
    /// 플레이어를 본 이후 일정 시간 동안만 기억하도록 설정 
    /// </summary>
    /// <param name="perception"></param>
    public void UpdateFromPerception(MonsterPerception perception)
    {
        if (perception.HasVisibleTarget)
        {
            if (CurrentTarget == null && Time.time - LastSeenTime > ReacquireResetSec)
                TargetAcquiredTime = Time.time;

            CurrentTarget = perception.VisibleTarget;

            LastKnownPosition = CurrentTarget.position;

            LastSeenTime = Time.time;

            HasLastKnownPosition = true;

            return;
        }

        CurrentTarget = null;

        if (perception.HeardNoisePosition.HasValue)
        {
            LastKnownPosition = perception.HeardNoisePosition.Value;
            HasLastKnownPosition = true;
        }

    }

    public void SetTarget(Transform target)
    {
        if (CurrentTarget == null && Time.time - LastSeenTime > ReacquireResetSec)
            TargetAcquiredTime = Time.time;

        CurrentTarget = target;
        LastKnownPosition = target.position;
        LastSeenTime = Time.time;
        HasLastKnownPosition = true;
    }

    // 수색을 마쳤을 때 마지막 위치 기억을 버린다 (Search -> Patrol 복귀)
    public void ForgetLastKnownPosition() { HasLastKnownPosition = false; }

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
        LastSeenTime = -999f;
    }

    // 동료가 맞았다는 소식을 "대략적인 위치"로만 받는다. 타겟을 직접 보고 있으면 무시.
    public void AlertToPosition(Vector3 position, float errorRadius)
    {
        if (HasTarget) return;

        Vector2 offset = Random.insideUnitCircle * errorRadius;
        LastKnownPosition = position + new Vector3(offset.x, 0f, offset.y);
        HasLastKnownPosition = true;
    }
}
