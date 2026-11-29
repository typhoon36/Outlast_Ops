using UnityEngine;
using UnityEngine.EventSystems;


/*
 * UI_ItemSlot - 모든 아이템 관련 슬롯은 상속받음.
 */
public class UI_ItemSlot : UI_Slot
{
    enum Texts { ItemCountText, }

    public ItemData item;

    // 호버 툴팁. _playScene은 GameScene에서만 생성되므로 Stash/TraderList 씬에서는 null일 수 있음
    protected static UI_ItemTooltipPopup SlotTip
    {
        get
        {
            var playScene = Managers.Game._playScene;
            return playScene != null ? playScene._slotTip : null;
        }
    }
    public int itemCount;

    public override void SetInfo()
    {
        base.SetInfo();

        BindText(typeof(Texts));

        // 빈 슬롯은 프리팹 기본 이미지(흰 사각형 등)가 보이지 않도록 투명 처리
        // (장착 아이템이 있으면 AddItem이 이미 item을 채웠으므로 건너뜀)
        if (item.IsNull())
            SetColor(0f);
    }

    //아이템 등록
    public virtual void AddItem(ItemData _item, int count = 1)
    {
        item = _item;

        // 탄약인경우 개수 설정
        if ((item is AmmoItemData) == true)
        {
            (item as AmmoItemData).itemCount = count;
            itemCount = count;
            GetText((int)Texts.ItemCountText).text = itemCount.ToString();
        }
        else
        {
            itemCount = 1;

            if (GetText((int)Texts.ItemCountText).IsNull() == false)
                GetText((int)Texts.ItemCountText).text = "";
        }

        ItemData sourceItem = null;
        bool hasMaster = false;

        if (item.itemIcon.IsFakeNull())
        {
            hasMaster = Managers.Data.TryGetItem(item.id, out sourceItem);

            if (hasMaster)
                item.itemIcon = sourceItem.itemIcon;
        }

        icon.sprite = item.itemIcon;

        // 아이콘이 없으면 흰 사각형으로 보이므로, 원인을 구분할 수 있게 로그로 남긴다.
        if (item.itemIcon == null)
        {
            Debug.LogWarning(
                $"[UI_ItemSlot] 아이콘 없음: id={item.id}, name={item.itemName}, " +
                $"데이터로드완료={Managers.Data.IsLoaded}, " +
                $"마스터데이터={(hasMaster ? "있음" : "없음")}, " +
                $"마스터아이콘={(hasMaster && sourceItem.itemIcon != null ? "있음" : "없음")}",
                this);
        }

        SetColor(1f);
    }

    // 아이템 개수 업데이트
    public virtual void SetCount(int count = 1)
    {
        itemCount += count;
        GetText((int)Texts.ItemCountText).text = itemCount.ToString();

        if (item is AmmoItemData)
        {
            (item as AmmoItemData).itemCount += count;
        }

        // 개수가 없다면
        if (itemCount <= 0)
        {
            ClearSlot();
        }
    }


    protected override void OnEnterSlot(PointerEventData eventData)
    {
        if (item.IsNull() == false)
        {
            Managers.Cursor.SetHoverCursor(CursorManager.CursorType.Item);

            UI_ShopPopup shop = GetComponentInParent<UI_ShopPopup>();
            TraderData shopTrader = shop.IsNull() == false ? shop.CurrentTrader : null;

            var tip = SlotTip;
            if (tip == null) return;

            tip.OnSlotTip(true);
            tip.background.position = icon.transform.position;
            tip.RefreshUI(item, shopTrader);
        }
    }

    protected override void OnExitSlot(PointerEventData eventData)
    {
        Managers.Cursor.ClearHoverCursor();

        if (item.IsNull() == false)
            SlotTip?.OnSlotTip(false);
    }


    protected override void SetColor(float _alpha)
    {
        base.SetColor(_alpha);

        if (GetText((int)Texts.ItemCountText).IsNull() == false)
            GetText((int)Texts.ItemCountText).color = icon.color;
    }

    public override void ClearSlot()
    {
        base.ClearSlot();
        item = null;
        itemCount = 0;

        if (GetText((int)Texts.ItemCountText).IsNull() == false)
            GetText((int)Texts.ItemCountText).text = "";

        SlotTip?.OnSlotTip(false);
    }
}