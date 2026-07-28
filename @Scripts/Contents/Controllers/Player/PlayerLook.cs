using KINEMATION.KShooterCore.Runtime.Camera;
using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using Scripts.Contents.Controllers.Player.Animation;
using UnityEngine;

namespace Scripts.Controller.Player
{
    // Owns everything that rotates the camera or feeds look-related values
    // into the procedural animation job: mouselook, lean, free-look toggle,
    // aim FOV. PlayerController never touches FPSCameraAnimator directly -
    // it only calls into this class.
    public class PlayerLook : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] protected FPSCameraAnimator _camAnim;
        [SerializeField] protected PlayerProceduralAnimation _proceduralAnimation;

        [Header("Settings")]
        [SerializeField, Min(0f)]  float _lookSensitivity = 1f;
        [SerializeField, Min(0f)]  float _leanAngle = 30f;
        [SerializeField, Min(0f)]  float _leanSmoothing = 8f;
        [SerializeField, Min(0f)]  float _fovSmoothing = 6f;

         void Awake()
        {
            // Same fallback pattern the original TacticalShooterPlayer used:
            // the camera usually lives on a different GameObject in the
            // rig, so we search from the root rather than requiring a
            // manual drag-and-drop reference every time a prefab is set up.
            if (_camAnim == null) _camAnim = transform.root.GetComponentInChildren<FPSCameraAnimator>();
            if (_proceduralAnimation == null) _proceduralAnimation = GetComponent<PlayerProceduralAnimation>();
        }

        // Called every frame by PlayerController with the raw mouse/stick delta.
        // Free-look and normal aiming are mutually exclusive, exactly like
        // the original UpdateLookInput() branch.
        public void UpdateLook(Vector2 rawDelta)
        {
            Vector2 delta = rawDelta * _lookSensitivity;

            if (_camAnim.UseFreeLook)
            {
                _camAnim.AddFreeLookInput(delta);
                return;
            }

            _proceduralAnimation.deltaLookInput = delta;

            _proceduralAnimation.pitchInput = Mathf.Clamp(_proceduralAnimation.pitchInput - delta.y, -90f, 90f);
            _proceduralAnimation.yawInput = Mathf.Clamp(_proceduralAnimation.yawInput + delta.x, -90f, 90f);
        }

        // Smoothed lean, same damping curve the original used (KMath.FloatInterp
        // instead of Mathf.Lerp keeps the same "speed-based" feel as the rest
        // of the animation system, rather than a fixed-time lerp).
        public void UpdateLean(float rawLeanInput)
        {
            float target = -rawLeanInput * _leanAngle;
            _proceduralAnimation.leanInput =
                KMath.FloatInterp(_proceduralAnimation.leanInput, target, _leanSmoothing, Time.deltaTime);
        }

         bool _wasFreeLookHeld;

        // Tarkov-style: free look is active only while the button is held.
        // FPSCameraAnimator only exposes ToggleFreeLook() (it flips a bool
        // internally, there's no direct setter), so we detect the held-state
        // *transition* here and call Toggle exactly once per press/release -
        // calling it every frame while held would flicker it on/off constantly.
        public void UpdateFreeLook(bool isHeld)
        {
            if (isHeld == _wasFreeLookHeld) return;

            _camAnim.ToggleFreeLook();
            _wasFreeLookHeld = isHeld;
        }

        // isAiming edge (not held state) should call this once - PlayerController
        // is responsible for detecting the transition, PlayerLook just applies it.
        public void SetAimFov(bool isAiming, float aimFov)
        {
            _camAnim.SetTargetFOV(isAiming ? aimFov : _camAnim.BaseFOV, _fovSmoothing);
        }

        // The procedural animation job owns pitch/yaw as the "source of truth"
        // (other systems read it too, e.g. spine look-at), so the camera itself
        // is synced from it once per frame rather than driven directly by input.
        public void SyncCameraLook()
        {
            _camAnim.lookInput.y = _proceduralAnimation.pitchInput;
            _camAnim.lookInput.x = _proceduralAnimation.yawInput;
        }
    }
}