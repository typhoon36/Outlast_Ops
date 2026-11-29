using UnityEngine;
using System.Collections.Generic;

/*
 * 총소리/발소리 등 "이번 프레임에 난 소음"을 임시 저장. 
 */
public static class NoiseAlertSystem
{
    // 소음 이벤트 구조체
    struct NoiseEvent
    {
        public Vector3 position;
        public float radius;
        public float expireTime;
    }

    // 소음 이벤트 리스트
    static readonly List<NoiseEvent> _events = new List<NoiseEvent>();
    static int _lastClearFrame = -1;
    static readonly int BlockMask = LayerMask.GetMask("Block");

    // 소음 이벤트를 발생시키는 메서드
    // 소음이 유지되는 시간(초).
    // 몬스터는 0.15초마다 한 번만 인지하므로 한 프레임만 유지하면 거의 못 듣는다.
    const float EventLifetimeSec = 0.4f;

    // 들은 위치 오차(m). 가까울수록 정확하고 멀수록 부정확하다.
    const float PositionErrorNearM = 0.5f;
    const float PositionErrorFarM = 4f;


    public static void Emit(Vector3 position, float radius) =>
        _events.Add(new NoiseEvent { position = position, radius = radius, expireTime = Time.time + EventLifetimeSec });

    public static void ClearFrame()
    {
        if (_lastClearFrame == Time.frameCount) return;


        _lastClearFrame = Time.frameCount;

        // 프레임이 아니라 시간 기준으로 만료
        // 프레임 기준이면 부정확함
        _events.RemoveAll(e => e.expireTime <= Time.time);
    }

    public static bool TryGetNearest(Vector3 from, out Vector3 pos)
    {
        pos = Vector3.zero;
        float best = float.MaxValue;
        bool found = false;

        foreach (var events in _events)
        {
            if (events.expireTime <= Time.time) continue;

            float dir = Vector3.Distance(from, events.position);

            // 벽 통과 시 소음 감쇄 연산 (Obstacle Occlusion)
            float effectiveRadius = events.radius;
            Vector3 toNoise = (events.position - from);

            if (toNoise.sqrMagnitude > 0.001f)
            {
                // 소리 발원지와 대상 사이에 벽이 있으면 전파 반경 50% 감쇄
                if (Physics.Raycast(from, toNoise.normalized, out RaycastHit hit, dir, BlockMask))
                {
                    effectiveRadius *= 0.5f;
                }
            }

            if (dir <= effectiveRadius && dir < best)
            {
                best = dir;
                float errM = Mathf.Lerp(PositionErrorNearM, PositionErrorFarM, Mathf.Clamp01(dir / Mathf.Max(effectiveRadius, 0.01f)));
                Vector2 err = Random.insideUnitCircle * errM;
                pos = events.position + new Vector3(err.x, 0f, err.y);
                found = true;
            }
        }
        return found;
    }
}