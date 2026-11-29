using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/*
 * File : UI_StashGridToolbar.cs
 * Desc : 스태시 툴바 UI
 * 
 * [Memo]
 * 책임: 스태시 그리드의 아이템 타입 필터링과 정렬을 처리한다.
 * 설계 포인트: 버튼 이벤트는 Initialize()에서 한 번만 등록하며,
 *             필터가 적용된 상태에서도 전체 그리드 아이템을 대상으로 정렬한다.
 */
public class UI_StashGridToolbar : MonoBehaviour
{
    [SerializeField] UI_GridContainer _stashGrid; // 필터와 정렬을 적용할 스태시 그리드
    [SerializeField] Button _sortButton; // 아이템 정렬 버튼
    [SerializeField] CategoryFilterButton[] _categoryFilterButtons; // 전체 및 아이템 타입별 필터 버튼

    Define.ItemType? _typeFilter; // null이면 전체 타입 표시
    bool _initialized; // 버튼 이벤트 중복 등록 방지

    /// <summary>
    /// 정렬 및 타입 필터 버튼의 이벤트를 등록한다.
    /// 중복 호출되어도 이벤트가 한 번만 등록되도록 한다.
    /// </summary>
    public void Init()
    {
        if (_initialized) return;

        _initialized = true;

        if (_sortButton.IsNull() == false)
        {
            _sortButton.onClick.AddListener(SortStashGrid);
        }

        if (_categoryFilterButtons.IsNull() == false)
        {
            foreach (CategoryFilterButton filter in _categoryFilterButtons)
            {
                if (filter?.button == null) continue;

                // 전체 버튼은 필터를 해제하고, 나머지 버튼은 지정된 타입으로 필터링한다.
                Define.ItemType? type = filter.isAll ? (Define.ItemType?)null : filter.itemType;

                filter.button.onClick.AddListener(() => SetFilter(type));
            }
        }

        ApplyFilter();
    }

    /// <summary>
    /// 외부에서 지정한 아이템 타입으로 스태시를 필터링한다.
    /// </summary>
    public void FilterByCategory(Define.ItemType itemType)
    {
        SetFilter(itemType);
    }

    /// <summary>
    /// 현재 타입 필터를 변경하고 그리드 표시를 갱신한다.
    /// </summary>
    /// <param name="type">필터 타입. null이면 전체 표시.</param>
    void SetFilter(Define.ItemType? type)
    {
        _typeFilter = type;
        ApplyFilter();
    }

    /// <summary>
    /// 현재 타입 필터와 일치하지 않는 아이템을 숨긴다.
    /// </summary>
    void ApplyFilter()
    {
        if (_stashGrid == null) return;

        foreach (UI_GridItem gridItem in _stashGrid.GetPlacedItems())
        {
            ItemData item = gridItem.Item;
            bool matches = item != null && (!_typeFilter.HasValue || item.itemType == _typeFilter.Value);

            gridItem.gameObject.SetActive(matches);
        }
    }

    /// <summary>
    /// 아이템을 타입순, 이름순으로 정렬해 그리드에 다시 배치한다.
    /// 정렬 후 현재 타입 필터를 다시 적용한다.
    /// </summary>
    void SortStashGrid()
    {
        if (_stashGrid == null) return;

        List<ItemData> items = new List<ItemData>();
        foreach (UI_GridItem gridItem in _stashGrid.GetPlacedItems())
        {
            if (gridItem.Item != null)
                items.Add(gridItem.Item);
        }

        items.Sort((a, b) =>
        {
            int typeCompare = a.itemType.CompareTo(b.itemType);

            return typeCompare != 0 ? typeCompare : string.Compare(a.itemName, b.itemName, System.StringComparison.Ordinal);
        });

        _stashGrid.ClearAll();

        foreach (ItemData item in items)
        {
            if (!_stashGrid.TryAdd(item))
            {
                Debug.LogWarning($"[UI_StashGridToolbar] 정렬 중 배치 실패: {item.itemName}");
            }
        }

        ApplyFilter();
    }
}