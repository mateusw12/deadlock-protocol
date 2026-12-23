using System;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Primeira parte de tests/trigger.test.ts: só WeaponState. O clique na simulação fica com quem porta a Simulation.</summary>
    public class TriggerStateTests
    {
        private const float Dt = 1f / 60;
        private static WeaponState Gun(WeaponId id) => new WeaponState(Weapons.Get(id), StatsRules.ComputeStats());
        private static (int Fire, int Dry, int Spin) Play(WeaponState w, int steps, bool held = false)
        {
            int fire = 0, dry = 0, spin = 0;
            for (int i = 0; i < steps; i++) { w.Update(Dt); var r = w.Trigger(held); if (r == TriggerResult.Fire) fire++; else if (r == TriggerResult.Dry) dry++; else if (r == TriggerResult.Spin) spin++; }
            return (fire, dry, spin);
        }
        /// <summary>Passos de espera entre dois tiros.</summary>
        private static int Gap(WeaponState w) => (int)MathF.Round(60 / w.Def.FireRate / Dt);

        [TestCase(WeaponId.Pistol)] [TestCase(WeaponId.Smg)] [TestCase(WeaponId.Carbine)] [TestCase(WeaponId.Pump)]
        public void CliqueMaisCurtoQueUmPassoDisparaUmaVez(WeaponId id) { var w = Gun(id); w.Press(); Assert.That(Play(w, 120).Fire, Is.EqualTo(1)); }

        [TestCase(WeaponId.Pistol)] [TestCase(WeaponId.Pump)]
        public void CliqueNoFimDaCadenciaSaiUmaVezSo(WeaponId id)
        {
            var w = Gun(id); int wait = Gap(w);
            Assert.That(Play(w, 1, true).Fire, Is.EqualTo(1));
            Assert.That(Play(w, wait - 5).Fire, Is.EqualTo(0));
            Assert.That(Play(w, 2, true).Fire, Is.EqualTo(0));
            Assert.That(Play(w, 4).Fire, Is.EqualTo(1));
            Assert.That(Play(w, 200).Fire, Is.EqualTo(0));
        }
        [Test] public void CliqueVelhoVence([Values] bool held)
        {
            var w = Gun(WeaponId.Pump);
            Play(w, 1, true); Play(w, 5);
            Assert.That(Play(w, 1, true).Fire, Is.EqualTo(0));
            Assert.That(Play(w, 200, held).Fire, Is.EqualTo(0));
        }
        [Test] public void SegurarASemiautomaticaDaUmTiro()
        {
            var w = Gun(WeaponId.Pistol);
            Assert.That(Play(w, 120, true).Fire, Is.EqualTo(1));
            Play(w, 1); Play(w, 1, true); Play(w, Gap(w) - 4);
            Assert.That(Play(w, 120, true).Fire, Is.EqualTo(1));
        }
        [Test] public void ClicarRapidoDemaisNaoPassaDaCadencia()
        {
            var w = Gun(WeaponId.Pistol);
            int n = 0;
            for (int i = 0; i < 120; i++) { w.Update(Dt); if (i % 2 == 1) w.Press(); if (w.Trigger(false) == TriggerResult.Fire) n++; }
            Assert.That(n, Is.InRange(11, 12));
        }
        [TestCase(WeaponId.Smg)] [TestCase(WeaponId.Carbine)]
        public void AutomaticaMantemACadenciaDaFicha(WeaponId id)
        {
            var w = Gun(id);
            w.Press();
            Assert.That(Math.Abs(Play(w, 120, true).Fire - w.Def.FireRate / 60 * 2), Is.LessThanOrEqualTo(1));
            Assert.That(Play(w, 60).Fire, Is.EqualTo(0));
        }
        [Test] public void GuardarRecarregarOuEsquecerDescartaOClique()
        {
            var drops = new Action<WeaponState>[] { w => w.Holster(), w => w.Forget(), w => { Assert.That(w.StartReload(), Is.True); w.CancelReload(); } };
            foreach (var drop in drops)
            {
                var w = Gun(WeaponId.Pistol);
                Play(w, 1, true); Play(w, Gap(w) - 3); w.Press(); w.Trigger(false); drop(w);
                Assert.That(Play(w, 60).Fire, Is.EqualTo(0));
            }
        }
        [Test] public void ArmaVaziaAcusaUmaVezPorClique()
        {
            var w = Gun(WeaponId.Smg);
            w.Ammo = w.Reserve = 0;
            w.Press();
            Assert.That(Play(w, 30).Dry, Is.EqualTo(1));
            w.Press();
            Assert.That(Play(w, 30, true).Dry, Is.EqualTo(1));
        }
        [Test] public void CanosFriosOToqueSoGira()
        {
            var w = Gun(WeaponId.Minigun);
            w.Press();
            Assert.That(Play(w, 60), Is.EqualTo((0, 0, 1)));
            for (int i = 0; i < 600 && Play(w, 1, true).Fire == 0; i++) { }
            w.Trigger(false); w.Press();
            Assert.That(Play(w, 60), Is.EqualTo((1, 0, 0)));
        }
        [Test] public void CliqueCurtoInterrompeARecargaPorCartucho()
        {
            var w = Gun(WeaponId.Pump);
            w.Ammo = 3; w.StartReload(); Play(w, 5); w.Press();
            Assert.That((Play(w, 1).Fire, w.Reloading, w.Ammo), Is.EqualTo((1, 0f, 2)));
            var v = Gun(WeaponId.Pump);
            v.Ammo = 0; v.StartReload();
            Play(v, (int)MathF.Round(v.Def.ReloadTime / Dt) - 3); v.Press();
            Assert.That((Play(v, 6).Fire, v.Reloading, v.Ammo), Is.EqualTo((1, 0f, 0)));
        }
    }
}
