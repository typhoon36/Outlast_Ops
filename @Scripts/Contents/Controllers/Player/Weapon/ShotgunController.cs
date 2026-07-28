using UnityEngine;
using Scripts.Utils;

namespace Scripts.Contents.Controllers.Player.Weapon
{
    [AddComponentMenu("FPS/Cotents/Shotgun")]
    public class ShotgunController : WeaponController
    {
        protected bool _skipFirstShell;

        public override void Reload()
        {
            if (_activeAmmo == tacWeaponSettings.ammoCapacity) return;

            _skipFirstShell = _activeAmmo > 0;

            PlayCharacterWeaponAnimation(_activeAmmo == 0
                ? FpsUtil.anim_ReloadStartEmpty._hash
                : FpsUtil.anim_ReloadStart._hash);

            PlaySound(_activeAmmo == 0 ? tacWeaponSettings.reloadEmptySound : tacWeaponSettings.reloadTacSound);
        }

        public override void ReloadWeapon()
        {
            if (!_skipFirstShell) _activeAmmo++;
            _skipFirstShell = false;

            bool isFull = _activeAmmo == tacWeaponSettings.ammoCapacity;
            PlayCharacterWeaponAnimation(isFull ? FpsUtil.anim_ReloadEnd._hash
                : FpsUtil.anim_ReloadLoop._hash);

            PlaySound(isFull ? tacWeaponSettings.reloadEndSound : tacWeaponSettings.reloadLoopSound);
        }
    }
}
