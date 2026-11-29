using UnityEngine;
using UnityEngine.UI;

/*
 *   모든 Popup의 부모
 */
public class UI_Popup : UI_Base
{
    public Define.Popup popupType = Define.Popup.Unknown;

    // 탭 전환 등으로 "완전히 닫지 않고" 화면만 가리고 싶을 때 사용하는 CanvasGroup.
    // ClosePopupUI()처럼 SetActive(false)로 완전히 끄면 자식의 코루틴(수색 타이머 등)이
    // 즉시 멈추므로, 상태를 보존해야 하는 숨김에는 반드시 ShowUI()/HideUI()를 사용한다.
    CanvasGroup _canvasGroup;

    public bool IsShown { get; private set; } = true;

    // 캐릭터 허브(정보/스킬/임무) 팝업만 true로 override. 스태시에서 씬의 BottomMenuBar와
    // 겹치지 않게 Background를 띄우고, 팝업 ExitButton 위치를 통일한다.
    protected virtual bool IsHubPopup => false;

    public const float BottomBarHeight = 100f;
    static readonly Vector2 ReferenceResolution4K = new Vector2(3840f, 2160f);
    static readonly Vector2 HubExitSize = new Vector2(300f, 120f);
    static readonly Vector2 HubExitPos = new Vector2(-20f, -20f);

    bool _hubCached;
    RectTransform _bgRect;
    GameObject _exitButton;
    float _bgOriginalBottom;

    public override bool Init()
    {
        if (base.Init() == false) return false;

        // Canvas 생성
        Managers.UI.SetCanvas(gameObject, true);

        _canvasGroup = ComponentUtil.GetOrAddComponent<CanvasGroup>(gameObject);

        return true;
    }

    /// <summary>
    /// 팝업을 "보이고 상호작용 가능"한 상태로 되돌린다. GameObject는 계속 활성 상태이므로
    /// 내부에서 진행 중이던 코루틴(수색 등)이 있었다면 끊기지 않고 그대로 이어진다.
    /// </summary>
    public virtual void ShowUI()
    {
        if (_canvasGroup == null) _canvasGroup = ComponentUtil.GetOrAddComponent<CanvasGroup>(gameObject);

        _canvasGroup.alpha = 1f;
        _canvasGroup.interactable = true;
        _canvasGroup.blocksRaycasts = true;
        IsShown = true;

        ApplyHubLayout();
    }

    /// <summary>
    /// 팝업을 "안 보이고 입력도 안 받는" 상태로 만들되, SetActive(false)는 하지 않는다.
    /// </summary>
    public virtual void HideUI()
    {
        if (_canvasGroup == null) _canvasGroup = ComponentUtil.GetOrAddComponent<CanvasGroup>(gameObject);

        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;
        IsShown = false;
    }

    /// <summary>
    /// 팝업 루트의 CanvasScaler 기준 해상도가 3840x2160일 때만 true.
    /// </summary>
    protected bool IsReference4K()
    {
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        return scaler != null
            && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
            && Mathf.Approximately(scaler.referenceResolution.x, ReferenceResolution4K.x)
            && Mathf.Approximately(scaler.referenceResolution.y, ReferenceResolution4K.y);
    }

    /// <summary>
    /// 풀링으로 인게임/스태시를 오가며 재사용되므로 Init이 아니라 열 때마다 호출한다.
    /// </summary>
    void ApplyHubLayout()
    {
        if (!IsHubPopup || !IsReference4K()) return;

        if (!_hubCached)
        {
            _hubCached = true;

            GameObject bg = ComponentUtil.FindChild(gameObject, "Background", true);
            _bgRect = bg != null ? bg.transform as RectTransform : null;
            if (_bgRect != null) _bgOriginalBottom = _bgRect.offsetMin.y;

            _exitButton = ComponentUtil.FindChild(gameObject, "ExitButton", true);
        }

        bool isStash = Managers.Scene.CurrentScene != null
            && Managers.Scene.CurrentScene.SceneType == Define.Scene.Stash;

        // 스태시: Background 아래쪽을 BottomMenuBar 높이만큼 띄워 씬의 하단바가 보이게 한다.
        // (Background는 세 팝업 모두 전체 화면 stretch 앵커라 offsetMin.y가 곧 아래 여백이다.)
        if (_bgRect != null)
        {
            Vector2 min = _bgRect.offsetMin;
            min.y = isStash ? BottomBarHeight : _bgOriginalBottom;
            _bgRect.offsetMin = min;
        }

        if (_exitButton == null) return;

        // 스태시에선 ClosePopupUI를 부르는 이 버튼이 허브 구조를 깨므로 숨긴다 (타이틀 이동은 하단바 메인메뉴).
        _exitButton.SetActive(!isStash);

        // 모든 허브 팝업의 ExitButton을 우상단 같은 자리·같은 크기로 통일 (탭바는 왼쪽이라 겹치지 않음).
        RectTransform exitRect = _exitButton.transform as RectTransform;
        if (exitRect != null)
        {
            exitRect.anchorMin = Vector2.one;
            exitRect.anchorMax = Vector2.one;
            exitRect.pivot = Vector2.one;
            exitRect.anchoredPosition = HubExitPos;
            exitRect.sizeDelta = HubExitSize;
        }
    }
}