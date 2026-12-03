using UnityEngine;

/*
 * File : PlayerFactionVisual.cs
 * Desc : 진영(PMC/스캐브)에 따라 플레이어 모델의 머티리얼 슬롯을 교체한다.
 *        Apply(isScav)로 호출하며, sharedMaterials를 통째로 재할당해 인스턴스 복제를 피한다.
 */
public class PlayerFactionVisual : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public Renderer target;   // 바꿀 SkinnedMeshRenderer
        public int slot;          // 머티리얼 슬롯 번호
        public Material pmc;      // PMC 레이드용
        public Material scav;     // 스캐브 레이드용
    }

    [SerializeField] Entry[] entries;

    public void Apply(bool isScav)
    {
        foreach (var e in entries)
        {
            if (e.target == null) continue;
            var mats = e.target.sharedMaterials;   // .materials는 인스턴스를 복제하므로 사용 안 함
            if (e.slot >= mats.Length) continue;
            var m = isScav ? e.scav : e.pmc;
            if (m != null) mats[e.slot] = m;
            e.target.sharedMaterials = mats;       // 배열을 통째로 재할당해야 반영됨
        }
    }
}