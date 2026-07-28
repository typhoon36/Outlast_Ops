using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;


[RequireComponent(typeof(RectTransform))]
public class UI_GridItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField]  Image _iconImage;
    [SerializeField]  TextMeshProUGUI _countText;
    [SerializeField]  Image _background;

    public ItemData Item { get;  set; }
    public UI_GridContainer Container { get;  set; }

     Canvas _canvas;
     RectTransform _rt;
     Vector2 _dragOffset;
     Transform _originalParent;
     int _originalSiblingIndex;

     UI_GridContainer _hoverContainer;

    public void Init(ItemData item, UI_GridContainer container)
    {
        Item = item;
        Container = container;
        _rt = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();

        RefreshUI();
    }

     void RefreshUI()
    {
        if (_iconImage != null)
        {
            _iconImage.sprite = Item.itemIcon;
            _iconImage.color = Item.itemIcon != null ? Color.white : Color.clear;
        }

        if (_countText != null)
        {
            if (Item is UseItemData useItem && useItem.itemCount > 1)
            {
                _countText.text = useItem.itemCount.ToString();
                _countText.enabled = true;
            }
            else _countText.enabled = false;
        }

        if (_background != null)
            _background.color = GradeColor(Item.itemGrade);
    }

 
    public void OnBeginDrag(PointerEventData e)
    {
        UI_GridContainer.DraggingItem = this;

        _originalParent = transform.parent;
        _originalSiblingIndex = transform.GetSiblingIndex();


        transform.SetParent(_canvas.transform, true);
        transform.SetAsLastSibling();

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _rt, e.position, e.pressEventCamera, out Vector2 local);
        _dragOffset = local;
    }

    public void OnDrag(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvas.GetComponent<RectTransform>(), e.position,
            e.pressEventCamera, out Vector2 pos);
        _rt.anchoredPosition = pos;


        UI_GridContainer hov = GetContainerUnderPointer(e);
        if (hov != _hoverContainer)
        {
            _hoverContainer?.ClearHighlight();
            _hoverContainer = hov;
        }

        if (_hoverContainer != null)
        {
            Vector2Int cell = _hoverContainer.WorldToCell(e.position);
            bool ok = _hoverContainer.CanPlace(Item.gridWidth, Item.gridHeight,
                                               cell.x, cell.y, this);
            _hoverContainer.ShowHighlight(cell.x, cell.y,
                                          Item.gridWidth, Item.gridHeight, ok);
        }
    }

    public void OnEndDrag(PointerEventData e)
    {
        _hoverContainer?.ClearHighlight();
        _hoverContainer = null;


        if (UI_GridContainer.DraggingItem == this)
        {
            transform.SetParent(_originalParent, true);
            transform.SetSiblingIndex(_originalSiblingIndex);

            if (Container != null && Container._placed.TryGetValue(this, out Vector2Int pos))
            {
        
            }
            UI_GridContainer.DraggingItem = null;
        }
    }

   
    public void OnPointerEnter(PointerEventData e)
    {
        GearPopupEvents.OnItemHover?.Invoke(Item);
    }

    public void OnPointerExit(PointerEventData e)
    {
        GearPopupEvents.OnItemHover?.Invoke(null);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Right)
            GearPopupEvents.OnItemRightClick?.Invoke(Item, Container);
    }

  
     UI_GridContainer GetContainerUnderPointer(PointerEventData e)
    {
        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(e, results);
        foreach (var r in results)
        {
            var cont = r.gameObject.GetComponentInParent<UI_GridContainer>();
            if (cont != null && cont != Container.GetComponentInParent<UI_GridContainer>())
                return cont;
            if (cont != null) return cont;
        }
        return null;
    }

     static Color GradeColor(Define.itemGrade grade) => grade switch
    {
        Define.itemGrade.Rare => new Color(0.15f, 0.30f, 0.55f, 0.45f),
        Define.itemGrade.Epic => new Color(0.35f, 0.15f, 0.55f, 0.45f),
        Define.itemGrade.Legendary => new Color(0.55f, 0.40f, 0.10f, 0.45f),
        _ => new Color(0.15f, 0.15f, 0.15f, 0.40f),
    };
}

public static class GearPopupEvents
{
    public static System.Action<ItemData> OnItemHover;
    public static System.Action<ItemData, UI_GridContainer> OnItemRightClick;
    public static System.Action<ItemData> OnEquipRequested;
}