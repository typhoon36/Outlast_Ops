using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using Scripts.Contents.Controllers.Player.Animation;
using Scripts.Utils;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Scripts.Controller.Player
{
    // Owns physical locomotion (CharacterController), the Gait animator
    // parameter, and footstep audio. Note: the original TacticalShooterPlayer
    // never actually moved the transform - it only fed moveInput into the
    // animation blend, since the Kinemation pack ships as an animation demo,
    // not a full locomotion controller. The stub already had
    // [RequireComponent(typeof(CharacterController))], so real movement is
    // added here to make the character actually walk/sprint, not just play
    // the matching animation in place.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)]  float _walkSpeed = 3.5f;
        [SerializeField, Min(0f)]  float _sprintSpeed = 6.5f;
        [SerializeField]  float _gravity = -18f;
        [SerializeField, Min(0f)]  float _gaitSmoothing = 6f;
        [SerializeField, Min(0f)]  float _walkDelayTime = .4f;
        [SerializeField, Min(0f)]  float _sprintDelayTime = .4f;

        [Header("Footstep Sounds")]
        [SerializeField]  List<AudioClip> _walkSounds;
        [SerializeField]  List<AudioClip> _sprintSounds;

         CharacterController _controller;
         Animator _animator;
         AudioSource _audioSource;
         PlayerProceduralAnimation _proceduralAnimation;

         float _verticalVelocity;
         float _soundPlayback;
         bool _wantsToSprint;

         void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();
            _audioSource = GetComponent<AudioSource>();
            _proceduralAnimation = GetComponent<PlayerProceduralAnimation>();
        }

        // PlayerController calls this on action-start (reload/inspect/etc.)
        // so an active action always cancels a pending sprint, same as the
        // original _hasActiveAction -> _wantsToSprint = false behaviour.
        public void SetSprintWanted(bool wantsToSprint)
        {
            _wantsToSprint = wantsToSprint;
        }

        public void UpdateMove(Vector2 moveInput)
        {
            // Procedural animation still needs the raw input for the
            // idle/walk pose blend, independent of whether we're actually
            // sprinting this frame.
            _proceduralAnimation.moveInput = moveInput;

            float desiredGait = GetDesiredGait(moveInput);

            ApplyMovement(moveInput, desiredGait);
            UpdateGaitParameter(desiredGait);
            PlayMovementSounds(desiredGait);
        }

        // Ported 1:1 from TacticalShooterPlayer.GetDesiredGait() - sprint only
        // "sticks" while still holding forward input, otherwise it cancels
        // itself instead of leaving the character stuck at sprint gait.
         float GetDesiredGait(Vector2 moveInput)
        {
            float desiredGait = moveInput.magnitude > 0f ? 1f : 0f;

            if (_wantsToSprint)
            {
                if (moveInput.y > 0f) desiredGait = 2f;
                else _wantsToSprint = false;
            }

            return desiredGait;
        }

         void ApplyMovement(Vector2 moveInput, float gait)
        {
            Vector3 direction = transform.TransformDirection(new Vector3(moveInput.x, 0f, moveInput.y));
            float speed = gait >= 2f ? _sprintSpeed : _walkSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += _gravity * Time.deltaTime;

            Vector3 velocity = direction.normalized * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            _animator.SetBool(FpsUtil.anim_IsInAir._hash, !_controller.isGrounded);
        }

         void UpdateGaitParameter(float desiredGait)
        {
            float gait = _animator.GetFloat(FpsUtil.anim_Gait._hash);
            gait = KMath.FloatInterp(gait, desiredGait, _gaitSmoothing, Time.deltaTime);
            _animator.SetFloat(FpsUtil.anim_Gait._hash, gait);
        }

        // Ported from TacticalShooterPlayer.PlayMovementSounds(), but gated on
        // _controller.isGrounded instead of an animator "IsInAir" read-back -
        // the controller already knows this directly, so there's no need to
        // round-trip through the Animator to ask a question we can answer here.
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

            // Note: the original used Random.Range(0, list.Count - 1), which
            // is an exclusive upper bound - it never actually picks the last
            // clip in the list. Using clips.Count here fixes that off-by-one.
            _audioSource.PlayOneShot(clips[Random.Range(0, clips.Count)]);
        }
    }
}