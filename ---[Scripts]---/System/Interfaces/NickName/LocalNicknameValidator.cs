using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/*
 * 로컬(오프라인) 닉네임 검증
 *
 * 현재 SaveManager는 단일 세이브 슬롯(고정 경로 파일 1개)만 다루므로,
 * "저장된 닉네임과 비교"는 사실상 자기 자신과의 비교밖에 안 된다.
 * 그래도 UX상 4단계 상태(빈값/짧음/중복/사용가능)는 여기서 그대로 재현하고,
 * 실질적인 다중 유저 중복검사는 ServerNicknameValidator가 맡는다.
 */
namespace Scripts.Contents
{
    public class LocalNicknameValidator : INicknameValidator
    {
        const int MinLength = 2;

        // 기존 Define.NameRegex(^[0-9a-zA-Z가-힣]{2,9}$)와 별개로,
        // 여기서는 "짧음" 상태를 세분화해서 보여주기 위해 길이만 직접 체크한다.
        static readonly Regex AllowedCharsRegex = new Regex(@"^[0-9a-zA-Z가-힣]*$");

        static readonly HashSet<string> ReservedNicknames = new HashSet<string>
        {
            "admin", "administrator", "관리자", "GM", "system", "운영자",
        };

        public void Check(string nickname, Action<NicknameCheckResult> onResult)
        {
            if (string.IsNullOrEmpty(nickname))
            {
                onResult(NicknameCheckResult.Empty);
                return;
            }

            if (AllowedCharsRegex.IsMatch(nickname) == false)
            {
                // 허용되지 않는 특수문자 등도 일단 "짧음"과 동일한 실패 취급으로 표시.
                // (닉네임 검증 상태값이 4개뿐이라 별도 케이스를 늘리지 않음)
                onResult(NicknameCheckResult.TooShort);
                return;
            }

            if (nickname.Length < MinLength)
            {
                onResult(NicknameCheckResult.TooShort);
                return;
            }

            if (IsDuplicateLocally(nickname))
            {
                onResult(NicknameCheckResult.Duplicate);
                return;
            }

            onResult(NicknameCheckResult.Available);
        }

        bool IsDuplicateLocally(string nickname)
        {
            if (ReservedNicknames.Contains(nickname))
                return true;

            // 단일 세이브 슬롯 구조라 현재 저장된 이름 하나만 대비 확인.
            // (멀티 슬롯/서버 붙을 때 이 부분을 실제 목록 순회로 확장)
            foreach (string existing in Managers.Game.GetAllSavedNicknames())
            {
                if (string.Equals(existing, nickname, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
    }
}