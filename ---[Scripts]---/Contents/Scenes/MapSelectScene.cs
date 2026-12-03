using System.Collections;
using System.Collections.Generic;
using Scripts.UI.Scene;
using UnityEngine;

namespace Scripts.Contents.Scenes
{
    /*
     * File : MapSelectScene.cs
     * Desc : 맵 선택 씬 진입점(BaseScene).
     *        SceneType을 MapSelect로 지정하고 맵 선택 UI를 만든다.
     *        에디터에서 이 씬을 직접 Play하면 데이터가 없을 수 있으므로, 캐시/시트에서 먼저 로드한 뒤 UI를 만든다.
     */
    public class MapSelectScene : BaseScene
    {
        [SerializeField] Transform[] characterPos; // [0]=PMC, [1]=SCAV

        protected override void Init()
        {
            base.Init();

            SceneType = Define.Scene.MapSelect;

#if UNITY_EDITOR
            // 에디터에서 이 씬을 직접 Play하면 UI_LoadPopup의 데이터 로드를 거치지 않는다.
            // 데이터가 없으면 UI_MapSlot이 TryGetMap 실패로 비활성화되므로, 로드 후 UI를 만든다.
            if (Managers.Data.IsLoaded == false)
            {
                // 1순위: 로컬 캐시가 있으면 네트워크 없이 즉시 로드
                if (Managers.Data.TryLoadAllFromCache())
                {
                    Managers.Game.ApplyStartData();
                }
                else
                {
                    // 2순위: 캐시가 없으면 시트에서 받은 뒤 UI를 만든다.
                    StartCoroutine(LoadDataThenBuild());
                    return;
                }
            }
#endif

            Build();
        }

#if UNITY_EDITOR
        IEnumerator LoadDataThenBuild()
        {
            Managers.Data.ConfigureLoad(3, 12, 1f);

            yield return Managers.Data.LoadAll(failedSheets => { }, 30f);

            // UI_LoadPopup.OnDataLoadComplete와 동일하게 시작 데이터를 적용한다.
            Managers.Game.ApplyStartData();

            Build();
        }
#endif

        // 캐시 로드(동기)와 네트워크 로드(코루틴) 두 경로가 공유하는 씬 구성.
        void Build()
        {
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