using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Equipment
{
    /*
     * EquipmentVisualTag
     *
     * 3인칭 바디에 미리 배치해둔 방어구 비주얼 오브젝트에 붙이는 마커.
     * (무기는 PlayerController.weaponPrefabs가 스폰한 오브젝트 자체가 곧 비주얼이라
     *  이 태그가 필요 없다 - PlayerController.SelectWeaponByItemId()로 처리)
     *
     * 이름 문자열을 파싱하지 않고, ItemId를 인스펙터에서 직접 지정한다.
     * (이름에 숫자가 섞인 아이템명 때문에 정규식 파싱이 깨지는 문제를 피하기 위함)
     *
     * 사용법:
     *  - 이 컴포넌트가 붙은 오브젝트는 기본적으로 비활성 상태로 배치한다.
     *    CharacterEquipmentBinder가 시작 시 전부 SetActive(false)로 정리하고,
     *    실제 장착/해제는 UI_ArmorSlot이 SetActive로 토글한다.
     *  - itemId는 ArmorItemData.id (구글시트 ArmorId)와 일치해야 한다.
     *  - 방어구 1개가 여러 파츠(예: 헬멧 본체 + 고글)로 이루어진 경우,
     *    같은 itemId를 가진 EquipmentVisualTag를 여러 개 배치하면 된다.
     *  - hideFromFirstPersonCamera: 헬멧/모자/헤드셋처럼 1인칭 카메라 위치(머리)에
     *    겹쳐서 시야를 가리면 안 되는 파츠에 체크한다. 체크하면 Bind 시점에 그 오브젝트
     *    하위 모든 Renderer를 ShadowCastingMode.ShadowsOnly로 바꿔, 어떤 카메라에도
     *    렌더링되지 않고 그림자만 지도록 만든다(바닥에 캐릭터 그림자는 정상적으로 나옴).
     */
    [DisallowMultipleComponent]
    public class EquipmentVisualTag : MonoBehaviour
    {
        [Tooltip("ArmorItemData.id (구글시트 ArmorId)")]
        [SerializeField] int itemId;

        [Tooltip("1인칭 카메라에 안보이게할 Bool")]
        [SerializeField] bool hideFromFirstPersonCamera;

        public int ItemId => itemId;
        public bool HideFromFirstPersonCamera => hideFromFirstPersonCamera;
    }
}