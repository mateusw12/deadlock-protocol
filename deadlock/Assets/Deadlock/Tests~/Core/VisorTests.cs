using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class VisorTests
    {
        private static TestArena With(Action<Loadout> gear = null) => new TestArena(loadout: k => { k.Primary = WeaponId.Smg; gear?.Invoke(k); });
        private static void Press(TestArena a) { a.Input.Visor = true; a.Run(SimulationRules.FixedDt); }
        /// <summary>Segundos até o movimento acabar.</summary>
        private static double Settle(TestArena a) { double t = SimulationRules.FixedDt; while (a.Sim.Player.VisorBusy && t < 3) { a.Run(SimulationRules.FixedDt); t += SimulationRules.FixedDt; } return t; }

        [Test]
        public void BaixaEm08ELevantaEm06ComAvisos()
        {
            var a = With(); var p = a.Sim.Player;
            Press(a);
            Assert.That(Settle(a), Is.EqualTo(GearRules.VisorDon).Within(0.03));
            Assert.That((p.VisorOn, p.Visor, p.VisorBusy), Is.EqualTo((true, 1f, false)));
            Press(a);
            Assert.That(Settle(a), Is.EqualTo(GearRules.VisorDoff).Within(0.03));
            Assert.That((p.VisorOn, p.Visor), Is.EqualTo((false, 0f)));
            Assert.That(a.Of<VisorMove>().Select(e => (e.On, e.Done)), Is.EqualTo(new[] { (true, false), (true, true), (false, false), (false, true) }));
        }

        [Test]
        public void DuranteOMovimentoNaoAtiraNemRecarregaEDepoisSim()
        {
            var a = With(); var p = a.Sim.Player;
            a.Run(0.6);
            p.Weapon.Ammo = 3;
            a.Input.Reload = true; a.Run(0.1);
            Assert.That(p.Weapon.Reloading, Is.GreaterThan(0));
            Press(a);
            Assert.That(p.Weapon.Reloading, Is.Zero);
            Assert.That(a.Of<ReloadEnd>().Single().Cut, Is.True);
            a.Input.Fire = a.Input.Reload = a.Input.Aim = true; a.Run(0.4);
            Assert.That((p.Shots, p.Weapon.Reloading, p.Aim), Is.EqualTo((0, 0f, 0f)));
            a.Input.Aim = false; a.Run(0.6);
            Assert.That(p.Shots, Is.GreaterThan(0));
        }

        [Test]
        public void TrocarDeArmaNoMeioTerminaOMovimento()
        {
            var a = With(); var p = a.Sim.Player;
            Press(a); a.Run(0.3);
            a.Input.Slot = SlotPick.Sidearm; a.Run(1);
            Assert.That((p.Active, p.Visor, p.VisorOn), Is.EqualTo((1, 1f, true)));
        }

        [Test]
        public void TeclaNoMeioDoCaminhoDesfaz()
        {
            var a = With(); var p = a.Sim.Player;
            Press(a); a.Run(0.4); Press(a); a.Run(1);
            Assert.That((p.VisorOn, p.Visor), Is.EqualTo((false, 0f)));
        }

        [Test]
        public void CairERenascerLevantam()
        {
            var a = With(); var p = a.Sim.Player;
            Press(a); a.Run(1);
            p.Fall();
            Assert.That((p.VisorOn, p.Visor), Is.EqualTo((false, 0f)));
            Press(a); a.Run(0.3);
            p.Respawn(Vec3.Zero, 0);
            Assert.That((p.VisorOn, p.Visor, p.Loadout.Nvg), Is.EqualTo((false, 0f, true)));
        }

        [Test]
        public void SemOAparelhoATeclaNaoFazNada()
        {
            var a = With(); var p = a.Sim.Player;
            p.Equip(new Outfit { Primary = WeaponId.Smg }, _ => { });
            Press(a); a.Run(1);
            Assert.That((p.VisorOn, p.Visor, a.Input.Visor), Is.EqualTo((false, 0f, false)));
        }

        [Test]
        public void SemCompraVemDeFabricaENaPartidaLivreCompraUmaVez()
        {
            Assert.That(With().Sim.Player.Loadout.Nvg, Is.True);
            var sim = new Simulation(MatchConfigRules.FreeLevel(Levels.Get(0), BotSkill.Normal), new Loadout(), 9, new MatchConfig { PerTeam = 3 });
            var shop = sim.Humans[0].Shop;
            Assert.That(sim.Player.Loadout.Nvg, Is.False);
            int money = shop.Money;
            Assert.That(shop.Purchase(GearRules.Visor), Is.True);
            sim.Step(new PlayerInput());
            Assert.That((sim.Player.Loadout.Nvg, money - shop.Money), Is.EqualTo((true, GearRules.VisorPrice)));
            Assert.That(shop.Offers.First(o => o.Id == GearRules.Visor).Refused, Is.EqualTo(Refusal.Owned));
            Assert.That(shop.Items, Does.Contain(GearRules.Visor));
            // Armas e colete novos não tiram o aparelho.
            sim.Player.Gain("vest", _ => { });
            sim.Player.Respawn(sim.Player.Pos, 0);
            Assert.That(sim.Player.Loadout.Nvg, Is.True);
        }

        [Test]
        public void NaBombaSeCompraEPerdeAoCair()
        {
            var sim = new Simulation(BombConfigRules.BombLevel(Levels.Get(0), BotSkill.Normal), new Loadout(), 6,
                new BombConfig { Level = 0, Skill = BotSkill.Normal, Side = Side.Attack, FriendlyFire = false, Watch = false });
            sim.Step(new PlayerInput());
            Assert.That(sim.Player.Loadout.Nvg, Is.False);
            Assert.That(sim.Bomb.Purchase(GearRules.Visor), Is.True);
            Assert.That((sim.Player.Loadout.Nvg, sim.Bomb.Rules.Money(0)), Is.EqualTo((true, BombRules.StartMoney - GearRules.VisorPrice)));
            Assert.That(ArsenalRules.Outfit(sim.Bomb.Rules.Members[0].Items).Nvg, Is.True);
            // A morte só conta com a rodada em andamento.
            for (int i = 0; i < 20 * 60 && sim.Bomb.Rules.Phase != Phase.Live; i++) sim.Step(new PlayerInput());
            sim.Bomb.Rules.Kill(null, 0, sim.Player.Pos);
            Assert.That(ArsenalRules.Outfit(sim.Bomb.Rules.Members[0].Items).Nvg, Is.False);
        }

        [Test]
        public void ClaraoComOVisorOfuscaMais()
        {
            float Blinded(bool visor)
            {
                var a = With(); var p = a.Sim.Player;
                if (visor) { Press(a); a.Run(1); }
                a.Events.Clear();
                // De lado e longe, para a força não bater no teto.
                typeof(Simulation).GetMethod("Flash", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(a.Sim, new object[] { new Vec3(9, p.EyeY, -1), a.Sim.Me });
                a.Events.AddRange(a.Sim.Drain());
                return a.Of<Flashed>().Single().Strength;
            }
            float plain = Blinded(false);
            Assert.That(plain, Is.InRange(0.01f, 1 / GearRules.VisorGlare));
            Assert.That(Blinded(true), Is.EqualTo(plain * GearRules.VisorGlare).Within(1e-4f));
        }
    }
}
