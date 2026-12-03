using System;

/*
 * File : DropItemData.cs
 * Desc : 드롭 테이블에 등록된 개별 아이템 데이터.
 */
[Serializable]
public class DropItemData
{
    /// <summary>
    /// 드롭 테이블 ID입니다.
    /// </summary>
    public int dropTableId;

    /// <summary>
    /// 드롭되는 아이템 ID입니다.
    /// </summary>
    public int itemId;

    /// <summary>
    /// 시트 ItemId 칸에 '|'로 여러 ID를 적었을 때의 후보 목록입니다.
    /// 판정에 성공하면 이 중 하나가 같은 확률로 선택됩니다.
    /// 후보가 하나뿐이면 itemId와 같은 값만 들어 있습니다.
    /// </summary>
    public int[] itemIds;

    /// <summary>
    /// 아이템 등장 확률입니다.
    /// 0~1 범위의 소수값을 사용합니다.
    /// 예: 0.25는 25% 확률입니다.
    /// </summary>
    public float chance;

    /// <summary>
    /// 드롭 수량의 최솟값입니다.
    /// </summary>
    public int minCount;

    /// <summary>
    /// 드롭 수량의 최댓값입니다.
    /// 최댓값도 포함됩니다.
    /// </summary>
    public int maxCount;
}