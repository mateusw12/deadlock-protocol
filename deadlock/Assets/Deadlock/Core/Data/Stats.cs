namespace Deadlock.Core
{
    public sealed class PlayerStats
    {
        public float MaxHealth, StartArmor, SpeedMul, ReserveMul, ReloadMul, RecoilMul;
        public PlayerStats Clone() => (PlayerStats)MemberwiseClone();
    }

    public static class StatsRules
    {
        public static PlayerStats ComputeStats() => new PlayerStats { MaxHealth = 100, StartArmor = 50, SpeedMul = 1, ReserveMul = 1, ReloadMul = 1, RecoilMul = 1 };
    }
}
