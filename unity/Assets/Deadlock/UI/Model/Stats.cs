using System;
using System.Collections.Generic;
using Deadlock.Core;

namespace Deadlock.UI
{
    /// <summary>Um atributo na loja. Ratio enche a barra; Score maior é melhor.</summary>
    public struct StatRow { public string Key, Text; public float Ratio, Score; }

    /// <summary>Atributos como o jogador os sente (src/ui/weaponStats.ts).</summary>
    public static class Stats
    {
        static StatRow Row(string key, string text, float ratio, float score) => new StatRow { Key = "stat." + key, Text = text, Ratio = Math.Max(0.03f, Math.Min(1f, ratio)), Score = score };
        static float Sqrt(float v) => (float)Math.Sqrt(v);
        static StatRow Mobility(float m) => Row("mobility", Num.Pct(m), (m - 0.6f) / 0.55f, m);

        public static List<StatRow> Weapon(WeaponVm d, ShopVm s)
        {
            if (d.Slash != null) return new List<StatRow>
            {
                Row("slash", Num.Fmt(d.Slash.Damage), d.Slash.Damage / 70, d.Slash.Damage),
                Row("chain", Num.Fmt(d.Slash.Chained), d.Slash.Chained / 70, d.Slash.Chained),
                Row("cuts", Num.Fmt(d.FireRate), d.FireRate / 220, d.FireRate),
                Row("slashReach", Num.Dec(d.Slash.Reach, 2) + " m", d.Slash.Reach / 2, d.Slash.Reach),
                Row("slashBack", Num.Fmt(d.Slash.Damage * d.Slash.Back), d.Slash.Damage * d.Slash.Back / 230, d.Slash.Damage * d.Slash.Back),
                Row("stab", Num.Fmt(d.Stab.Damage), d.Stab.Damage / 70, d.Stab.Damage),
                Row("stabBack", Num.Fmt(d.Stab.Damage * d.Stab.Back), d.Stab.Damage * d.Stab.Back / 230, d.Stab.Damage * d.Stab.Back),
                Mobility(d.Mobility),
            };
            float dmg = d.Damage * d.Pellets, rel = d.ReloadTime * s.ReloadMul * (d.PerShell ? d.Capacity : 1), res = (float)Math.Round(d.Reserve * s.ReserveMul), spread = d.Spread * d.AimSpread;
            return new List<StatRow>
            {
                Row("damage", d.Pellets > 1 ? Num.Fmt(d.Damage) + " × " + d.Pellets : Num.Fmt(d.Damage), dmg / 140, dmg),
                Row("rate", Num.Fmt(d.FireRate), d.FireRate / 1200, d.FireRate),
                Row("range", Num.Fmt(d.Range) + " m", Sqrt(d.Range / 90), d.Range),
                Row("accuracy", Num.Dec(Math.Max(0, 100 - spread * 30), 1) + "%", 1 - spread / 2.6f, -spread),
                Row("magazine", d.Capacity.ToString(), Sqrt(d.Capacity / 150f), d.Capacity),
                Row("reserve", Num.Fmt(res), res / 400, res),
                Row("reload", Num.Dec(rel, 1) + " s", 1 - rel / 6.5f, -rel),
                Mobility(d.Mobility),
            };
        }

        public static List<StatRow> Grenade(GrenadeVm g)
        {
            var max = Row("belt", g.Max.ToString(), g.Max / 2f, 0); var fuse = Row("fuse", Num.Dec(g.Fuse, 1) + " s", g.Fuse / 3, 0); var reach = Row("range", Num.Fmt(g.Radius) + " m", g.Radius / 24, 0);
            if (g.Id == GrenadeId.Smoke) return new List<StatRow> { Row("cloud", Num.Fmt(g.Radius) + " m", g.Radius / 8, 0), Row("lasts", Num.Fmt(g.Duration) + " s", g.Duration / 20, 0), Row("opens", Text.Get("stat.onStop"), 1, 0), max };
            if (g.Id == GrenadeId.Flash) return new List<StatRow> { Row("blinds", Text.Get("stat.upTo", Num.Dec(g.Duration, 1)), g.Duration / 5, 0), Row("stuns", Text.Get("stat.upTo", Num.Dec(g.Stun, 1)), g.Stun / 5, 0), reach, fuse, max };
            return new List<StatRow> { Row("near", Num.Fmt(g.DamageNear), 1, 0), Row("far", Num.Fmt(g.DamageFar), g.DamageNear > 0 ? g.DamageFar / g.DamageNear : 0, 0), reach, fuse, max };
        }

        /// <param name="g">Nulo é sem colete, para comparar.</param>
        public static List<StatRow> Gear(GearVm g, ShopVm s)
        {
            if (g != null && g.Id == GearId.Shield)
            {
                float up = g.Mobility * s.GuardSpeed;
                return new List<StatRow> { Row("frontShots", Text.Get("stat.allShots"), 1, 1), Row("frontBlast", Text.Get("stat.holds", Num.Pct(1 - s.GuardBlast)), 1 - s.GuardBlast, 1), Row("raise", Num.Dec(s.GuardTime, 2) + " s", 1 - s.GuardTime, 1), Mobility(g.Mobility), Row("mobilityUp", Num.Pct(up), (up - 0.3f) / 0.8f, up) };
            }
            float armor = s.StartArmor + (g?.Armor ?? 0), absorb = g?.Absorb ?? s.BareAbsorb; bool helmet = g != null && g.Helmet;
            return new List<StatRow> { Row("startArmor", Num.Fmt(armor), armor / 200, armor), Row("absorb", Num.Pct(absorb), absorb, absorb), Row("headshot", helmet ? Text.Get("stat.headNormal") : Text.Get("stat.headBonus", Num.Pct(s.HeadBonus - 1)), helmet ? 1 : 0.3f, helmet ? 1 : 0), Mobility(g?.Mobility ?? 1) };
        }
    }
}
