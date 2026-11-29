using System;


/*
 * File : RaidSession.cs
 * Desc : 한 번의 레이드 상태를 담는 일반 클래스(GameManager.Raid가 소유).
 * 상태 변화는 StateChanged로 알리며, "레이드 시작 시 초기화" 같은 로직은 구독자가 맡는다.
 */
public class RaidSession
{
    public const float DEFAULT_TIME_LIMIT_SEC = 1200f;

    public RaidState State { get; private set; } = RaidState.None;
    public RaidMode Mode { get; private set; } = RaidMode.Pmc;
    public float TimeLimitSec { get; private set; } = DEFAULT_TIME_LIMIT_SEC;
    public RaidRecord Record { get; }

    public bool IsInRaid => State == RaidState.InRaid;

    // 상태가 바뀔 때마다(시작/탈출/사망/MIA/포기) 새 상태와 함께 발행.
    public event Action<RaidState> StateChanged;

    public RaidSession()
    {
        Record = new RaidRecord(() => IsInRaid);
    }

    public void Begin(RaidMode mode)
    {
        Mode = mode;
        TimeLimitSec = DEFAULT_TIME_LIMIT_SEC;
        Record.Reset();
        SetState(RaidState.InRaid);
    }

    /// <summary>
    /// 배치 로딩 시간을 레이드 시간에서 제외하기 위해, 맵 씬이 실제로 시작된 시점에 호출한다.
    /// 레이드 중이 아니면(에디터에서 맵 씬 직접 실행 등) 아무것도 하지 않는다.
    /// </summary>
    public void RestartClock()
    {
        if (!IsInRaid) return;
        Record.RestartClock();
    }

    public void SetState(RaidState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }
}