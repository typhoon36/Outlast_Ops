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

    // 닉네임 중복검사용 - 현재 로드된 GameData를 건드리지 않고
    // 디스크에 저장된 세이브 파일의 Name 필드만 가볍게 확인한다.
    public bool TryPeekSavedName(out string name)
    {
        name = null;

        if (File.Exists(_savePath) == false)
            return false;

        SaveLoadResult result = TryLoadFrom(_savePath, out GameData data);
        if (result != SaveLoadResult.Success || data == null || string.IsNullOrEmpty(data.Name))
            return false;

        name = data.Name;
        return true;
    }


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
            catch (Exception cleanupEx)
            {
                // 저장 결과(위 return)는 이미 확정된 뒤이므로 여기서 반환값을 바꾸지 않는다.
                // 다음 저장 시 잔여 .tmp 파일이 남는 원인을 진단할 수 있도록 기록만 한다.
                Debug.LogWarning($"[SaveManager] 임시 파일 삭제 실패 ({_tempPath}): {cleanupEx}");
            }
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

            if (loaded == null) return SaveLoadResult.Corrupted;

            if (loaded.BodyParts == null)
                loaded.BodyParts = new Dictionary<Define.BodyPart, BodyPartHealth>();

            if (loaded.DefaultPartData == null)
                loaded.DefaultPartData = new List<DataDictionary<Define.DefaultPart, SkinnedData>>();

            if (loaded.QuickSlotListData == null)
                loaded.QuickSlotListData = new List<DataDictionary<int, ItemData>>();

            if (loaded.CurrentArmorData == null)
                loaded.CurrentArmorData = new List<DataDictionary<Define.ArmorType, ArmorItemData>>();

            if (loaded.InvenUseItemData == null) loaded.InvenUseItemData = new List<DataDictionary<int, UseItemData>>();

            if (loaded.InvenWeaponItemData == null) loaded.InvenWeaponItemData = new List<DataDictionary<int, WeaponItemData>>();

            if (loaded.InvenArmorItemData == null) loaded.InvenArmorItemData = new List<DataDictionary<int, ArmorItemData>>();

            if (loaded.SkillProgressData == null) loaded.SkillProgressData = new List<DataDictionary<int, SkillProgress>>();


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
        if (data.QuickSlotListData == null) data.QuickSlotListData = new List<DataDictionary<int, ItemData>>();
        if (data.CurrentArmorData == null) data.CurrentArmorData = new List<DataDictionary<Define.ArmorType, ArmorItemData>>();
        if (data.InvenUseItemData == null) data.InvenUseItemData = new List<DataDictionary<int, UseItemData>>();
        if (data.InvenWeaponItemData == null) data.InvenWeaponItemData = new List<DataDictionary<int, WeaponItemData>>();
        if (data.InvenArmorItemData == null) data.InvenArmorItemData = new List<DataDictionary<int, ArmorItemData>>();
        if (data.SkillProgressData == null) data.SkillProgressData = new List<DataDictionary<int, SkillProgress>>();


        if (string.IsNullOrEmpty(data.Name)) data.Name = "Player";
        if (data.MaxHp <= 0) data.MaxHp = 100;
        if (data.MaxHunger <= 0) data.MaxHunger = 100;
        if (data.MaxThirst <= 0) data.MaxThirst = 100;

        data.saveVersion = CURRENT_SAVE_VERSION;
        return data;
    }
}