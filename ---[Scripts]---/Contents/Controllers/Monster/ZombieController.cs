using UnityEngine;

namespace Scripts.Contents.Controllers.Monster
{
    /* 
     * 근접 공격 좀비: 
     * - 휘두르기 시작 -> windup 후 판정 -> AttackInterval 대기 
     */
    [AddComponentMenu("Scripts/Monster/ZombieController")]
    public class ZombieController : MonsterController
    {
        [Header("Melee")]
        [SerializeField] float _meleeRange = 1.8f;
        [SerializeField] float _meleeWindupSec = 0.6f;
        [SerializeField] float _meleeHitAngleDeg = 60f;
        [SerializeField] float _meleeBleedChance = 0.25f;
        [SerializeField] int _attackDamage = 15;
        [SerializeField] int _attackPenetration = 10;
        [SerializeField] float _aimHeight = 1.2f;
        [SerializeField] LayerMask _hitMask = ~0;

        static readonly RaycastHit[] s_hits = new RaycastHit[8];
        float _swingHitTime;

        public override float AttackRange => _meleeRange;

        protected override void OnInit()
        {
            if (_stat != null && _stat.AttackDamage > 0) _attackDamage = _stat.AttackDamage;
        }

        public override void AttackReset() => _swingHitTime = 0f;

        public override void AttackTick(ref float nextAttackTime)
        {
            if (_swingHitTime > 0f)
            {
                if (Time.time < _swingHitTime) return;
                _swingHitTime = 0f;
                ApplyMeleeHit();
                nextAttackTime = Time.time + AttackInterval;
                return;
            }

            if (Time.time < nextAttackTime) return;
            if (Time.time < FireBlockedUntil) return; // 피격 경직

            MonsterAnim.PlayAttack();
            Context.Voice.OnAttack();
            _swingHitTime = Time.time + _meleeWindupSec;
        }

        // 근접 판정. 범위 밖/몸이 안 돌아감/벽 뒤면 헛스윙. 다른 몬스터는 투과, 벽은 차단.
        void ApplyMeleeHit()
        {
            if (_health != null && _health.IsDead) return;
            if (Memory == null || !Memory.HasTarget) return;

            Transform target = Memory.CurrentTarget;
            Vector3 origin = transform.position + Vector3.up * _aimHeight;
            Vector3 to = target.position + Vector3.up * _aimHeight - origin;
            float dist = to.magnitude;
            float reach = _meleeRange + 0.3f;
            if (dist < 0.03f || dist > reach) return;

            Vector3 flat = to; flat.y = 0f;
            if (flat.sqrMagnitude > 0.001f && Vector3.Angle(transform.forward, flat) > _meleeHitAngleDeg) return;

            Vector3 dir = to / dist;
            int n = Physics.RaycastNonAlloc(origin, dir, s_hits, reach, _hitMask, QueryTriggerInteraction.Ignore);

            bool found = false;
            RaycastHit best = default;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = s_hits[i];
                if (h.collider.transform.root == transform.root) continue;
                if (h.collider.GetComponentInParent<MonsterHealth>() != null) continue;
                if (!found || h.distance < best.distance) { best = h; found = true; }
            }
            if (!found) return;

            IDamageable damageable = best.collider.GetComponentInParent<IDamageable>();
            if (damageable == null) return;

            BodyPartTag partTag = best.collider.GetComponentInParent<BodyPartTag>();
            Define.BodyPart hitPart = partTag != null ? partTag.part : Define.BodyPart.Thorax;

            damageable.TakeDamage(new DamageInfo
            {
                amount = _attackDamage,
                hitPart = hitPart,
                penetration = _attackPenetration,
                armorDamage = 0,
                bleedChance = _meleeBleedChance,
                heavyBleedChance = 0f,
                attacker = gameObject,
                hitPoint = best.point,
                hitDirection = dir,
                distance = best.distance,
            });
        }
    }
}
