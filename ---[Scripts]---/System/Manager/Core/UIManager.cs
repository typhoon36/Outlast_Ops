using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using @Scripts.UI.Scene;


public class UIManager
{
    int _order = 10;

    List<UI_Popup> _popupList = new List<UI_Popup>();
    UI_Scene _sceneUI = null;

    // 프리팹 오브젝트 부모
    public GameObject Root
    {
        get
        {
            GameObject root = GameObject.Find("@UI_Root");

            if (root.IsNull() == true)
                root = new GameObject { name = "@UI_Root" };

            return root;
        }
    }

    // 오브젝트에 Canvas를 추가하고 order을 설정
    public void SetCanvas(GameObject go, bool sort = true)
    {
        Canvas canvas = ComponentUtil.GetOrAddComponent<Canvas>(go);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;

        if (sort)
            SetOrder(canvas);
        else
            canvas.sortingOrder = 0;
    }

    public void SetOrder(Canvas canvas)
    {
        canvas.sortingOrder = _order;
        _order++;
    }

    // 3D 안에 있는 WorldSpace에서 UI 생성 
    public T MakeWorldSpaceUI<T>(Transform parent = null, string name = null) where T : UI_Base
    {
        if (string.IsNullOrEmpty(name))
            name = typeof(T).Name;

        GameObject go = Managers.Resource.Instantiate($"UI/WorldSpace/{name}");

        if (parent.IsNull() == false)
            go.transform.SetParent(parent);

        Canvas canvas = go.GetOrAddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;

        return go.GetOrAddComponent<T>();
    }

    public T MakeSubItem<T>(Transform parent = null, string name = null) where T : UI_Base
    {
        if (string.IsNullOrEmpty(name))
            name = typeof(T).Name;

        // UI_Guide 프리팹에는 Canvas가 없다. 부모 없이 만들면 씬 오브젝트 밑에 붙어 화면에 안 그려지므로
        // 항상 떠 있는 오버레이 캔버스 밑에 만든다.
        bool isGuide = typeof(T) == typeof(UI_Guide) && parent.IsNull();
        bool isTip = typeof(T) == typeof(UI_ItemTooltip) && parent.IsNull();
        if (isGuide) parent = GuideRoot;
        else if (isTip) parent = TooltipRoot;

        GameObject go = Managers.Resource.Instantiate($"UI/SubItem/{name}");

        if (parent.IsNull() == false)
            go.transform.SetParent(parent, (isGuide || isTip) ? false : true);

        if (isGuide && go.transform is RectTransform rect)
        {
            // 화면 하단 중앙에서 위로 떠오르게 배치 (프리팹 원본은 우하단 모서리 기준)
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 420f);
            rect.localScale = Vector3.one;
        }


        return go.GetOrAddComponent<T>();
    }

    GameObject _tooltipRoot;

    // 툴팁 전용 오버레이 캔버스 (팝업보다 위, Guide보다 아래. 씬이 바뀌어도 유지)
    Transform TooltipRoot
    {
        get
        {
            if (_tooltipRoot == null)
            {
                _tooltipRoot = new GameObject("@UI_TooltipRoot");
                Object.DontDestroyOnLoad(_tooltipRoot);

                Canvas canvas = _tooltipRoot.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.overrideSorting = true;
                canvas.sortingOrder = 29000;

                var scaler = _tooltipRoot.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(3840f, 2160f);
                scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            return _tooltipRoot.transform;
        }
    }

    GameObject _guideRoot;

    // Guide 전용 오버레이 캔버스 (씬이 바뀌어도 유지, 파괴됐으면 다시 만든다)
    Transform GuideRoot
    {
        get
        {
            if (_guideRoot == null)
            {
                _guideRoot = new GameObject("@UI_GuideRoot");
                Object.DontDestroyOnLoad(_guideRoot);

                Canvas canvas = _guideRoot.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.overrideSorting = true;
                canvas.sortingOrder = 30000; // 팝업(10부터 1씩 증가)보다 항상 위

                var scaler = _guideRoot.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(3840f, 2160f);
                scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            return _guideRoot.transform;
        }
    }

    public T ShowSceneUI<T>(string name = null) where T : UI_Scene
    {
        // name = null 경우
        if (string.IsNullOrEmpty(name))
        {
            name = typeof(T).Name;
        }

        GameObject go = Managers.Resource.Instantiate($"UI/Scene/{name}");
        T sceneUI = ComponentUtil.GetOrAddComponent<T>(go);
        _sceneUI = sceneUI;

        return sceneUI;
    }

    // UI에 만들어질 프리팹을 stack에 넣어 order을 관리
    public T ShowPopupUI<T>(string name = null) where T : UI_Popup
    {
        if (string.IsNullOrEmpty(name))
            name = typeof(T).Name;

        // 이미 생성된 Popup이면 종료
        foreach (UI_Popup existing in _popupList)
        {
            if (existing is T) return null;
        }

        GameObject go = Managers.Resource.Instantiate($"UI/Popup/{name}");
        T popup = ComponentUtil.GetOrAddComponent<T>(go);
        _popupList.Add(popup);

        go.transform.SetParent(Root.transform);

        return popup;
    }

    // 팝업창 켜기
    public void OnPopupUI(UI_Popup popup)
    {
        // 이미 켜져있으면 진행 X
        if (popup.gameObject.activeSelf == true) return;

        _popupList.Add(popup);
        Managers.Pool.Pop(popup.gameObject);
        SetOrder(popup.GetComponent<Canvas>());

        Managers.Game.isPopups[popup.popupType] = true;

        popup.transform.SetParent(Root.transform);
    }

    // 리스트에 popup이 있나 확인 후 삭제
    public void ClosePopupUI(UI_Popup popup)
    {
        if (_popupList.Count == 0)
            return;

        if (_popupList.Contains(popup) == false)
        {
            Debug.Log("Close Popup Failed!");
            return;
        }

        _order--;

        Managers.Game.isPopups[popup.popupType] = false;
        _popupList.Remove(popup);
        Managers.Resource.Destroy(popup.gameObject);
    }

    // 가장 마지막에 연 팝업부터 닫는다. (기존에는 리스트 맨 앞 = 가장 먼저 연 팝업을 닫았다)
    // 숨김 상태나 스태시 기본 화면도 가리지 않고 닫으므로 CloseAllPopupUI/씬 정리용이다.
    // 사용자 입력(뒤로 버튼, ESC)에는 CloseTopPopupUI()를 쓴다.
    public bool ClosePopupUI()
    {
        for (int i = _popupList.Count - 1; i >= 0; i--)
        {
            UI_Popup popup = _popupList[i];
            if (popup.IsNull() == false)
            {
                OnClosePopup(popup);
                return true;
            }
        }

        return false;
    }

    // 화면에 보이는 창 중 가장 위에 있는(마지막에 연) 창 하나만 닫는다.
    // 스태시의 기본 화면(인벤토리)은 닫지 않는다. 닫을 창이 없으면 false.
    public bool CloseTopPopupUI()
    {
        UI_Popup top = GetTopVisiblePopup(skipBaseScreen: true);
        if (top == null) return false;

        OnClosePopup(top);
        return true;
    }

    // popup이 현재 화면에서 가장 위에 보이는 팝업인가 (기본 화면 포함)
    public bool IsTopPopup(UI_Popup popup)
    {
        return popup != null && GetTopVisiblePopup(skipBaseScreen: false) == popup;
    }

    // 스태시 씬에서는 인벤토리가 "기본 화면"이라 뒤로/ESC로 닫으면 빈 배경만 남는다.
    bool IsBaseScreen(UI_Popup popup)
    {
        return popup is UI_InvenPopup
            && Managers.Scene.CurrentScene != null
            && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;
    }

    // 보이는 팝업 중 sortingOrder가 가장 높은(같으면 나중에 연) 팝업. TryGetTopVisiblePopupType과 같은 기준.
    UI_Popup GetTopVisiblePopup(bool skipBaseScreen)
    {
        UI_Popup top = null;
        int highestOrder = int.MinValue;

        foreach (UI_Popup popup in _popupList)
        {
            if (popup.IsNull() == true || popup.IsShown == false) continue;
            if (skipBaseScreen && IsBaseScreen(popup)) continue;

            Canvas canvas = popup.GetComponent<Canvas>();
            int order = canvas != null ? canvas.sortingOrder : 0;

            if (top == null || order >= highestOrder)
            {
                top = popup;
                highestOrder = order;
            }
        }

        return top;
    }

    void OnClosePopup(UI_Popup popup)
    {
        Managers.Game.isPopups[popup.popupType] = false;
        _popupList.Remove(popup);

        // fake null 체크
        if (popup.IsFakeNull() == true)
        {
            popup = null;
        }
        else
        {
            Managers.Resource.Destroy(popup.gameObject);
        }
        _order--;
    }

    // List 전체 Close
    public void CloseAllPopupUI()
    {
        while (true)
        {
            if (ClosePopupUI() == false)
            {
                break;
            }
        }

        _popupList.Clear();
    }

    // 화면에 실제로 보이는 팝업이 하나라도 있는가 (HideUI로 숨긴 팝업은 제외)
    public bool HasVisiblePopup
    {
        get
        {
            foreach (UI_Popup popup in _popupList)
            {
                if (popup.IsNull() == false && popup.IsShown) return true;
            }
            return false;
        }
    }

    public bool TryGetTopVisiblePopupType(out Define.Popup popupType)
    {
        popupType = Define.Popup.Unknown;

        UI_Popup topPopup = null;
        int highestOrder = int.MinValue;

        foreach (UI_Popup popup in _popupList)
        {
            if (popup == null || popup.IsShown == false)
                continue;

            Canvas canvas = popup.GetComponent<Canvas>();
            int order = canvas != null ? canvas.sortingOrder : 0;

            if (topPopup == null || order >= highestOrder)
            {
                topPopup = popup;
                highestOrder = order;
            }
        }

        if (topPopup == null)
            return false;

        popupType = topPopup.popupType;
        return true;
    }

    public void Clear()
    {
        CloseAllPopupUI();
        UI_ItemTooltip.Hide();
    }
}