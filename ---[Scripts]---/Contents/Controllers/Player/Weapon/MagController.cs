using KINEMATION.KShooterCore.Runtime.Weapon;
using KINEMATION.Shared.KAnimationCore.Runtime.Core;
using UnityEngine;

namespace Scripts.Contents.Controllers.Player.Weapon
{
    [AddComponentMenu("Scripts/Mag Controller")]
    public class MagController : MonoBehaviour
    {
        [Header("Magazine")]
        [SerializeField, Min(0)] protected int _magCapacity;
        [SerializeField, Min(0)] protected float _timeStep;
        [SerializeField, Min(0)] protected float _interpSpeed;
        [SerializeField, Range(0, 1)] protected float _magProgress;

        protected Animator _anim;
        protected KShooterWeapon _weapon;

        protected float _bulletAnimLength;

         void Start()
        {
            _weapon = transform.GetComponentInParent<KShooterWeapon>();
            _anim = GetComponent<Animator>();
            _bulletAnimLength = _anim.runtimeAnimatorController.animationClips[0].length;
        }

         void Update()
        {
            if (_anim == null) return;

            if (_weapon != null)
            {
                int activeAmmo = _weapon.GetActiveAmmo();

                if(activeAmmo >= _magCapacity)
                {
                    _magProgress = 0;
                }
                else
                {
                    _magProgress = KMath.FloatInterp(_magProgress, (_magCapacity - activeAmmo) * (_timeStep / _bulletAnimLength),
                        _interpSpeed, Time.deltaTime);
                    _magProgress = Mathf.Clamp01(_magProgress);
                }

            }

            _anim.SetFloat(Utils.FpsUtil.anim_MagProgress._hash, _magProgress);
        }

    }
}