using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Scripts.Contents.Controllers.Monster
{
    /* 
     * 폭발 좀비: 
     * 사거리 진입 -> 점화(이동 불가) -> fuse 후 폭발. 점화 중 사망해도 폭발. 
     */
    [AddComponentMenu("Scripts/Monster/ExploderController")]
    public class ExploderController : MonsterController
    {
        [Header("Exploder")]
        [SerializeField, FormerlySerializedAs("_meleeRange")] float _triggerRange = 1.8f;
        [SerializeField] float _fuseSec = 1.2f;
        [SerializeField] float _blastRadius = 5f;
        [SerializeField] int _blastDamageMax = 90;
        [SerializeField] int _blastDamageMin = 15;
        [SerializeField] int _blastPenetration = 40;
        [SerializeField] float _blastNoiseRadius = 40f;
        [SerializeField] GameObject _blastVfxPrefab;
        [SerializeField, Min(0.5f)] float _blastVfxLifetime = 5f;   // 폭발 이펙트를 남겨 둘 시간(초). 지나면 파괴한다.
        [SerializeField] LayerMask _hitMask = ~0;
        [SerializeField] float _concussionMaxSec = 8f;  // 폭발 중심
        [SerializeField] float _concussionMinSec = 2f;  // 반경 끝

        static readonly (Define.BodyPart part, float share)[] BlastParts =
        {
            (Define.BodyPart.Thorax, 0.30f), (Define.BodyPart.Stomach, 0.20f),
            (Define.BodyPart.LeftArm, 0.10f),  (Define.BodyPart.RightArm, 0.10f),
            (Define.BodyPart.LeftLeg, 0.15f), (Define.BodyPart.RightLeg, 0.15f),
        };

        float _fuseEndTime;
        bool _exploded;

        public bool FuseActive => _fuseEndTime > 0f && !_exploded;
        public override float AttackRange => _triggerRange;
        public override bool WillExplodeOnDeath => FuseActive;
        public override void ExplodeOnDeath() => Explode();

        public override void AttackTick(ref float nextAttackTime)
        {
            if (Time.time >= nextAttackTime && Time.time >= FireBlockedUntil)
            {
                StartFuse();
            }
        }

        /// <summary>
        /// 점화 중엔 AI 틱 중단 + 이동 불가, 시간이 되면 폭발
        /// </summary>
        protected override bool TickOverride()
        {
            if (!FuseActive) return false;

            //점화가 시작되니 멈추고
            StopAgent();

            if (Time.time >= _fuseEndTime) Explode();

            return true;
        }

        void StopAgent()
        {
            if (Context.Agent.enabled && Context.Agent.isOnNavMesh) Context.Agent.isStopped = true;
        }

        /// <summary>
        /// 점화 시작
        /// </summary>
        void StartFuse()
        {
            if (FuseActive || _exploded) return;
            _fuseEndTime = Time.time + _fuseSec;

            StopAgent();
            MonsterAnim.PlayAttack();
            Context.Voice.OnSpotted();

            //주위 몬스터들에게 알려줌
            NoiseAlertSystem.Emit(transform.position, 15f);
        }

        /// <summary>
        /// 반경 내 플레이어에게 거리 감쇠 피해. 
        /// 벽 뒤는 피해 없음.
        /// </summary>
        void Explode()
        {
            if (_exploded) return;

            _exploded = true;
            _fuseEndTime = 0f;

            Vector3 center = transform.position + Vector3.up * 1f;
            int blockMask = 1 << (int)Define.Layer.Block;

            NoiseAlertSystem.Emit(transform.position, _blastNoiseRadius);
            Managers.Sound.PlayAtPoint("SFX/Zombie_Explosion", transform.position);

            if (_blastVfxPrefab != null)
            {
                GameObject vfx = Instantiate(_blastVfxPrefab, center, Quaternion.identity);
                Destroy(vfx, _blastVfxLifetime);   // 정리하지 않으면 폭발할 때마다 씬에 계속 쌓인다
            }

            var done = new HashSet<Transform>();
            foreach (Collider coll in Physics.OverlapSphere(center, _blastRadius, _hitMask, QueryTriggerInteraction.Ignore))
            {
                IDamageable target = coll.GetComponentInParent<IDamageable>();
                if (target == null || target is MonsterHealth) continue;
                if (!done.Add(coll.transform.root)) continue;

                Vector3 chest = coll.transform.root.position + Vector3.up * 1.2f;
                float dist = Vector3.Distance(center, chest);
                if (dist > _blastRadius) continue;
                if (Physics.Linecast(center, chest, blockMask)) continue;

                float k = 1f - Mathf.Clamp01(dist / _blastRadius);
                float total = Mathf.Lerp(_blastDamageMin, _blastDamageMax, k);
                Vector3 dir = (chest - center).normalized;

                if (target is PlayerHealth)
                {
                    Managers.Game.Health.ApplyConcussion(Mathf.Lerp(_concussionMinSec, _concussionMaxSec, k));

                    foreach (var (part, share) in BlastParts)
                    {
                        target.TakeDamage(MakeBlastDamage(Mathf.Max(1, Mathf.RoundToInt(total * share)), part, chest, dir, 0.15f));
                    }
                }
                else
                {
                    target.TakeDamage(MakeBlastDamage(Mathf.RoundToInt(total), Define.BodyPart.Thorax, chest, dir, 0f));
                }
            }

            Destroy(gameObject);
        }

        DamageInfo MakeBlastDamage(int amount, Define.BodyPart part, Vector3 point, Vector3 dir, float bleed)
        => new DamageInfo
        {
            amount = amount,
            hitPart = part,
            penetration = _blastPenetration,
            armorDamage = 5,
            bleedChance = bleed,
            heavyBleedChance = bleed * 0.3f,
            attacker = gameObject,
            hitPoint = point,
            hitDirection = dir,
            distance = 0f,
        };
    }
}