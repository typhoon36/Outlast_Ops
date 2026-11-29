using UnityEngine;

/*
 * File : DroppedItem
 * Desc : 인벤토리에서 버린 아이템의 월드 오브젝트.
 * - Spawn(): 카메라가 바라보는 지점(바닥)에 itemObject 프리팹을 생성
 * - Interact(): 인벤토리에 넣고 월드 오브젝트 제거 (공간 부족 시 유지)
 * - 아무도 줍지 않으면 Lifetime 후 자동 삭제 (아이템 데이터도 함께 소멸)
 */
public class DroppedItem : MonoBehaviour, IInteractable, IInteractLabel
{
    public const float Lifetime = 180f;     // 자동 삭제까지 시간(초)
    const float DropDistance = 2f;         // 바라보는 방향으로 던질 최대 거리

    ItemData _item;
    bool _consumed;

    public string InteractionVerb => Loc.Get("줍기");
    public string InteractionTargetName => _item.itemCount > 1 ? $"{Loc.Get(_item.itemName)} x{_item.itemCount}" : Loc.Get(_item.itemName);

    /// <summary>
    /// 아이템 오브젝트 설정 및 카메라 시선 방향으로 생성
    /// </summary>
    public static bool Spawn(ItemData item)
    {
        Camera cam = Camera.main;

        if (item.IsNull() == true || cam.IsNull() == true) return false;

        // 시선 방향 목표 지점 (벽/물체에 맞으면 그 앞, 아니면 최대 거리)
        Transform selfPos = Managers.Game.GetPlayer()?.transform; // 플레이어 자신의 콜라이더(바디파트 등)는 무시
        Vector3 originPos
            = cam.transform.position, dir = cam.transform.forward;
        Vector3 targetPos
            = Cast(originPos, dir, DropDistance, selfPos, out RaycastHit hit)
            ? hit.point + hit.normal * 0.2f
            : originPos + dir * DropDistance;

        // 목표 지점 아래 바닥으로 스냅
        Vector3 pos = Cast(targetPos, Vector3.down, 10f, selfPos, out RaycastHit ground)
            ? ground.point : targetPos;

        item.RestoreAssets();

        // 생성 (itemObject가 없으면 임시 큐브)
        GameObject go = item.itemObject != null ? Instantiate(item.itemObject, pos, Quaternion.identity) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        if (item.itemObject == null) go.transform.localScale = Vector3.one * 0.2f;
        go.name = $"Dropped_{item.itemName}";

        // 콜라이더 보장 + 트리거화(플레이어/몬스터 이동 방해 X, 레이캐스트는 감지됨) + 레이어
        Bounds b = CalcBounds(go);
        if (go.GetComponentInChildren<Collider>() == null)
        {
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(b.center);
            box.size = Vector3.Scale(b.size, new Vector3(1f / go.transform.lossyScale.x, 1f / go.transform.lossyScale.y, 1f / go.transform.lossyScale.z));
        }
        foreach (Collider c in go.GetComponentsInChildren<Collider>()) c.isTrigger = true;
        foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = (int)Define.Layer.Item;

        // 바닥에 닿게 보정 + 플레이어 시선 방향(yaw)으로 회전
        go.transform.position += Vector3.up * (pos.y - b.min.y + 0.01f);
        go.transform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);

        go.AddComponent<DroppedItem>()._item = item;
        Destroy(go, Lifetime); // 시간 초과 시 자동 삭제
        return true;
    }

    public void Interact(GameObject interactor)
    {
        if (_consumed) return;

        if (!UI_InvenPopup.TryPickupWorldItem(_item))
        {
            Managers.UI.MakeSubItem<UI_Guide>().SetInfo("공간이 부족합니다!", Color.yellow);
            return;
        }

        _consumed = true;
        Destroy(gameObject); // 월드 오브젝트 제거
    }

    /// <summary>
    /// 자기 자신/다른 드롭 아이템(Item 레이어)/트리거를 제외한 가장 가까운 충돌
    /// </summary>
    /// <param name="o"></param>
    /// <param name="d"></param>
    /// <param name="dist"></param>
    /// <param name="self"></param>
    /// <param name="best"></param>
    /// <returns></returns>
    static bool Cast(Vector3 o, Vector3 d, float dist, Transform self, out RaycastHit best)
    {
        best = default;
        float min = float.MaxValue;
        bool found = false;

        foreach (RaycastHit h in Physics.RaycastAll(o, d, dist, ~(1 << (int)Define.Layer.Item), QueryTriggerInteraction.Ignore))
        {
            if (h.distance >= min || (self != null && h.collider.transform.IsChildOf(self))) continue;
            best = h; min = h.distance; found = true;
        }

        return found;
    }

    /// <summary>
    /// GameObject의 경계 상자를 계산합니다.
    /// </summary>
    /// <param name="go"></param>
    /// <returns></returns>
    static Bounds CalcBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.2f);

        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        {
            return b;
        }
    }
}