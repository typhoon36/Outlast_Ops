

/*
 * 몬스터 행동 클래스
 * - 몬스터의 특정 행동을 정의하고 실행
 * - 각 행동은 몬스터의 상태와 환경에 따라 다르게 동작할 수 있음
 * - 행동의 실행은 몬스터의 컨텍스트를 기반으로 이루어짐
 */
public abstract class MonsterAction
{
    protected readonly MonsterContext Context;

    protected MonsterAction
        (MonsterContext context)
    {
        Context = context;
    }

    public abstract void Execute();
}