using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*Effect 관련 스크립트의 부모.*/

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