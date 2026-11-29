using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Weapon
{
    // TSP TacticalMX68 이식판.
    // 원본은 _activeAmmo/ammoCapacity(죽은 필드) 기반이라 그대로 못 씀 -> GetActiveAmmo()/GetMaxAmmo()로 교체.
    // Fire()/Reload()는 base(WeaponController)의 잼·내구도·탄창 로직을 그대로 재사용하고,
    // LMG 고유 연출(3단계 리로드 애니, 탄약 잔량 프로그레스바)만 오버라이드.
    [AddComponentMenu("FPS/Cotents/LMG")]
    public class LmgController : WeaponController
    {
        [SerializeField] protected AudioClip reload02Sound; // 절반 남았을 때 재장전 사운드

        private static readonly int Reload01Hash = Animator.StringToHash("Reload_01"); // 가득 참 상태 재장전
        private static readonly int Reload02Hash = Animator.StringToHash("Reload_02"); // 절반 이하 재장전
        private static readonly int Reload03Hash = Animator.StringToHash("Reload_03"); // 완전 소진 재장전
        private static readonly int AmmoProgressHash = Animator.StringToHash("AmmoProgress");

        // 벨트/드럼 잔탄 게이지 연출 임계치. MagazineItemData.capacity 기준 값이라 필드가 아니라 프로퍼티로 계산.
        private int AmmoThreshold => Mathf.Max(1, GetMaxAmmo());

        public override void Reload()
        {
            // 잼 상태가 아니고 이미 꽉 차있으면 스킵 (base와 동일 조건)
            if (!_isJammed && loadedMagazine != null && loadedMagazine.IsFull && chamberedRound != null) return;

            int activeAmmo = GetActiveAmmo();
            int reloadHash;
            AudioClip reloadSound;

            if (activeAmmo == 0)
            {
                reloadHash = Reload03Hash;
                reloadSound = tacWeaponSettings.reloadEmptySound;
            }
            else if (activeAmmo < AmmoThreshold / 2)
            {
                reloadHash = Reload02Hash;
                reloadSound = reload02Sound;
            }
            else
            {
                reloadHash = Reload01Hash;
                reloadSound = tacWeaponSettings.reloadTacSound;
            }

            PlayCharacterWeaponAnimation(reloadHash);
            PlaySound(reloadSound);

            // 잼 해제 타이밍은 base Reload()와 동일하게 애니 시작 시점에 처리
            if (_isJammed)
            {
                _isJammed = false;
            }
        }

        protected void Update()
        {
            // 벨트/드럼 잔탄 비율을 웨폰 애니메이터에 실시간 전달 (급탄 벨트 시각화용)
            float progress = (float)Mathf.Max(AmmoThreshold - GetActiveAmmo(), 0) / AmmoThreshold;
            _weaponAnimator.SetFloat(AmmoProgressHash, progress);
        }
    }
}