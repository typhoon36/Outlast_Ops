using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 시트 목록, 로드 상태, 로드 설정, 전체 로드, 시트별 Loader 분배.
public partial class DataManager
{
    /// <summary>
    /// 로드해야 할 시트 전체 목록입니다.
    /// </summary>
    static readonly string[] AllSheetIds = new string[]
        {
            Define.StartNumber,
            Define.LevelNumber,
            Define.SkillNumber,
            Define.UseItemNumber,
            Define.WeaponItemNumber,
            Define.ArmorItemNumber,
            Define.AmmoItemNumber,
            Define.MagazineNumber,
            Define.DropItemNumber,
            Define.MonsterNumber,
            Define.ShopNumber,
            Define.JunkItemNumber,
            Define.KeyItemNumber,
            Define.MapNumber,
            Define.QuestNumber,
            Define.QuestTargetNumber,
            Define.QuestRewardNumber,
            Define.QuestDialogueNumber,
        };

    /// <summary>
    /// 전체 데이터 로드가 완료되었는지 나타냅니다.
    /// </summary>
    public bool IsLoaded { get; private set; }

    /// <summary>
    /// 현재 데이터 로드가 진행 중인지 나타냅니다.
    /// </summary>
    public bool IsLoading { get; private set; }

    /// <summary>
    /// 마지막 데이터 로드에서 실패한 시트가 있는지 나타냅니다.
    /// </summary>
    public bool HasLoadFailures { get; private set; }

    /// <summary>
    /// 데이터 로드 설정을 적용합니다.
    /// </summary>
    /// <param name="maxAttempts">최대 재시도 횟수입니다.</param>
    /// <param name="timeoutSeconds">개별 요청 제한 시간입니다.</param>
    /// <param name="baseBackoffSeconds">재시도 대기 시간입니다.</param>
    public void ConfigureLoad(int maxAttempts, int timeoutSeconds, float baseBackoffSeconds)
    {
        _dataLoadCoordinator.Configure(
            Mathf.Max(1, maxAttempts),
            Mathf.Max(1, timeoutSeconds),
            Mathf.Max(0f, baseBackoffSeconds));
    }

    /// <summary>
    /// 전체 마스터 데이터를 로드합니다.
    /// </summary>
    /// <param name="onComplete">로드 완료 콜백입니다.</param>
    /// <param name="overallTimeoutSeconds">전체 제한 시간입니다.</param>
    /// <param name="onProgress">진행률 콜백입니다.</param>
    public IEnumerator LoadAll(
        System.Action<List<string>> onComplete,
        float overallTimeoutSeconds = 0f,
        System.Action<float> onProgress = null)
    {
        if (IsLoading)
        {
            Debug.LogWarning("[DataManager] 이미 데이터 로드가 진행 중입니다.");

            yield break;
        }

        IsLoading = true;
        IsLoaded = false;
        HasLoadFailures = false;
        isData = false;

        List<string> failedSheets = null;

        yield return _dataLoadCoordinator.LoadAll(
            AllSheetIds,
            ParseSheet,
            result => failedSheets = result,
            overallTimeoutSeconds,
            onProgress);

        _questDataLinker.Link(
            Quest,
            QuestTargetsByQuest,
            QuestRewardsByQuest,
            QuestDialoguesByQuest);

        _shopDataSynchronizer.Synchronize(
            Shop,
            Traders);

        SynchronizeTraderQuests();

        HasLoadFailures = failedSheets != null && failedSheets.Count > 0;

        IsLoaded = true;
        IsLoading = false;

        isData = HasLoadFailures == false;

        if (HasLoadFailures)
        {
            Debug.LogWarning(
                "[DataManager] 로드 실패한 시트: " +
                $"{string.Join(", ", failedSheets)}");
        }

        onComplete?.Invoke(failedSheets ?? new List<string>());
    }

    /// <summary>
    /// 모든 시트가 로컬 캐시(DataCache)에 있으면 네트워크 없이 로드합니다.
    /// 하나라도 캐시가 없거나 파싱에 실패하면 상태를 초기화하고 false를 반환합니다.
    /// (에디터에서 씬을 직접 Play할 때의 대기 시간을 줄이는 용도)
    /// </summary>
    public bool TryLoadAllFromCache()
    {
        if (IsLoading)
            return false;

        foreach (string sheetId in AllSheetIds)
        {
            if (_csvCacheService.Exists(sheetId) == false)
                return false;
        }

        IsLoading = true;
        IsLoaded = false;
        HasLoadFailures = false;
        isData = false;

        try
        {
            foreach (string sheetId in AllSheetIds)
            {
                string data = _csvCacheService.Load(sheetId);

                if (string.IsNullOrEmpty(data))
                    throw new System.Exception($"{sheetId} 캐시가 비어 있습니다.");

                ParseSheet(sheetId, data);
            }

            // LoadAll의 후처리와 동일
            _questDataLinker.Link(
                Quest,
                QuestTargetsByQuest,
                QuestRewardsByQuest,
                QuestDialoguesByQuest);

            _shopDataSynchronizer.Synchronize(
                Shop,
                Traders);

            SynchronizeTraderQuests();
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"[DataManager] 캐시 로드 실패, 네트워크로 전환합니다: {exception}");

            // 중간까지 파싱된 데이터가 남지 않도록 전체 초기화
            Init();

            return false;
        }

        IsLoaded = true;
        IsLoading = false;
        isData = true;

        return true;
    }

    /// <summary>
    /// 개별 시트 데이터를 적절한 Loader에 전달하고, 성공한 Loader의 결과를 프로퍼티에 연결합니다.
    /// </summary>
    /// <param name="dataNumber">시트 식별자입니다.</param>
    /// <param name="data">시트 CSV 데이터입니다.</param>
    void ParseSheet(string dataNumber, string data)
    {
        if (_progressionDataLoader.TryLoad(dataNumber, data))
        {
            BindProgression();
            return;
        }

        if (_itemDataLoader.TryLoad(dataNumber, data))
        {
            BindItems();
            return;
        }

        if (_monsterDataLoader.TryLoad(dataNumber, data))
        {
            BindMonsters();
            return;
        }

        if (_mapDataLoader.TryLoad(dataNumber, data))
        {
            BindMaps();
            return;
        }

        if (_shopDataLoader.TryLoad(dataNumber, data))
        {
            BindShops();
            return;
        }

        if (_questDataLoader.TryLoad(dataNumber, data))
        {
            BindQuests();
            return;
        }
    }
}
