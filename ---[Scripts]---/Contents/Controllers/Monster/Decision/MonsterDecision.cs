using UnityEngine;


namespace Scripts.Contents.Controllers.Monster
{
    /*
     * File: MonsterDecision.cs
     * Desc: 몬스터 행동 결정 시스템
     */
    public sealed class MonsterDecision
    {
        readonly MonsterMemory _memory;
        readonly MonsterContext _context;
        readonly MonsterPerception _perception;
        readonly MonsterHealth _health;

        public MonsterDecisionType CurrentDecision { get; set; }

        public MonsterDecision(MonsterContext context, MonsterMemory memory, MonsterPerception perception)
        {
            _memory = memory;
            _context = context;
            _perception = perception;
            _context.Monster.TryGetComponent(out _health);
        }

        /// <summary>
        /// 매 프레임마다 현재 상태를 평가하고 결정
        /// </summary>
        public void Tick() { CurrentDecision = Evaluate(); }

        /// <summary>
        /// 현재 상태를 평가하고 결정
        /// </summary>
        MonsterDecisionType Evaluate() => EvaluateMelee();

        // 스캐브런: 카르마가 높을수록 타겟을 놓친 뒤 수색/배회 없이 제자리에 머무는 개체가 늘어난다. 개체당 1회만 굴린다.
        readonly float _stayRoll = Random.value;

        // 근접 거리 안이면 Attack, 아니면 끝까지 Chase.
        MonsterDecisionType EvaluateMelee()
        {
            if (_memory.HasTarget)
            {
                float dist = Vector3.Distance(_context.Transform.position, _memory.CurrentTarget.position);
                return dist <= _context.Monster.AttackRange ? MonsterDecisionType.Attack : MonsterDecisionType.Chase;
            }

            if (MissionManager.Mode == RaidMode.Scav && _stayRoll < Managers.Game.Trader.GetScavStayChance())
                return MonsterDecisionType.Idle;

            if (_memory.HasLastKnownPosition) return MonsterDecisionType.Search;

            return MonsterDecisionType.Patrol;
        }
    }
}