using System;

namespace Deadlock.Core
{
    /// <summary>Alvo do sistema de dano comum a jogador e inimigos.</summary>
    public interface IVitals { float Health { get; set; } float Armor { get; set; } }

    public readonly struct DamageResult
    {
        public readonly float Dealt, Absorbed; public readonly bool Killed;
        public DamageResult(float dealt, float absorbed, bool killed) { Dealt = dealt; Absorbed = absorbed; Killed = killed; }
    }

    public static class DamageRules
    {
        /// <summary>Parte do dano que a proteção absorve enquanto existir.</summary>
        public const float ArmorAbsorb = 0.6f;

        public static float DamageAtDistance(WeaponDef w, float dist)
        {
            if (dist <= w.Range) return w.Damage;
            if (dist >= w.RangeMax) return w.MinDamage;
            float t = (dist - w.Range) / (w.RangeMax - w.Range);
            return w.Damage + (w.MinDamage - w.Damage) * t;
        }

        public static DamageResult ApplyDamage(IVitals v, float amount, float absorb = ArmorAbsorb)
        {
            if (v.Health <= 0 || !(amount > 0)) return default;
            float absorbed = Math.Min(v.Armor, amount * absorb);
            float dealt = Math.Min(v.Health, amount - absorbed);
            v.Armor = Math.Max(0, v.Armor - absorbed);
            float health = Math.Max(0, v.Health - dealt);
            v.Health = health < 0.01f ? 0 : health;
            return new DamageResult(dealt, absorbed, v.Health == 0);
        }
    }
}
