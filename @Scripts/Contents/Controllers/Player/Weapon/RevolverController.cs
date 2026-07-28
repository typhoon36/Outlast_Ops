using System.Collections.Generic;
using UnityEngine;


namespace Scripts.Contents.Controllers.Player.Weapon
{
    [AddComponentMenu("FPS/Cotents/Revolver")]
    public class RevolverController : WeaponController
    {
        [SerializeField] protected AnimationClip[] reloadAnims;
        [SerializeField] protected List<AudioClip> reloadSounds;

        protected int[] _reloadHashes;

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

        }

        public override void Reload()
        {
            if (_activeAmmo == tacWeaponSettings.ammoCapacity) return;

            int index = GetMaxAmmo() - _activeAmmo - 1;
            if (index < 0 || index > GetMaxAmmo() - 1) return;
            PlayCharacterWeaponAnimation(_reloadHashes[index]);
        }

    }
}