using System;

/*
 * File :   DropItemData.cs
 * Desc :   드랍 테이블의 개별 아이템 한 줄 (스토커/타르코프식 파밍용)
 */

[Serializable]
public class DropItemData
{
    public int dropTableId;  
    public int itemId;      
    public float chance;     // 0~100 (%) - 이 아이템이 등장할 확률
    public int minCount;     // 등장 시 최소 개수
    public int maxCount;     // 등장 시 최대 개수 (포함)
}