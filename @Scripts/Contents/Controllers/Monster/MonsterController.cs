using KINEMATION.KShooterCore.Runtime.Character;
using KINEMATION.KShooterCore.Runtime.Weapon;
using UnityEngine;
using UnityEngine.AI;


/*
 * 몬스터 컨트롤러
 * - 몬스터의 상태와 행동을 관리하는 핵심 클래스
 * - 몬스터의 위치, 이동, 공격 등 다양한 기능을 제공
 */
namespace Scripts.Contents.Controllers.Monster
{
    [AddComponentMenu("Scripts/Monster/MonsterController")]
    public class MonsterController : KShooterCharacter
    {
        [SerializeField] KShooterWeapon _activeWeapon;
        [SerializeField]  float _tickInterval = 0.15f;
         float _nextTickTime;


        #region Component Ref
        public MonsterContext Context { get;  set; }

        public MonsterPerception Perception { get;  set; }

        public MonsterMemory Memory { get;  set; }

        public MonsterDecision Decision { get;  set; }

        public MonsterStateMachine StateMachine { get;  set; }
        #endregion


        void Awake()
        {
            NavMeshAgent agent = GetComponent<NavMeshAgent>();

            Context = new MonsterContext(this, transform, agent);

            Perception = new MonsterPerception(Context);

            Memory = new MonsterMemory();

            Decision = new MonsterDecision(Memory);

            StateMachine = new MonsterStateMachine(Context, Memory);

            _nextTickTime = Time.time + Random.Range(0f, _tickInterval);
        }

        void Update()
        {
            if (Time.time < _nextTickTime)
                return;

            _nextTickTime = Time.time + _tickInterval;

            Perception.Tick();

            Memory.UpdateFromPerception(Perception);

            Decision.Tick();

            StateMachine.Tick(Decision.CurrentDecision);
        }

        void OnDestroy()
        {
            StateMachine?.Dispose();
        }
    }
}
