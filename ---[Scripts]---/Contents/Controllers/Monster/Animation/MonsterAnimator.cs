using System.Collections.Generic;
using UnityEngine;

namespace Scripts.Contents.Controllers.Monster
{
    /*
     * File : MonsterAnimator
     * 
     * Desc : 
     * - 몬스터 애니메이터 파라미터 헬퍼
     * - Animator Controller에 없는 파라미터는 호출을 건너뜁니다.
     * 
     * 코드 규칙: 몬스터 관련은 sealed로 외부 접근 차단해야 코드혼동을 줄임.
     */
    public sealed class MonsterAnimator
    {
        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int HitHash = Animator.StringToHash("Hit");
        static readonly int DeathHash = Animator.StringToHash("Death");
        static readonly int IsDeadHash = Animator.StringToHash("IsDead");

        readonly Animator _animator;
        readonly HashSet<int> _params = new HashSet<int>();

        public MonsterAnimator(Animator animator)
        {
            _animator = animator;
            if (_animator == null || _animator.runtimeAnimatorController == null) return;

            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                _params.Add(parameter.nameHash);
            }
        }

        public void SetSpeed(float speed)
        {
            if (_animator.IsNull() == true || !_params.Contains(SpeedHash)) return;

            _animator.SetFloat(SpeedHash, speed);
        }

        public void PlayAttack() => Trigger(AttackHash);
        public void PlayHit() => Trigger(HitHash);

        public void PlayDeath()
        {
            Trigger(DeathHash);

            if (_animator.IsNull() == false && _params.Contains(IsDeadHash))
            {
                _animator.SetBool(IsDeadHash, true);
            }
        }

        void Trigger(int hash)
        {
            if (_animator == null || !_params.Contains(hash)) return;

            _animator.SetTrigger(hash);
        }
    }
}
