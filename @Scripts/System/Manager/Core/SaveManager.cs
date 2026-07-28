using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;


public enum SaveLoadResult
{
    Success,
    RestoredFromBackup,
    NotFound,
    Corrupted,
    IOError,
}
public class SaveManager
{
    public const int CURRENT_SAVE_VERSION = 1;

     string _savePath;
     string _backupPath;
     string _tempPath;


    public void Init()
    {
        _savePath = Path.Combine(Application.persistentDataPath, "SaveData.json");
        _backupPath = _savePath + ".bak";
        _tempPath = _savePath + ".tmp";
    }

    // Async save that performs file I/O off the main thread.
    // Usage: StartCoroutine(Managers.Game.SaveGameCoroutine(callback))
    public System.Collections.IEnumerator SaveAsync(GameData data, Action<SaveLoadResult> onComplete)
    {
        // JsonUtility 직렬화는 Unity 객체 참조를 건드릴 수 있어서 메인스레드에서 한다.
        data.saveVersion = CURRENT_SAVE_VERSION;
        string json = JsonUtility.ToJson(data, true);

        Task<SaveLoadResult> task = Task.Run(() => WriteToDisk(json));

        while (!task.IsCompleted)
            yield return null;

        if (task.Result != SaveLoadResult.Success)
            Debug.LogError($"[SaveManager] 비동기 저장 실패: {task.Result}");

        onComplete?.Invoke(task.Result);
    }

    public bool HasSaveFile => File.Exists(_savePath);

    // 동기 버전. UI 흐름상 코루틴을 쓰기 애매한 곳(예: 씬 전환 직전 마지막 저장)에서
    // 여전히 필요해서 남겨뒀지만, 실제 파일 쓰기는 SaveAsync와 같은 WriteToDisk()를
    // 공유한다 - 예전엔 이 둘이 File.Replace/폴백 로직을 거의 그대로 복붙하고
    // 있었는데, 원자적 쓰기처럼 실수하면 세이브가 통째로 날아갈 수 있는 로직을
    // 두 군데서 따로 유지하는 건 위험하다 (한쪽만 고치고 한쪽을 깜빡하기 쉬움).
    public SaveLoadResult Save(GameData data)
    {
        data.saveVersion = CURRENT_SAVE_VERSION;
        string json = JsonUtility.ToJson(data, true);

        SaveLoadResult result = WriteToDisk(json);

        if (result == SaveLoadResult.Success)
            Debug.Log($"[SaveManager] 저장 완료: {_savePath}");

        return result;
    }

    // 임시 파일에 먼저 쓰고 -> 원자적 교체(File.Replace) -> 미지원 플랫폼이면
    // 수동 copy 폴백. Save()/SaveAsync() 양쪽에서 공유하는 유일한 실제 쓰기 경로.
     SaveLoadResult WriteToDisk(string json)
    {
        try
        {
            File.WriteAllText(_tempPath, json);

            try
            {
                if (File.Exists(_savePath))
                    File.Replace(_tempPath, _savePath, _backupPath);
                else
                    File.Move(_tempPath, _savePath);
            }
            catch (PlatformNotSupportedException)
            {
                if (File.Exists(_savePath))
                    File.Copy(_savePath, _backupPath, true);
                File.Copy(_tempPath, _savePath, true);
                File.Delete(_tempPath);
            }

            return SaveLoadResult.Success;
        }
        catch (IOException ioEx)
        {
            Debug.LogError($"[SaveManager] IO 오류로 저장 실패: {ioEx}");
            return SaveLoadResult.IOError;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] 저장 실패: {e}");
            return SaveLoadResult.IOError;
        }
        finally
        {
            try
            {
                if (File.Exists(_tempPath))
                    File.Delete(_tempPath);
            }
            catch { /* 무시 */ }
        }
    }

    public SaveLoadResult Load(out GameData data)
    {
        data = null;

        if (File.Exists(_savePath) == false)
            return SaveLoadResult.NotFound;

        SaveLoadResult result = TryLoadFrom(_savePath, out data);
        if (result == SaveLoadResult.Success)
            return result;

        Debug.LogWarning($"[SaveManager] 메인 세이브 손상됨({result}) - 백업 확인");

        if (File.Exists(_backupPath))
        {
            SaveLoadResult backupResult = TryLoadFrom(_backupPath, out data);
            if (backupResult == SaveLoadResult.Success)
            {
                Debug.LogWarning("[SaveManager] 백업에서 복구 완료");
                return SaveLoadResult.RestoredFromBackup;
            }
        }

        return SaveLoadResult.Corrupted;
    }

     SaveLoadResult TryLoadFrom(string path, out GameData data)
    {
        data = null;
        try
        {
            string json = File.ReadAllText(path);
            GameData loaded = JsonUtility.FromJson<GameData>(json);

            if (loaded == null)  return SaveLoadResult.Corrupted;

            if (loaded.BodyParts == null)
                loaded.BodyParts = new Dictionary<Define.BodyPart, BodyPartHealth>();
            if (loaded.DefaultPartData == null)
                loaded.DefaultPartData = new List<DataDictionary<Define.DefaultPart, SkinnedData>>();
            if (loaded.UseItemBarListData == null)
                loaded.UseItemBarListData = new List<DataDictionary<int, UseItemData>>();
            if (loaded.CurrentArmorData == null)
                loaded.CurrentArmorData = new List<DataDictionary<Define.ArmorType, ArmorItemData>>();
            if (loaded.InvenUseItemData == null) loaded.InvenUseItemData = new List<DataDictionary<int, UseItemData>>();
            if (loaded.InvenWeaponItemData == null) loaded.InvenWeaponItemData = new List<DataDictionary<int, WeaponItemData>>();
            if (loaded.InvenArmorItemData == null) loaded.InvenArmorItemData = new List<DataDictionary<int, ArmorItemData>>();

            if (loaded.saveVersion != CURRENT_SAVE_VERSION)
                loaded = Migrate(loaded);

            data = loaded;
            return SaveLoadResult.Success;
        }
        catch (IOException ioEx)
        {
            Debug.LogError($"[SaveManager] 파일 읽기 실패 ({path}): {ioEx}");
            return SaveLoadResult.IOError;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] 파싱 실패 ({path}): {e}");
            return SaveLoadResult.Corrupted;
        }
    }



     GameData Migrate(GameData data)
    {
        Debug.LogWarning($"[SaveManager] 세이브 버전 {data.saveVersion} -> {CURRENT_SAVE_VERSION} 이관");


        if (data.BodyParts == null) data.BodyParts = new Dictionary<Define.BodyPart, BodyPartHealth>();
        if (data.DefaultPartData == null) data.DefaultPartData = new List<DataDictionary<Define.DefaultPart, SkinnedData>>();
        if (data.UseItemBarListData == null) data.UseItemBarListData = new List<DataDictionary<int, UseItemData>>();
        if (data.CurrentArmorData == null) data.CurrentArmorData = new List<DataDictionary<Define.ArmorType, ArmorItemData>>();
        if (data.InvenUseItemData == null) data.InvenUseItemData = new List<DataDictionary<int, UseItemData>>();
        if (data.InvenWeaponItemData == null) data.InvenWeaponItemData = new List<DataDictionary<int, WeaponItemData>>();
        if (data.InvenArmorItemData == null) data.InvenArmorItemData = new List<DataDictionary<int, ArmorItemData>>();


        if (string.IsNullOrEmpty(data.Name)) data.Name = "Player";
        if (data.MaxHp <= 0) data.MaxHp = 100;
        if (data.MaxHunger <= 0) data.MaxHunger = 100;
        if (data.MaxThirst <= 0) data.MaxThirst = 100;

        data.saveVersion = CURRENT_SAVE_VERSION;
        return data;
    }
}