using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * File :   Effect.cs
 * Desc :   Effect 관련 스크립트의 부모이다.
 *
 * NOTE: GetComponent<ParticleSystem>()를 OnEnable/OnDisable에서 매번 호출하고
 *       있었는데, 이 클래스는 PoolManager로 재사용되는 게 목적이라
 *       (스택 안에서 SetActive(true/false)만 반복) OnEnable/OnDisable이
 *       총알 한 발/피격 이펙트 하나마다 계속 불립니다. Awake()에서 한 번만
 *       캐싱하도록 바꿨습니다 - GetComponent 자체가 컴포넌트 배열을 매번
 *       뒤지는 비용이 있어서, 발사 빈도가 높은 슈터에서는 반복 호출될수록
 *       누적됩니다.
 */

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