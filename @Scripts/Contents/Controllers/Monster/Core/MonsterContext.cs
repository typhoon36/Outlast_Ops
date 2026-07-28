using Scripts.Contents.Controllers.Monster;
using UnityEngine;
using UnityEngine.AI;

/*
 * 몬스터 컨텍스트
 * - 몬스터의 상태와 행동을 관리하는 핵심 클래스
 * - 몬스터의 위치, 이동, 공격 등 다양한 기능을 제공
 * - 몬스터의 상태를 기반으로 행동을 결정하고, 필요한 정보를 제공
 */
public sealed class MonsterContext
{
    public MonsterController Monster { get; }

    public Transform Transform { get; }

    public NavMeshAgent Agent { get; }

    
    public MonsterContext(MonsterController monster, Transform transform, NavMeshAgent agent)
    {
        Monster = monster;
        Transform = transform;
        Agent = agent;
    }
}