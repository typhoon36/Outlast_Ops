using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Scripts.Contents.Effects
{
    /*
     * File : HitEffect.cs
     * Desc : 피격 이펙트(피, 임팩트 등) 프리팹의 생명주기를 관리한다. 이펙트 프리팹의 루트에 붙인다.
     *
     *        WeaponController.PerformHitscan()은 이펙트를 Instantiate만 하고 정리하지 않는다.
     *        그래서 아래 문제가 생긴다.
     *         1) Looping이 켜진 파티클(Vefects Free Blood의 Splat 14개)이 영원히 반복되어 같은 자리에 피가 계속 생김
     *         2) 파티클이 끝나도 GameObject가 남아 쏠 때마다 씬에 쌓임
     *         3) 자동 사격 시 파티클 시스템(프리팹 하나에 29개)이 한꺼번에 늘어남
     *
     *        이 컴포넌트가 하는 일
     *         - 모든 자식 파티클의 Loop를 꺼서 한 번만 재생 (Awake)
     *         - 재생이 끝나면(IsAlive가 false) 자동으로 정리. 안전장치로 최대 수명도 둔다
     *         - 같은 프리팹이 동시에 _maxActiveCount개를 넘으면 가장 오래된 것부터 정리
     *         - (선택) 변형(직계 자식) 중 일부만 무작위로 재생
     *         - 표면 법선 방향으로 살짝 띄우고, 바닥/천장이면 무작위로 돌려 같은 모양이 반복되지 않게 함
     *
     *        사용법: 프리팹 루트(예: BloodEffect_1, ImpactEffect)에 추가. 코드 변경은 필요 없다.
     *        전제: WeaponController가 Instantiate(prefab, hit.point, Quaternion.LookRotation(hit.normal))로
     *              생성하므로 루트의 forward가 표면 법선이다.
     *
     *        주의: ApplySurfaceTweaks()는 Awake에서 한 번만 실행된다.
     *              PoolManager로 전환하면 재사용 시 보정이 빠지므로 OnEnable로 옮겨야 한다.
     */
    [DisallowMultipleComponent]
    public class HitEffect : MonoBehaviour
    {
        [Header("수명")]
        [Tooltip("재생이 끝나지 않아도 이 시간이 지나면 강제로 정리한다 (안전장치, 초)")]
        [SerializeField, Min(0.5f)] float _maxLifeSeconds = 8f;

        [Header("동시 개수 제한")]
        [Tooltip("같은 프리팹의 이펙트가 동시에 이 개수를 넘으면 가장 오래된 것부터 정리한다")]
        [SerializeField, Min(1)] int _maxActiveCount = 24;

        [Header("변형 선택 (피 이펙트용)")]
        [Tooltip("직계 자식 중 이 개수만 무작위로 재생한다. 0이면 모두 재생 (프리팹 그대로)")]
        [SerializeField, Min(0)] int _variantsPerHit = 0;

        [Header("표면 보정")]
        [Tooltip("끄면 루트의 앞쪽(+Z)이 표면 법선이다 (WeaponController의 LookRotation(hit.normal) 그대로). 이펙트가 표면에 수직으로 서서 보이면 켠다: 위쪽(+Y)을 법선으로 돌린다 (\"Floor\"용으로 만든 프리팹)")]
        [SerializeField] bool _upIsSurfaceNormal = false;

        [Tooltip("표면과 겹쳐 깜빡이는 것(z-fighting)을 막기 위해 법선 방향으로 띄우는 거리 (m)")]
        [SerializeField, Min(0f)] float _surfaceOffset = 0.01f;

        [Tooltip("바닥/천장에 생길 때 법선을 축으로 무작위로 돌려 같은 모양이 반복되지 않게 한다. 벽은 그대로 둔다(흘러내리는 방향 유지)")]
        [SerializeField] bool _randomRollOnFlatSurface = true;

        [Tooltip("법선의 Y 성분이 이 값 이상이면 바닥/천장으로 본다")]
        [SerializeField, Range(0.5f, 1f)] float _flatSurfaceDot = 0.9f;

        const float CheckIntervalSeconds = 0.25f;
        const string CloneSuffix = "(Clone)";

        static readonly WaitForSeconds CheckWait = new WaitForSeconds(CheckIntervalSeconds);

        // 프리팹 이름별로 지금 살아 있는 이펙트 (오래된 것이 앞)
        static readonly Dictionary<string, List<HitEffect>> ActiveByKey = new Dictionary<string, List<HitEffect>>();

        ParticleSystem[] _systems;
        readonly List<GameObject> _variants = new List<GameObject>();
        string _key;
        Coroutine _routine;
        bool _isFinishing;

        // 에디터에서 Domain Reload를 끄고 재생해도 이전 재생의 정적 목록이 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ActiveByKey.Clear();

        void Awake()
        {
            _systems = GetComponentsInChildren<ParticleSystem>(true);
            _key = GetKey();

            CacheVariants();
            DisableLooping();
            ApplySurfaceTweaks();
        }

        void OnEnable()
        {
            _isFinishing = false;

            SelectVariants();
            RegisterActive();
            PlayAll();

            _routine = StartCoroutine(WaitAndFinish());
        }

        void OnDisable()
        {
            UnregisterActive();

            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }

        #region ==== Setup ============
        // 직계 자식 중 파티클을 가진 것을 "변형"으로 본다. (Vefects: VFX_Splat_* 14개)
        void CacheVariants()
        {
            _variants.Clear();

            foreach (Transform child in transform)
            {
                if (child.GetComponent<ParticleSystem>() != null)
                {
                    _variants.Add(child.gameObject);
                }
            }
        }

        // Loop가 켜져 있으면 Duration마다 다시 방출되어 이펙트가 끝나지 않으므로 한 번만 재생하게 한다.
        void DisableLooping()
        {
            foreach (ParticleSystem system in _systems)
            {
                ParticleSystem.MainModule main = system.main;
                main.loop = false;
            }
        }

        // 생성 직후의 위치/회전(= 표면 법선을 forward로 한 상태)을 기준으로 보정한다.
        void ApplySurfaceTweaks()
        {
            Vector3 normal = transform.forward;

            // 위쪽(+Y)이 법선이 되도록 돌린다. (Euler X +90: 로컬 위쪽이 원래의 앞쪽으로 간다)
            if (_upIsSurfaceNormal == true)
            {
                transform.rotation *= Quaternion.Euler(90f, 0f, 0f);
            }

            // 법선을 축으로 무작위로 돌린다. 법선 축은 +Z(기본) 또는 +Y(_upIsSurfaceNormal)
            if (_randomRollOnFlatSurface == true && Mathf.Abs(normal.y) >= _flatSurfaceDot)
            {
                float roll = Random.Range(0f, 360f);

                if (_upIsSurfaceNormal == true)
                {
                    transform.Rotate(0f, roll, 0f, Space.Self);
                }
                else
                {
                    transform.Rotate(0f, 0f, roll, Space.Self);
                }
            }

            transform.position += normal * _surfaceOffset;
        }

        void SelectVariants()
        {
            if (_variantsPerHit <= 0 || _variants.Count <= _variantsPerHit) return;

            // 일단 전부 켜고, 앞에서부터 무작위로 뽑은 _variantsPerHit개만 남긴다. (Fisher-Yates)
            foreach (GameObject variant in _variants)
            {
                variant.SetActive(true);
            }

            for (int i = _variants.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (_variants[i], _variants[j]) = (_variants[j], _variants[i]);
            }

            for (int i = _variantsPerHit; i < _variants.Count; i++)
            {
                _variants[i].SetActive(false);
            }
        }

        void PlayAll()
        {
            foreach (ParticleSystem system in _systems)
            {
                if (system.gameObject.activeInHierarchy == false) continue;

                system.Clear(false);
                system.Play(false);
            }
        }
        #endregion

        #region Lifetime
        IEnumerator WaitAndFinish()
        {
            float elapsed = 0f;

            while (elapsed < _maxLifeSeconds)
            {
                yield return CheckWait;

                elapsed += CheckIntervalSeconds;

                if (IsAnyAlive() == false)
                {
                    Finish(false);
                    yield break;
                }
            }

            // 안전장치: 끝나지 않는 파티클이 있어도 최대 수명 뒤에는 정리한다.
            Finish(true);
        }

        bool IsAnyAlive()
        {
            foreach (ParticleSystem system in _systems)
            {
                if (system.gameObject.activeInHierarchy == false) continue;

                if (system.IsAlive(false) == true)
                {
                    return true;
                }
            }

            return false;
        }

        ///<summary>
        /// force가 true면 남은 파티클을 즉시 지운다. 풀링(Poolable)이 붙어 있으면 풀에 반납하고, 아니면 파괴한다.
        /// </summary>  
        void Finish(bool force)
        {
            if (_isFinishing == true) return;

            _isFinishing = true;

            if (force == true)
            {
                foreach (ParticleSystem system in _systems)
                {
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            // GetComponent는 에디터에서 fake null을 돌려줘 IsNull()(ReferenceEquals)로 걸러지지 않는다. TryGetComponent를 쓴다.
            if (TryGetComponent(out Poolable poolable) == true)
            {
                Managers.Pool.Push(poolable);
                return;
            }

            Destroy(gameObject);
        }
        #endregion

        #region Active limit
        void RegisterActive()
        {
            if (ActiveByKey.TryGetValue(_key, out List<HitEffect> list) == false)
            {
                list = new List<HitEffect>();
                ActiveByKey.Add(_key, list);
            }

            // 이미 파괴된 항목 정리 (IsNull은 파괴된 Unity 객체를 못 거르므로 IsFakeNull 사용)
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].IsFakeNull() == true)
                {
                    list.RemoveAt(i);
                }
            }

            // 개수 제한: 가장 오래된 것부터 정리
            while (list.Count >= _maxActiveCount)
            {
                HitEffect oldest = list[0];

                list.RemoveAt(0);
                oldest.Finish(true);
            }

            list.Add(this);
        }

        void UnregisterActive()
        {
            if (_key == null) return;

            if (ActiveByKey.TryGetValue(_key, out List<HitEffect> list) == true)
            {
                list.Remove(this);
            }
        }

        ///<summary>
        /// 생성된 이름은 "프리팹이름(Clone)"이므로 접미사를 떼어 같은 프리팹끼리 묶는다.
        /// </summary>
        string GetKey()
        {
            string objectName = name;

            return objectName.EndsWith(CloneSuffix)
                ? objectName.Substring(0, objectName.Length - CloneSuffix.Length)
                : objectName;
        }
        #endregion
    }
}