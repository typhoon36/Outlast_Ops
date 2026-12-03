using KINEMATION.ProceduralRecoilAnimationSystem.Runtime;

namespace Scripts.Contents.Controllers.Player.Weapon.FireStrategies
{
    /* 
     * File : FireModeStrategy.cs
     * Desc : 발사 모드 전략(Strategy 패턴).
     * 단발/점사/연사별로 연속 발사 여부를 판단하는 IFireModeStrategy 구현체들과,
     * FireMode 값으로 전략을 골라주는 FireModeStrategyFactory를 모아둔다.
     */
    public interface IFireModeStrategy
    {
        /// <summary>
        /// 한 발 발사 직후 호출된다. 다음 발을 자동으로 이어서 쏠지 여부를 반환한다.
        /// burstsLeft는 버스트 모드에서만 의미 있으며, 필요 시 여기서 감소시킨다.
        /// </summary>
        bool ShouldContinueAutoFire(bool hasChamberedRound, ref int burstsLeft);
    }

    /// 단발: 한 발 쏘면 무조건 멈춘다. 트리거를 다시 당겨야 다음 발이 나간다.
    public sealed class SemiFireStrategy : IFireModeStrategy
    {
        public static readonly SemiFireStrategy Instance = new SemiFireStrategy();
        private SemiFireStrategy() { }

        public bool ShouldContinueAutoFire(bool hasChamberedRound, ref int burstsLeft) => false;
    }

    /// 점사: 남은 버스트 탄수가 있고 약실에 탄이 있으면 계속, 다 쏘면 멈춘다.
    public sealed class BurstFireStrategy : IFireModeStrategy
    {
        public static readonly BurstFireStrategy Instance = new BurstFireStrategy();
        private BurstFireStrategy() { }

        public bool ShouldContinueAutoFire(bool hasChamberedRound, ref int burstsLeft)
        {
            if (!hasChamberedRound || burstsLeft == 0) return false;
            burstsLeft--;
            return true;
        }
    }

    /// 완전자동: 약실에 탄이 남아있는 한 계속 쏜다.
    public sealed class AutoFireStrategy : IFireModeStrategy
    {
        public static readonly AutoFireStrategy Instance = new AutoFireStrategy();
        private AutoFireStrategy() { }

        public bool ShouldContinueAutoFire(bool hasChamberedRound, ref int burstsLeft) => hasChamberedRound;
    }

    public static class FireModeStrategyFactory
    {
        public static IFireModeStrategy Get(FireMode mode)
        {
            switch (mode)
            {
                case FireMode.Burst: return BurstFireStrategy.Instance;
                case FireMode.Auto: return AutoFireStrategy.Instance;
                case FireMode.Semi:
                default: return SemiFireStrategy.Instance;
            }
        }
    }
}
