using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * File :   QuestData.cs
 * Desc :   퀘스트 데이터
 *
 & Functions
 &  : QuestClear()  - 퀘스트 성공 보상 지급
 *
 */

[Serializable]
public class RewardItem
{
    public int ItemId;
    public int itemCount;
}

[Serializable]
public class QuestData
{
    public int id;
    public string titleName;
    public Define.QuestType questType;
    public int minLevel;
    public int targetId;
    public int targetCount;
    public int currnetTargetCount;
    public int rewardGold;
    public int rewardExp;
    public List<RewardItem> rewardItems;
    public string description;
    public string targetDescription;
    public Vector3 targetPos;

    public bool isAccept = false;   
    public bool isClear = false;    

    // 퀘스트 성공
    public void QuestClear()
    {
        isClear = true;

  

        Managers.Game.Gold += rewardGold;
        Managers.Game.Exp += rewardExp;
    }
}
