using UnityEngine;

/* 
 * 몬스터 감지 시스템
 * - 몬스터가 주변 환경을 스캔하여 플레이어를 감지
 * - 감지된 타겟은 메모리에 저장되어 행동 결정에 사용됨
 */
public sealed class MonsterPerception
{
     readonly MonsterContext _context;

    public Transform VisibleTarget { get;  set; }

    public bool HasVisibleTarget => VisibleTarget != null;

    public MonsterPerception(MonsterContext context)
    {
        _context = context;
    }

    public void Tick()
    {
        VisibleTarget = ScanTarget();
    }

     Transform ScanTarget()
    {
        return null;
    }
}