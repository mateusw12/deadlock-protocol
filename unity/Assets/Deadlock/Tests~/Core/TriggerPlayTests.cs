using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/trigger.test.ts: o gatilho dentro da partida (a arma está em TriggerStateTests; Input é só da web).
    public class TriggerPlayTests
    {
        private const double Dt = 1.0 / 60;
        /// <summary>Clique inteiro entre dois passos: nenhum passo vê o botão apertado.</summary>
        private static void Click(TestArena a) => a.Input.FireTap = true;
        private static int Shots(TestArena a) => a.Of<PlayerShot>().Count;
        private static TestArena Armed() { var a = new TestArena(); a.Run(0.5); return a; }

        [Test]
        public void DisparaUmaVezEEConsumido()
        {
            var a = Armed();
            Click(a); a.Run(1);
            Assert.That((Shots(a), a.Input.FireTap), Is.EqualTo((1, false)));
        }

        [Test]
        public void BotaoAindaApertadoContaComoOMesmoClique()
        {
            var a = Armed();
            Click(a); a.Input.Fire = true; a.Run(1);
            Assert.That(Shots(a), Is.EqualTo(1));
        }

        [Test]
        public void TrocarDeArmaERecarregarDescartamOCliqueGuardado()
        {
            foreach (var change in new Action<TestArena>[] { a => a.Input.Slot = SlotPick.Melee, a => a.Input.Slot = SlotPick.Grenade, a => a.Input.Reload = true })
            {
                var a = new TestArena(loadout: k => k.Grenades = new GrenadeCounts { Frag = 1 });
                a.Run(0.5); Click(a); a.Run(Dt * 6); Click(a); a.Run(Dt); change(a); a.Run(Dt);
                a.Input.Slot = SlotPick.Sidearm; a.Run(3);
                Assert.That(Shots(a), Is.EqualTo(1));
                Assert.That(a.Of<SwingStart>().Count, Is.EqualTo(0));
                Assert.That(a.Of<GrenadePin>().Count, Is.EqualTo(0));
            }
        }

        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public void CliqueNoFimDoSaqueValeNoComecoVence(bool early, int n)
        {
            var a = Armed();
            a.Input.Slot = SlotPick.Melee; a.Run(0.6); a.Input.Slot = SlotPick.Sidearm; a.Run(Dt);
            if (!early) a.Run(2, () => a.Sim.Player.Switching < 0.05f);
            Click(a); a.Run(1);
            Assert.That(Shots(a), Is.EqualTo(n));
        }

        [Test]
        public void EscudoLevantadoDescarta()
        {
            var a = new TestArena(loadout: k => k.Shield = true);
            a.Input.Aim = true; a.Run(0.6); Click(a); a.Run(0.1); a.Input.Aim = false; a.Run(1);
            Assert.That(Shots(a), Is.EqualTo(0));
        }

        [Test]
        public void CaidoOCliqueNaoEsperaORenascimento()
        {
            var a = Armed(); var p = a.Sim.Player;
            Click(a); a.Run(Dt * 6); Click(a); a.Run(Dt);
            p.Fall(); p.Respawn(Vec3.Zero, 0); a.Run(1);
            Assert.That(Shots(a), Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FacaToqueCurtoCortaOuEstocaUmaVez(bool stab)
        {
            var a = Armed().Draw();
            if (stab) a.Input.AimTap = true; else a.Input.FireTap = true;
            a.Run(1.5);
            Assert.That(a.Of<SwingStart>().Select(e => e.Kind), Is.EqualTo(new[] { stab ? MeleeKind.Stab : MeleeKind.Slash }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GranadaToqueCurtoPuxaOPinoEArremessa(bool shortThrow)
        {
            var a = new TestArena(loadout: k => k.Grenades = new GrenadeCounts { Frag = 2 });
            a.Input.Slot = SlotPick.Grenade; a.Run(0.6);
            if (shortThrow) a.Input.AimTap = true; else a.Input.FireTap = true;
            a.Run(GrenadesRules.PinTime + GrenadesRules.ThrowTime + 0.2);
            Assert.That(a.Of<GrenadeThrow>().Select(e => e.How), Is.EqualTo(new[] { shortThrow ? ThrowKind.Short : ThrowKind.Long }));
        }
    }
}
