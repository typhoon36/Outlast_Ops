using UnityEngine;

/*
 * File: UI_ShopPopup.StashGrid.cs
 * Desc: UI_ShopPopup의 우측 플레이어 스태시 그리드 — 휴대 그리드 등록/해제
 */
public partial class UI_ShopPopup
{
    #region === Stash Grid ===
    /// <summary>
    /// 상점 세션에서 플레이어 스태시 그리드를 휴대 그리드로 등록하고 저장된 아이템을 복원한다.
    /// </summary>
    void PrepareShopStashGrid()
    {
        UI_GridContainer stashContainer = GetStashContainer();
        if (stashContainer == null) return;

        // 인벤토리(스태시 화면)에서 옮기거나 정리한 내용이 아직 데이터에 저장되지 않았을 수 있으므로
        // 상점이 스태시를 복원하기 전에 먼저 저장한다.
        UI_InvenPopup inven = UI_InvenPopup.Instance;
        if (inven.IsNull() == false) inven.SaveAllToData();

        if (!UI_GridContainer.PlayerCarriedContainers.Contains(stashContainer))
            UI_GridContainer.PlayerCarriedContainers.Add(stashContainer);

        stashContainer.ClearAll();
        foreach (var item in Managers.Game.InvenItem.Values)
        {
            if (item != null)
                stashContainer.TryAdd(item);
        }
    }

    /// <summary>
    /// 상점 세션이 끝나거나 퀘스트 탭으로 넘어갈 때 플레이어 스태시 그리드의 휴대 그리드 등록을 해제한다.
    /// </summary>
    void UnregisterShopStashGrid()
    {
        UI_GridContainer stashContainer = GetStashContainer();
        if (stashContainer != null && UI_GridContainer.PlayerCarriedContainers.Contains(stashContainer))
        {
            UI_GridContainer.PlayerCarriedContainers.Remove(stashContainer);
        }

        // 상점에서 사고판 결과(InvenItem)를 인벤토리 팝업의 스태시 그리드에 다시 반영한다.
        // 팝업은 닫혀 있는 동안 갱신되지 않아서, 이걸 하지 않으면 구매한 아이템이 스태시에 안 보이고
        // 판 아이템이 되살아난다.
        UI_InvenPopup inven = UI_InvenPopup.Instance;
        if (inven.IsNull() == false)
        {
            inven.ReloadStashFromData();
        }
    }

    UI_GridContainer GetStashContainer()
    {
        GameObject stashGridGo = GetObject((int)Gameobjects.PlayerStashGrid);
        if (stashGridGo == null) return null;

        return stashGridGo.GetComponent<UI_GridContainer>();
    }
    #endregion
}