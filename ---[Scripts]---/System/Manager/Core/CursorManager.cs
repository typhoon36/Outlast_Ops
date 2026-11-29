using System.Collections.Generic;
using UnityEngine;
using Scripts.Contents.Scenes;

/*
 * 커서 표시/잠금과 UI별 커서 이미지를 관리합니다.
 */
public class CursorManager
{
    public enum CursorType { Default, Info, Quest, Item, Drag, Drop }
    bool _isDragging;
    bool _showingDropCursor;
    float _dropCursorEndTime;

    BaseScene _scene;

    readonly Dictionary<CursorType, Texture2D> _cursorTextures =
        new Dictionary<CursorType, Texture2D>();

    CursorType? _lastAppliedCursor;
    CursorType? _hoverCursor;

    // 커서가 풀려 있는가 (= UI 조작 상태). 플레이어 입력 차단에도 사용
    public bool IsCursorFree { get; set; } = true;

    public void OnUpdate()
    {
        if (_scene == null)
            _scene = Object.FindAnyObjectByType<BaseScene>();

        bool inGame = _scene != null && _scene.SceneType == Define.Scene.Game;
        bool hasPopup = Managers.UI.TryGetTopVisiblePopupType(out Define.Popup popupType);

        IsCursorFree = !inGame || hasPopup;

        CursorLockMode wantedLock = IsCursorFree
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        if (Cursor.lockState != wantedLock)
            Cursor.lockState = wantedLock;

        if (Cursor.visible != IsCursorFree)
            Cursor.visible = IsCursorFree;

        CursorType baseCursor = hasPopup
            ? GetCursorType(popupType)
            : CursorType.Default;

        if (_showingDropCursor)
        {
            if (Time.unscaledTime < _dropCursorEndTime)
            {
                ApplyCursor(CursorType.Drop);
                return;
            }

            _showingDropCursor = false;
        }

        ApplyCursor(_isDragging ? CursorType.Drag : _hoverCursor ?? baseCursor);
    }

    // 슬롯 등 포인터가 올라간 UI가 호출합니다.
    public void SetHoverCursor(CursorType cursorType)
    {
        _hoverCursor = cursorType;

        if (_isDragging == false)
            ApplyCursor(cursorType);
    }

    public void ClearHoverCursor()
    {
        _hoverCursor = null;
    }

    public void BeginDragCursor()
    {
        _isDragging = true;
        ApplyCursor(CursorType.Drag);
    }

    public void EndDragCursor()
    {
        _isDragging = false;
    }

    CursorType GetCursorType(Define.Popup popupType)
    {
        switch (popupType)
        {
            case Define.Popup.ItemDetail:
            case Define.Popup.ItemContext:
            case Define.Popup.WeaponMod:
            case Define.Popup.Repair:
            case Define.Popup.Insurance:
            case Define.Popup.Inventory:
            case Define.Popup.SkillUI:
            default:
                return CursorType.Default;

            case Define.Popup.Info:
                return CursorType.Info;

            case Define.Popup.Quest:
            case Define.Popup.QuestTracker:
                return CursorType.Quest;
        }
    }

    void ApplyCursor(CursorType cursorType)
    {
        if (_lastAppliedCursor == cursorType) return;

        if (_cursorTextures.TryGetValue(cursorType, out Texture2D texture) == false)
        {
            string resourcePath = $"Cursors/{cursorType}";
            texture = Resources.Load<Texture2D>(resourcePath);
            _cursorTextures[cursorType] = texture;

            if (texture == null)
                Debug.LogWarning($"커서 텍스처를 찾을 수 없습니다: Resources/{resourcePath}");
        }

        // 해당 텍스처가 없으면 Unity 기본 커서로 돌아갑니다.
        Cursor.SetCursor(texture, Vector2.zero, CursorMode.Auto);
        _lastAppliedCursor = cursorType;
    }

    public void ShowDropCursor(float duration = 0.15f)
    {
        _isDragging = false;
        _hoverCursor = null;
        _showingDropCursor = true;
        _dropCursorEndTime = Time.unscaledTime + duration;

        ApplyCursor(CursorType.Drop);
    }
}