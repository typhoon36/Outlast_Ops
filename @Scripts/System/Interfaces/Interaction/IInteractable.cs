using UnityEngine;

/// <summary>
///  상호작용 가능한 객체를 나타내는 인터페이스. 구현체는 Interact 호출을 통해 정의된 상호작용 동작을 제공한다.
/// </summary>
/// <remarks>게임, UI 또는 도메인 모델 등에서 사용한다.
/// 상호작용의 구체적 동작(상태 변경, 이벤트 발생 등)은 구현에 따라 달라지며, 
/// 비동기 처리나 스레드 안전성이 필요할 경우 구현에서 명확히 문서화해야 한다.
/// </remarks>

public interface IInteractable
{
    void Interact(GameObject interactor);
}