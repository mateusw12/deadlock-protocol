using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class CombatTests
    {
        private sealed class Target : IVitals { public float Health { get; set; } public float Armor { get; set; } }
        private static readonly PlayerStats Base = StatsRules.ComputeStats();
        private static WeaponState Gun(WeaponId id, PlayerStats s = null) => new WeaponState(Weapons.Get(id), s ?? Base);
        private static int Run(WeaponState w, float seconds, bool held = false)
        {
            int n = 0;
            for (int i = 0; i < seconds * 60; i++) { w.Update(1f / 60); if (w.Trigger(held) == TriggerResult.Fire) n++; }
            return n;
        }

        [Test] public void DanoCaiComADistanciaSemPassarDosLimites()
        {
            foreach (var w in Weapons.List.Where(g => g.Melee == null))
            {
                Assert.That(DamageRules.DamageAtDistance(w, 0), Is.EqualTo(w.Damage));
                Assert.That(DamageRules.DamageAtDistance(w, w.RangeMax + 50), Is.EqualTo(w.MinDamage));
                Assert.That(DamageRules.DamageAtDistance(w, (w.Range + w.RangeMax) / 2), Is.LessThan(w.Damage).And.GreaterThan(w.MinDamage));
            }
        }
        [Test] public void ProtecaoAbsorve60PorCentoAteAcabar()
        {
            var v = new Target { Health = 100, Armor = 30 };
            var a = DamageRules.ApplyDamage(v, 40);
            Assert.That((a.Dealt, a.Absorbed, a.Killed), Is.EqualTo((16f, 24f, false)));
            var b = DamageRules.ApplyDamage(v, 40);
            Assert.That((b.Dealt, b.Absorbed), Is.EqualTo((34f, 6f)));
            Assert.That((v.Health, v.Armor), Is.EqualTo((50f, 0f)));
        }
        [Test] public void HarpiaDerrubaColeteLeveESoOMilitarSegura()
        {
            bool Hit(float armor, float absorb) => DamageRules.ApplyDamage(new Target { Health = 100, Armor = armor }, Weapons.Get(WeaponId.Antimat).MinDamage, absorb).Killed;
            GearDef vest = Gears.Get(GearId.Vest), military = Gears.Get(GearId.Military);
            Assert.That(new[] { Hit(0, DamageRules.ArmorAbsorb), Hit(vest.Armor, vest.Absorb), Hit(military.Armor, military.Absorb) }, Is.EqualTo(new[] { true, true, false }));
        }
        [Test] public void MataUmaUnicaVezEIgnoraDanoInvalido()
        {
            var v = new Target { Health = 10 };
            Assert.That(DamageRules.ApplyDamage(v, 50).Killed, Is.True);
            var again = DamageRules.ApplyDamage(v, 50);
            Assert.That((again.Dealt, again.Absorbed, again.Killed), Is.EqualTo((0f, 0f, false)));
            var u = new Target { Health = 10 };
            foreach (float bad in new[] { 0, -5, float.NaN }) DamageRules.ApplyDamage(u, bad);
            Assert.That(u.Health, Is.EqualTo(10));
        }

        [Test] public void RespeitaACadencia() => Assert.That(Run(Gun(WeaponId.Carbine), 1, true), Is.InRange(10, 11));
        [Test] public void SemiautomaticaExigeSoltarOGatilho() => Assert.That(Run(Gun(WeaponId.Pistol), 1, true), Is.EqualTo(1));
        [Test] public void PenteVazioAcusaUmaVezPorToque()
        {
            var w = Gun(WeaponId.Pistol);
            w.Ammo = 0;
            Assert.That(new[] { w.Trigger(true), w.Trigger(true), w.Trigger(false), w.Trigger(true) }, Is.EqualTo(new[] { TriggerResult.Dry, TriggerResult.None, TriggerResult.None, TriggerResult.Dry }));
        }
        [Test] public void RecargaConservaOTotalDeMunicao()
        {
            var w = Gun(WeaponId.Smg);
            w.Ammo = 5; w.Reserve = 20;
            Assert.That(w.StartReload(), Is.True);
            Assert.That(w.Trigger(true), Is.EqualTo(TriggerResult.None));
            Run(w, Weapons.Get(WeaponId.Smg).ReloadTime + 0.1f);
            Assert.That((w.Ammo, w.Reserve), Is.EqualTo((25, 0)));
            Assert.That(w.StartReload(), Is.False);
        }
        [Test] public void CancelarARecargaNaoCriaMunicao()
        {
            var w = Gun(WeaponId.Smg);
            w.Ammo = 5; w.StartReload(); w.Update(0.5f); w.CancelReload(); Run(w, 3);
            Assert.That(w.Ammo, Is.EqualTo(5));
        }
        [Test] public void EscopetaDeBombearRecarregaUmCartuchoPorVez()
        {
            var w = Gun(WeaponId.Pump); var seen = new List<string>();
            w.Ammo = 5; w.Reserve = 9;
            Assert.That(w.StartReload(), Is.True);
            for (int i = 0; i < 60 * (w.Def.ReloadTime * 3 + 0.2f); i++) { var s = w.Update(1f / 60); if (s != ReloadTick.None) seen.Add($"{s} {w.Ammo}"); }
            Assert.That(seen, Is.EqualTo(new[] { "Next 6", "Next 7", "End 8" }));
            Assert.That((w.Reserve, w.Reloading), Is.EqualTo((6, 0f)));
        }
        [Test] public void AtirarNoMeioDaRecargaPorCartuchoConservaOQueEntrou()
        {
            var w = Gun(WeaponId.Pump);
            w.Ammo = 0; w.Reserve = 9; w.StartReload();
            Assert.That(w.Trigger(true), Is.EqualTo(TriggerResult.None));
            w.Trigger(false); Run(w, w.Def.ReloadTime * 1.5f);
            Assert.That((w.Ammo, w.Reloading > 0), Is.EqualTo((1, true)));
            Assert.That((w.Trigger(true), w.Ammo, w.Reserve, w.Reloading), Is.EqualTo((TriggerResult.Fire, 0, 8, 0f)));
        }
        [Test] public void AtributosAlteramReservaERecarga()
        {
            var w = Gun(WeaponId.Carbine, new PlayerStats { MaxHealth = 100, SpeedMul = 1, RecoilMul = 1, ReserveMul = 1.5f, ReloadMul = 0.7f });
            Assert.That(w.MaxReserve, Is.EqualTo(180));
            Assert.That(w.ReloadTime, Is.EqualTo(2.2f * 0.7f).Within(0.005f));
        }
        [Test] public void NenhumaArmaDeFogoEPiorEmTudoQueOutraMaisBarata()
        {
            var guns = Weapons.List.Where(w => w.Melee == null).ToArray();
            float[] Score(WeaponDef w) => new[] { w.Damage * w.Pellets, w.Damage * w.Pellets * w.FireRate / 60, w.Range, w.Capacity, w.Capacity * w.Damage * w.Pellets, -w.Spread * w.AimSpread, -w.ReloadTime, w.Mobility, -w.Recoil, -w.AimZoom };
            foreach (var w in guns) foreach (var o in guns)
            {
                if (o == w || o.Slot != w.Slot || o.Cost > w.Cost) continue;
                var rival = Score(o);
                Assert.That(Score(w).Where((v, i) => v > rival[i]).Any(), Is.True, $"{w.Id} não supera {o.Id} em nada");
            }
        }
        [Test] public void DispersaoCresceAtirandoEVoltaAoNormal()
        {
            var w = Gun(WeaponId.Carbine);
            Run(w, 0.8f, true);
            Assert.That(w.Spread, Is.GreaterThan(w.Def.Spread + 0.5f));
            Run(w, 2);
            Assert.That(w.Spread, Is.EqualTo(w.Def.Spread).Within(0.005f));
        }
        [Test] public void MunicaoRecolhidaArredondaComoNaWeb()
        {
            // Valores de Math.ceil(maxReserve * f) da versão web.
            foreach (var (id, f, want) in new[] { (WeaponId.Drum, 0.08f, 6), (WeaponId.Smg, 0.08f, 13), (WeaponId.Minigun, 0.08f, 16), (WeaponId.Shotgun, 0.5f, 18) })
            {
                var w = Gun(id);
                w.Reserve = 0;
                Assert.That(w.AddReserve(f), Is.True);
                Assert.That(w.Reserve, Is.EqualTo(want), id.ToString());
            }
            Assert.That(Gun(WeaponId.Smg).AddReserve(0.5f), Is.False);
        }
    }
}
