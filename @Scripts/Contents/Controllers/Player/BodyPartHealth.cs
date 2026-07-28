using System;
using UnityEngine;

[Serializable]
public class BodyPartHealth
{
    public Define.BodyPart part;
    public int currentHp;
    public int maxHp;
    public Define.BodyState states = Define.BodyState.None;

    public bool IsDestroyed => currentHp <= 0;

    public static int DefaultMaxHp(Define.BodyPart p) => p switch
    {
        Define.BodyPart.Head => 35,
        Define.BodyPart.Thorax => 85,
        Define.BodyPart.Stomach => 70,
        Define.BodyPart.LeftArm => 60,
        Define.BodyPart.RightArm => 60,
        Define.BodyPart.LeftLeg => 65,
        Define.BodyPart.RightLeg => 65,
        _ => 50,
    };

    public void TakeDamage(int amount)
    {
        currentHp = Mathf.Clamp(currentHp - amount, 0, maxHp);
        if (currentHp == 0)
            states |= Define.BodyState.Destroyed;
    }

    public void Heal(int amount)
    {
        if ((states & Define.BodyState.Destroyed) != 0) return;
        currentHp = Mathf.Clamp(currentHp + amount, 0, maxHp);
    }

    public void AddState(Define.BodyState s) => states |= s;
    public void RemoveState(Define.BodyState s) => states &= ~s;
    public bool HasState(Define.BodyState s) => (states & s) != 0;
}