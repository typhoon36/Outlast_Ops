using KINEMATION.KShooterCore.Runtime.Camera;
using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using Scripts.Contents.Controllers.Player.Animation;
using UnityEngine;

namespace Scripts.Controller.Player
{
    /*
     * File : PlayerLook.cs
     * Desc : 카메라 시점 처리.
     *        마우스 시선(UpdateLook), 기울이기(UpdateLean), 자유 시점(UpdateFreeLook), 조준 FOV(SetAimFov)를 담당한다.
     */
    public class PlayerLook : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] protected FPSCameraAnimator _camAnim;
        [SerializeField] protected PlayerProceduralAnimation _proceduralAnimation;

        [Header("Settings")]
        [SerializeField, Min(0f)] float _lookSensitivity = 1f;
        [SerializeField, Min(0f)] float _leanAngle = 30f;
        [SerializeField, Min(0f)] float _leanSmoothing = 8f;
        [SerializeField, Min(0f)] float _fovSmoothing = 6f;

        Transform _root;   // 좌우 회전을 적용할 루트(CharacterController가 있는 오브젝트)

        void Awake()
        {
            var cc = GetComponentInParent<CharacterController>();
            _root = cc != null ? cc.transform : transform;

            if (_camAnim == null) _camAnim = transform.root.GetComponentInChildren<FPSCameraAnimator>();
            if (_proceduralAnimation == null) _proceduralAnimation = GetComponent<PlayerProceduralAnimation>();
        }


        public void UpdateLook(Vector2 rawDelta)
        {
            // 뇌진탕(헬멧 도탄) 상태에선 조준 감도가 절반으로 둔해진다 - 얼얼해서 정밀 조준이 어려운 느낌.
            float concussionMultiplier = Managers.Game != null ? Managers.Game.Health.ConcussionLookMultiplier : 1f;

            // 설정 팝업(UI_SettingPopup)의 마우스 감도는 "배율"로 곱한다.
            // (인스펙터의 _lookSensitivity를 완전히 대체하면 무기/카메라별로 잡아둔 기본 감도 튜닝이 무의미해지므로,
            //  SettingService.MouseSensitivity(기본값 1.0, 범위 0.05~2)를 곱연산 배율로만 사용)
            float userSensitivityScale = Managers.Game != null ? Managers.Game.Setting.MouseSensitivity : 1f;
            bool invertY = Managers.Game != null && Managers.Game.Setting.InvertY;

            // 방어구 turnSpeed 페널티(무거운 헬멧/방탄복 등) 반영. WeaponController의 인체공학 감산과
            // 동일한 규칙(합산치 10당 5%, 최대 ±50%)을 적용해 감도가 무기 인체공학과 같은 체감으로 깎이게 한다.
            float armorTurnSpeed = Managers.Game != null ? Managers.Game.TotalArmorTurnSpeed : 0;
            float armorTurnMultiplier = 1f + Mathf.Clamp(armorTurnSpeed / 10f * 0.05f, -0.5f, 0.5f);

            Vector2 delta = rawDelta * _lookSensitivity * concussionMultiplier * armorTurnMultiplier;

            if (_camAnim.UseFreeLook)
            {
                _camAnim.AddFreeLookInput(delta);
                return;
            }

            _proceduralAnimation.deltaLookInput = delta;

            // 좌우: 루트를 직접 회전 -> PlayerMotor의 이동 기준(transform)이 항상 시선과 일치
            _root.Rotate(0f, delta.x, 0f, Space.World);

            // 상하만 룩 레이어로 전달. yaw는 루트가 담당하므로 0 고정(이중 회전 방지)
            _proceduralAnimation.pitchInput = Mathf.Clamp(_proceduralAnimation.pitchInput - delta.y, -90f, 90f);
            _proceduralAnimation.yawInput = 0f;
        }


        public void UpdateLean(float rawLeanInput)
        {
            float target = -rawLeanInput * _leanAngle;
            _proceduralAnimation.leanInput =
                KMath.FloatInterp(_proceduralAnimation.leanInput, target, _leanSmoothing, Time.deltaTime);
        }

        bool _wasFreeLookHeld;
        public void UpdateFreeLook(bool isHeld)
        {
            if (isHeld == _wasFreeLookHeld) return;

            _camAnim.ToggleFreeLook();
            _wasFreeLookHeld = isHeld;
        }


        public void SetAimFov(bool isAiming, float aimFov)
        {
            _camAnim.SetTargetFOV(isAiming ? aimFov : _camAnim.BaseFOV, _fovSmoothing);
        }

        public void SyncCameraLook()
        {
            _camAnim.lookInput.y = _proceduralAnimation.pitchInput;
            _camAnim.lookInput.x = _proceduralAnimation.yawInput;
        }
    }
}