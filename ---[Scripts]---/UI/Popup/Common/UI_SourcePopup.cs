using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Scripts.UI.SubItem;

/* 
 * 출처(에셋 크레딧 등) 표기 팝업.
 */
public class UI_SourcePopup : UI_Popup
{
    [Serializable]
    public class CreditEntry
    {
        public Sprite previewImage;
        [TextArea] public string sourceText;
    }

    enum Gameobjects { Background, ExitButton, Content, }

    [SerializeField] List<CreditEntry> _entries = new List<CreditEntry>();

    public override bool Init()
    {
        if (base.Init() == false) return false;

        //자식 객체 불러오기
        BindObject(typeof(Gameobjects));

        SetInfo();
        PopulateEntries(_entries);
        return true;
    }


    void PopulateEntries(List<CreditEntry> entries)
    {
        Transform content = GetObject((int)Gameobjects.Content)?.transform;
        if (content == null) return;

        // 기존 항목 정리 (팝업 재사용 시 중복 생성 방지, Poolable 자식은 풀로 반납)
        content.DestroyAllChildren(true);

        if (entries != null)
        {
            foreach (CreditEntry entry in entries)
            {
                UI_SourceCreditItem item = Managers.UI.MakeSubItem<UI_SourceCreditItem>(content);
                item.SetInfo(entry.previewImage, entry.sourceText);
            }
        }

        // ContentSizeFitter가 새로 생긴 항목들 기준으로 Content 높이를 다시 잡도록 강제 갱신
        RectTransform contentRect = content.GetComponent<RectTransform>();
        if (contentRect != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }
    }

    void SetInfo()
    {
        // Order 설정
        GetObject((int)Gameobjects.Background).BindEvent((PointerEventData eventData)
            => Managers.UI.SetOrder(GetComponent<Canvas>()), Define.UIEvent.Click);

        // Exit 버튼
        GetObject((int)Gameobjects.ExitButton).BindEvent((PointerEventData eventData)
            => Managers.UI.ClosePopupUI(this), Define.UIEvent.Click);
    }
}