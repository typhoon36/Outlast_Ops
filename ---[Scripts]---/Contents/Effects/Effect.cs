using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * File : Effect.cs
 * Desc : Effect 관련 스크립트의 부모.
 * 오브젝트와 자식에 있는 ParticleSystem을 모두 가져와 활성화될 때 재생하고, 비활성화될 때 정지한다.
 * 루트에 ParticleSystem이 없고 자식(Smoke/Flame/Flash 등)에 파티클이 있는 그룹 프리팹(ExplosionGroup)도 지원한다.
 */
namespace Scripts.Contents.Effects
{
    public class Effect : MonoBehaviour
    {
        protected ParticleSystem[] _particles;

        protected virtual void Awake()
        {
            _particles = GetComponentsInChildren<ParticleSystem>(true);

            if (_particles.Length == 0)
            {
                Debug.LogWarning($"[Effect] ParticleSystem이 없습니다: {name}", this);
            }
        }

        void OnEnable()
        {
            if (_particles == null) return;

            foreach (ParticleSystem particle in _particles)
            {
                // 씬 정리 중 이미 파괴된 파티클, 꺼진 자식은 건너뛴다. (Unity 객체라 == null로 비교)
                if (particle == null || particle.gameObject.activeInHierarchy == false) continue;

                particle.Play(false);
            }
        }

        void OnDisable()
        {
            if (_particles == null) return;

            foreach (ParticleSystem particle in _particles)
            {
                if (particle == null) continue;

                particle.Stop(false);
            }
        }
    }
}