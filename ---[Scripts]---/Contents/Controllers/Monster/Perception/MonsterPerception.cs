using Scripts.Contents.Controllers.Monster;
using UnityEngine;

/* 
 * 감지 시스템
 * 시야(거리/각도/벽) + 근접 감각(등 뒤여도 가까우면 인지) + 소음
 */
public sealed class MonsterPerception
{
    readonly MonsterContext _context;

    const float DefaultViewDistance = 15f;
    const float DefaultViewAngle = 100f;
    const float DefaultEyeHeight = 1.6f;
    const float SenseRadius = 3f; // 이 거리 안은 시야각 무시 (시야 차단 레이어만 검사)

    float ViewDistance => _stat != null ? _stat.ViewDistance : DefaultViewDistance;
    float ViewAngle => _stat != null ? _stat.ViewAngle : DefaultViewAngle;
    float EyeHeight => _stat != null ? _stat.EyeHeight : DefaultEyeHeight;

    static readonly int BlockMask = 1 << (int)Define.Layer.Block;

    Transform _player;
    readonly MonsterStat _stat;

    public Transform VisibleTarget { get; set; }
    public Vector3? HeardNoisePosition { get; set; }
    public bool HasVisibleTarget => VisibleTarget != null;

    public MonsterPerception(MonsterContext context)
    {
        _context = context;
        context.Monster.TryGetComponent(out _stat);
    }

    public void Tick()
    {
        VisibleTarget = ScanPlayer();

        HeardNoisePosition = null;
        if (VisibleTarget == null && NoiseAlertSystem.TryGetNearest(_context.Transform.position, out var pos))
            HeardNoisePosition = pos;
    }

    public bool HasLineOfSight(Vector3 targetPosition)
    {
        Vector3 eye = _context.Transform.position + Vector3.up * EyeHeight;
        return !Physics.Linecast(eye, targetPosition, BlockMask);
    }

    /// <summary>
    /// 플레이어 스캔
    /// </summary>
    Transform ScanPlayer()
    {
        if (_player == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go == null) return null;
            _player = go.transform;
        }

        Vector3 eye = _context.Transform.position + Vector3.up * EyeHeight;
        Vector3 toPlayer = _player.position - eye;
        float dist = toPlayer.magnitude;

        if (dist > ViewDistance) return null;

        if (dist > SenseRadius && Vector3.Angle(_context.Transform.forward, toPlayer) > ViewAngle * 0.5f)
            return null;

        if (Physics.Linecast(eye, _player.position, BlockMask)) return null;

        return _player;
    }
}