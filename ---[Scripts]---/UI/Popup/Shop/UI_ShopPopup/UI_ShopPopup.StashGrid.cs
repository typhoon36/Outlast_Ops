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
            UI_GridContainer.PlayerCarriedContainers.Remove(stashContainer);
    }

    UI_GridContainer GetStashContainer()
    {
        GameObject stashGridGo = GetObject((int)Gameobjects.PlayerStashGrid);
        if (stashGridGo == null) return null;

        return stashGridGo.GetComponent<UI_GridContainer>();
    }
    #endregion
}
