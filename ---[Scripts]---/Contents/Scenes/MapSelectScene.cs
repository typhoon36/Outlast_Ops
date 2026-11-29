using System.Collections.Generic;
using Scripts.UI.Scene;
using UnityEngine;

namespace Scripts.Contents.Scenes
{
    public class MapSelectScene : BaseScene
    {
        [SerializeField] Transform[] characterPos; // [0]=PMC, [1]=SCAV

        protected override void Init()
        {
            base.Init();

            SceneType = Define.Scene.MapSelect;

            // PMC : 스태시에서 장착한 장비 그대로
            // SCAV: 랜덤 장비 (레이드 시작 시 실제 지급되는 것과 동일)
            SpawnPreview("PMC", 0, Managers.Game.CurrentArmor?.Values);
            SpawnPreview("SCAV", 1, Managers.Game.Scav?.PreviewArmor.Values);

            //UI 생성
            Managers.UI.ShowSceneUI<UI_MapSelectScene>();
        }

        void SpawnPreview(string prefabName, int idx, IEnumerable<ArmorItemData> armors)
        {
            if (characterPos == null || idx >= characterPos.Length || characterPos[idx] == null)
            {
                Debug.LogWarning($"[MapSelectScene] characterPos[{idx}]가 연결되지 않았습니다. ({prefabName})");
                return;
            }

            GameObject go = Managers.Resource.Instantiate(prefabName, characterPos[idx]);
            if (go == null) return;

            // 같은 프레임(첫 렌더 전)에 장비를 먼저 세팅하므로 렌더텍스처에는 완성된 모습만 보인다.
            CharacterPreviewEquipment equip = go.GetComponent<CharacterPreviewEquipment>();
            if (equip == null)
            {
                Debug.LogWarning($"[MapSelectScene] {prefabName} 프리팹에 CharacterPreviewEquipment가 없습니다.");
                return;
            }

            equip.ApplyArmor(armors);
        }

        public override void Clear() { }
    }
}