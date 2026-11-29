using UnityEngine;
using Random = UnityEngine.Random;

/*
 * 몬스터 보이스(발견음,피격음 등)
 */
public sealed class MonsterVoice
{
    readonly string _voicePrefix;
    readonly AudioSource _source;

    float _nextIdleMumbleTime;
    float _nextSpottedTime;
    float _nextHitTime;

    const float SpottedCooldownSec = 6f;
    const float HitCooldownSec = 0.4f; // 자동사격 시 피격음 도배 방지

    public MonsterVoice(string voicePrefix, AudioSource source)
    {
        _voicePrefix = voicePrefix;
        _source = source;
        ScheduleNextMumble();
    }

    /// <summary>
    /// 발견했을때 호출
    /// </summary>
    public void OnSpotted()
    {
        if (Time.time < _nextSpottedTime) return;
        _nextSpottedTime = Time.time + SpottedCooldownSec;
        Play($"Spotted{Random.Range(1, 4)}");
    }

    public void OnLostTarget() => Play($"Search{Random.Range(1, 3)}");

    public void OnHitTaken()
    {
        if (Time.time < _nextHitTime) return;
        _nextHitTime = Time.time + HitCooldownSec;
        Play($"Hit{Random.Range(1, 4)}");
    }

    public void OnAttack() => Play($"Attack{Random.Range(1, 3)}");
    public void OnDeath() => Play($"Death{Random.Range(1, 3)}");

    /// <summary>
    /// Patrol/Idle Tick에서 매프레임 호출
    /// </summary>
    public void TickAmbient()
    {
        if (Time.time < _nextIdleMumbleTime) return;
        Play($"Idle{Random.Range(1, 4)}");
        ScheduleNextMumble();
    }

    void Play(string suffix) => Managers.Sound.PlayAt(_source, $"{_voicePrefix}{suffix}");
    void ScheduleNextMumble() => _nextIdleMumbleTime = Time.time + Random.Range(8f, 20f);
}