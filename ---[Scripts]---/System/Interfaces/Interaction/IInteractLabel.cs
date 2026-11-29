/// <summary>
/// 조준점(crosshair)이 대상에 정확히 맞았을 때(포커스 상태) 표시할 프롬프트 텍스트.
/// 스크린샷처럼 위쪽엔 동작 동사("확인", "검색"), 그 아래엔 대상 이름("시체" 등)을
/// 별도 줄로 표시하는 2줄 구조를 지원한다.
///
/// InteractionTargetName은 없으면(빈 문자열/null) 둘째 줄을 그리지 않는다 - 상자/문처럼
/// 굳이 대상 이름을 따로 보여줄 필요 없는 경우 비워두면 기존처럼 한 줄만 표시됨.
///
/// 구현하지 않으면 UI_PlayScene이 기본 문구("상호작용")를 사용한다.
/// IInteractOptions를 함께 구현한 경우, 이 라벨은 사용되지 않고 각 옵션의 Label이 대신 표시된다
/// (단, 거리 기반 전환으로 "근거리 단일" 상태일 때는 옵션의 첫 번째 라벨이 이 자리를 대신 씀).
/// </summary>
public interface IInteractLabel
{
    string InteractionVerb { get; }       // 스크린샷의 "확인", "검색" 같은 동작 동사 (필수)
    string InteractionTargetName { get; } // 스크린샷의 "시체" 같은 대상 이름 (선택, 없으면 null/빈문자열)
}
