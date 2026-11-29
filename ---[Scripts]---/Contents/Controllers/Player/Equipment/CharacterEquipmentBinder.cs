using System.Collections.Generic;
using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Equipment
{
    /*
     * CharacterEquipmentBinder
     *
     * 3인칭 바디 프리팹에 붙이는 컴포넌트. (무기는 대상 아님 - PlayerController가 별도 처리)
     * 하위에 미리 배치해둔 EquipmentVisualTag(방어구) 오브젝트들을 전부 스캔해서,
     * 마스터 아이템 데이터(Managers.Data.Item[id])의 ArmorItemData.charEquipment 필드에
     * 채워 넣는다.
     *
     * 기존 UI_ArmorSlot.EquipmentActive()는 charEquipment가 "이미 채워져 있다"고 가정하고
     * SetActive만 토글하므로, 이 스크립트가 그 채워주는 역할을 담당한다.
     *
     * 주의: Managers.Data.Item은 DataManager.Init() 완료(Managers.Data.isData == true) 후에만
     * 유효하다. 게임 씬은 로드 팝업이 끝난 뒤 진입하므로 보통 안전하지만, 방어적으로 체크한다.
     */
    public class CharacterEquipmentBinder : MonoBehaviour
    {
        [Tooltip("true면 Awake에서 자동으로 Bind() 호출. 스폰 타이밍을 직접 제어하려면 끄고 수동 호출.")]
        [SerializeField] bool bindOnAwake = true;

        bool _bound;

        void Awake()
        {
            if (bindOnAwake)
                Bind();
        }

        // 외부(플레이어 스폰 로직 등)에서 명시적으로 호출할 수도 있게 public으로 노출
        public void Bind()
        {
            if (_bound)
                return;

            if (Managers.Data.isData == false)
            {
                Debug.LogWarning("[CharacterEquipmentBinder] DataManager 로드가 끝나기 전에 Bind()가 호출됐습니다. " +
                    "장비 비주얼이 비어있는 채로 등록될 수 있습니다.");
                return;
            }

            EquipmentVisualTag[] tags = GetComponentsInChildren<EquipmentVisualTag>(true);

            foreach (EquipmentVisualTag tag in tags)
            {
                // 기본적으로 꺼둔 채로 시작 - 실제 장착 여부는 UI_ArmorSlot이 이후에 켠다.
                tag.gameObject.SetActive(false);

                if (tag.HideFromFirstPersonCamera)
                    ApplyShadowsOnly(tag.gameObject);

                BindArmor(tag);
            }

            _bound = true;
        }

        void BindArmor(EquipmentVisualTag tag)
        {
            if (Managers.Data.TryGetItem(
          tag.ItemId,
          out ItemData data) == false)
            {
                Debug.LogWarning(
                    $"[CharacterEquipmentBinder] ArmorId {tag.ItemId}에 해당하는 아이템 데이터가 없습니다. ({tag.name})");

                return;
            }

            ArmorItemData armor = data as ArmorItemData;
            if (armor == null)
            {
                Debug.LogWarning($"[CharacterEquipmentBinder] ItemId {tag.ItemId}는 ArmorItemData가 아닙니다. ({tag.name})");
                return;
            }

            if (armor.charEquipment == null)
                armor.charEquipment = new List<GameObject>();

            // 방어구 1개 = 여러 파츠(헬멧+고글 등)가 같은 itemId로 여러 개 태그될 수 있음
            armor.charEquipment.Add(tag.gameObject);
        }

        // 1인칭 카메라(및 다른 모든 카메라)에는 렌더링되지 않고 그림자만 지도록 설정.
        // 헬멧/모자/헤드셋처럼 머리에 밀착돼 1인칭 카메라와 겹치는 파츠에 사용.
        void ApplyShadowsOnly(GameObject obj)
        {
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }
    }
}