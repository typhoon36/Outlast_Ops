using System;
using System.Collections.Generic;
using UnityEngine;

// 저장/불러오기와 딕셔너리 직렬화 헬퍼
public partial class GameManager
{
    readonly SaveManager _saveManager = new SaveManager();

    public void InitSaveManager() { _saveManager.Init(); }

    public bool IsSaveLoad() { return _saveManager.HasSaveFile; }

    /// <summary>
    /// 모든 저장된 닉네임을 가져옵니다.
    /// </summary>
    public IEnumerable<string> GetAllSavedNicknames()
    {
        if (_saveManager.TryPeekSavedName(out string savedName))
            yield return savedName;
    }

    /// <summary>
    /// 저장 직전에 런타임 상태를 GameData에 반영합니다.
    /// SaveGame과 SaveGameCoroutine이 공통으로 사용합니다.
    /// </summary>
    void PrepareSaveSnapshot()
    {
        GameStateSnapshotBuilder.Apply(this);
    }

    /// <summary> 게임 저장 </summary>
    public SaveLoadResult SaveGame()
    {
        PrepareSaveSnapshot();

        SaveLoadResult result = _saveManager.Save(_gameData);

        if (result != SaveLoadResult.Success)
            Debug.LogError($"[GameManager] 저장 실패: {result}");

        return result;
    }

    public System.Collections.IEnumerator SaveGameCoroutine(Action<SaveLoadResult> onComplete)
    {
        PrepareSaveSnapshot();

        yield return _saveManager.SaveAsync(_gameData, onComplete);
    }

    public SaveLoadResult LoadGame()
    {
        SaveLoadResult result = _saveManager.Load(out GameData data);

        if (result != SaveLoadResult.Success && result != SaveLoadResult.RestoredFromBackup)
            return result;

        // List -> Dictionary 복원, 인벤토리 복원
        GameStateRestorer.RestoreCollections(this, data);
        GameStateRestorer.RestoreInventoryItems(Inventory, data);
        GameStateRestorer.RestoreQuickSlots(data);   // 인벤토리 복원 뒤에 퀵슬롯을 실제 아이템에 다시 연결

        // 로드된 데이터로 교체
        SaveData = data;
        Inventory?.Dispose();

        GameStateRestorer.RelinkStaticData(data);
        CreateDataBoundServices();
        BindSaveBoundServices(replaceExisting: true);

        Quests.Refresh();

        if (_gameData.BodyParts.IsNull() == true || _gameData.BodyParts.Count == 0)
        {
            Health.InitBodyParts();
        }

        // 혹시 세이브가 손상되었다면 복구
        if (result == SaveLoadResult.RestoredFromBackup)
            Debug.LogWarning("[GameManager] 메인 세이브가 손상되어 백업에서 복구했습니다.");

        _isSaveLoaded = true;
        return result;
    }

    #region Save Dictionary
    public static List<DataDictionary<TKey, TValue>> ToDictionary<TKey, TValue>(Dictionary<TKey, TValue> dicData)
    {
        List<DataDictionary<TKey, TValue>> dataList = new List<DataDictionary<TKey, TValue>>();

        if (dicData.IsNull() == true) return dataList;

        foreach (KeyValuePair<TKey, TValue> pair in dicData)
        {
            if (pair.Value.IsNull() == true) continue;

            dataList.Add(new DataDictionary<TKey, TValue> { Key = pair.Key, Value = pair.Value });
        }

        return dataList;
    }

    public static Dictionary<TKey, TValue> FromDictionary<TKey, TValue>(List<DataDictionary<TKey, TValue>> dataList)
    {
        Dictionary<TKey, TValue> returnDictionary = new Dictionary<TKey, TValue>();

        if (dataList.IsNull() == true) return returnDictionary;

        foreach (DataDictionary<TKey, TValue> item in dataList)
        {
            if (item == null) continue;

            returnDictionary[item.Key] = item.Value;
        }

        return returnDictionary;
    }
    #endregion
}