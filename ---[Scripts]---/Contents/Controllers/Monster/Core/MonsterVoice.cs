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

    // 플레이어와 이 거리(m)보다 멀면 재생하지 않는다. (다수 좀비가 동시에 떠드는 소음 방지)
    const float AmbientRange = 10f;   // 평상시 웅얼거림
    const float CombatRange = 18f;    // 발견/공격/피격/사망
    // 모든 좀비가 공유하는 최소 간격. 웅얼거림/피격/공격 음성이 겹쳐 도배되는 것을 막는다.
    const float GlobalMinIntervalSec = 0.8f; // 으어어 소리가 겹치지 않도록 넉넉히
    static float s_nextAnyVoiceTime;
    const float OwnVoiceBusySec = 1.5f; // 한 좀비가 한 번 소리 내고 다음 소리까지 최소 간격
    float _ownBusyUntil;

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
        Play($"Spotted{Random.Range(1, 4)}", CombatRange, throttle: true);
    }

    public void OnLostTarget() => Play($"Search{Random.Range(1, 3)}", AmbientRange, throttle: true);

    public void OnHitTaken()
    {
        if (Time.time < _nextHitTime) return;
        _nextHitTime = Time.time + HitCooldownSec;
        Play($"Hit{Random.Range(1, 4)}", CombatRange, throttle: true);
    }

    public void OnAttack() => Play($"Attack{Random.Range(1, 3)}", CombatRange, throttle: true);
    public void OnDeath() => Play($"Death{Random.Range(1, 3)}", CombatRange, throttle: false, interrupt: true);

    /// <summary>
    /// Patrol/Idle Tick에서 매프레임 호출
    /// </summary>
    public void TickAmbient()
    {
        if (Time.time < _nextIdleMumbleTime) return;
        Play($"Idle{Random.Range(1, 4)}", AmbientRange, throttle: true);
        ScheduleNextMumble();
    }

    void Play(string suffix, float range, bool throttle, bool interrupt = false)
    {
        if (_source == null) return;

        Camera cam = Camera.main;
        if (cam != null && (cam.transform.position - _source.transform.position).sqrMagnitude > range * range) return;

        // 이 좀비가 방금 음성을 냈으면 겹치지 않게 건너뛴다. (사망음만 기존 소리를 끊고 재생)
        // 발소리도 같은 AudioSource를 쓸 수 있어 isPlaying 대신 시간으로 판단한다.
        if (Time.time < _ownBusyUntil)
        {
            if (!interrupt) return;
            _source.Stop();
        }
        _ownBusyUntil = Time.time + OwnVoiceBusySec;

        if (throttle)
        {
            if (Time.time < s_nextAnyVoiceTime) return;
            s_nextAnyVoiceTime = Time.time + GlobalMinIntervalSec;
        }

        Managers.Sound.PlayAt(_source, $"{_voicePrefix}{suffix}");
    }
    void ScheduleNextMumble() => _nextIdleMumbleTime = Time.time + Random.Range(8f, 20f);
}