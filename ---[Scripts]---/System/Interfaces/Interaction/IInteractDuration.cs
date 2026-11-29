/// <summary>
/// IInteractable 중에서 즉시 처리되지 않고 일정 시간 완료되는 대상.
/// 시체 루팅, 컨테이너 수색 등에 사용. 구현하지 않으면 기존처럼 즉시 상호작용으로 처리됨.
/// </summary>

public interface IInteractDuration
{
    float InteractDuration { get; }
}