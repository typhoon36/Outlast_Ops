using UnityEngine;

/*
 * [커맨드 패턴 / Command Pattern]
 *
 * 기존 IInteractOptions는 InteractOptionData(Label, Action<GameObject> Execute)로
 * 옵션을 표현했다. 이건 "요청을 객체로 캡슐화한다"는 커맨드 패턴의 핵심은 이미 어느 정도
 * 만족하지만(델리게이트 자체가 실행 가능 객체), 아래 두 가지가 안 된다.
 *
 *   1) 실행 가능 여부(CanExecute)를 명령 스스로 판단하지 못한다
 *      -> LockedDoor.GetInteractOptions()처럼 호출부가 매번 if로 필터링해야 함.
 *   2) 명령 자체가 상태/로그를 갖지 못한다
 *      -> "마지막으로 어떤 상호작용을 했는지" 기록하거나, 나중에 실행 취소/재실행,
 *         레이드 행동 로그를 붙이고 싶어도 Action 델리게이트만으로는 확장이 어렵다.
 *
 * IInteractionCommand는 이 둘을 명시적인 객체로 승격시킨다. 기존 InteractOptionData는
 * 그대로 두고(하위 호환), 이 인터페이스를 감싸는 생성자만 하나 추가해서 두 방식이
 * 공존하도록 했다 - 기존에 Action을 넘기던 다른 IInteractOptions 구현체들은 전혀
 * 수정할 필요가 없다.
 */
public interface IInteractionCommand
{
    string Label { get; }

    bool CanExecute(GameObject interactor);

    void Execute(GameObject interactor);
}
