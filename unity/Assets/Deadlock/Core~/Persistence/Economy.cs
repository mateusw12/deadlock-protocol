using System;

namespace Deadlock.Core
{
    /// <summary>Com Ok, Save é o novo progresso; sem, Reason diz por que não.</summary>
    public sealed class ShopResult
    {
        public readonly bool Ok; public readonly SaveData Save; public readonly string Reason;
        private ShopResult(bool ok, SaveData save, string reason) { Ok = ok; Save = save; Reason = reason; }
        internal static ShopResult Done(SaveData s) => new ShopResult(true, s, null);
        internal static ShopResult Fail(string reason) => new ShopResult(false, null, reason);
    }

    public sealed class LevelOutcome
    {
        public int Level, Objectives, Bounty, LevelReward; public float Time, Accuracy;
        /// <summary>Granadas gastas na fase; nulo é nenhuma.</summary>
        public GrenadeCounts Grenades;
    }
    public sealed class RewardBreakdown { public int Objectives, Bounty, Completion, Total; public bool FirstTime; }

    /// <summary>Loja e prêmios da campanha. Nada altera o SaveData recebido. Os "Blocker" devolvem nulo quando pode comprar.</summary>
    public static class EconomyRules
    {
        private static ShopResult Fail(string reason) => ShopResult.Fail(reason);

        /// <summary>Arma principal e escudo disputam a mesma mão.</summary>
        private static SaveData Hold(SaveData s, WeaponId id)
        {
            var c = s.Clone();
            var slot = Weapons.Get(id).Slot;
            c[slot] = id;
            if (slot == WeaponSlot.Primary) c.Shield = false;
            return c;
        }

        /// <summary>Fase e saldo, comuns a tudo o que se vende.</summary>
        private static string Blocker(SaveData s, int requiresLevel, int cost)
        {
            if (s.Completed < requiresLevel) return $"Conclua a fase {requiresLevel}";
            return s.Credits < cost ? $"Faltam {cost - s.Credits} créditos" : null;
        }

        public static string WeaponBlocker(SaveData s, WeaponId id)
        {
            var w = Weapons.Get(id);
            return s.Weapons.Contains(id) ? "Você já tem este equipamento" : Blocker(s, w.RequiresLevel, w.Cost);
        }

        public static ShopResult BuyWeapon(SaveData s, WeaponId id)
        {
            string no = WeaponBlocker(s, id);
            if (no != null) return Fail(no);
            var c = Hold(s, id);
            c.Credits -= Weapons.Get(id).Cost;
            c.Weapons.Add(id);
            return ShopResult.Done(c);
        }

        public static ShopResult EquipWeapon(SaveData s, WeaponId id) => s.Weapons.Contains(id) ? ShopResult.Done(Hold(s, id)) : Fail("Compre antes de equipar");

        public static string GearBlocker(SaveData s, GearId id)
        {
            var g = Gears.Get(id);
            return s.Gear.Contains(id) ? "Você já tem este equipamento" : Blocker(s, g.RequiresLevel, g.Cost);
        }

        public static ShopResult BuyGear(SaveData s, GearId id)
        {
            string no = GearBlocker(s, id);
            if (no != null) return Fail(no);
            var c = s.Clone();
            c.Credits -= Gears.Get(id).Cost;
            c.Gear.Add(id);
            return Wear(c, id, true);
        }

        /// <summary>Veste ou tira. Só um colete por vez; o escudo manda a arma principal para a base.</summary>
        public static ShopResult Wear(SaveData s, GearId id, bool on)
        {
            if (!s.Gear.Contains(id)) return Fail("Compre antes de equipar");
            var c = s.Clone();
            if (id == GearId.Shield) { c.Shield = on; if (on) c.Primary = WeaponId.None; }
            else if (on) c.Vest = id;
            else if (c.Vest == id) c.Vest = GearId.None;
            return ShopResult.Done(c);
        }

        public static string GrenadeBlocker(SaveData s, GrenadeId id)
        {
            var g = Grenades.Get(id);
            if (s.Grenades[id] >= g.Max) return g.Max > 1 ? $"Cabem só {g.Max} no cinto" : "Cabe só uma no cinto";
            return Blocker(s, g.RequiresLevel, g.Cost);
        }

        public static ShopResult BuyGrenade(SaveData s, GrenadeId id)
        {
            string no = GrenadeBlocker(s, id);
            if (no != null) return Fail(no);
            var c = s.Clone();
            c.Credits -= Grenades.Get(id).Cost;
            c.Grenades[id]++;
            return ShopResult.Done(c);
        }

        /// <summary>Preço do próximo nível, ou nulo no máximo.</summary>
        public static int? NextUpgradeCost(SaveData s, UpgradeId id) { var costs = Upgrades.Get(id).Costs; int lv = s.Upgrades[id]; return lv < costs.Length ? costs[lv] : (int?)null; }

        public static string UpgradeBlocker(SaveData s, UpgradeId id)
        {
            var u = Upgrades.Get(id);
            var cost = NextUpgradeCost(s, id);
            if (cost == null) return "Nível máximo";
            if (u.Requires != UpgradeId.None && s.Upgrades[u.Requires] < u.RequiresLevel) return $"Exige {Upgrades.Get(u.Requires).Name} nível {u.RequiresLevel}";
            return Blocker(s, 0, cost.Value);
        }

        public static ShopResult BuyUpgrade(SaveData s, UpgradeId id)
        {
            string no = UpgradeBlocker(s, id);
            if (no != null) return Fail(no);
            var c = s.Clone();
            c.Credits -= NextUpgradeCost(s, id).Value;
            c.Upgrades[id]++;
            return ShopResult.Done(c);
        }

        /// <summary>Repetir uma fase concluída rende metade.</summary>
        public static RewardBreakdown RewardFor(SaveData s, LevelOutcome o)
        {
            bool first = o.Level >= s.Completed;
            int Pay(int v) => first ? v : (int)Math.Floor(v * 0.5 + 0.5);
            var r = new RewardBreakdown { Objectives = Pay(o.Objectives), Bounty = Pay(o.Bounty), Completion = Pay(o.LevelReward), FirstTime = first };
            r.Total = r.Objectives + r.Bounty + r.Completion;
            return r;
        }

        /// <summary>Só a fase concluída gasta as granadas: quem cai ou desiste volta com as que tinha, como acontece com os créditos.</summary>
        public static SaveData CompleteLevel(SaveData s, LevelOutcome o, int levelCount)
        {
            if (o.Level > s.Completed) return s;
            var c = s.Clone();
            c.Credits += RewardFor(s, o).Total;
            if (o.Grenades != null) foreach (var g in Grenades.All) c.Grenades[g.Id] = Math.Max(0, s.Grenades[g.Id] - o.Grenades[g.Id]);
            c.Completed = Math.Min(levelCount, Math.Max(s.Completed, o.Level + 1));
            bool had = s.Records.TryGetValue(o.Level, out var old);
            c.Records[o.Level] = new LevelRecord { BestTime = had ? Math.Min(old.BestTime, o.Time) : o.Time, BestAccuracy = had ? Math.Max(old.BestAccuracy, o.Accuracy) : Math.Max(0, o.Accuracy) };
            return c;
        }

        public static bool IsUnlocked(SaveData s, int level) => level <= s.Completed;
    }
}
