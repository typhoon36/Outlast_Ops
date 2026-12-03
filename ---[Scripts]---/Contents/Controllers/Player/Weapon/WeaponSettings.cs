using System;
using System.Collections.Generic;
using KINEMATION.Shared.KAnimationCore.Runtime.Attributes;
using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using KINEMATION.KShooterCore.Runtime.Camera;
using KINEMATION.ProceduralRecoilAnimationSystem.Runtime;
using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Weapon
{ 
    /*
     * File : WeaponSettings.cs
     * Desc : 무기별 애니메이션/오프셋/스웨이 설정을 담는 ScriptableObject(WeaponSettings).
     *        포함 타입: CurveAnimIntensity(애니메이션 곡선 강도 구조체)
     */
    [Serializable]
    public struct CurveAnimIntensity
    {
        [Range(0f, 1f)] public float _stand;
        [Range(0f, 1f)] public float _aim;
        [Range(0f, 1f)] public float _fire;
    }

    [CreateAssetMenu(fileName = "NewWeaponSetting")]
    public class WeaponSettings : ScriptableObject
    {
        public string _name = string.Empty;

        [Tab("Animation")]
        public bool _isOneHanded = false;

        [Header("Controllers")]
        public RuntimeAnimatorController _playerAnim;
        public RuntimeAnimatorController _weaponAnim;
        [Min(0)] public float _drawSpeed = 1;
        [Header("Offsets")]
        public Quaternion weaponRotationOffset = Quaternion.identity;
        public KTransform weaponOffset = KTransform.Identity;
        public KTransform rightHandOffset = KTransform.Identity;
        public KTransform leftHandOffset = KTransform.Identity;

        [Header("Pistol Quick Draw")]
        public KTransform quickDrawOffset = KTransform.Identity;
        public KTransform quickDrawRightHandOffset = KTransform.Identity;

        [Header("Weapon Sway")]
        public Weaponway movementSway = Weaponway.shooterMovePreset;
        public Weaponway aimingSway = Weaponway.ShooterAimPreset;

        [Header("Procedural Movement")]
        public CurveAnimIntensity idleIntensity = new CurveAnimIntensity()
        {
            _stand = 1f,
            _aim = 1f,
            _fire = 1f
        };

        public CurveAnimIntensity walkIntensity = new CurveAnimIntensity()
        {
            _stand = 1f,
            _aim = 1f,
            _fire = 1f
        };

        [Header("Sprinting")]
        public KTransform sprintPoseOffset = KTransform.Identity;

        [Header("Aiming")]
        [Min(0f)] public float aimingSpeed;
        [Min(0f)] public float aimFov = 70f;

        [Tab("Firing")]

        [Header("Recoil")]
        public RecoilAnimData recoilData;
        public FPSCameraShake recoilShake;
        [Min(0f)] public float fireRate;

        [Header("Fire mode")]
        public bool supportsFullAuto = false;
        public int burstRounds = 0;
        public int ammoCapacity;

        [Header("Hit Detection")]
        [Min(0f)] public float range = 100f;
        public LayerMask hitMask = ~0;
        public GameObject impactEffectPrefab;
        public GameObject bloodEffectPrefab;

        [Header("Noise (총소리가 몬스터에게 들리는 반경, m)")]
        [Min(0f)] public float fireNoiseRadius = 30f;
        [Min(0f)] public float suppressedFireNoiseRadius = 8f;


        [Tab("Sound")]
        [Header("Fire")]
        public Vector2 firePitchRange = Vector2.one;
        public Vector2 fireVolumeRange = Vector2.one;
        public AudioClip fireModeSwitchSound;
        public List<AudioClip> fireSounds;
        public List<AudioClip> suppressedFireSounds;

        [Header("Aiming")]
        public AudioClip aimInSound;
        public AudioClip aimOutSound;

        [Header("Draw/Holster")]
        public AudioClip drawSound;
        public AudioClip holsterSound;
        public AudioClip quickDrawSound;
        public AudioClip quickHolsterSound;

        [Header("Reload")]
        public AudioClip reloadEmptySound;
        public AudioClip reloadTacSound;
        public AudioClip reloadLoopSound;
        public AudioClip reloadEndSound;

        [Header("Actions")]
        public AudioClip magCheckSound;
        public AudioClip inspectSound;

        public AudioClip deployAttachmentSound;
        public AudioClip stowAttachmentSound;
    }
}