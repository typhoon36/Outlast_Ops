using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/*
 * Pool 여부 판단
 */
public class Poolable : MonoBehaviour
{
    public bool IsUsing;
}

// 풀에서 꺼내지거나(재사용) 반납될 때 내부 상태를 리셋하기 위한 훅.
public interface IPoolable
{
    void OnSpawnFromPool();
    void OnReturnToPool();
}