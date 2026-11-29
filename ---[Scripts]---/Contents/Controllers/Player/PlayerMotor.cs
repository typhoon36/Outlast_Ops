using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using Scripts.Contents.Controllers.Player.Animation;
using Scripts.Utils;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Scripts.Controller.Player
{

    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] float _walkSpeed = 3.5f;
        [SerializeField, Min(0f)] float _sprintSpeed = 6.5f;
        [SerializeField] float _gravity = -18f;
        [SerializeField, Min(0f)] float _gaitSmoothing = 6f;
        [SerializeField, Min(0f)] float _walkDelayTime = .4f;
        [SerializeField, Min(0f)] float _sprintDelayTime = .4f;

        [Header("Jump")]
        [SerializeField, Min(0f)] float _jumpHeight = 0.8f;
        [SerializeField, Min(0)] int _jumpStaminaCost = 5;

        [Header("Crouch")]
        [Tooltip("CharacterController 반지름이 0.6이면 최소 1.2 이상이어야 합니다.")]
        [SerializeField, Min(1.2f)] float _crouchHeight = 1.3f;
        [SerializeField, Range(0.1f, 1f)] float _crouchSpeedMultiplier = 0.5f;
        [SerializeField, Min(0f)] float _crouchTransitionSpeed = 4f;
        [Tooltip("카메라(FPCamera)가 달린 스켈레톤 루트(Military_2). 앉을 때 이 오브젝트를 내려 시점을 낮춥니다.")]
        [SerializeField] Transform _bodyRoot;
        [SerializeField, Min(0f)] float _crouchBodyDrop = 0.5f;
        [Tooltip("일어설 때 머리 위 천장으로 인정할 레이어. 플레이어/히트박스 레이어는 빼세요.")]
        [SerializeField] LayerMask _ceilingMask = ~0;

        [Header("Stamina/Weight")]
        [SerializeField, Min(0f)] float _staminaDrainPerSec = 15f;
        [SerializeField, Min(0f)] float _staminaRegenPerSec = 10f;
        [SerializeField, Min(0f)] float _overweightThreshold = 1.0f;

        [Header("Skill Growth")]
        [SerializeField, Min(0f)] float _strExpPerSecOverweight = 1f;
        [SerializeField, Min(0f)] float _enduranceExpPerSecSprint = 1f;

        [Header("Footstep Sounds")]
        [SerializeField] List<AudioClip> _walkSounds;
        [SerializeField] List<AudioClip> _sprintSounds;

        CharacterController _controller;
        Animator _animator;
        AudioSource _audioSource;
        PlayerProceduralAnimation _proceduralAnimation;

        float _verticalVelocity;
        float _soundPlayback;
        bool _wantsToSprint;

        float _standHeight;
        float _feetOffset;      // 피벗 기준 캡슐 바닥의 높이 (보통 0)
        float _standBodyY;
        float _crouchBlend;     // 0 = 서 있음, 1 = 앉음
        bool _isCrouching;

        public bool IsCrouching => _isCrouching;

        float WeightRatio => Managers.Game.MaxCarryWeight <= 0f ? 0f
            : Managers.Game.TotalCarryWeight / Managers.Game.MaxCarryWeight;

        bool IsOverweight => WeightRatio >= _overweightThreshold;

        bool CanSprintWithLegs
        {
            get
            {
                if (Managers.Game.Health.IsPainKillerActive) return true;

                var leftLeg = Managers.Game.Health.GetPart(Define.BodyPart.LeftLeg);
                var rightLeg = Managers.Game.Health.GetPart(Define.BodyPart.RightLeg);

                if (leftLeg.IsDestroyed || rightLeg.IsDestroyed) return false;
                if (leftLeg.HasState(Define.BodyState.Fracture) || rightLeg.HasState(Define.BodyState.Fracture)) return false;

                return true;
            }
        }

        public bool IsSprinting => _wantsToSprint && _controller.isGrounded && !_isCrouching
            && _proceduralAnimation.moveInput.y > 0f && Managers.Game.Stamina > 0
            && !IsOverweight && CanSprintWithLegs;


        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _standHeight = _controller.height;
            _feetOffset = _controller.center.y - _standHeight * 0.5f;

            if (_bodyRoot != null) _standBodyY = _bodyRoot.localPosition.y;

            _animator = GetComponentInChildren<Animator>();
            _audioSource = GetComponent<AudioSource>();
            _proceduralAnimation = GetComponent<PlayerProceduralAnimation>();
        }


        public void SetSprintWanted(bool wantsToSprint) => _wantsToSprint = wantsToSprint;

        // 점프: 땅에 있고, 서 있고, 과체중/다리 부상이 아니며 스태미나가 충분할 때만
        public bool TryJump()
        {
            if (!_controller.isGrounded || _isCrouching) return false;
            if (IsOverweight || !CanSprintWithLegs) return false;
            if (Managers.Game.Stamina < _jumpStaminaCost) return false;

            Managers.Game.Stamina -= _jumpStaminaCost;
            _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
            return true;
        }

        // 앉기 토글 (C). 천장이 막혀 있으면 일어서지 못한다.
        public void ToggleCrouch()
        {
            if (_isCrouching)
            {
                if (!CanStandUp()) return;
                _isCrouching = false;
                return;
            }

            _isCrouching = true;
            _wantsToSprint = false;
        }

        bool CanStandUp()
        {
            float radius = _controller.radius * 0.9f;
            float extra = _standHeight - _controller.height;
            if (extra <= 0f) return true;

            Vector3 origin = transform.position + Vector3.up * (_controller.height - radius);
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, extra + 0.05f,
                _ceilingMask, QueryTriggerInteraction.Ignore);
        }

        void UpdateCrouch()
        {
            float target = _isCrouching ? 1f : 0f;
            _crouchBlend = Mathf.MoveTowards(_crouchBlend, target, _crouchTransitionSpeed * Time.deltaTime);

            float height = Mathf.Lerp(_standHeight, _crouchHeight, _crouchBlend);
            _controller.height = height;
            _controller.center = new Vector3(_controller.center.x, _feetOffset + height * 0.5f, _controller.center.z);

            if (_bodyRoot != null)
            {
                Vector3 p = _bodyRoot.localPosition;
                p.y = _standBodyY - _crouchBodyDrop * _crouchBlend;
                _bodyRoot.localPosition = p;
            }
        }

        public void UpdateMove(Vector2 moveInput)
        {
            UpdateCrouch();
            _proceduralAnimation.moveInput = moveInput;

            float desiredGait = GetDesiredGait(moveInput);

            UpdateStamina(desiredGait);
            ApplyMovement(moveInput, desiredGait);
            UpdateGaitParameter(desiredGait);
            PlayMovementSounds(desiredGait);
        }

        // 스태미나는 정수라서 프레임당 변화량(예: 15/초 x 0.016초 = 0.25)을 그대로 반올림하면 0이 되어
        // 소모/회복이 거의 일어나지 않는다. 소수 부분을 모아 정수 단위가 될 때마다 반영한다.
        float _staminaRemainder;

        void ChangeStamina(float amount)
        {
            _staminaRemainder += amount;

            int whole = (int)_staminaRemainder;

            if (whole == 0)
            {
                return;
            }

            _staminaRemainder -= whole;
            Managers.Game.Stamina += whole;
        }

        void UpdateStamina(float desiredGait)
        {
            bool sprinting = desiredGait >= 2f && IsSprinting;
            bool walking = desiredGait > 0f && !sprinting;

            if (sprinting)
            {
                ChangeStamina(-_staminaDrainPerSec * Time.deltaTime);


                Managers.Game.AddEnduranceSkillExp(_enduranceExpPerSecSprint * Time.deltaTime);
            }
            else
            {
                if (walking && IsOverweight)
                {

                    float overWeightPenalty = (WeightRatio - _overweightThreshold) * (_staminaDrainPerSec * 0.5f);
                    ChangeStamina(-overWeightPenalty * Time.deltaTime);


                    Managers.Game.AddStrSkillExp(_strExpPerSecOverweight * Time.deltaTime);
                }
                else
                {

                    if (Managers.Game.Hunger > 0 && Managers.Game.Thirst > 0)
                    {
                        ChangeStamina(
                            (_staminaRegenPerSec + Managers.Game.Health.StimStaminaRecoveryBonus) * Time.deltaTime);
                    }
                }
            }
        }

        float GetDesiredGait(Vector2 moveInput)
        {
            float desiredGait = moveInput.magnitude > 0f ? 1f : 0f;

            if (_wantsToSprint)
            {
                if (moveInput.y > 0f)
                    desiredGait = IsSprinting ? 2f : 1f;
                else _wantsToSprint = false;
            }

            return desiredGait;
        }

        float WeightSpeedMultiplier
        {
            get
            {
                float ratio = WeightRatio;
                if (ratio <= 0.8f) return 1f;
                if (ratio >= _overweightThreshold) return 0.5f;
                return Mathf.Lerp(1f, 0.7f, (ratio - 0.8f) / (_overweightThreshold - 0.8f));
            }
        }

        void ApplyMovement(Vector2 moveInput, float gait)
        {
            Vector3 direction = transform.TransformDirection(new Vector3(moveInput.x, 0f, moveInput.y));
            float speed = (gait >= 2f ? _sprintSpeed : _walkSpeed) * WeightSpeedMultiplier 
                * Mathf.Lerp(1f, _crouchSpeedMultiplier, _crouchBlend)
                * Managers.Game.Health.MoveSpeedModifier * Managers.Game.TotalMoveSpeedMultiplier;

            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += _gravity * Time.deltaTime;

            Vector3 velocity = direction.normalized * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            // 파밍 통계용 이동거리 누적 - 수직 성분(낙하/점프)은 제외하고 수평 이동량만 집계.
            float horizontalDistance = (direction.normalized * speed * Time.deltaTime).magnitude;
            RaidStats.AddDistance(horizontalDistance);

            _animator.SetBool(FpsUtil.anim_IsInAir._hash, !_controller.isGrounded);
        }

        void UpdateGaitParameter(float desiredGait)
        {
            float gait = _animator.GetFloat(FpsUtil.anim_Gait._hash);
            gait = KMath.FloatInterp(gait, desiredGait, _gaitSmoothing, Time.deltaTime);
            _animator.SetFloat(FpsUtil.anim_Gait._hash, gait);
        }


        void PlayMovementSounds(float gait, float error = 0.4f)
        {
            if (_audioSource == null) return;

            if (Mathf.Approximately(gait, 0f) || !_controller.isGrounded)
            {
                _soundPlayback = 0f;
                return;
            }

            _soundPlayback += Time.deltaTime;

            if (gait >= error && gait <= 1f + error)
            {
                if (_soundPlayback >= _walkDelayTime)
                {
                    PlayRandomClip(_walkSounds);
                    _soundPlayback = 0f;
                }
                return;
            }

            if (gait >= 1f + error && gait <= 2f + error)
            {
                if (_soundPlayback >= _sprintDelayTime)
                {
                    PlayRandomClip(_sprintSounds);
                    _soundPlayback = 0f;
                }
            }
        }

        void PlayRandomClip(List<AudioClip> clips)
        {
            if (clips == null || clips.Count == 0) return;

            _audioSource.PlayOneShot(clips[Random.Range(0, clips.Count)]);
        }
    }
}