using System.Collections.Generic;
using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Weapon
{
    // 버그 수정: 기존 _activeAmmo/ammoCapacity 참조는 절대 갱신되지 않는 값이라
    // base Fire()의 chamberedRound 체크를 못 넘어 발사 불가 상태였음.
    // -> 실린더를 "탈부착 불가 내장 MagazineItemData"로 모델링, base 파이프라인 재사용.
    [AddComponentMenu("FPS/Cotents/Revolver")]
    public class RevolverController : WeaponController
    {
        [SerializeField] protected AnimationClip[] reloadAnims;
        [SerializeField] protected List<AudioClip> reloadSounds;

        protected int[] _reloadHashes;
        protected MagazineItemData cylinder; // 탈부착 불가 실린더(내장 탄창)

        public void RevolverSoundPlay(string soundName)
        {
            if (string.IsNullOrEmpty(soundName)) return;
            PlaySound(reloadSounds.Find(clip => clip.name.ToLower().Contains(soundName.ToLower())));
        }

        public override void Initialize(GameObject owner, Transform rightHand)
        {
            base.Initialize(owner, rightHand);

            _reloadHashes = new int[reloadAnims.Length];
            for (int i = 0; i < reloadAnims.Length; i++)
            {
                _reloadHashes[i] = Animator.StringToHash($"Reload_0{i + 1}");
            }

            WeaponItemData weaponData = Managers.Game.CurrentWeapon;
            if (weaponData == null || weaponData.IsNull()) return;

            cylinder = new MagazineItemData
            {
                caliber = weaponData.caliber,
                capacity = tacWeaponSettings.ammoCapacity, // 예: 6발 실린더
            };
            AttachMagazine(cylinder); // 비어있으므로 이 시점엔 챔버링 안 됨 - 정상
        }

        public override void Reload()
        {
            if (!_isJammed && loadedMagazine != null && loadedMagazine.IsFull && chamberedRound != null) return;

            // 인덱스 기반 리로드 애니(칸별로 다른 클립)는 실제 잔탄 수(GetActiveAmmo)로 계산해야
            // 정확하다 - 기존엔 항상 0인 _activeAmmo라 index가 매번 GetMaxAmmo()-1로 고정되던 버그였음.
            int index = GetMaxAmmo() - GetActiveAmmo() - 1;
            if (index < 0 || index > _reloadHashes.Length - 1) return;
            PlayCharacterWeaponAnimation(_reloadHashes[index]);
        }

        // 실제 급탄: 인벤토리 낱개 탄약을 실린더에 채우고 약실 챔버링까지 수행.
        public override void ReloadWeapon()
        {
            if (cylinder == null) return;

            int need = cylinder.capacity - cylinder.currentAmmoCount;
            if (need > 0)
            {
                Managers.Game.LoadMagazine(cylinder, cylinder.caliber, need);
            }

            ChamberNextRound();
            _isJammed = false;
        }
    }
}