using UnityEngine;
using UnityEngine.InputSystem;

/*
 * File : PlayerInputHandler.cs
 * Desc : 플레이어 입력 상태 보관소(New Input System).
 *        이동/시선/점프/사격/조준 등의 입력 값을 프로퍼티로 노출한다.
 *        시작 시 KeyBindingService에 InputActionAsset을 넘겨 키 리바인드를 가능하게 한다.
 */
public class PlayerInputHandler : MonoBehaviour
{
    [Header("Rebinding")]
    [Tooltip("설정 팝업(조작 탭)의 키 리바인드가 대상으로 삼는 PlayerInput. " +
             "비워두면 같은 오브젝트에서 자동으로 찾는다.")]
    [SerializeField] UnityEngine.InputSystem.PlayerInput _playerInput;

    void Awake()
    {
        if (_playerInput.IsNull())
            _playerInput = GetComponent<UnityEngine.InputSystem.PlayerInput>();

        // KeyBindingService는 GameManager 생성 시점에 이미 만들어져 있고(Managers.Game.KeyBinding),
        // 실제 InputActionAsset은 씬에 플레이어가 스폰돼야만 얻을 수 있으므로 여기서 넘겨준다.
        // 이미 초기화(오버라이드 로드까지 완료)돼 있으면 다시 하지 않는다 — 씬 재진입 시 매번
        // LoadBindingOverridesFromJson을 또 호출할 필요는 없음(같은 프로젝트 자산이라 값은 동일).
        if (_playerInput != null && Managers.Game.KeyBinding.IsReady == false)
            Managers.Game.KeyBinding.Init(_playerInput.actions);
    }

    public Vector2 MoveInput { get; set; }
    public Vector2 LookInput { get; set; }
    public bool JumpPressed { get; set; }
    public bool CrouchPressed { get; set; }

    public bool SprintHeld { get; set; }

    public bool FireHeld { get; set; }
    public bool FirePressed { get; set; }

    public bool ADSHeld { get; set; }


    public bool FreeLookHeld { get; set; }

    public float LeanInput { get; set; }

    public bool InteractPressed { get; set; }
    public bool InteractHeld { get; set; }
    public bool ReloadPressed { get; set; }

    public float InteractScrollInput { get; set; }

    public int HotkeyPressedIndex { get; set; } = -1;


    public bool QuickDrawPressed { get; set; }
    public bool InspectPressed { get; set; }
    public bool MagCheckPressed { get; set; }

    public bool ChangeFireModePressed { get; set; }
    public bool ToggleAttachmentPressed { get; set; }

    public void OnMove(InputAction.CallbackContext ctx)
    {
        MoveInput = ctx.ReadValue<Vector2>();
    }


    public void OnSprint(InputAction.CallbackContext ctx)
    {
        SprintHeld = ctx.ReadValueAsButton();
    }



    public void OnLook(InputAction.CallbackContext ctx)
    {
        LookInput = ctx.ReadValue<Vector2>();
    }


    public void OnJump(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            JumpPressed = true;
    }

    public void OnCrouch(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            CrouchPressed = true;
    }

    public void OnFire(InputAction.CallbackContext ctx)
    {
        FireHeld = ctx.ReadValueAsButton();
        if (ctx.performed) FirePressed = true;
    }

    public void ConsumeFire() => FirePressed = false;

    public void OnADS(InputAction.CallbackContext ctx)
    {
        ADSHeld = ctx.ReadValueAsButton();
    }

    //마우스 가운데 버튼으로 양옆을 둘러볼수있는 액션
    public void OnFreeLook(InputAction.CallbackContext ctx)
    {
        FreeLookHeld = ctx.ReadValueAsButton();
    }

    //고개 기울이기
    public void OnLean(InputAction.CallbackContext ctx)
    {
        LeanInput = ctx.ReadValue<float>();
    }

    //상호작용(기본은 F)
    public void OnInteract(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            InteractPressed = true;

        InteractHeld = ctx.ReadValueAsButton();
    }

    //
    public void OnInteractScroll(InputAction.CallbackContext ctx)
    {
        InteractScrollInput = ctx.ReadValue<float>();
    }


    public void OnHotkey(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;

        string n = ctx.action.name;
        if (n.Length == 7 && n.StartsWith("Hotkey", System.StringComparison.OrdinalIgnoreCase) && char.IsDigit(n[6]))
        {
            int digit = n[6] - '0';
            HotkeyPressedIndex = digit == 0 ? 10 : digit;
        }
    }

    public void ConsumeHotkey() => HotkeyPressedIndex = -1;

    public void OnQuickDraw(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            QuickDrawPressed = true;
    }

    public void OnInspect(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            InspectPressed = true;
    }

    public void OnMagCheck(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            MagCheckPressed = true;
    }

    public void OnChangeFireMode(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            ChangeFireModePressed = true;
    }

    public void OnToggleAttachment(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            ToggleAttachmentPressed = true;
    }

    // 탈출구 목록 표시 요청 
    public static event System.Action OnExtractListRequested;

    public void OnExtractList(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            OnExtractListRequested?.Invoke();
    }

    public void OnReload(InputAction.CallbackContext ctx) { if (ctx.performed) ReloadPressed = true; }
    public void ConsumeReload() => ReloadPressed = false;

    public void ConsumeInteract() => InteractPressed = false;
    public void ConsumeJump() => JumpPressed = false;
    public void ConsumeCrouch() => CrouchPressed = false;
    public void ConsumeQuickDraw() => QuickDrawPressed = false;
    public void ConsumeInspect() => InspectPressed = false;
    public void ConsumeMagCheck() => MagCheckPressed = false;
    public void ConsumeChangeFireMode() => ChangeFireModePressed = false;
    public void ConsumeToggleAttachment() => ToggleAttachmentPressed = false;
}