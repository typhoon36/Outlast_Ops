/*
 * 몬스터 상태 인터페이스
 */
public interface IMonsterState
{
    void Enter();
    void Tick();
    void Exit();
}