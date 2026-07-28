using System.Collections.Generic;
using KINEMATION.KShooterCore.Runtime;
using KINEMATION.KShooterCore.Runtime.Character;
using KINEMATION.KShooterCore.Runtime.Weapon;
using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using Scripts.Contents.Controllers.Player.Animation;
using Scripts.Contents.Controllers.Player.Weapon;
using Scripts.Utils;
using UnityEngine;
using Cursor = UnityEngine.Cursor;




namespace Scripts.Controller.Player
{
    
    [AddComponentMenu("Scripts/Player/Player Controller")]
    public class PlayerController : KShooterCharacter
    {
        [Header("Sub-controllers")]
        [SerializeField] protected PlayerLook _look;
        [SerializeField] protected PlayerMotor _motor;
        [SerializeField] protected PlayerInputHandler _input;

        [Header("Weapons")]
        [SerializeField] protected GameObject[] weaponPrefabs;

        [Header("Animation")]
        [SerializeField] protected IKMotion aimIkMotion;
        [SerializeField] protected IKMotion fireModeIkMotion;

        [Header("Sounds")]
        [SerializeField] protected AudioClip quickDrawSound;
        [SerializeField] protected AudioClip quickHolsterSound;

        protected WeaponSettings _weaponSettings;
        protected List<WeaponController> _weapons;
        protected int _activeWeaponIndex;

        // Pistol quick draw.
        protected int _quickDrawWeaponIndex;
        protected bool _quickDrawPistol;
        protected bool _isAiming;

        protected Animator _animator;
        protected AudioSource _audioSource;
        protected PlayerProceduralAnimation _proceduralAnimation;

        protected bool _hasActiveAction;

        public Define.State State = Define.State.Idle;


        public void OnActionStarted()
        {
            _hasActiveAction = true;
            _motor.SetSprintWanted(false);
        }

        public void OnActionEnded()
        {
            _hasActiveAction = false;
        }

        public override KShooterWeapon GetActiveShooterWeapon()
        {
            return GetActiveWeapon();
        }

        public WeaponController GetActiveWeapon()
        {
            return _weapons[_activeWeaponIndex];
        }

        public WeaponController GetPrimaryWeapon()
        {
            return _quickDrawPistol ? _weapons[_quickDrawWeaponIndex] : GetActiveWeapon();
        }

         void Start()
        {
            Application.targetFrameRate = 120;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;

            State = Define.State.Idle;

            _proceduralAnimation = GetComponent<PlayerProceduralAnimation>();
            _audioSource = GetComponent<AudioSource>();
            _animator = GetComponentInChildren<Animator>();

            _weapons = new List<WeaponController>();
            var bones = _proceduralAnimation.bones;

            foreach (var prefab in weaponPrefabs)
            {
                var weapon = Instantiate(prefab, bones.ikHandGun).GetComponentInChildren<WeaponController>();
                weapon.Initialize(gameObject, bones.rightHand);
                weapon.HideWeapon();

                _weapons.Add(weapon);
            }

            EquipWeapon();
        }

         void Update()
        {
            UpdateAiming();
            UpdateAimPoint();
            UpdateCurveAnimIntensity(_weaponSettings.idleIntensity, FpsUtil.anim_IdleIntensity);
            UpdateCurveAnimIntensity(_weaponSettings.walkIntensity, FpsUtil.anim_WalkIntensity);

            // Look / lean are polled every frame - PlayerInputHandler exposes
            // continuously-updated values for these (not one-shot events),
            // so PlayerController just forwards them each frame.
            _look.UpdateFreeLook(_input.FreeLookHeld);
            _look.UpdateLook(_input.LookInput);
            _look.UpdateLean(_input.LeanInput);
            _look.SyncCameraLook();

            _motor.SetSprintWanted(_input.SprintHeld);
            _motor.UpdateMove(_input.MoveInput);

            HandleFiring();
            HandleOneShotActions();
        }

        // aimingWeight blends toward 0/1 based on whether ADS is currently
        // held, and the FOV/animation-side effects only fire once, on the
        // actual press/release edge - not every frame ADS is held.
         void UpdateAiming()
        {
            bool wasAiming = _isAiming;
            _isAiming = _input.ADSHeld;

            float aimingSpeed = GetPrimaryWeapon().AimingSpeed * (_isAiming ? 1f : -1f);
            _proceduralAnimation.aimWeight =
                Mathf.Clamp01(_proceduralAnimation.aimWeight + Time.deltaTime * aimingSpeed);

            if (_isAiming == wasAiming) return;

            GetPrimaryWeapon().OnAiming(_isAiming);
            _proceduralAnimation.PlayIkMotion(aimIkMotion);
            _look.SetAimFov(_isAiming, GetPrimaryWeapon().tacWeaponSettings.aimFov);
        }

         void UpdateAimPoint()
        {
            Transform aimPoint = GetPrimaryWeapon().GetAimPoint();
            KTransform aimTransform = KTransform.Identity;

            if (aimPoint != null)
            {
                aimTransform = new KTransform(GetPrimaryWeapon().transform);
                aimTransform = aimTransform.GetRelativeTransform(new KTransform(aimPoint), false);
                aimTransform.position *= -1f;
            }

            _proceduralAnimation.UpdateAimPoint(aimTransform);
        }

         void UpdateCurveAnimIntensity(CurveAnimIntensity intensity, AnimStateName stateName)
        {
            float value = _animator.GetFloat(stateName._hash);
            float target = GetActiveWeapon().IsFiring ? intensity._fire : intensity._stand;
            target = Mathf.Lerp(target, intensity._aim, _proceduralAnimation.aimWeight);
            _animator.SetFloat(stateName._hash, KMath.FloatInterp(value, target, 8f, Time.deltaTime));
        }

        // FireHeld/StopFiring driven purely off the held state, since
        // WeaponController.StartFiring()/StopFiring() are already idempotent
        // (StartFiring bails out if there's no ammo, StopFiring just clears
        // the firing flag) - no separate press/release bookkeeping needed here.
         void HandleFiring()
        {
            var weapon = GetPrimaryWeapon();

            if (_hasActiveAction)
            {
                if (weapon.IsFiring) weapon.StopFiring();
                return;
            }

            if (_input.FireHeld && !weapon.IsFiring) weapon.StartFiring();
            else if (!_input.FireHeld && weapon.IsFiring) weapon.StopFiring();
        }

        // One-shot actions all follow the same "blocked while another action
        // or quick-draw is in progress, then consume the input" pattern, so
        // they're grouped together instead of repeating the guard five times
        // across separate Input System callback methods.
         void HandleOneShotActions()
        {
            bool blocked = _hasActiveAction || _quickDrawPistol;

            if (_input.ReloadPressed)
            {
                _input.ConsumeReload();
                if (!blocked) GetActiveWeapon().Reload();
            }

            if (_input.InspectPressed)
            {
                _input.ConsumeInspect();
                if (!blocked) GetActiveWeapon().Inspect();
            }

            if (_input.MagCheckPressed)
            {
                _input.ConsumeMagCheck();
                if (!blocked) GetActiveWeapon().DoMagCheck();
            }

            if (_input.QuickDrawPressed)
            {
                _input.ConsumeQuickDraw();
                OnQuickPistolDraw();
            }
        }

        protected void EquipWeapon(bool playDraw = true)
        {
            Transform weaponTransform = GetActiveWeapon().GetWeaponRoot();
            weaponTransform.parent = _proceduralAnimation.bones.ikHandGun;
            weaponTransform.localPosition = Vector3.zero;
            weaponTransform.localRotation = Quaternion.identity;

            _weaponSettings = GetActiveWeapon().tacWeaponSettings;
            _proceduralAnimation.UpdateAnimationSettings(GetActiveWeapon());

            GetActiveWeapon().Draw(playDraw, true, playDraw ? 0.03f : -1f);
        }

        protected void ChangeWeapon(int direction)
        {
            GetActiveWeapon().HideWeapon();

            _activeWeaponIndex += direction;
            if (_activeWeaponIndex < 0) _activeWeaponIndex = _weapons.Count - 1;
            if (_activeWeaponIndex > _weapons.Count - 1) _activeWeaponIndex = 0;

            EquipWeapon(direction > 0);
            GetActiveWeapon().RestoreWeaponVisibility();
        }

        // Public so it can be wired up once PlayerInputHandler gets a scroll/
        // number-key binding for weapon switching - not consumed by the
        // current input set yet.
        public void OnChangeWeapon(int direction)
        {
            if (_hasActiveAction || _quickDrawPistol) return;
            ChangeWeapon(direction);
        }

        public void OnChangeFireMode()
        {
            if (_hasActiveAction || _quickDrawPistol) return;

            var prevFireMode = GetActiveWeapon().FireMode;
            GetActiveWeapon().ChangeFireMode();

            if (GetActiveWeapon().FireMode != prevFireMode) _proceduralAnimation.PlayIkMotion(fireModeIkMotion);
        }

        public void OnToggleAttachment()
        {
            if (_hasActiveAction || _quickDrawPistol) return;
            GetActiveWeapon().ToggleAttachment();
        }

         void OnQuickPistolDraw()
        {
            if (_hasActiveAction && !_quickDrawPistol) return;
            if (GetActiveWeapon().tacWeaponSettings._isOneHanded) return;

            if (!_quickDrawPistol)
            {
                _quickDrawWeaponIndex = FindOneHandedWeaponIndex();

                if (_quickDrawWeaponIndex < 0)
                {
                    Debug.LogWarning("Couldn't find a one-handed weapon.");
                    return;
                }

                _quickDrawPistol = true;

                // Equip the gun without playing the animation.
                GetPrimaryWeapon().Draw(false, false, 0.2f);

                // Update the right-handed pose.
                _proceduralAnimation.UpdateRightHandPose(GetPrimaryWeapon().gunRightHandPose);

                // Parent the weapon to the main gun bone.
                Transform weaponTransform = GetPrimaryWeapon().GetWeaponRoot();
                weaponTransform.parent = _proceduralAnimation.bones.ikHandGun.parent;
                weaponTransform.localPosition = Vector3.zero;
                weaponTransform.localRotation = Quaternion.identity;
            }
            else
            {
                GetPrimaryWeapon().Holster(false, 0.35f);
                GetActiveWeapon().Draw(false);
                _quickDrawPistol = false;
                _quickDrawWeaponIndex = -1;
            }

            if (_audioSource != null)
            {
                _audioSource.PlayOneShot(_quickDrawPistol ? quickDrawSound : quickHolsterSound);
            }

            _animator.SetBool(FpsUtil.anim_UseQuickDraw._hash, _quickDrawPistol);
        }

        // Searches forward from the active weapon first, then wraps around -
        // ported as-is from the original OnQuickPistolDraw two-pass loop.
         int FindOneHandedWeaponIndex()
        {
            for (int i = _activeWeaponIndex + 1; i < _weapons.Count; i++)
            {
                if (_weapons[i].IsOneHanded) return i;
            }

            for (int i = 0; i < _activeWeaponIndex; i++)
            {
                if (_weapons[i].IsOneHanded) return i;
            }

            return -1;
        }
    }
}