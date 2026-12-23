using System;

namespace Deadlock.Core
{
    public sealed class PlayerStats
    {
        public float MaxHealth, StartArmor, SpeedMul, ReserveMul, ReloadMul, RecoilMul;
        public PlayerStats Clone() => (PlayerStats)MemberwiseClone();
    }

    public static class StatsRules
    {
        /// <summary>Valor do atributo num nível. Sempre calculado do zero a partir da base, então um bônus nunca se acumula duas vezes.</summary>
        public static float UpgradeValue(UpgradeId id, int level)
        {
            var u = Upgrades.Get(id);
            return u.Base + u.PerLevel * Math.Max(0, Math.Min(level, u.Costs.Length));
        }

        public static PlayerStats ComputeStats(UpgradeLevels levels = null)
        {
            float V(UpgradeId id) => UpgradeValue(id, levels == null ? 0 : levels[id]);
            return new PlayerStats
            {
                MaxHealth = V(UpgradeId.Vitality), StartArmor = V(UpgradeId.Armor), SpeedMul = V(UpgradeId.Mobility),
                ReserveMul = V(UpgradeId.Reserve), ReloadMul = V(UpgradeId.Reload), RecoilMul = V(UpgradeId.Stability),
            };
        }
    }
}
