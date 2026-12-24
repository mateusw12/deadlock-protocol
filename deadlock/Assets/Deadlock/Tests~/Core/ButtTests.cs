using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Coronhada: golpe com a arma de fogo, sem trocar para a faca.</summary>
    public class ButtTests
    {
        private const float Front = MathF.PI;

        private static TestArena Armed(WeaponId gun, EnemyKind kind = EnemyKind.Heavy)
        {
            bool side = Weapons.Get(gun).Slot == WeaponSlot.Sidearm;
            var a = new TestArena(new[] { TestArena.Foe(0, -8, 0, kind) }, k => { if (side) k.Sidearm = gun; else k.Primary = gun; });
            a.Sim.Enemies[0].Frozen = true;
            return a;
        }
        private static float Hurt(TestArena a) { var e = a.Sim.Enemies[0]; return e.Def.Health + e.Def.Armor - e.Health - e.Armor; }
        private static void Butt(TestArena a, double wait = 0.35) { a.Input.Butt = true; a.Run(wait); }

        [Test]
        public void TodaArmaDeFogoBateConformeOPeso()
        {
            foreach (var w in Weapons.List)
            {
                if (w.Melee != null) { Assert.That(MeleeRules.Butt(w), Is.Null); continue; }
                float want = w.Slot == WeaponSlot.Sidearm ? 30 : w.Weight == WeaponWeight.Heavy ? 55 : 45;
                foreach (float yaw in new[] { 0, Front })
                {
                    var a = Armed(w.Id); a.Face(1.2f, yaw); Butt(a);
                    Assert.That(Hurt(a), Is.EqualTo(want).Within(0.01), $"{w.Id} {yaw}");
                }
            }
        }

        [Test]
        public void UmToqueEUmGolpeENaoGastaMunicao()
        {
            var a = Armed(WeaponId.Carbine); a.Face(1.2f, Front); int ammo = a.Sim.Player.Weapon.Ammo; Butt(a, 3);
            Assert.That(a.Of<SwingStart>().Select(e => e.Kind), Is.EqualTo(new[] { MeleeKind.Butt }));
            Assert.That(a.Sim.Player.Weapon.Ammo, Is.EqualTo(ammo));
            var hit = a.Of<EnemyHit>().Single(); Assert.That(hit.Blade && hit.Blunt);
        }

        [Test]
        public void DeLongeNaoAcerta() { var a = Armed(WeaponId.Carbine); a.Face(2.2f, Front); Butt(a); Assert.That(Hurt(a), Is.EqualTo(0)); }

        [Test]
        public void LargaARecargaENaoAtiraDuranteOGolpe()
        {
            var a = Armed(WeaponId.Smg); var w = a.Sim.Player.Weapon; w.Ammo = 5;
            a.Input.Reload = true; a.Run(0.2); Assert.That(w.Reloading, Is.GreaterThan(0));
            a.Input.Butt = true; a.Input.Fire = a.Input.Aim = true; a.Run(0.6);
            Assert.That(a.Of<ReloadEnd>().Select(e => e.Cut), Is.EqualTo(new[] { true }));
            Assert.That(w.Ammo, Is.EqualTo(5)); Assert.That(w.Reloading, Is.EqualTo(0)); Assert.That(a.Sim.Player.Aim, Is.EqualTo(0));
            a.Run(0.5); Assert.That(w.Ammo, Is.LessThan(5));
        }

        [Test]
        public void TrocarDeArmaDesfazOGolpe()
        {
            var a = Armed(WeaponId.Carbine); a.Face(1.2f, Front); a.Input.Butt = true; a.Run(0.05); a.Input.Slot = SlotPick.Sidearm; a.Run(1);
            Assert.That(Hurt(a), Is.EqualTo(0)); Assert.That(a.Sim.Player.Slots[0].Butting, Is.False);
        }

        [Test]
        public void NaParedeMarcaPancadaENaoLamina()
        {
            var a = new TestArena(loadout: k => k.Primary = WeaponId.Carbine, build: b => b.Box(new Vec3(0, 1, -1), new Vec3(4, 2, 0.2f), "concrete")); Butt(a);
            var hit = a.Of<Impact>().Single(); Assert.That(hit.Blade && hit.Blunt);
        }

        /// <summary>Jogador colado num bot, que recua enquanto luta, até ele começar o golpe.</summary>
        private static TestArena Glued()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -8, Front) }); a.Face(1.1f, Front); var p = a.Sim.Player;
            a.AfterStep = () => { var e = a.Sim.Enemies[0].Pos; Vec3 d = new Vec3(p.Pos.X - e.X, 0, p.Pos.Z - e.Z).Normalized * 1.1f; p.Pos = new Vec3(e.X + d.X, p.Pos.Y, e.Z + d.Z); };
            Assert.That(a.Run(6, () => a.Of<EnemySwing>().Any()), Is.True);
            return a;
        }

        [Test]
        public void BotColadoBateEOJogadorSobrevive()
        {
            var a = Glued();
            a.Events.Clear(); float was = a.Sim.Player.Health; a.Run(0.4);
            float lost = a.Of<PlayerHit>().Sum(h => h.Amount);
            Assert.That(lost, Is.EqualTo(28).Within(0.01)); Assert.That(a.Sim.Player.Health, Is.GreaterThan(0).And.LessThan(was));
            Assert.That(a.Of<EnemyShot>(), Is.Empty);
        }

        [Test]
        public void QuemRecuaATempoEscapaDoBot()
        {
            var a = Glued();
            a.Events.Clear(); a.AfterStep = null; a.Sim.Player.Pos = new Vec3(0, a.Sim.Player.Pos.Y, a.Sim.Enemies[0].Pos.Z + 2.6f); a.Run(0.35);
            Assert.That(a.Of<PlayerHit>(), Is.Empty);
        }
    }
}
