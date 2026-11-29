using System;

/*
 * 키와 값을 저장하는 사전 클래스
 */
[Serializable]
public class DataDictionary<TKey, TValue>
{
    public TKey Key;
    public TValue Value;
}