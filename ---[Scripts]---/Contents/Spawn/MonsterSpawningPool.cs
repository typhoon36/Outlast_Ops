using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/*
 * File :   MonsterSpawningPool.cs
 * Desc :   몬스터 생성
 */

public class MonsterSpawningPool : MonoBehaviour
{
    public GameObject _spawnMonsterNumber;

    [SerializeField] Vector3 _spawnPos;              // 스폰 위치

    [SerializeField] float _spawnRadius = 5f;      // 스폰 최대 거리

    [SerializeField] float _spawnDelayMin = 0.2f;
    [SerializeField] float _spawnDelayMax = 1.0f;

    [SerializeField] float _hordeDelayMin = 0.05f;
    [SerializeField] float _hordeDelayMax = 0.6f;

    [SerializeField] int _monsterCount = 0;      // 현재 몬스터 수

    [SerializeField] int _keepMonsterCount = 0;  // 최대 몬스터 수

    // NavMesh 상에서 유효한 스폰 위치를 찾기 위한 최대 시도 횟수.
    [SerializeField] int _maxAttempts = 20;

    int _oldCount = 0;      // 임시 변수 (에러 방지)

    // 몬스터가 죽은 뒤 이 시간(초)이 지나야 슬롯이 비워져 다시 스폰된다. 0이면 즉시 리필.
    [SerializeField] float _refillDelaySec = 0f;

    // 몬스터 수 증가/감소.
    public void AddMonsterCount(Transform parent, int value)
    {
        // 스포너 부모 체크
        if (transform != parent) return;

        // 감소(사망)는 리필 지연 후 반영한다.
        if (value < 0 && _refillDelaySec > 0f)
        {
            StartCoroutine(CoDelayedCountChange(value, _refillDelaySec));
            return;
        }

        this._monsterCount += value;
    }

    IEnumerator CoDelayedCountChange(int value, float delaySec)
    {
        yield return new WaitForSeconds(delaySec);
        this._monsterCount += value;
    }

    // 최대 몬스터 지정
    public void SetKeepMonsterCount(int count) => this._keepMonsterCount = count;

    void Start()
    {
        Managers.Game.OnSpawnEvent -= AddMonsterCount;
        Managers.Game.OnSpawnEvent += AddMonsterCount;
    }

    void Update()
    {
        // 최대 몬스터 수 만큼 생성
        while ((_oldCount + _monsterCount) < _keepMonsterCount)
            StartCoroutine(ReserveSpawn(_spawnDelayMin, _spawnDelayMax));
    }

    void OnDestroy()
    {
        // 씬 전환/스포너 파괴 시 이벤트 구독 해제. 
        if (Managers.Game.IsNull() == false) Managers.Game.OnSpawnEvent -= AddMonsterCount;
    }

    // 호드: 유지 수(_keepMonsterCount)와 별개로 count마리를 짧은 간격으로 추가 스폰.
    // 호출 예: pool.SpawnHorde(20);  (경보기/이벤트/타이머 등에서)
    public void SpawnHorde(int count)
    {
        for (int i = 0; i < count; i++)
        {
            StartCoroutine(ReserveSpawn(_hordeDelayMin, _hordeDelayMax));
        }
    }

    // 몬스터 스폰 설정
    IEnumerator ReserveSpawn(float delayMin, float delayMax)
    {
        _oldCount++;

        yield return new WaitForSeconds(Random.Range(delayMin, delayMax));

        // 몬스터 생성
        GameObject prefab = PickMonsterPrefab();
        if (prefab == null)
        {
            Debug.LogWarning($"[SpawningPool] {name} : 스폰할 몬스터 프리팹이 지정되지 않았습니다.");
            _oldCount--;
            yield break;
        }

        GameObject obj = Managers.Game.Spawn(Define.WorldObject.Monster, prefab, transform);
        NavMeshAgent nav = obj.GetOrAddComponent<NavMeshAgent>();

        Vector3 randPos = _spawnPos;
        bool foundValidPos = false;

        // 시도마다 새로 할당하지 않고 재사용
        NavMeshPath path = new NavMeshPath();

        // 소환 가능한 위치를 찾을 때까지 루프 (기존 while(true) -> 시도 횟수 제한으로 변경)
        for (int attempt = 0; attempt < _maxAttempts; attempt++)
        {
            Vector3 randDir = Random.insideUnitSphere * _spawnRadius;
            randDir.y = 0;
            Vector3 candidate = _spawnPos + randDir;

            if (nav.CalculatePath(candidate, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                randPos = candidate;
                foundValidPos = true;
                break;
            }
        }

        // 시도 횟수를 다 채우도록 유효한 위치를 못 찾은 경우, 원래 스폰 기준점(_spawnPos)으로
        // 폴백한다. 프리즈보다는 다소 부자연스러운 위치에 스폰되는 편이 낫다.
        if (!foundValidPos)
            Debug.LogWarning
                ($"[SpawningPool] {name} : {_maxAttempts}회 시도했지만 유효한 NavMesh 위치를 찾지 못해 _spawnPos로 폴백합니다.");

        obj.transform.position = randPos;

        // 위치 설정
        nav.nextPosition = randPos;

        // 순찰 앵커(spawnPos) 기록.
        if (obj.TryGetComponent(out Scripts.Contents.Controllers.Monster.MonsterController controller))
            controller.spawnPos = randPos;

        // while의 에러 예방 목적인 변수이므로 코루틴이 끝날땐 --를 해준다.
        _oldCount--;
    }

    // 스폰에 사용할 프리팹.
    GameObject PickMonsterPrefab() { return _spawnMonsterNumber; }


    // ---- 봇 스폰 밀도 조절 ----
    // 레이드 경과 시간에 따라 목표 동시 생존 몬스터 수(_keepMonsterCount)를 startCount에서
    // endCount까지 durationSec에 걸쳐 단계적으로 올린다. 
    // 호출 예: spawningPool.RampDensityOverTime(startCount: 2, endCount: 8, durationSec: 300f, stepIntervalSec: 30f);
    public void RampDensityOverTime(int startCount, int endCount, float durationSec, float stepIntervalSec = 30f)
    {
        StopCoroutine(nameof(DensityRampCoroutine));
        StartCoroutine(nameof(DensityRampCoroutine), new Vector4(startCount, endCount, durationSec, stepIntervalSec));
    }

    // 몬스터 수를 단계적으로 증가
    IEnumerator DensityRampCoroutine(Vector4 args)
    {
        int startCount = (int)args.x;
        int endCount = (int)args.y;
        float durationSec = args.z;
        float stepIntervalSec = Mathf.Max(1f, args.w);

        SetKeepMonsterCount(startCount);

        float elapsed = 0f;
        while (elapsed < durationSec)
        {
            yield return new WaitForSeconds(stepIntervalSec);
            elapsed += stepIntervalSec;

            float t = Mathf.Clamp01(elapsed / durationSec);
            int nextCount = Mathf.RoundToInt(Mathf.Lerp(startCount, endCount, t));
            SetKeepMonsterCount(nextCount);
        }

        SetKeepMonsterCount(endCount);
    }
}