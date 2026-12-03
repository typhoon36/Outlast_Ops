using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using System;
using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Weapon
{ 
    /*
     * File : WeaponWay.cs
     * Desc : 무기 스웨이(흔들림)용 스프링 설정 구조체(Weaponway)와 이동/조준 프리셋.
     */
    [Serializable]
    public struct Weaponway
    {
        public VectorSpring position;
        public VectorSpring rotation;
        public Vector3 clampPosition;
        public Vector3 clampRotation;
        public float dampingFactor;
        public float adsScale;

        public static Weaponway Identity = new Weaponway()
        {
            position = VectorSpring.identity,
            rotation = VectorSpring.identity,
            dampingFactor = 0
        };

        public static Weaponway ShooterAimPreset = new Weaponway()
        {
            position = new VectorSpring()
            {
                damping = new Vector3(0.4f, 0.4f, 0.4f),
                stiffness = new Vector3(0.4f, 0.4f, 0.8f),
                speed = new Vector3(7f, 7f, 7f),
                scale = new Vector3(1f, 1f, 1f),
            },
            rotation = new VectorSpring()
            {
                damping = new Vector3(0.4f, 0.4f, 0.3f),
                stiffness = new Vector3(0.8f, 0.8f, 0.8f),
                speed = new Vector3(15f, 20f, 15f),
                scale = new Vector3(-2f, 2f, -2f),
            },
            dampingFactor = 8f
        };

        public static Weaponway shooterMovePreset = new Weaponway()
        {
            position = new VectorSpring()
            {
                damping = new Vector3(0.4f, 0.4f, 0.4f),
                stiffness = new Vector3(0.8f, 0.8f, 0.8f),
                speed = new Vector3(7f, 7f, 7f),
                scale = new Vector3(1f, 0f, 1f),
            },
            rotation = new VectorSpring()
            {
                damping = new Vector3(0.4f, 0.4f, 0.4f),
                stiffness = new Vector3(0.8f, 0.8f, 0.8f),
                speed = new Vector3(12f, 12f, 12f),
                scale = new Vector3(2f, 2f, -2f),
            },
            dampingFactor = 8f
        };

    }
}