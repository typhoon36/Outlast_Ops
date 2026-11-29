using System;
using System.Collections;

/*
 * 마스터 데이터 테이블(CSV)을 어디에서 가져올지 추상화합니다.
 * Google Sheets, 로컬 파일, 테스트용 가짜 데이터 등으로 교체할 수 있습니다.
 * 재시도와 캐시 처리는 호출자(DataLoadCoordinator)가 담당합니다.
 */
public interface IDataTableSource
{
    /// <summary>
    /// 지정된 테이블의 CSV를 한 번 요청합니다.
    /// </summary>
    /// <param name="dataNumber">테이블 식별자입니다. Google Sheets에서는 GID입니다.</param>
    /// <param name="timeoutSeconds">요청 타임아웃 초입니다.</param>
    /// <param name="onComplete">
    /// 요청 완료 콜백입니다.
    /// success, csvData, errorMessage 순서로 전달됩니다.
    /// </param>
    IEnumerator Request(string dataNumber, int timeoutSeconds, Action<bool, string, string> onComplete);
}