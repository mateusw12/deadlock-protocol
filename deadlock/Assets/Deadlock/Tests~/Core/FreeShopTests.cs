using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/freeShop.test.ts
    public class FreeShopTests
    {
        /// <summary>Partida livre com os bots parados.</summary>
        private sealed class Play
        {
            public readonly Simulation Sim;
            public readonly PlayerInput Input = new PlayerInput();
            public readonly List<SimEvent> Events = new List<SimEvent>();
            public Play(Action<Loadout> gear = null, bool friendlyFire = false)
            {
                var kit = new Loadout { Primary = WeaponId.Smg };
                gear?.Invoke(kit);
                Sim = new Simulation(MatchConfigRules.FreeLevel(Levels.Get(0), BotSkill.Normal), kit, 9, new MatchConfig { PerTeam = 3, FriendlyFire = friendlyFire });
                foreach (var e in Sim.Enemies) e.Frozen = true;
            }
            public FreeShop Shop => Sim.Humans[0].Shop;
            public Player Me => Sim.Player;
            public void Run(double seconds = 0.1) { for (int i = 0; i < (int)Math.Round(seconds * 60); i++) { Sim.Step(Input); Events.AddRange(Sim.Drain()); } }
            /// <summary>Compra pela mesma porta da tela.</summary>
            public bool Buy(string id) { bool ok = Shop.Purchase(id); Run(); return ok; }
            public Refusal Refused(string id) => Shop.Offers.First(o => o.Id == id).Refused;
            public void Kill(int team)
            {
                var e = Sim.Enemies.First(q => q.Alive && q.Team == team);
                e.Safe = false;
                Sim.HurtEnemy(e.Id, 9999, false, e.Pos, new Vec3(0, 0, 1), false, new Author(Sim.Humans[0].Me, WeaponId.Smg));
                Run();
            }
            public void Fall(ITargetView by = null)
            {
                by ??= Sim.Enemies.First(q => q.Alive && q.Team == 1);
                var h = Sim.Humans[0];
                h.Me.Safe = false;
                typeof(Simulation).GetMethod("HurtPlayer", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(Sim, new object[] { h, 9999f, by.Pos, null, new Vec3(0, 0, 1), new Author(by, WeaponId.Smg), 0f, null, false, false });
                Run();
            }
        }

        private static float Base => StatsRules.ComputeStats().StartArmor;
        private static (int, int, int) Belt(Player p) => (p.Belt.Count.Frag, p.Belt.Count.Smoke, p.Belt.Count.Flash);

        [Test]
        public void ComecaNoValorInicialRendeEDesconta()
        {
            var p = new Play(friendlyFire: true);
            Assert.That(p.Shop.Money, Is.EqualTo(BombRules.StartMoney));
            p.Kill(1);
            Assert.That(p.Shop.Money, Is.EqualTo(BombRules.StartMoney + BombRules.KillPrize));
            p.Kill(0);
            Assert.That(p.Shop.Money, Is.EqualTo(BombRules.StartMoney + BombRules.KillPrize - BombRules.AllyFine));
        }

        [Test]
        public void FicaEntreZeroEOTetoECairSozinhoNaoCusta()
        {
            var p = new Play();
            p.Fall(p.Sim.Humans[0].Me);
            Assert.That(p.Me.Alive, Is.False);
            Assert.That(p.Shop.Money, Is.EqualTo(BombRules.StartMoney));
            for (int i = 0; i < 40; i++) p.Shop.Kill(false);
            Assert.That(p.Shop.Money, Is.EqualTo(BombRules.MaxMoney));
            for (int i = 0; i < 40; i++) p.Shop.Kill(true);
            Assert.That(p.Shop.Money, Is.EqualTo(0));
        }

        [Test]
        public void CenarioSemModoNaoTemLoja() => Assert.That(new Simulation(Levels.Get(0), new Loadout { Primary = WeaponId.Smg }, 1).Humans[0].Shop, Is.Null);

        [Test]
        public void AArmaVemParaAMaoCarregadaEODinheiroSaiUmaVez()
        {
            var p = new Play();
            p.Shop.Money = 5000;
            Assert.That(p.Buy("carbine"), Is.True);
            p.Run(0.5);
            Assert.That(p.Me.Weapon.Def.Id, Is.EqualTo(WeaponId.Carbine));
            Assert.That(p.Me.Weapon.Ammo, Is.EqualTo(p.Me.Weapon.Capacity));
            Assert.That(p.Shop.Money, Is.EqualTo(5000 - Weapons.Get(WeaponId.Carbine).Cost));
            Assert.That(p.Events.OfType<WeaponSwitch>().Count(), Is.EqualTo(1));
            Assert.That(p.Refused("carbine"), Is.EqualTo(Refusal.Owned));
        }

        [Test]
        public void SemDinheiroNaoVendeEOKitNaoEstaAVenda()
        {
            var p = new Play();
            Assert.That(p.Refused("minigun"), Is.EqualTo(Refusal.Money));
            Assert.That(p.Buy("minigun"), Is.False);
            Assert.That(p.Shop.Money, Is.EqualTo(BombRules.StartMoney));
            Assert.That(FreeShopRules.Stock.Any(o => o.Id == BombRules.Kit), Is.False);
        }

        [Test]
        public void ColeteGastoVoltaAVenda()
        {
            var p = new Play();
            p.Shop.Money = 9000;
            p.Buy("military");
            Assert.That(p.Me.Armor, Is.EqualTo(Base + Gears.Get(GearId.Military).Armor));
            Assert.That((p.Refused("military"), p.Refused("vest")), Is.EqualTo((Refusal.Owned, Refusal.Owned)));
            p.Me.Armor = 10;
            Assert.That(p.Buy("military"), Is.True);
            Assert.That(p.Me.Armor, Is.EqualTo(Base + Gears.Get(GearId.Military).Armor));
        }

        [Test]
        public void QuemLevaEscudoNaoCompraArmaGrande()
        {
            var p = new Play(k => { k.Primary = WeaponId.None; k.Shield = true; });
            p.Shop.Money = 9000;
            Assert.That(p.Refused("carbine"), Is.EqualTo(Refusal.Shield));
            Assert.That(p.Buy("revolver"), Is.True);
            Assert.That(p.Me.Weapon.Def.Id, Is.EqualTo(WeaponId.Revolver));
        }

        [Test]
        public void CompraFeitaNoChaoValeNaVolta()
        {
            var p = new Play(k => k.Grenades = new GrenadeCounts { Frag = 1 });
            p.Shop.Money = 9000;
            p.Buy("vest");
            p.Fall();
            Assert.That((p.Buy("carbine"), p.Buy("smoke")), Is.EqualTo((true, true)));
            p.Run(4.2);
            Assert.That(p.Me.Alive, Is.True);
            Assert.That(p.Me.Weapon.Def.Id, Is.EqualTo(WeaponId.Carbine));
            Assert.That(p.Me.Armor, Is.EqualTo(Base + Gears.Get(GearId.Vest).Armor));
            Assert.That(Belt(p.Me), Is.EqualTo((1, 1, 0)));
            // Só a granada do começo se repõe sozinha.
            p.Me.Belt.Set(new GrenadeCounts());
            p.Fall();
            p.Run(4.2);
            Assert.That(Belt(p.Me), Is.EqualTo((1, 0, 0)));
        }

        // ------------------------------------------------ bots
        private static string Bag(WeaponId wish, int money, params string[] items) => string.Join(" ", RosterRules.Shopping(wish, money, items).Select(p => p.Id));

        [TestCase(WeaponId.Carbine, 1799, "smg", "")]
        [TestCase(WeaponId.Carbine, 1800, "smg", "carbine")]
        [TestCase(WeaponId.Carbine, 650, "smg carbine", "vest")]
        [TestCase(WeaponId.Carbine, 2450, "smg", "carbine vest")]
        [TestCase(WeaponId.Carbine, 3900, "smg", "carbine military")]
        [TestCase(WeaponId.Carbine, 9000, "smg vest carbine military", "")]
        [TestCase(WeaponId.Smg, 800, "smg", "vest")]
        [TestCase(WeaponId.Smg, 2100, "smg vest", "military")]
        // Quem quer arma pouco mais cara que o fuzil junta para ela; quem quer uma bem mais cara passa pelo fuzil.
        [TestCase(WeaponId.Marksman, 2500, "smg", "")]
        [TestCase(WeaponId.Lmg, 1800, "smg", "carbine")]
        [TestCase(WeaponId.Lmg, 3500, "smg vest carbine", "")]
        [TestCase(WeaponId.Lmg, 3600, "smg vest carbine", "lmg")]
        public void OBotCompraAArmaDeleEDepoisOColeteMelhor(WeaponId wish, int money, string items, string bought) => Assert.That(Bag(wish, money, items.Split(' ')), Is.EqualTo(bought));

        [Test]
        public void OBotComecaComoOJogadorECompraQuandoVolta()
        {
            var p = new Play(friendlyFire: true); var match = (TeamMatch)p.Sim.Match;
            foreach (var e in p.Sim.Enemies) Assert.That(e.Def.Weapon, Is.EqualTo(RosterRules.Starter));
            // O primeiro do time rival quer o fuzil e junta para ele.
            var buyer = p.Sim.Enemies.First(e => e.Team == 1); int who = match.MemberOf(buyer.Id).Id;
            void Slay(Enemy by, Enemy victim) { by.Safe = victim.Safe = false; p.Sim.HurtEnemy(victim.Id, 9999, false, victim.Pos, new Vec3(0, 0, 1), false, new Author(by, by.Def.Weapon)); }
            Enemy Up(int team) => p.Sim.Enemies.First(e => e.Alive && e.Team == team && e.Id != buyer.Id);
            int before = match.MoneyOf(who);
            Assert.That((before, buyer.Armor), Is.EqualTo((BombRules.StartMoney, 0f)));
            Slay(buyer, Up(0));
            Assert.That(match.MoneyOf(who), Is.EqualTo(before + BombRules.KillPrize));
            Slay(buyer, Up(1));
            Assert.That(match.MoneyOf(who), Is.EqualTo(before));
            int kills = (Weapons.Get(WeaponId.Carbine).Cost - before + BombRules.KillPrize - 1) / BombRules.KillPrize;
            for (int i = 0; i < kills; i++) { while (!p.Sim.Enemies.Any(e => e.Alive && e.Team == 0)) { p.Run(); foreach (var e in p.Sim.Enemies) e.Frozen = true; } Slay(buyer, Up(0)); }
            Assert.That(buyer.Def.Weapon, Is.EqualTo(RosterRules.Starter), "só compra ao voltar");
            int saved = match.MoneyOf(who);
            Slay(Up(0), buyer);
            p.Run(TeamMatchRules.Respawn + 0.1);
            var back = p.Sim.Enemies[buyer.Id];
            Assert.That((back.Alive, back.Def.Weapon, back.Armor, match.MoneyOf(who)), Is.EqualTo((true, WeaponId.Carbine, 0f, saved - Weapons.Get(WeaponId.Carbine).Cost)));
        }
    }
}
