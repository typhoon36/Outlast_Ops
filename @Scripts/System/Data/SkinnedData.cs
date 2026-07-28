using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * File :   SkinnedData.cs
 * Desc :   커스텀이나 세이브를 불러올 때 사용될 데이터
 */

[Serializable]
public class SkinnedData
{
    public string sharedMeshName;
    public Bounds bounds;
    public List<string> bones;
    public string rootBoneName;
}
