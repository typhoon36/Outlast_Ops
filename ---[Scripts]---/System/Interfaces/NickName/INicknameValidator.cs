using System;

/*
 * 닉네임 검증 결과/인터페이스
 *
 * - 지금은 LocalNicknameValidator(단일 세이브 슬롯 기준)로 동작.
 *   UI(UI_NicknameField)나 CharacterCustom 쪽은 인터페이스만 보고 있어서
 *   구현체 교체 시 다른 코드를 건드릴 필요가 없다.
 */
namespace Scripts.Contents
{
    public enum NicknameCheckResult
    {
        Empty,      // 입력 없음 (placeholder만 표시)
        TooShort,   // 최소 길이 미달
        Duplicate,  // 이미 사용 중
        Available,  // 사용 가능
    }

    public interface INicknameValidator
    {
        // 서버 검증을 흉내낼 수 있도록 비동기(콜백) 시그니처로 통일.
        // 로컬 구현체는 즉시 콜백을 호출하고, 서버 구현체는 응답이 온 뒤 호출하면 된다.
        void Check(string nickname, Action<NicknameCheckResult> onResult);
    }
}