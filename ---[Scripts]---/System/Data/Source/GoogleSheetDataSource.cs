using System;
using System.Collections;
using UnityEngine.Networking;


/* 
 * Google Sheets에서 CSV 데이터를 한 번 요청합니다.
 * 재시도와 캐시 처리는 호출자가 담당합니다.
 */
public sealed class GoogleSheetDataSource : IDataTableSource
{
    const string BaseUrl = "https://docs.google.com/spreadsheets/d/1I7u1f7YLJqOOs64nFAcMCHi13i6ftMJWezchUslbjPg/export?format=csv&gid=";

    /// <summary>
    /// Google Sheets의 지정된 시트를 요청합니다.
    /// </summary>
    /// <param name="dataNumber">Google Sheets의 GID입니다.</param>
    /// <param name="timeoutSeconds">요청 타임아웃 초입니다.</param>
    /// <param name="onComplete"> 요청 완료 콜백입니다.
    /// success, csvData, errorMessage 순서로 전달됩니다.
    /// </param>
    public IEnumerator Request(string dataNumber, int timeoutSeconds, Action<bool, string, string> onComplete)
    {
        if (string.IsNullOrEmpty(dataNumber))
        {
            onComplete?.Invoke(false, null, "시트 식별자가 비어 있습니다.");

            yield break;
        }

        using (UnityWebRequest request = UnityWebRequest.Get(BaseUrl + dataNumber))
        {
#if UNITY_2020_1_OR_NEWER
            request.timeout = Math.Max(1, timeoutSeconds);
#endif

            yield return request.SendWebRequest();

            bool success;

#if UNITY_2020_1_OR_NEWER
            success = request.result == UnityWebRequest.Result.Success;
#else
            success = !(request.isNetworkError || request.isHttpError);
#endif

            if (success)
            {
                onComplete?.Invoke(true, request.downloadHandler.text, null);
            }
            else
            {
                onComplete?.Invoke(false, null, request.error);
            }
        }
    }
}