using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * File : Effect.cs
 * Desc : Effect 관련 스크립트의 부모.
 * ParticleSystem을 가져와 활성화될 때 재생하고, 비활성화될 때 정지한다.
 */

namespace Scripts.Contents.Effects
{
    public class Effect : MonoBehaviour
    {
        protected ParticleSystem _particle;

        protected virtual void Awake()
        {
            _particle = GetComponent<ParticleSystem>();
        }

        void OnEnable() { _particle.Play(); }
        void OnDisable() { _particle.Stop(); }
    }
}