

public interface IGridDropTarget
{
    bool CanAccept(ItemData item);
    void OnGridItemDropped(UI_GridItem gridItem);
}