using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;



// 그리드 기반 인벤토리 컨테이너
// 책임: 셀 단위 점유 상태 관리, UI 셀(빈 슬롯) 생성/갱신, UI_GridItem의 배치/제거
// 설계 포인트: 좌표계는 RectTransform anchor(0,1)=좌상단, _occupied는 [col,row] 인덱싱
public class UI_GridContainer : MonoBehaviour, IDropHandler
{
    [Header("Grid Config")]
    [SerializeField]  int _cols = 10;
    [SerializeField]  int _rows = 4;
    [SerializeField]  float _cellSize = 64f;
    [SerializeField]  float _cellSpacing = 2f;

    [Header("Prefabs")]
    [SerializeField]  GameObject _cellImagePrefab;   // 빈 슬롯(비주얼) 프리팹. 로컬 좌표(anchor 0,1)로 배치됨
    [SerializeField]  UI_GridItem _gridItemPrefab;   // 격자에 놓일 아이템 뷰 프리팹. Init 이후 크기/위치가 결정됨

    [Header("Drag Highlight Colors")]
    [SerializeField]  Color _highlightOk = new Color(0.2f, 0.8f, 0.2f, 0.35f);
    [SerializeField]  Color _highlightFail = new Color(0.8f, 0.2f, 0.2f, 0.35f);

    // 점유 맵: [col, row] 순서. true면 해당 셀이 다른 아이템에 점유되어 있음
     bool[,] _occupied;


    // 배치된 아이템들의 메타: UI_GridItem -> top-left 셀 인덱스
    // 삭제/이동 시 이 맵을 기준으로 기존 점유를 해제한다
    internal readonly Dictionary<UI_GridItem, Vector2Int> _placed =  new Dictionary<UI_GridItem, Vector2Int>();


     readonly List<Image> _highlightCells = new List<Image>();


    // 시각적 셀(Image) 캐시. 하이라이트/리셋 시 직접 접근
     Image[,] _cellImages;

    public static UI_GridItem DraggingItem { get; set; }

    void Awake()
    {
        // Awake 시점에 그리드(비주얼+내부 상태) 구성
        BuildGrid();
    }

 
     void BuildGrid()
    {
        // 크기 변경이나 리빌드를 대비한 새 배열 할당
        _occupied = new bool[_cols, _rows];
        _cellImages = new Image[_cols, _rows];

        RectTransform rt = GetComponent<RectTransform>();
        float totalW = _cols * _cellSize + (_cols - 1) * _cellSpacing;
        float totalH = _rows * _cellSize + (_rows - 1) * _cellSpacing;
        rt.sizeDelta = new Vector2(totalW, totalH);

       
        // 비주얼 셀 프리팹 없으면 더 이상 할 필요 없음
        if (_cellImagePrefab == null) return;
        // 기존 자식(이전 빌드에서 생성한 셀들)을 전부 제거하고 재생성
        foreach (Transform child in transform) Destroy(child.gameObject);

        for (int r = 0; r < _rows; r++)
        {
            for (int c = 0; c < _cols; c++)
            {
                GameObject cell = Instantiate(_cellImagePrefab, transform);
                RectTransform crt = cell.GetComponent<RectTransform>();
                crt.sizeDelta = new Vector2(_cellSize, _cellSize);
                // anchor 0,1 기준으로 좌상단에 맞춰 배치
                crt.anchorMin = crt.anchorMax = new Vector2(0, 1);
                crt.anchoredPosition = CellToLocal(c, r);
                cell.name = $"Cell_{c}_{r}";

                _cellImages[c, r] = cell.GetComponent<Image>();
            }
        }
    }

  
    public bool TryAdd(ItemData item)
    {
        int w = item.gridWidth, h = item.gridHeight;
        // 단순한 First-Fit 스캔: 위->아래, 좌->우 순서로 가능한 첫 위치에 배치
        for (int r = 0; r <= _rows - h; r++)
            for (int c = 0; c <= _cols - w; c++)
                if (CanPlace(w, h, c, r))
                    return AddItem(item, c, r);
        return false;
    }

    public bool AddItem(ItemData item, int col, int row)
    {
        int w = item.gridWidth, h = item.gridHeight;
        if (!CanPlace(w, h, col, row)) return false;

        // 내부 점유 상태를 먼저 반영 (동기적인 상태 유지가 중요)
        SetOccupied(col, row, w, h, true);

        // 뷰 생성: 초기화 후 RectTransform을 정확한 셀 크기/위치로 설정
        UI_GridItem gi = Instantiate(_gridItemPrefab, transform);
        gi.Init(item, this);

        RectTransform rt = gi.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(w * _cellSize + (w - 1) * _cellSpacing,
                                          h * _cellSize + (h - 1) * _cellSpacing);
        rt.anchoredPosition = CellToLocal(col, row);
        rt.SetAsLastSibling(); // 시각적으로 위에 놓기

        _placed[gi] = new Vector2Int(col, row);
        return true;
    }

    public void RemoveItem(UI_GridItem gi)
    {
        // 존재 확인 후 점유 해제 -> 맵에서 제거 -> 오브젝트 파괴
        if (!_placed.TryGetValue(gi, out Vector2Int pos)) return;
        SetOccupied(pos.x, pos.y, gi.Item.gridWidth, gi.Item.gridHeight, false);
        _placed.Remove(gi);
        Destroy(gi.gameObject);
    }

    // ── 배치 가능 여부 ─────────────────────────────────────────────────────────
    public bool CanPlace(int w, int h, int col, int row, UI_GridItem ignore = null)
    {
        if (col < 0 || row < 0 || col + w > _cols || row + h > _rows) return false;
        for (int r = row; r < row + h; r++)
            for (int c = col; c < col + w; c++)
            {
                // 이동 중인(UI 드래그) 아이템의 기존 점유는 검사에서 제외한다
                // -> 같은 컨테이너 내에서 자기 자신을 재배치할 때 필요
                if (ignore != null && _placed.TryGetValue(ignore, out Vector2Int ipos) &&
                    c >= ipos.x && c < ipos.x + ignore.Item.gridWidth &&
                    r >= ipos.y && r < ipos.y + ignore.Item.gridHeight)
                    continue;
                if (_occupied[c, r]) return false;
            }
        return true;
    }

    // ── 드래그 오버 하이라이트 ─────────────────────────────────────────────────
    public void ShowHighlight(int col, int row, int w, int h, bool canPlace)
    {
        ClearHighlight();
        // 유효성에 따른 색상으로 영역을 칠함. ClearHighlight로 원상복구 가능
        Color c = canPlace ? _highlightOk : _highlightFail;
        for (int r = row; r < row + h && r < _rows; r++)
            for (int cc = col; cc < col + w && cc < _cols; cc++)
            {
                Image img = _cellImages[cc, r];
                if (img == null) continue;
                img.color = c;
                _highlightCells.Add(img);
            }
    }

    public void ClearHighlight()
    {
        foreach (Image img in _highlightCells)
            if (img != null) img.color = Color.white;
        _highlightCells.Clear();
    }

    // ── IDropHandler — 드래그된 아이템을 이 컨테이너에 드롭 ────────────────────
    public void OnDrop(PointerEventData eventData)
    {
        if (DraggingItem == null) return;
        ClearHighlight();

        Vector2Int cell = WorldToCell(eventData.position);
        ItemData item = DraggingItem.Item;

        // 드롭 오프셋: 아이템 좌상단이 포인터 기준 정렬
        int col = cell.x, row = cell.y;

        if (CanPlace(item.gridWidth, item.gridHeight, col, row, DraggingItem))
        {
            // 기존 컨테이너에서 제거 후 이 컨테이너에 추가
            UI_GridContainer src = DraggingItem.Container;
            // 다른 컨테이너에서 온 경우: src.RemoveItem으로 기존 점유/오브젝트 제거
            if (src != null && src != this) src.RemoveItem(DraggingItem);
            else if (src == this)
            {
                // 동일 컨테이너 내에서 이동하는 경우: 기존 점유를 해제하고 맵에서 임시 제거
                SetOccupied(col, row,
                    item.gridWidth, item.gridHeight, false); // 자기 자리 해제 후 재배치
                _placed.Remove(DraggingItem);
            }
            AddItem(item, col, row);
        }

        DraggingItem = null;
    }

    // ── 유틸 ──────────────────────────────────────────────────────────────────
     void SetOccupied(int col, int row, int w, int h, bool val)
    {
        // 경계 검사 포함하여 영역을 설정. 외부 호출자는 유효성 검사(CanPlace)를 했을 가능성이 높음
        for (int r = row; r < row + h; r++)
            for (int c = col; c < col + w; c++)
                if (c < _cols && r < _rows)
                    _occupied[c, r] = val;
    }

    // 로컬 좌표 계산 (anchorMin/Max = 0,1 → 좌상단 기준)
     Vector2 CellToLocal(int col, int row)
    {
        // 로컬 좌표계(좌상단 기준)로 변환. y는 아래로 갈수록 음수
        float x = col * (_cellSize + _cellSpacing);
        float y = -row * (_cellSize + _cellSpacing);
        return new Vector2(x, y);
    }

    // 스크린 좌표 → 격자 인덱스
    public Vector2Int WorldToCell(Vector2 screenPos)
    {
        RectTransform rt = GetComponent<RectTransform>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rt, screenPos, null, out Vector2 local);

        // 로컬 포인트를 셀 인덱스(정수)로 변환. 계산 결과를 그리드 범위로 클램프
        int col = Mathf.Clamp(Mathf.FloorToInt(local.x / (_cellSize + _cellSpacing)), 0, _cols - 1);
        int row = Mathf.Clamp(Mathf.FloorToInt(-local.y / (_cellSize + _cellSpacing)), 0, _rows - 1);
        return new Vector2Int(col, row);
    }

    // 외부에서 컨테이너 크기 동적 변경 (Rig 교체 시)
    public void Resize(int cols, int rows)
    {
        _cols = cols;
        _rows = rows;
        BuildGrid();
    }
}