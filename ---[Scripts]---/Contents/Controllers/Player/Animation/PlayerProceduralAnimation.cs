using KINEMATION.KShooterCore.Runtime;
using KINEMATION.Shared.KAnimationCore.Runtime.Attributes;
using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using Scripts.Contents.Controllers.Player.Weapon;
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Experimental.Animations;
using UnityEngine.Playables;

namespace Scripts.Contents.Controllers.Player.Animation
{
    /*
     * File : PlayerProceduralAnimation.cs
     * Desc : 플레이어 절차적 애니메이션 구성 요소.
     *        스켈레톤 본 참조 구조체(SpineBone, SpineBoneAtom 등)와, 조준/IK/척추 각도 분배를
     *        PlayerJob에 반영하는 PlayerProceduralAnimation을 포함한다.
     */
    [Serializable]
    public struct SpineBone
    {
        public Transform bone;
        public Vector2 clampedAngle;
        [HideInInspector] public Vector2 cachedClampedAngle;
    }

    public struct SpineBoneAtom
    {
        public TransformStreamHandle handle;
        public Vector2 clampedAngle;
    }

    [Serializable]
    public struct TacSkeletonBones
    {
        public Transform ikHandGun;
        public Transform ikHandGunAdditive;

        public Transform headBone;
        public Transform camera;

        public Transform ikRightHand;
        public Transform ikLeftHand;
        public Transform rightHand;
        public Transform leftHand;
        public Transform spineRoot;

        [Unfold] public List<SpineBone> lookUpBones;
        [Unfold] public List<SpineBone> lookRightBones;
    }


    [Serializable]
    public struct FPSSkeletonBones
    {
        public Transform ikHandGun;
        public Transform ikHandGunAdditive;

        public Transform headBone;
        public Transform camera;

        public Transform ikRightHand;
        public Transform ikLeftHand;
        public Transform rightHand;
        public Transform leftHand;
        public Transform spineRoot;

        [Unfold] public List<SpineBone> lookUpBones;
        [Unfold] public List<SpineBone> lookRightBones;
    }

    // PlayerController.Start()가 UpdateAnimationSettings()를 호출하므로, 이 컴포넌트의 Start()
    // (_animator/_job/_playable 생성)가 먼저 실행되도록 실행 순서를 앞당긴다.
    [DefaultExecutionOrder(-100)]
    public class PlayerProceduralAnimation : MonoBehaviour
    {
        [Header("Inputs")]
        [Range(0f, 1f)] public float aimWeight = 0f;
        [Range(-90f, 90f)] public float pitchInput = 0f;
        [Range(-90, 90f)] public float yawInput = 0f;
        [Range(-90, 90f)] public float leanInput = 0f;
        [Range(0f, 1f)] public float spineStabilization = 0f;
        [HideInInspector] public Vector2 deltaLookInput;
        [HideInInspector] public Vector2 moveInput = Vector2.zero;

        [Header("Bone References")]
        public TacSkeletonBones bones;

        protected PlayerJob _job;
        protected AnimationScriptPlayable _playable;
        protected AnimationPlayableOutput _tacOutput;

        protected Animator _animator;
        protected IkMotionPlayer _ikMotionPlayer = new IkMotionPlayer();

        public void UpdateRightHandPose(KTransform rightHandPose)
        {
            _job.cachedIkHandGunRight = rightHandPose;
        }

        public void UpdateAimPoint(KTransform newAimPointTransform)
        {
            _job.aimPointTransform = newAimPointTransform;
        }

        public void PlayIkMotion(IKMotion newMotion)
        {
            _ikMotionPlayer.PlayIkMotion(newMotion);
        }

        public void UpdateAnimationSettings(WeaponController weapon)
        {
            _job._weaponSettings = weapon.tacWeaponSettings;

            if (weapon.BaseIdlePose != null)
            {
                weapon.BaseIdlePose.SampleAnimation(_animator.gameObject, 0f);

                Transform pelvis = bones.spineRoot.parent;
                _job.stablePelvisRotation = Quaternion.Inverse(_animator.transform.rotation) * pelvis.rotation;
            }

            _playable.SetJobData(_job);
        }

        protected void Start()
        {
            _animator = GetComponentInChildren<Animator>();
            _job = new PlayerJob();

            _job.lookUpBones
                = new NativeArray<SpineBoneAtom>(bones.lookUpBones.Count, Allocator.Persistent);
            for (int i = 0; i < bones.lookUpBones.Count; i++)
            {
                _job.lookUpBones[i] = new SpineBoneAtom()
                {
                    handle = _animator.BindStreamTransform(bones.lookUpBones[i].bone),
                    clampedAngle = bones.lookUpBones[i].clampedAngle
                };
            }

            _job.lookRightBones = new NativeArray<SpineBoneAtom>(bones.lookRightBones.Count, Allocator.Persistent);
            for (int i = 0; i < bones.lookRightBones.Count; i++)
            {
                _job.lookRightBones[i] = new SpineBoneAtom()
                {
                    handle = _animator.BindStreamTransform(bones.lookRightBones[i].bone),
                    clampedAngle = bones.lookRightBones[i].clampedAngle
                };
            }

            _job.SetupIkBones(_animator, bones);

            _playable = AnimationScriptPlayable.Create(_animator.playableGraph,
                _job);

            _tacOutput = AnimationPlayableOutput.Create(_animator.playableGraph,
                "ShooterOutput", _animator);
            _tacOutput.SetSourcePlayable(_playable);
            _tacOutput.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
        }

        protected void Update()
        {
            _ikMotionPlayer.ProcessIkMotion();

            _job.aimingWeight = aimWeight;
            _job.spineStabilization = spineStabilization;

            Vector3 prevLookInput = _job.lookInput;
            _job.lookInput = new Vector3(yawInput, pitchInput, leanInput);
            _job.deltaLookInput = _job.lookInput - prevLookInput;

            _job._ikMotion = _ikMotionPlayer.IkMotion;
            _job.moveInput = moveInput;

            _job.UpdateJob(_playable);
            _playable.SetJobData(_job);
        }

        protected void OnDestroy()
        {
            if (_job.lookUpBones.IsCreated) _job.lookUpBones.Dispose();
            if (_job.lookRightBones.IsCreated) _job.lookRightBones.Dispose();
        }

        protected void ApplyAngleDistribution(List<SpineBone> spineBones)
        {
            int count = spineBones.Count;
            int adjustStartIndex = 0;

            Vector2 angleToDistribute = Vector2.zero;

            bool bShallDistribute = false;
            bool bDistributeForX = false;

            for (int i = 0; i < count; i++)
            {
                var element = spineBones[i];

                angleToDistribute.x += Mathf.Abs(element.clampedAngle.x);
                angleToDistribute.y += Mathf.Abs(element.clampedAngle.y);

                if (!Mathf.Approximately(element.cachedClampedAngle.x, element.clampedAngle.x))
                {
                    adjustStartIndex = i + 1;
                    bShallDistribute = true;
                    bDistributeForX = true;
                    break;
                }

                if (!Mathf.Approximately(element.cachedClampedAngle.y, element.clampedAngle.y))
                {
                    adjustStartIndex = i + 1;
                    bShallDistribute = true;
                    break;
                }
            }

            if (bShallDistribute)
            {
                for (int i = adjustStartIndex; i < count; i++)
                {
                    var element = spineBones[i];

                    if (bDistributeForX)
                    {
                        element.clampedAngle.x = (90f - angleToDistribute.x) / (count - adjustStartIndex);
                    }
                    else
                    {
                        element.clampedAngle.y = (90f - angleToDistribute.y) / (count - adjustStartIndex);
                    }

                    spineBones[i] = element;
                }
            }

            for (int i = 0; i < count; i++)
            {
                var element = spineBones[i];
                element.cachedClampedAngle.x = element.clampedAngle.x;
                element.cachedClampedAngle.y = element.clampedAngle.y;
                spineBones[i] = element;
            }
        }

        protected void OnValidate()
        {
            ApplyAngleDistribution(bones.lookUpBones);
            ApplyAngleDistribution(bones.lookRightBones);
        }

    }
}