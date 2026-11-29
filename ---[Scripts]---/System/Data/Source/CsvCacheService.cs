using System;
using System.IO;
using UnityEngine;

/*
 * 마스터 데이터 CSV의 로컬 캐시를 관리합니다.
 */
public sealed class CsvCacheService
{
    const string CacheDirectoryName = "DataCache";

    /// <summary>
    /// CSV 캐시가 저장되는 디렉터리 경로입니다.
    /// </summary>
    string CacheDirectoryPath
    {
        get
        {
            return Path.Combine(Application.persistentDataPath, CacheDirectoryName);
        }
    }

    /// <summary>
    /// 데이터 식별자에 해당하는 캐시 파일 경로를 반환합니다.
    /// </summary>
    string GetCachePath(string dataNumber)
    {
        return Path.Combine(CacheDirectoryPath, dataNumber + ".csv");
    }

    /// <summary>
    /// CSV 데이터를 로컬 캐시에 저장합니다.
    /// </summary>
    public bool Save(string dataNumber, string data)
    {
        if (string.IsNullOrEmpty(dataNumber) || string.IsNullOrEmpty(data))
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(CacheDirectoryPath);
            File.WriteAllText(GetCachePath(dataNumber), data);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[CsvCacheService] {dataNumber} 캐시 저장 실패: {exception}");

            return false;
        }
    }

    /// <summary>
    /// 로컬 캐시에서 CSV 데이터를 읽습니다.
    /// </summary>
    public string Load(string dataNumber)
    {
        if (string.IsNullOrEmpty(dataNumber)) return null;

        string path = GetCachePath(dataNumber);

        if (File.Exists(path) == false) return null;

        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[CsvCacheService] {dataNumber} 캐시 읽기 실패: {exception}");

            return null;
        }
    }

    /// <summary>
    /// 지정된 데이터의 캐시 파일이 존재하는지 확인합니다.
    /// </summary>
    public bool Exists(string dataNumber)
    {
        if (string.IsNullOrEmpty(dataNumber)) return false;

        return File.Exists(GetCachePath(dataNumber));
    }

    /// <summary>
    /// 모든 CSV 캐시를 삭제합니다.
    /// </summary>
    public void Clear()
    {
        try
        {
            if (Directory.Exists(CacheDirectoryPath))
            {
                Directory.Delete(CacheDirectoryPath, true);
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[CsvCacheService] 캐시 삭제 실패: {exception}");
        }
    }
}