using System;
using UnityEngine;



namespace Scripts.Contents.Effects
{
    /*  ParticleSystem의 물리적 접촉이 필요할 때 사용 */
    public class EffectParticle : Effect
    {
        Action _onParticleCollider;

        // 설정
        public void SetInfo(Action onParticleCollider)
            => _onParticleCollider = onParticleCollider;

        // 파티클 접촉 시 호출
        void ParticleCollider()
        {
            if (_onParticleCollider.IsNull() == false)
            {
                _onParticleCollider.Invoke();
                _onParticleCollider = null;
            }
            else if (_onParticleCollider.IsNull())
            {
                Debug.LogError("EffectParticle.cs: _onParticleCollider is null");
                return;           
            }
        }

        // 파티클 물리적 접촉 확인
        void OnParticleCollision(GameObject other)
        {
            // 플레이어가 접촉하면 True
            if (other.CompareTag("Player")) ParticleCollider();
            //플레이어가 아닌 다른 오브젝트가 접촉하면 False
            else return;
        }
    }
}
