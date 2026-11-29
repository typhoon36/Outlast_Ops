using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// StreamingAssets 아래의 CSV 파일을 읽는 데이터 소스입니다.
/// 네트워크 없이 마스터 데이터를 테스트할 때 사용합니다.
/// </summary>
public sealed class LocalCsvDataSource : IDataTableSource
{
    readonly string _directory;

    public LocalCsvDataSource(string directory = null)
    {
        _directory = directory ?? Path.Combine(Application.streamingAssetsPath, "Tables");
    }

    public IEnumerator Request(
        string dataNumber,
        int timeoutSeconds,
        Action<bool, string, string> onComplete)
    {
        string path = Path.Combine(_directory, dataNumber + ".csv");

        if (File.Exists(path) == false)
        {
            onComplete?.Invoke(false, null, $"파일이 없습니다: {path}");
            yield break;
        }

        string csv;

        try
        {
            csv = File.ReadAllText(path);
        }
        catch (Exception exception)
        {
            onComplete?.Invoke(false, null, exception.Message);
            yield break;
        }

        onComplete?.Invoke(true, csv, null);
    }
}