using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * 키 리바인드 서비스.
 *
 * 설계 방향: KeyCode를 직접 폴링하는 자체 테이블을 새로 만들지 않고,
 * 프로젝트가 이미 쓰고 있는 Unity Input System(PlayerInputHandler의 OnMove/OnFire 등
 * InputAction.CallbackContext 콜백 방식)의 표준 리바인드 API를
 * (PerformInteractiveRebinding / SaveBindingOverridesAsJson)을 그대로 활용한다.
 * 
 * 스코프: "키보드와 마우스" 액션맵만 지원 
 */
public class KeyBindingService
{
    const string PrefKeyPrefix = "Setting_KeyBind_"; // + actionMap 이름
    const string ActionMapName = "Player";

    InputActionAsset _actionAsset;

    public bool IsReady => _actionAsset != null;

    // 지금 이 에셋을 리바인드 대상으로 쓰고 있는가 (Unity 객체 비교)
    public bool IsUsing(InputActionAsset asset) => _actionAsset == asset;

    // 리바인드 진행 중인 오퍼레이션 (취소/정리용)
    InputActionRebindingExtensions.RebindingOperation _activeRebind;

    // 리바인드가 마지막으로 끝난(완료/취소) 프레임
    int _lastRebindEndFrame = -1;

    /// <summary>
    /// 리바인드가 진행 중이거나, 이번 프레임에 방금 끝났는가.
    /// 리바인드 취소 키가 ESC라서 "뒤로가기(ESC)"와 같은 프레임에 겹치는 것을 막는 용도.
    /// (Input System은 기본 설정에서 Update 직전에 이벤트를 처리하므로, 취소 콜백이 Update보다 먼저 실행된다.)
    /// </summary>
    public bool IsRebindActiveOrJustEnded => _activeRebind != null || _lastRebindEndFrame == Time.frameCount;


    public void Init(InputActionAsset actionAsset)
    {
        _actionAsset = actionAsset;

        if (_actionAsset.IsNull() == true)
        {
            Debug.LogWarning("[KeyBindingService] InputActionAsset이 연결되지 않았습니다. 키 리바인드 UI가 동작하지 않습니다.");
            return;
        }

        LoadOverrides();
    }

    /// <summary>
    /// 아직 초기화되지 않았다면 Resources 폴더의 InputActionAsset으로 초기화한다.
    /// Init()은 레이드에서 플레이어(PlayerInputHandler)가 생성될 때만 불렸기 때문에,
    /// 스태시/타이틀처럼 플레이어가 없는 씬에서 설정 팝업을 열면 조작 탭의 키 목록이 비어 있었다.
    /// 에셋 이름에 의존하지 않도록 Resources 아래의 모든 InputActionAsset 중 "Player" 액션맵이 있는 것을 사용한다.
    /// (플레이어의 PlayerInput이 같은 에셋을 참조하므로 두 곳이 같은 에셋을 공유한다.)
    /// </summary>
    public bool EnsureReady()
    {
        if (IsReady) return true;

        foreach (InputActionAsset asset in Resources.LoadAll<InputActionAsset>(string.Empty))
        {
            if (asset.FindActionMap(ActionMapName, throwIfNotFound: false) == null) continue;

            Init(asset);
            return IsReady;
        }

        Debug.LogWarning($"[KeyBindingService] Resources 폴더에서 \"{ActionMapName}\" 액션맵이 있는 InputActionAsset을 찾지 못했습니다. " +
                         "플레이어의 PlayerInput이 쓰는 .inputactions 파일을 Resources 폴더 안으로 옮겨 주세요.");
        return false;
    }

    public InputActionMap GetPlayerActionMap()
    {
        if (_actionAsset.IsNull()) return default;
        return _actionAsset.FindActionMap(ActionMapName, throwIfNotFound: false);
    }

    // 리바인드 UI 목록 구성용 — 액션맵 안의 모든 액션을 순서대로 반환.
    public List<InputAction> GetAllActions()
    {
        List<InputAction> result = new List<InputAction>();
        var map = GetPlayerActionMap();
        if (map == null) return result;

        foreach (var action in map.actions)
            result.Add(action);

        return result;
    }

    // 특정 액션의 특정 바인딩(복합 바인딩 대비 bindingIndex 지정 가능, 기본 0)을 사람이 읽을 수 있는 문자열로.
    public string GetBindingDisplayString(InputAction action, int bindingIndex = 0)
    {
        if (action == null || action.bindings.Count <= bindingIndex) return Loc.Get("미 설정");

        string display = action.GetBindingDisplayString(bindingIndex);
        return string.IsNullOrEmpty(display) ? Loc.Get("미 설정") : display;
    }

    // 인터랙티브 리바인드 시작. 사용자가 다음 키/버튼을 누르면 완료 콜백 호출
    public void StartRebind(InputAction action, int bindingIndex, System.Action onComplete, System.Action onCancel = null)
    {
        if (action == null) return;

        // 중복 진행 방지
        CancelActiveRebind();

        action.Disable();

        _activeRebind = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsExcluding("Mouse/position")
            .WithControlsExcluding("Mouse/delta")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(op =>
            {
                op.Dispose();
                _activeRebind = null;
                _lastRebindEndFrame = Time.frameCount;
                action.Enable();
                onComplete?.Invoke();
            })
            .OnCancel(op =>
            {
                op.Dispose();
                _activeRebind = null;
                _lastRebindEndFrame = Time.frameCount;
                action.Enable();
                onCancel?.Invoke();
            }).Start();
    }

    /// <summary> 진행 중인 리바인드가 있으면 취소. </summary>
    public void CancelActiveRebind()
    {
        _activeRebind?.Cancel();
        _activeRebind?.Dispose();
        _activeRebind = null;
    }

    /// <summary> 특정 액션의 특정 바인딩을 기본값으로 초기화. </summary>
    public void ResetActionToDefault(InputAction action, int bindingIndex)
    {
        if (action == null) return;
        action.RemoveBindingOverride(bindingIndex);
    }

    /// <summary> 액션맵 전체를 기본값으로 초기화. </summary>
    public void ResetAllToDefault()
    {
        if (_actionAsset.IsNull()) return;
        _actionAsset.RemoveAllBindingOverrides();
    }

    /// <summary> 저장된 바인딩 오버라이드를 PlayerPrefs에 저장. </summary>
    public void SaveOverrides()
    {
        if (_actionAsset.IsNull()) return;

        string json = _actionAsset.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString(PrefKeyPrefix + ActionMapName, json);
        PlayerPrefs.Save();
    }

    /// <summary> PlayerPrefs에 저장된 바인딩 오버라이드를 불러와 적용. </summary>
    void LoadOverrides()
    {
        string json = PlayerPrefs.GetString(PrefKeyPrefix + ActionMapName, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        _actionAsset.LoadBindingOverridesFromJson(json);
    }
}