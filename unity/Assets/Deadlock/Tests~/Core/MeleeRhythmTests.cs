using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Ritmo da faca e cadência das rotativas (tests/melee.test.ts). Os golpes na partida ficam com quem porta a Simulation.</summary>
    public class MeleeRhythmTests
    {
        private static MeleeDef Knife => Weapons.Get(WeaponId.Knife).Melee;
        private static MeleeDef Karambit => Weapons.Get(WeaponId.Karambit).Melee;
        private static List<Swing> Swings(MeleeState m, float seconds, bool slash, bool stab)
        {
            var o = new List<Swing>();
            for (int i = 0; i < seconds * 60 - 1e-4f; i++) { var s = m.Update(1f / 60, slash, stab).Start; if (s != null) o.Add(s); }
            return o;
        }

        [Test] public void SegurarRepeteNaCadenciaAlternandoOLado()
        {
            var s = Swings(new MeleeState(Knife), 2, true, false);
            Assert.That(s.Select(x => x.Side), Is.EqualTo(new[] { 1, -1, 1, -1, 1 }));
            Assert.That(s.Select(x => x.Damage), Is.EqualTo(new[] { 40f, 25, 25, 25, 25 }));
            Assert.That(Swings(new MeleeState(Karambit), 2, true, false).Count, Is.GreaterThan(5));
        }
        [Test] public void APausaDevolveAForca()
        {
            var m = new MeleeState(Knife);
            Swings(m, 0.1f, true, false); Swings(m, 1, false, false);
            var s = Swings(m, 0.1f, true, false)[0];
            Assert.That((s.Damage, s.Side), Is.EqualTo((40f, 1)));
        }
        [Test] public void EstocadaSaiUmaPorSegundo() => Assert.That(Swings(new MeleeState(Knife), 2.9f, false, true).Count, Is.EqualTo(3));
        [Test] public void GuardarAFacaDesfazOGolpe()
        {
            var m = new MeleeState(Knife);
            m.Update(1f / 60, false, true); m.Cancel();
            for (int i = 0; i < 60; i++) Assert.That(m.Update(1f / 60, false, false).Land, Is.Null);
        }
        [Test] public void ALaminaFereNaJanelaAteSerGasta()
        {
            var m = new MeleeState(Knife);
            int lands = 0;
            for (int i = 0; i < 24; i++) if (m.Update(1f / 60, i == 0, false).Land != null) lands++;
            // 0,08 s de corte a 60 passos por segundo.
            Assert.That(lands, Is.InRange(5, 6));
            m = new MeleeState(Knife); lands = 0;
            for (int i = 0; i < 24; i++) if (m.Update(1f / 60, i == 0, false).Land != null) { lands++; m.Spend(); }
            Assert.That(lands, Is.EqualTo(1));
        }
        [Test] public void CliqueDadoAntesDaHoraSaiUmaVezSo()
        {
            foreach (var def in new[] { Knife, Karambit })
            {
                var m = new MeleeState(def);
                int Tap() => Swings(m, 0.07f, true, false).Count;
                Assert.That(Tap() + Swings(m, 1.5f, false, false).Count, Is.EqualTo(1));
                Tap(); Swings(m, 0.1f, false, false);
                Assert.That(Tap(), Is.EqualTo(0));
                Assert.That(Swings(m, 1.5f, false, false).Count, Is.EqualTo(1));
            }
        }
        [Test] public void CliqueCedoDemaisSePerde()
        {
            var m = new MeleeState(Knife);
            Swings(m, 0.1f, false, true); Swings(m, 0.07f, true, false);
            Assert.That(Swings(m, 2, false, false), Is.Empty);
        }
        [Test] public void ReconheceAsCostas()
        {
            Assert.That(MeleeRules.IsBehind(0, 0, 0, -1, 0), Is.True);
            Assert.That(MeleeRules.IsBehind(0, 0, 0, -1, Mathx.Pi), Is.False);
            Assert.That(MeleeRules.IsBehind(0, 0, 0, -1, Mathx.Pi / 2), Is.False);
        }

        [Test] public void RotativaGiraAntesDeAtirarEPerdeOGiroAoSoltar()
        {
            var w = new WeaponState(Weapons.Get(WeaponId.Rotary), StatsRules.ComputeStats());
            Assert.That(w.Trigger(true), Is.EqualTo(TriggerResult.Spin));
            for (int i = 0; i < 20; i++) { w.Update(1f / 60); Assert.That(w.Trigger(true), Is.EqualTo(TriggerResult.None)); }
            for (int i = 0; i < 20; i++) { w.Update(1f / 60); w.Trigger(true); }
            Assert.That(w.Ammo, Is.LessThan(150));
            for (int i = 0; i < 70; i++) { w.Update(1f / 60); w.Trigger(false); }
            Assert.That(w.Spin, Is.EqualTo(0));
        }
        [TestCase(WeaponId.Rotary, 3.6f, 59, 61)] [TestCase(WeaponId.Minigun, 2.9f, 29, 31)] [TestCase(WeaponId.Smg, 2, 29, 31)] [TestCase(WeaponId.Lmg, 3, 34, 36)]
        public void ACadenciaRealEADaFicha(WeaponId id, float seconds, int min, int max)
        {
            var w = new WeaponState(Weapons.Get(id), StatsRules.ComputeStats());
            int n = 0;
            for (int i = 0; i < seconds * 60 - 1e-3f; i++) { w.Update(1f / 60); if (w.Trigger(true) == TriggerResult.Fire) n++; }
            Assert.That(n, Is.InRange(min, max));
        }
    }
}
