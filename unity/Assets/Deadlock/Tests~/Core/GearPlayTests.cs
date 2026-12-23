using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/gear.test.ts (loja e save da proteção estão em EconomyTests)
    public class GearPlayTests
    {
        private static float Base => StatsRules.ComputeStats().StartArmor;
        private static TestArena Vest(GearId vest) => new TestArena(loadout: k => k.Vest = vest);
        private static TestArena Shield(WeaponId primary = WeaponId.None) => new TestArena(loadout: k => { k.Shield = true; k.Primary = primary; });

        /// <summary>Inimigo parado a dez metros, já atirando no jogador, que tem vida de sobra.</summary>
        private static TestArena Duel(float z = -10)
        {
            var foe = TestArena.Foe(0, z, z < 0 ? MathF.PI : 0, EnemyKind.Marksman);
            var a = new TestArena(new[] { foe }, k => { var s = StatsRules.ComputeStats(); s.MaxHealth = 5000; k.Stats = s; k.Shield = true; });
            a.Sim.Enemies[0].OnDamaged(a.Sim.Me);
            return a;
        }

        [Test]
        public void ColetesSomamAProtecaoInicial()
        {
            Assert.That(new TestArena().Sim.Player.Armor, Is.EqualTo(Base));
            Assert.That(Vest(GearId.Vest).Sim.Player.Armor, Is.EqualTo(Base + Gears.Get(GearId.Vest).Armor));
            Assert.That(Vest(GearId.Military).Sim.Player.Armor, Is.EqualTo(Base + Gears.Get(GearId.Military).Armor));
            Assert.That(Gears.Get(GearId.Military).Armor, Is.GreaterThan(Gears.Get(GearId.Vest).Armor));
        }

        [Test]
        public void ColetesReduzemODanoQueChegaNaVida()
        {
            float Lost(GearId vest) { var p = Vest(vest).Sim.Player; p.Damage(30); return 100 - p.Health; }
            Assert.That(Lost(GearId.Vest), Is.LessThan(Lost(GearId.None)));
            Assert.That(Lost(GearId.Military), Is.LessThan(Lost(GearId.Vest)));
        }

        [Test]
        public void TiroNaCabecaDoiMaisSemCapacete()
        {
            float Lost(GearId vest, bool head) { var p = Vest(vest).Sim.Player; p.Damage(20, head); return 100 - p.Health; }
            TestArena.Near(Lost(GearId.Vest, true), Lost(GearId.Vest, false) * ShieldRules.HeadBonus, 4);
            TestArena.Near(Lost(GearId.Military, true), Lost(GearId.Military, false), 4);
        }

        [Test]
        public void SoOAltoDoCorpoContaComoCabeca()
        {
            var p = new TestArena().Sim.Player;
            Assert.That(p.IsHead(new Vec3(0, p.Pos.Y + 1.65f, 0)), Is.True);
            Assert.That(p.IsHead(new Vec3(0, p.Pos.Y + 1.2f, 0)), Is.False);
            p.Crouched = true;
            Assert.That(p.IsHead(new Vec3(0, p.Pos.Y + 1.05f, 0)), Is.True);
        }

        [Test]
        public void OMilitarDeixaMaisLento()
        {
            float Walk(GearId vest) { var a = Vest(vest); a.Input.Forward = 1; a.Run(1); return -a.Sim.Player.Pos.Z; }
            Assert.That(Walk(GearId.Military), Is.LessThan(Walk(GearId.Vest)));
        }

        [Test]
        public void EscudoDeixaAArmaPrincipalNaBase()
        {
            var p = Shield(WeaponId.Carbine).Sim.Player;
            Assert.That(p.Slots[0], Is.Null);
            Assert.That(p.Weapon.Def.Id, Is.EqualTo(WeaponId.Pistol));
        }

        [Test]
        public void EscudoARodaEATecla1NuncaTrazemArmaGrande()
        {
            var a = Shield(WeaponId.Carbine);
            foreach (var s in new[] { SlotPick.Primary, SlotPick.Next, SlotPick.Next, SlotPick.Prev, SlotPick.Primary }) { a.Input.Slot = s; a.Run(0.5); Assert.That(a.Sim.Player.Weapon.Def.Slot, Is.Not.EqualTo(Weapons.Get(WeaponId.Carbine).Slot)); }
        }

        [Test]
        public void EscudoLevantadoRepeleTirosDeFrente()
        {
            var a = Duel();
            a.Input.Aim = true;
            // Agachado o escudo cobre o corpo todo.
            a.Input.Crouch = true;
            a.Run(25, () => a.Of<ShieldStruck>().Count >= 4);
            Assert.That(a.Of<ShieldStruck>().Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(a.Of<PlayerHit>().Count, Is.EqualTo(0));
            Assert.That(a.Of<ShieldStruck>().All(e => e.Raised), Is.True);
            a.Input.Aim = false;
            Assert.That(a.Run(30, () => a.Of<PlayerHit>().Count > 0), Is.True);
        }

        [Test]
        public void EscudoNaoProtegeAsCostas()
        {
            var a = Duel(10);
            a.Input.Aim = true;
            Assert.That(a.Run(30, () => a.Of<PlayerHit>().Count > 0), Is.True);
            Assert.That(a.Of<ShieldStruck>().Count, Is.EqualTo(0));
        }

        [Test]
        public void EscudoLevantadoNaoAtiraAbaixadoAtira()
        {
            var a = Shield();
            a.Input.Aim = true; a.Run(ShieldRules.GuardTime + 0.1);
            a.Input.Fire = true; a.Run(0.5);
            Assert.That(a.Of<PlayerShot>().Count, Is.EqualTo(0));
            a.Input.Aim = a.Input.Fire = false; a.Run(ShieldRules.GuardTime + 0.1);
            a.Input.Fire = true; a.Run(0.1);
            Assert.That(a.Of<PlayerShot>().Count, Is.EqualTo(1));
        }

        [Test]
        public void EscudoAndaMaisDevagarSemCorrer()
        {
            float Walk(bool shield, bool aim) { var a = new TestArena(loadout: k => k.Shield = shield); a.Input.Aim = aim; a.Run(0.3); a.Input.Forward = 1; a.Input.Sprint = aim; a.Run(1); return -a.Sim.Player.Pos.Z; }
            float free = Walk(false, false), down = Walk(true, false), up = Walk(true, true);
            Assert.That(down, Is.LessThan(free * 0.9f));
            Assert.That(up, Is.LessThan(down * 0.8f));
            Assert.That(up, Is.GreaterThan(1));
        }

        [Test]
        public void EscudoBaixaSozinhoParaRecarregar()
        {
            var a = Shield(); var p = a.Sim.Player;
            a.Input.Aim = true; a.Run(0.4);
            p.Weapon.Ammo = 0; a.Run(0.5);
            Assert.That(p.Weapon.Reloading, Is.EqualTo(0));
            Assert.That(p.Guard, Is.EqualTo(1));
            a.Input.Reload = true; a.Run(0.4);
            Assert.That(p.Weapon.Reloading, Is.GreaterThan(0));
            Assert.That(p.Guard, Is.EqualTo(0));
        }

        [Test]
        public void ComAFacaOBotaoDireitoLevantaOEscudo()
        {
            var a = Shield().Draw();
            a.Input.Aim = true; a.Run(0.5);
            Assert.That(a.Of<SwingStart>().Count, Is.EqualTo(0));
            Assert.That(a.Sim.Player.Guard, Is.EqualTo(1));
        }

        [Test]
        public void EscudoSeguraAExplosaoDeFrente()
        {
            float Lost(bool shield)
            {
                var a = new TestArena(loadout: k => k.Shield = shield); a.Input.Aim = true; a.Run(0.4);
                a.Sim.Grenades.Throw(GrenadeId.Frag, new Vec3(0, 1, -3), new Vec3(0, 1, -3), Vec3.Zero); a.Run(2);
                return 100 - a.Sim.Player.Health;
            }
            Assert.That(Lost(true), Is.LessThan(Lost(false) * 0.5f));
        }
    }
}
