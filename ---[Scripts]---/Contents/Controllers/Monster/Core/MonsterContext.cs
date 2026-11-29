using Scripts.Contents.Controllers.Monster;
using UnityEngine;
using UnityEngine.AI;

/*
 * File : MonsterContext.cs
 * Desc : 몬스터의 상태와 관련된 정보를 캡슐화하는 역할을 합니다.
 */

public sealed class MonsterContext
{
    public MonsterController Monster { get; }

    public Transform Transform { get; }

    public NavMeshAgent Agent { get; }

    public Animator Animator { get; }
    public MonsterVoice Voice { get; }

    public MonsterContext(MonsterController monster, Transform transform,
        NavMeshAgent agent, Animator animator, MonsterVoice voice)
    {
        Monster = monster;
        Transform = transform;
        Agent = agent;
        Animator = animator;
        Voice = voice;
    }
}