using UnityEngine;

namespace Scripts.Contents
{
    /*
     *  캐릭터 생성 (PvE 온보딩 최소 버전)
     */
    public class CharacterCustom : MonoBehaviour
    {
        [SerializeField] GameObject fixedHead;

        // UI RawImage에 띄울 미리보기용 카메라/렌더텍스처
        [SerializeField] Camera previewCamera;
        [SerializeField] RenderTexture previewRT;

        public RenderTexture PreviewRT => previewRT;

        public Define.Faction faction { get; private set; } = Define.Faction.VIPER;

        void Awake()
        {

            if (fixedHead.IsNull())
            {
                Debug.LogWarning("[CharacterCustom] fixedHead가 연결되지 않았습니다. 캐릭터 헤드가 표시되지 않습니다.");
            }
            else
            {
                fixedHead.SetActive(true);
            }

            if (previewCamera.IsNull() || previewRT.IsNull())
            {
                Debug.LogWarning("[CharacterCustom] previewCamera 또는 previewRT가 연결되지 않았습니다. UI_CustomScene의 PreviewImage가 빈 화면으로 표시됩니다.");
            }
            else
            {
                previewCamera.targetTexture = previewRT;
                previewCamera.enabled = true;
            }
        }

        // 닉네임 입력 완료 후 확정 저장 { UI_CustomScene.OnClickApply }
        public void SaveCustom()
        {
            Managers.Game.PlayerFaction = faction;

            Managers.Game.DefaultPart = new System.Collections.Generic.Dictionary<Define.DefaultPart, SkinnedData>();
            Managers.Game.DefaultPart.Add(Define.DefaultPart.Head, SetSkinned(fixedHead));
        }

        SkinnedData SetSkinned(GameObject skinnedObject)
        {
            SkinnedMeshRenderer skinnedMesh = skinnedObject.GetComponent<SkinnedMeshRenderer>();

            SkinnedData skinned = new SkinnedData()
            {
                sharedMeshName = skinnedMesh.name,
                bounds = skinnedMesh.localBounds,
                rootBoneName = skinnedMesh.rootBone.name,
            };

            skinned.bones = new System.Collections.Generic.List<string>();
            foreach (Transform child in skinnedMesh.bones)
                skinned.bones.Add(child.name);

            return skinned;
        }
    }
}