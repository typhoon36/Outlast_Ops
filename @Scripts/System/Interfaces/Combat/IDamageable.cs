using UnityEngine;

/*
 * File :   IDamageable.cs
 * Desc :   데미지를 받을 수 있는 인터페이스
 */
public interface IDamageable
{
    int CurrentHP { get; }
    void TakeDamage(DamageInfo info);
    void OnDeath();
}

/*
 * File :   DamageInfo.cs
 * Desc :   데미지 정보 구조체
 * 
 */
[System.Serializable]
public struct DamageInfo
{
    public int amount;
    public Define.BodyPart hitPart;
    public int penetration;
    public int armorDamage;
    public float bleedChance;
    public float heavyBleedChance;
    public GameObject attacker;
    public Vector3 hitPoint;
    public Vector3 hitDirection;
}