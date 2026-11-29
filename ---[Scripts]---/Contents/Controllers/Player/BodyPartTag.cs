using UnityEngine;

/*
 * File : BodyPartTag.cs
 * Desc : 
 *       - 부위별 콜라이더에 붙이는 태그.
 *       - 사람 메시의 각 본(머리/가슴/배/팔/다리)에 콜라이더 + 이 컴포넌트.
 */
public class BodyPartTag : MonoBehaviour
{
    public Define.BodyPart part = Define.BodyPart.Thorax;
    public float damageMultiplier = 1.0f;   // 부위별 데미지 증폭
}