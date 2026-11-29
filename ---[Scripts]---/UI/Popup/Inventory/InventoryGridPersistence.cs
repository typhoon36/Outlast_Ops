using System.Collections.Generic;
using UnityEngine;

/*
 * 인벤토리 그리드 저장 및 복원
 * 책임: 스태시, 파우치, 조끼, 주머니, 배낭 그리드와 Managers.Game 데이터를 동기화한다.
 * 설계 포인트: 그리드별 반복 처리는 공통 메서드로 처리하고, 호출 순서는 UI_InvenPopup에서 관리한다.
 */
public sealed class InventoryGridPersistence
{
    readonly UI_GridContainer _stashGrid; // 스태시 아이템 그리드
    readonly UI_GridContainer _pouchGrid; // 보안 컨테이너 아이템 그리드
    readonly UI_GridContainer _rigGrid; // 전술 조끼 아이템 그리드
    readonly UI_GridContainer _pocketGrid; // 주머니 아이템 그리드
    readonly UI_GridContainer _backpackGrid; // 배낭 아이템 그리드

    /// <summary>
    /// 저장 및 복원에 사용할 각 인벤토리 그리드를 지정한다.
    /// </summary>
    /// <param name="stashGrid">스태시 아이템 그리드</param>
    /// <param name="pouchGrid">보안 컨테이너 아이템 그리드</param>
    /// <param name="rigGrid">전술 조끼 아이템 그리드</param>
    /// <param name="pocketGrid">주머니 아이템 그리드</param>
    /// <param name="backpackGrid">배낭 아이템 그리드</param>
    public InventoryGridPersistence(UI_GridContainer stashGrid, UI_GridContainer pouchGrid,
        UI_GridContainer rigGrid, UI_GridContainer pocketGrid, UI_GridContainer backpackGrid)
    {
        _stashGrid = stashGrid;
        _pouchGrid = pouchGrid;
        _rigGrid = rigGrid;
        _pocketGrid = pocketGrid;
        _backpackGrid = backpackGrid;
    }

    /// <summary>
    /// Managers.Game에 저장된 스태시 아이템을 스태시 그리드에 복원한다.
    /// </summary>
    public void RestoreStash()
    {
        RestoreGrid(_stashGrid, Managers.Game.InvenItem);
    }

    /// <summary>
    /// Managers.Game에 저장된 휴대 인벤토리 아이템을 각 그리드에 복원한다.
    /// 호출 전에 장비 그리드 크기가 설정되어 있어야 한다.
    /// </summary>
    public void RestoreCarriedGrids()
    {
        RestoreGrid(_pouchGrid, Managers.Game.PouchItem);
        RestoreGrid(_rigGrid, Managers.Game.RigItem);
        RestoreGrid(_pocketGrid, Managers.Game.PocketItem);
        RestoreGrid(_backpackGrid, Managers.Game.BackpackItem);
    }

    /// <summary>
    /// 모든 인벤토리 그리드의 현재 아이템을 Managers.Game에 저장한다.
    /// </summary>
    public void SaveAll()
    {
        SaveGrid(_stashGrid, Managers.Game.InvenItem);
        SaveGrid(_pouchGrid, Managers.Game.PouchItem);
        SaveGrid(_rigGrid, Managers.Game.RigItem);
        SaveGrid(_pocketGrid, Managers.Game.PocketItem);
        SaveGrid(_backpackGrid, Managers.Game.BackpackItem);
    }

    /// <summary>
    /// 저장된 아이템들을 지정된 그리드에 추가한다.
    /// </summary>
    /// <param name="grid">아이템을 복원할 그리드.</param>
    /// <param name="savedItems">복원할 아이템 데이터.</param>
    static void RestoreGrid(UI_GridContainer grid, Dictionary<int, ItemData> savedItems)
    {
        if (grid == null || savedItems == null) return;

        foreach (var pair in savedItems)
        {
            if (pair.Value != null)
            {
                grid.TryAdd(pair.Value);
            }
        }
    }

    /// <summary>
    /// 그리드의 현재 아이템으로 저장 데이터를 비우고 다시 구성한다.
    /// </summary>
    /// <param name="grid">저장할 아이템이 배치된 그리드.</param>
    /// <param name="savedItems">아이템을 기록할 저장 데이터.</param>
    static void SaveGrid(UI_GridContainer grid, Dictionary<int, ItemData> savedItems)
    {
        if (grid.IsNull() == true || savedItems.IsNull() == true) return;

        savedItems.Clear();
        int index = 0;

        foreach (Transform child in grid.transform)
        {
            UI_GridItem gridItem = child.GetComponent<UI_GridItem>();
            if (gridItem != null && gridItem.Item != null)
            {
                savedItems[index++] = gridItem.Item;
            }
        }
    }
}