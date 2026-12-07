using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Scripts.Contents.Controllers.Monster
{
    /*
     * File : MonsterHealth.cs
     * Desc : 몬스터 체력 
     */
    [DisallowMultipleComponent]
    public class MonsterHealth : MonoBehaviour, IDamageable, IInteractable, IInteractLabel
    {
        List<ItemData> _lootItems;
        bool _isLootGenerated;

        [Header("Zombie Corpse")]
        [SerializeField, Min(0f)] float _searchDuration = 4f;
        [SerializeField] float _fallDurationSec = 0.7f;

        int _currentHp;
        bool _isDead;
        bool _isZombie;

        // 시체 무한 축적 방지용 정적 레지스트리 
        static readonly List<MonsterHealth> s_activeCorpses = new List<MonsterHealth>();
        const int MaxCorpseCount = 12;

        GameObject _lastAttacker;
        DamageInfo _lastDamageInfo;
        bool _spawnSlotReleased; // 스포너 슬롯 반환 여부 (중복 방지)

        #region Health Variuables
        [SerializeField] int _maxHp = 100;
        public int CurrentHP => _currentHp;
        public int MaxHP => _maxHp;
        public bool IsDead => _isDead;
        #endregion

        public string InteractionVerb => Loc.Get("확인");
        public string InteractionTargetName => Loc.Get("시체");

        static readonly Define.Currency[] DropCurrencies =
        {
           Define.Currency.Credit,
           Define.Currency.TetherCoin,
           Define.Currency.ChronoChip,
        };

        void Awake()
        {
            TryGetComponent(out MonsterStat stat);

            if (stat != null)
            {
                _maxHp = stat.MaxHp;
            }

            _isZombie = stat != null;

            _currentHp = _maxHp;

            EnsureCollider();
        }

        void OnEnable()
        {
            UI_GridContainer.OnItemRemovedGlobal += HandleItemRemovedFromAnyGrid;
        }

        void OnDisable()
        {
            UI_GridContainer.OnItemRemovedGlobal -= HandleItemRemovedFromAnyGrid;
        }

        void OnDestroy() { s_activeCorpses.Remove(this); }

        void HandleItemRemovedFromAnyGrid(ItemData item) => _lootItems?.Remove(item);

        void EnsureCollider()
        {
            if (GetComponentInChildren<Collider>() != null) return;

            var capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.radius = 0.4f;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (_isDead) return;

            int finalDamage = info.amount;
            _currentHp = Mathf.Max(0, _currentHp - finalDamage);

            RaidStats.AddDamageDealt(finalDamage);

            if (info.attacker.IsNull() == false)
            {
                _lastAttacker = info.attacker;
            }

            _lastDamageInfo = info; // 킬로그에 정보 보내기


            if (TryGetComponent(out MonsterController controller))
            {
                // Hit 애니메이션은 죽지 않은 피격에만 재생
                if (_currentHp > 0)
                {
                    controller.MonsterAnim?.PlayHit();
                    controller.PlayHitVoice();
                    controller.DelayFire(controller.HitFlinchSec);
                }

                if (info.attacker != null)
                {
                    controller.Memory.SetTarget(info.attacker.transform);
                    controller.Memory.NotifyDamaged();

                    // 10m 이내 동료 좀비에게 지연 + 위치 오차를 두고 전파
                    Vector3 alertPos = info.attacker.transform.position;
                    float alertRangeSqr = 10f * 10f;

                    foreach (MonsterController other in MonsterController.ActiveMonsters)
                    {
                        if (other == null || other == controller) continue;
                        if ((other.transform.position - transform.position).sqrMagnitude > alertRangeSqr) continue;

                        other.ReceiveAlert(alertPos);
                    }
                }
            }

            if (_currentHp > 0) return;

            _isDead = true;

            OnDeath();
        }

        public void OnDeath()
        {
            // 점화된 상태에서 죽으면 그대로 폭발한다 (사살해도 폭발을 막을 수 없음)
            bool wasFusing = false;
            MonsterController deadController = null;
            if (TryGetComponent(out deadController))
            {
                deadController.MonsterAnim?.PlayDeath();
                deadController.PlayDeathVoice();
                wasFusing = deadController.WillExplodeOnDeath; // 점화 중 사망 → 폭발
                deadController.enabled = false;
            }

            if (TryGetComponent(out UnityEngine.AI.NavMeshAgent agent))
            {
                agent.enabled = false;
            }

            //상호작용이 되는 레이어로 변경(살아있는 몬스터와 구분)
            gameObject.layer = (int)Define.Layer.DeadBody;

            IgnorePlayerBodyCollision();

            // 부위별 자식 콜라이더(머리/팔/다리 등)도 DeadBody로 바꾼다.
            // 안 바꾸면 Monster 레이어로 남아 시체가 총알을 막고, 상호작용 레이도 부위에 따라 어긋난다.
            foreach (Collider col in GetComponentsInChildren<Collider>(true))
            {
                col.gameObject.layer = (int)Define.Layer.DeadBody;
            }

            // 스포너에 슬롯 반환 (죽은 뒤 스포너가 다시 채우도록). OnDeath 중복 호출 시 한 번만 반환.
            if (!_spawnSlotReleased)
            {
                _spawnSlotReleased = true;
                Managers.Game.ReleaseSpawnSlot(transform.parent);
            }

            if (TryGetComponent(out MonsterStat stat))
            {
                QuestManager.NotifyMonsterKilled(stat.Id);

                string mapName = "Unknown";
                foreach (var m in Managers.Data.Map.Values) { mapName = m.mapName; break; }

                string weaponName = Managers.Game.CurrentWeapon.IsNull() == false ?
                    Managers.Game.CurrentWeapon.itemName : "???";

                string statusText = BuildKillStatusText(_lastDamageInfo, weaponName);
                string factionLabel = GetFactionLabel(stat.MonsterType);

                RaidStats.AddKill(mapName, stat.Name, statusText, factionLabel, weaponName);

                // 스캐브 카르마 회복: 플레이어가 직접 처치한 경우만 (다른 좀비의 폭발 등으로 죽은 건 제외)
                if (_lastAttacker != null
                    && _lastAttacker.GetComponentInParent<Scripts.Controller.Player.PlayerController>() != null)
                {
                    Managers.Game.RegisterKillKarma(stat.MonsterType);
                }

                if (stat.DropExp > 0)
                {
                    Managers.Game.Exp += stat.DropExp;
                    RaidStats.AddExp(stat.DropExp);
                }

                if (stat.DropGold > 0)
                {
                    // 3개 통화 중 하나를 균등 확률로 골라 즉시 지급 (오브젝트 드롭 없음)
                    // DropGold는 Credit 기준 가치이므로, 선택된 통화로 환산해 가치가 같게 지급
                    Define.Currency currency = DropCurrencies[Random.Range(0, DropCurrencies.Length)];
                    int amount = CurrencyExchange.ConvertFromRub(stat.DropGold, currency);

                    Managers.Game.AddCurrency(currency, amount);
                    RaidStats.AddGold(stat.DropGold);
                }
            }

            if (wasFusing)
            {
                deadController.ExplodeOnDeath();
                return;
            }

            // 좀비: 죽는 클립이 없어도 쓰러뜨려서 시체로 고정 
            if (_isZombie)
            {
                StartCoroutine(FallAndFreeze());
                RegisterCorpseAndEvictIfNeeded();
                return;
            }

            RegisterCorpseAndEvictIfNeeded();
        }

        // 시체 콜라이더를 끄면 상호작용 레이캐스트(확인/시체)도 맞지 않게 된다.
        // 그래서 콜라이더는 살려 두고, 플레이어의 CharacterController와의 물리 충돌만 무시한다.
        void IgnorePlayerBodyCollision()
        {
            GameObject player = Managers.Game.GetPlayer();
            if (player == null) return;

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller == null || controller.enabled == false) return;

            foreach (Collider col in GetComponentsInChildren<Collider>())
            {
                if (col == null || col.isTrigger) continue;
                Physics.IgnoreCollision(controller, col, true);
            }
        }


        // 앞으로 쓰러뜨린 뒤 애니메이터를 멈춰 자세를 고정한다 (사망 클립 불필요).
        IEnumerator FallAndFreeze()
        {
            Quaternion from = transform.rotation;
            Quaternion to = from * Quaternion.Euler(90f, 0f, 0f);
            Vector3 startPos = transform.position;

            // 앞으로 눕히면 몸의 앞쪽(배) 두께만큼 바닥에 파묻히므로, 그 두께만큼만 올린다 (고정 0.2m는 덩치가 큰 몬스터가 바닥에 파묻힘).
            Vector3 endPos = startPos + Vector3.up * MeasureFrontThickness();


            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(_fallDurationSec, 0.01f);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                transform.SetPositionAndRotation(Vector3.Lerp(startPos, endPos, k), Quaternion.Slerp(from, to, k));
                yield return null;
            }

            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.enabled = false;
        }

        // 피벗(발) 기준으로 앞으로 눕혔을 때 바닥에 닿는 몸 앞쪽의 두께를 렌더러 범위에서 구한다.
        // 렌더러가 없거나 값이 비정상이면 기본값을 쓴다.
        float MeasureFrontThickness()
        {
            const float DefaultLift = 0.2f;
            const float MinLift = 0.05f;
            const float MaxLift = 0.5f;

            bool hasBounds = false;
            Bounds bounds = default;

            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                // 이펙트 렌더러는 몸 두께와 무관하므로 제외
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;

                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }

            if (!hasBounds) return DefaultLift;

            // 몬스터 정면(forward) 방향으로 피벗에서 가장 멀리 나온 거리 = 눕혔을 때 바닥을 향하는 두께
            Vector3 forward = transform.forward;
            float front = float.MinValue;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                        front = Mathf.Max(front, Vector3.Dot(corner - transform.position, forward));
                    }

            return Mathf.Clamp(front, MinLift, MaxLift);
        }

        // 시체 등록 + 초과 시 가장 오래된 시체 정리.
        void RegisterCorpseAndEvictIfNeeded()
        {
            s_activeCorpses.Add(this);

            while (s_activeCorpses.Count > MaxCorpseCount)
            {
                MonsterHealth oldest = s_activeCorpses[0];
                s_activeCorpses.RemoveAt(0);

                if (oldest != null && oldest != this)
                {
                    Destroy(oldest.gameObject);
                }
            }
        }

        // 헤드샷이면 "헤드샷 (무기, 거리)", 아니면 "사살 (무기, 부위, 거리)".
        string BuildKillStatusText(DamageInfo info, string weaponName)
        {
            string distanceText = $"{info.distance:F1}m";

            if (info.hitPart == Define.BodyPart.Head)
            {
                return Loc.Format("헤드샷 ({0}, {1})", weaponName, distanceText);
            }

            return Loc.Format("사살 ({0}, {1}, {2})", weaponName, GetBodyPartLabel(info.hitPart), distanceText);
        }

        /// <summary>
        /// 킬로그 표기용 부위 이름 
        /// </summary>
        /// <param name="part"></param>
        /// <returns></returns>
        string GetBodyPartLabel(Define.BodyPart part) => part switch
        {
            Define.BodyPart.Head => Loc.Get("머리"),
            Define.BodyPart.Thorax => Loc.Get("흉부"),
            Define.BodyPart.Stomach => Loc.Get("복부"),
            Define.BodyPart.LeftArm => Loc.Get("왼쪽팔"),
            Define.BodyPart.RightArm => Loc.Get("오른쪽팔"),
            Define.BodyPart.LeftLeg => Loc.Get("왼쪽다리"),
            Define.BodyPart.RightLeg => Loc.Get("오른쪽다리"),
            _ => Loc.Get("몸통"),
        };

        /// <summary>
        /// 킬로그용 팩션  
        /// </summary>
        /// <param name="type"></param>
        string GetFactionLabel(Define.MonsterType type) => type switch
        {
            Define.MonsterType.CommonInfected => "ZOMBIE",
            Define.MonsterType.Exploder => "EXPLODER",
            _ => "???",
        };


        /// 드롭 아이템을 처음 확인할 때 한 번만 굴린다.
        /// MonsterStat.DropItemId가 가리키는 DropItem 시트 테이블 결과를 리스트로 만든다.
        /// 무기를 떨어뜨리려면 DropItem 시트에 무기 ID(WeaponItemData)를 넣으면 같은 경로로 나온다.
        void GenerateLootIfNeeded()
        {
            if (_isLootGenerated) return;
            _isLootGenerated = true;
            _lootItems = new List<ItemData>();

            if (!TryGetComponent(out MonsterStat stat)) return;

            foreach (var drop in Managers.Data.RollDrop(stat.DropItemId))
            {
                ItemData item = Managers.Data.CallItem(drop.itemId);

                if (item.IsNull() == true) continue;

                item.itemCount = drop.count;
                _lootItems.Add(item);
            }
        }

        public void Interact(GameObject interactor)
        {
            if (!_isDead) return;

            GenerateLootIfNeeded();

            var invenPopup = Managers.UI.ShowPopupUI<UI_InvenPopup>();
            if (invenPopup == null) return;

            string corpseName = Loc.Get("시체");

            var single = new LootContainer(corpseName, _searchDuration, _lootItems);
            invenPopup.OpenLoot(corpseName, null, new List<LootContainer> { single }, isCorpse: false);
            Managers.Game.IsInteract = true;
        }
    }
}