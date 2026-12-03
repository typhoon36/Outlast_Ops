using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Experimental.Animations;
using UnityEngine.Playables;

/*
 * File : WeaponBone.cs
 * Desc : 무기 본(ik_hand_gun)을 손 IK 본에 맞추는 애니메이션 잡(WeaponBoneJob)과,
 *        이를 애니메이션 그래프에 연결하는 WeaponBone 컴포넌트.
 */
public struct WeaponBoneJob : IAnimationJob
{
    public TransformStreamHandle _weaponBoneHandle;
    public TransformStreamHandle _rightHandIkBoneHandle;
    public TransformStreamHandle _rightHandBoneHandle;

    [ReadOnly] public float weight;

    public void ProcessAnimation(AnimationStream stream)
    {
        if (!_weaponBoneHandle.IsValid(stream) || !_rightHandIkBoneHandle.IsValid(stream)
                                              || !_rightHandBoneHandle.IsValid(stream)) return;


        KTransform weaponTransform = KAnimationMath.GetTransform(stream, _weaponBoneHandle);
        weaponTransform = KAnimationMath.GetTransform(stream, _rightHandIkBoneHandle)
            .GetRelativeTransform(weaponTransform, false);

        weaponTransform = KAnimationMath.GetTransform(stream, _rightHandBoneHandle)
            .GetWorldTransform(weaponTransform, false);
        weaponTransform = KTransform.Lerp(KAnimationMath.GetTransform(stream, _weaponBoneHandle),
            weaponTransform, weight);

        _weaponBoneHandle.SetPosition(stream, weaponTransform.position);
        _weaponBoneHandle.SetRotation(stream, weaponTransform.rotation);
    }

    public void ProcessRootMotion(AnimationStream stream) { }

}

[ExecuteInEditMode]
public class WeaponBone : MonoBehaviour
{
    [Tooltip("Use this to control the influence of this component.")]
    [SerializeField][Range(0f, 1f)] protected float weight = 1f;

    [Tooltip("This bone contains baked weapon movement (e.g., ik_hand_gun).")]
    [SerializeField] protected Transform weaponBone;
    [Tooltip("This bone contains baked right hand movement (e.g., ik_hand_r).")]
    [SerializeField] protected Transform rightHandIkBone;
    [Tooltip("This is the right hand bone (e.g., hand_r).")]
    [SerializeField] protected Transform rightHandBone;

    protected AnimationScriptPlayable _playable;
    protected WeaponBoneJob _job;

    protected Animator _animator;
    protected bool _isInitialized;

    protected const string WeaponBoneName = "ik_hand_gun";
    protected const string RightHandIkBoneName = "ik_hand_r";
    protected const string RightHandBoneName = "hand_r";

    protected void FindBoneByName(Transform search, ref Transform bone, string boneName)
    {
        if (search.name.Equals(boneName))
        {
            bone = search;
            return;
        }

        for (int i = 0; i < search.childCount; i++)
        {
            FindBoneByName(search.GetChild(i), ref bone, boneName);
        }
    }

    protected void OnEnable()
    {
        if (Application.isPlaying) return;

        if (weaponBone == null)
        {
            FindBoneByName(transform.root, ref weaponBone, WeaponBoneName);
        }

        if (rightHandIkBone == null)
        {
            FindBoneByName(transform.root, ref rightHandIkBone, RightHandIkBoneName);
        }

        if (rightHandBone == null)
        {
            FindBoneByName(transform.root, ref rightHandBone, RightHandBoneName);
        }
    }

    void Start()
    {
        if (!Application.isPlaying) return;

        _animator = transform.root.GetComponentInChildren<Animator>();
        if (_animator == null) return;

        _job = new WeaponBoneJob()
        {
            _weaponBoneHandle = _animator.BindStreamTransform(weaponBone),
            _rightHandIkBoneHandle = _animator.BindStreamTransform(rightHandIkBone),
            _rightHandBoneHandle = _animator.BindStreamTransform(rightHandBone),
            weight = 1f
        };

        _playable = AnimationScriptPlayable.Create(_animator.playableGraph, _job);
        var output = AnimationPlayableOutput.Create(_animator.playableGraph, "Weapon Bone",
            _animator);
        output.SetSourcePlayable(_playable);
        output.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);

        _isInitialized = true;
    }

     void Update()
    {
        if (!_isInitialized) return;

        _job.weight = weight;
        _playable.SetJobData(_job);
    }
}
