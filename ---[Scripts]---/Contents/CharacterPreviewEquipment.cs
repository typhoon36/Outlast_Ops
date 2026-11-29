using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Scripts.Contents
{
    /*
     * PMC/SCAV 미리보기 프리팹의 루트에 붙인다.
     * 자식 중 "이름_아이템ID"(예: SentryLightVest_3015) 오브젝트를 모아두고,
     * ApplyArmor()로 넘긴 방어구의 ID에 해당하는 것만 켠다.
     *
     * CharacterEquipmentBinder/EquipmentVisualTag는 쓰지 않는다.
     * Binder는 마스터 ArmorItemData.charEquipment(전역 리스트)에 오브젝트를 계속 누적하므로,
     * 프리뷰 오브젝트가 섞이면 UI_ArmorSlot.EquipmentActive가 프리뷰를 건드리고
     * 씬 전환 후 파괴된 참조가 리스트에 남는다.
     */
    public class CharacterPreviewEquipment : MonoBehaviour
    {
        static readonly Regex IdSuffix = new Regex(@"_(\d{4})$");

        readonly Dictionary<int, List<GameObject>> _parts = new Dictionary<int, List<GameObject>>();

        void Awake()
        {
            // true: 비활성 오브젝트까지 검색
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                Match m = IdSuffix.Match(t.name);
                if (m.Success == false) continue;

                int id = int.Parse(m.Groups[1].Value);

                if (_parts.TryGetValue(id, out List<GameObject> list) == false)
                    _parts[id] = list = new List<GameObject>();

                list.Add(t.gameObject);
                t.gameObject.SetActive(false); // 기본은 전부 숨김
            }
        }

        /// <summary>넘겨받은 방어구만 보이게 한다. null 요소/미등록 ID는 무시.</summary>
        public void ApplyArmor(IEnumerable<ArmorItemData> armors)
        {
            foreach (List<GameObject> list in _parts.Values)
                foreach (GameObject go in list)
                    go.SetActive(false);

            if (armors == null) return;

            foreach (ArmorItemData armor in armors)
            {
                if (armor == null) continue;

                if (_parts.TryGetValue(armor.id, out List<GameObject> list))
                    foreach (GameObject go in list)
                        go.SetActive(true);
            }
        }
    }
}