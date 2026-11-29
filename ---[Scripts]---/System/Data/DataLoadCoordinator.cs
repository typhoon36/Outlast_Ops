using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 마스터 데이터 시트의 전체 로드 흐름을 관리합니다.
/// 네트워크 요청, 재시도, 캐시 복구, 진행률 집계를 담당합니다.
/// </summary>
public sealed class DataLoadCoordinator
{
    readonly IDataTableSource _dataSource;
    readonly CsvCacheService _cacheService;

    int _maxAttempts = 2;
    int _timeoutSeconds = 12;
    float _baseBackoffSeconds = 1.0f;

    /// <summary>
    /// 데이터 로드에 필요한 외부 서비스를 주입합니다.
    /// </summary>
    public DataLoadCoordinator(IDataTableSource dataSource, CsvCacheService cacheService)
    {
        _dataSource = dataSource;
        _cacheService = cacheService;
    }

    /// <summary>
    /// 데이터 로드 설정을 적용합니다.
    /// </summary>
    public void Configure(
        int maxAttempts,
        int timeoutSeconds,
        float baseBackoffSeconds)
    {
        _maxAttempts = Mathf.Max(1, maxAttempts);
        _timeoutSeconds = Mathf.Max(1, timeoutSeconds);
        _baseBackoffSeconds = Mathf.Max(0f, baseBackoffSeconds);
    }

    /// <summary>
    /// 모든 시트를 로드합니다.
    /// </summary>
    public IEnumerator LoadAll(IList<string> sheetIds, Action<string, string> onDataLoaded,
    Action<List<string>> onComplete, float overallTimeoutSeconds = 0f, Action<float> onProgress = null)
    {
        List<string> failedSheets = new List<string>();
        HashSet<string> completedSheets = new HashSet<string>();

        if (sheetIds == null || sheetIds.Count == 0)
        {
            onProgress?.Invoke(1f);
            onComplete?.Invoke(failedSheets);
            yield break;
        }

        float startTime = Time.realtimeSinceStartup;

        for (int i = 0; i < sheetIds.Count; i++)
        {
            if (overallTimeoutSeconds > 0f &&
                Time.realtimeSinceStartup - startTime >=
                overallTimeoutSeconds)
            {
                for (int j = i; j < sheetIds.Count; j++)
                {
                    if (failedSheets.Contains(sheetIds[j]) == false)
                        failedSheets.Add(sheetIds[j]);
                }

                Debug.LogWarning(
                    $"[DataLoadCoordinator] 전체 타임아웃 발생: " +
                    $"{overallTimeoutSeconds}초");

                break;
            }

            // Unity가 RequestOne 내부의 중첩 코루틴까지 실행합니다.
            yield return RequestOne(
                sheetIds[i],
                failedSheets,
                completedSheets,
                onDataLoaded);

            onProgress?.Invoke(
                (float)completedSheets.Count / sheetIds.Count);
        }

        if (failedSheets.Count > 0)
        {
            Debug.LogWarning(
                $"[DataLoadCoordinator] 로드 실패 시트: " +
                $"{string.Join(", ", failedSheets)}");
        }

        onProgress?.Invoke(1f);
        onComplete?.Invoke(failedSheets);
    }

    /// <summary>
    /// 개별 시트를 요청하고 파싱 대상으로 전달합니다.
    /// </summary>
    IEnumerator RequestOne(
        string dataNumber,
        List<string> failedSheets,
        HashSet<string> completedSheets,
        Action<string, string> onDataLoaded)
    {
        string data = null;
        bool succeeded = false;

        for (int attempt = 1;
             attempt <= _maxAttempts;
             attempt++)
        {
            bool requestSucceeded = false;
            string requestData = null;
            string requestError = null;

            yield return _dataSource.Request(
                dataNumber,
                _timeoutSeconds,
                (success, responseData, errorMessage) =>
                {
                    requestSucceeded = success;
                    requestData = responseData;
                    requestError = errorMessage;
                });

            if (requestSucceeded)
            {
                data = requestData;
                _cacheService.Save(dataNumber, data);
                succeeded = true;
                break;
            }

            Debug.LogWarning(
                $"[DataLoadCoordinator] {dataNumber} 요청 실패 " +
                $"({requestError}) - " +
                $"시도 {attempt}/{_maxAttempts}");

            if (attempt < _maxAttempts)
            {
                yield return new WaitForSeconds(
                    _baseBackoffSeconds *
                    Mathf.Pow(2, attempt - 1));
            }
        }

        if (succeeded == false)
        {
            Debug.LogWarning(
                $"[DataLoadCoordinator] {dataNumber} 요청 실패 - " +
                "로컬 캐시 확인");

            data = _cacheService.Load(dataNumber);

            if (data == null)
            {
                failedSheets.Add(dataNumber);
                completedSheets.Add(dataNumber);

                Debug.LogError(
                    $"[DataLoadCoordinator] {dataNumber}: " +
                    "캐시도 존재하지 않습니다.");

                yield break;
            }
        }

        try
        {
            onDataLoaded?.Invoke(dataNumber, data);
            completedSheets.Add(dataNumber);
        }
        catch (Exception exception)
        {
            failedSheets.Add(dataNumber);
            completedSheets.Add(dataNumber);

            Debug.LogError(
                $"[DataLoadCoordinator] {dataNumber} 처리 실패: " +
                $"{exception}");
        }
    }
}