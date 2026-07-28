using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerInputHandler : MonoBehaviour
{
    public Vector2 MoveInput { get; set; }
    public Vector2 LookInput { get; set; }
    public bool JumpPressed { get; set; }
    public bool CrouchPressed { get; set; }

    public bool SprintHeld { get; set; }

    public bool FireHeld { get; set; }
    public bool FirePressed { get;  set; }

    public bool ADSHeld { get; set; }

    // Tarkov-style free look: held down + mouse movement while held pans the
    // camera left/right without turning the character, released -> snaps back.
    public bool FreeLookHeld { get; set; }

    public float LeanInput { get;  set; }

    public bool InteractPressed { get;  set; }
    public bool ReloadPressed { get;  set; }

    // Weapon actions
    public bool QuickDrawPressed { get;  set; }
    public bool InspectPressed { get;  set; }
    public bool MagCheckPressed { get;  set; }

    //Movement(Invoke Events)
    public void OnMove(InputAction.CallbackContext ctx)
    {
        MoveInput = ctx.ReadValue<Vector2>();
    }


    public void OnSprint(InputAction.CallbackContext ctx)
    {
        SprintHeld = ctx.ReadValueAsButton();
    }


    //Camera Movement(Invoke Event)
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

    // Bind this to the middle mouse button (<Mouse>/middleButton) in the
    // Input Actions asset. ReadValueAsButton() means it's true for as long
    // as the button is held, not just on the initial press.
    public void OnFreeLook(InputAction.CallbackContext ctx)
    {
        FreeLookHeld = ctx.ReadValueAsButton();
    }
    public void OnLean(InputAction.CallbackContext ctx)
    {
        LeanInput = ctx.ReadValue<float>();
    }
    public void OnInteract(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            InteractPressed = true;
    }

    // Weapon actions (Invoke Events)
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
    public void OnReload(InputAction.CallbackContext ctx) { if (ctx.performed) ReloadPressed = true; }
    public void ConsumeReload() => ReloadPressed = false;

    public void ConsumeInteract() => InteractPressed = false;
    public void ConsumeJump() => JumpPressed = false;
    public void ConsumeCrouch() => CrouchPressed = false;
    public void ConsumeQuickDraw() => QuickDrawPressed = false;
    public void ConsumeInspect() => InspectPressed = false;
    public void ConsumeMagCheck() => MagCheckPressed = false;
}