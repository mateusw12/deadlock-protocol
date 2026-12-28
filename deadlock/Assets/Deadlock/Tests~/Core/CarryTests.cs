using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Pegar, bater e arremessar objetos do cenário.</summary>
    public class CarryTests
    {
        private const float Dt = SimulationRules.FixedDt;

        /// <summary>Um objeto a 1,2 m do jogador, já na mira.</summary>
        private static TestArena With(string id, EnemySpawn[] foes = null, Action<LevelBuilder> build = null, Action<Loadout> loadout = null)
        {
            var a = new TestArena(foes, loadout, b => { b.Prop(id, 0, 0, -1.2, 0); build?.Invoke(b); });
            foreach (var e in a.Sim.Enemies) e.Frozen = true;
            var size = Props.Get(id).Size; a.Input.Pitch = MathF.Atan2(size.Y / 2 - 1.6f, 1.2f);
            a.Run(0.3); a.Events.Clear();
            return a;
        }
        private static void Press(TestArena a) { a.Input.Interact = true; a.Run(Dt); a.Input.Interact = false; a.Run(Dt); }
        private static TestArena Take(TestArena a) { Press(a); Assert.That(a.Sim.Humans[0].Carry, Is.Not.Null); a.Input.Pitch = 0; a.Run(0.1); return a; }
        private static void Blow(TestArena a) { a.Input.Fire = true; a.Run(Dt); a.Input.Fire = false; a.Run(1.2); }
        private static void Throw(TestArena a, double wind = 0.8) { a.Input.Aim = true; a.Run(wind); a.Input.Aim = false; a.Run(Dt); }
        private static Vec3 At(TestArena a, LooseItem o) => a.Sim.Phys.GetPose(o.Body).Pos;

        [Test]
        public void TodaFichaEDeObjetoSolto()
        {
            foreach (string id in CarryDef.Ids) Assert.That(Props.Get(id).Mass, Is.GreaterThan(0), id);
        }

        [Test]
        public void PegaGuardaAArmaEDevolveAoSoltar()
        {
            var a = With("cafe_chair"); var h = a.Sim.Humans[0]; var p = a.Sim.Player;
            Assert.That(h.NearThing, Is.Not.Null);
            Take(a);
            var o = h.Carry.Item; int ammo = p.Weapon.Ammo;
            Blow(a);
            Assert.That(p.Weapon.Ammo, Is.EqualTo(ammo), "a arma não atira com as mãos ocupadas");
            Assert.That(a.Of<PlayerShot>(), Is.Empty);
            Press(a);
            Assert.That(h.Carry, Is.Null);
            a.Run(1.5);
            var at = At(a, o);
            Assert.That(at.Z, Is.InRange(-1.8f, -0.6f)); Assert.That(at.Y, Is.InRange(0.2f, 0.6f));
            a.Input.Fire = true; a.Run(0.2); a.Input.Fire = false;
            Assert.That(a.Of<PlayerShot>(), Is.Not.Empty);
        }

        [Test]
        public void TrocarDeArmaLargaOObjeto()
        {
            var a = Take(With("cafe_chair"));
            a.Input.Slot = SlotPick.Sidearm; a.Run(Dt);
            Assert.That(a.Sim.Humans[0].Carry, Is.Null); Assert.That(a.Sim.Player.Active, Is.EqualTo(1));
        }

        [Test]
        public void CadeiraBateEQuebraNaTerceira()
        {
            var a = Take(With("cafe_chair", new[] { TestArena.Foe(0, -1.7f, MathF.PI) }));
            var e = a.Sim.Enemies[0]; e.Health = 1000; float was = e.Health + e.Armor; e.Pos = new Vec3(0, e.Pos.Y, -1.7f); e.Sync();
            Blow(a);
            var hit = a.Of<EnemyHit>().Single();
            Assert.That(hit.Blunt, Is.True); Assert.That(was - e.Health - e.Armor, Is.EqualTo(40).Within(1)); Assert.That(a.Sim.Humans[0].Carry, Is.Not.Null);
            for (int i = 0; i < 2; i++) { e.Pos = new Vec3(0, e.Pos.Y, -1.7f); e.Sync(); Blow(a); }
            Assert.That(a.Of<PropBreak>(), Has.Count.EqualTo(1)); Assert.That(a.Sim.Humans[0].Carry, Is.Null);
        }

        [Test]
        public void CadeiraArremessadaFereEAtordoaESeDesfaz()
        {
            var a = Take(With("cafe_chair", new[] { TestArena.Foe(0, -7, MathF.PI) }));
            var e = a.Sim.Enemies[0]; e.Health = 1000; float was = e.Health + e.Armor;
            Throw(a); a.Run(1.5);
            Assert.That(a.Of<EnemyHit>(), Has.Count.EqualTo(1)); Assert.That(was - e.Health - e.Armor, Is.InRange(25, 46));
            Assert.That(a.Of<EnemyStunned>(), Is.Not.Empty); Assert.That(a.Of<PropBreak>(), Has.Count.EqualTo(1));
        }

        [Test]
        public void ForcaJuntadaMandaMaisLonge()
        {
            float Far(double wind) { var a = Take(With("trash_can")); var o = a.Sim.Humans[0].Carry.Item; Throw(a, wind); a.Run(3); return -At(a, o).Z; }
            Assert.That(Far(0.8), Is.GreaterThan(Far(0.05) + 1.5f));
        }

        [Test]
        public void OPneuRolaEOBarrilDeLixoPara()
        {
            float Far(string id, out float low) { var a = Take(With(id)); var o = a.Sim.Humans[0].Carry.Item; Throw(a); float y = 9; a.AfterStep = () => y = MathF.Min(y, At(a, o).Y); a.Run(1.6); low = y; return -At(a, o).Z; }
            float tyre = Far("old_tyre", out float up), can = Far("trash_can", out _);
            Assert.That(tyre, Is.GreaterThan(can + 2)); Assert.That(up, Is.GreaterThan(0.2f), "em pé enquanto rola");
        }

        [Test]
        public void ObjetoPesadoNaoDeixaCorrer()
        {
            var a = Take(With("old_tyre")); a.Input.Forward = -1; a.Run(0.3); a.Input.Forward = 1; a.Input.Sprint = true; a.Run(0.8);
            Assert.That(a.Sim.Player.Sprinting, Is.False);
            float slow = Mathx.Hypot(a.Sim.Player.Vel.X, a.Sim.Player.Vel.Z);
            a = Take(With("cardboard_box_01")); a.Input.Forward = 1; a.Input.Sprint = true; a.Run(0.8);
            Assert.That(a.Sim.Player.Sprinting, Is.True); Assert.That(Mathx.Hypot(a.Sim.Player.Vel.X, a.Sim.Player.Vel.Z), Is.GreaterThan(slow + 1));
        }

        private static void Shoot(TestArena a, float amount, float z)
        {
            var hurt = typeof(Simulation).GetMethod("HurtPlayer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); var by = a.Sim.Enemies[0]; var p = a.Sim.Player; a.Sim.Me.Safe = false; var chest = p.Pos + new Vec3(0, 1.1f, 0);
            hurt.Invoke(a.Sim, new object[] { a.Sim.Humans[0], amount, new Vec3(0, 0, z), (Vec3?)chest, new Vec3(0, 0, -MathF.Sign(z)), new Author(by, by.Def.Weapon), 0f, (Vec3?)chest, false, false });
        }

        [Test]
        public void OCaixoteSeguraParteDoTiroSoDeFrente()
        {
            float Lost(float z) { var a = Take(With("wooden_crate_01", new[] { TestArena.Foe(0, -10) })); var p = a.Sim.Player; float was = p.Health + p.Armor; Shoot(a, 20, z); return was - p.Health - p.Armor; }
            float front = Lost(-10), back = Lost(10);
            Assert.That(front, Is.EqualTo(back / 2).Within(0.6f));
        }

        [Test]
        public void OCaixoteSeDesfazDeTantoTiroEAsMaosFicamLivres()
        {
            var a = Take(With("wooden_crate_01", new[] { TestArena.Foe(0, -10) })); a.Sim.Player.Health = 1000;
            for (int i = 0; i < 6; i++) Shoot(a, 20, -10);
            Assert.That(a.Of<PropBreak>().Count + a.Sim.Drain().OfType<PropBreak>().Count(), Is.EqualTo(1)); Assert.That(a.Sim.Humans[0].Carry, Is.Null);
        }

        [Test]
        public void BotijaoLevadoEstouraComTiro()
        {
            var a = Take(With("propane_tank", new[] { TestArena.Foe(0, -10) }));
            for (int i = 0; i < 8; i++) Shoot(a, 20, -10);
            a.Run(0.3);
            Assert.That(a.Of<GrenadeBurst>(), Is.Not.Empty); Assert.That(a.Sim.Humans[0].Carry, Is.Null);
        }

        [Test]
        public void NenhumObjetoAtravessaChaoOuParede()
        {
            foreach (string id in CarryDef.Ids)
            {
                var a = Take(With(id, build: b => b.Box(new Vec3(0, 1.5f, -5f), new Vec3(12, 3, 0.2f), "concrete"))); var o = a.Sim.Humans[0].Carry.Item;
                Throw(a); a.Run(2.5);
                if (a.Of<PropBreak>().Count + a.Of<CanisterBurst>().Count > 0) continue;
                var at = At(a, o); Assert.That(at.Z, Is.GreaterThan(-5), id); Assert.That(at.Y, Is.GreaterThan(0), id);
            }
        }

        [Test]
        public void EncostadoNaParedeSoltaDoLadoDeCa()
        {
            var a = Take(With("cafe_table", build: b => b.Box(new Vec3(0, 1.5f, -2.4f), new Vec3(12, 3, 0.2f), "concrete"))); var o = a.Sim.Humans[0].Carry.Item;
            a.Input.Forward = 1; a.Run(1.5); a.Input.Forward = 0; Press(a); a.Run(1.5);
            var at = At(a, o); Assert.That(at.Z, Is.GreaterThan(-2.4f)); Assert.That(at.Y, Is.GreaterThan(0));
        }

        [Test]
        public void QuemCaiLargaOObjeto()
        {
            var a = Take(With("cafe_chair", new[] { TestArena.Foe(0, -10) })); Shoot(a, 9999, 10); a.Run(0.1);
            Assert.That(a.Sim.Player.Alive, Is.False); Assert.That(a.Sim.Humans[0].Carry, Is.Null); Assert.That(a.Sim.Player.Load, Is.Null);
        }

        [Test]
        public void OBotDesviaDoQueVemVoando()
        {
            var a = Take(With("trash_can", new[] { TestArena.Foe(0, -9, MathF.PI) })); var e = a.Sim.Enemies[0]; a.Sim.Player.Health = 5000;
            e.Frozen = false; e.OnDamaged(a.Sim.Me); bool fled = false, gone = false;
            // A mira acompanha o bot até o arremesso; depois ele tem de sair do lugar.
            a.AfterStep = () => { if (a.Sim.Humans[0].Carry != null) a.Input.Yaw = MathF.Atan2(-(e.Pos.X - a.Sim.Player.Pos.X), -(e.Pos.Z - a.Sim.Player.Pos.Z)); else gone = true; if (!gone) Assert.That(e.Fleeing, Is.LessThanOrEqualTo(0)); fled |= gone && e.Fleeing > 0; };
            Throw(a); a.Run(0.7);
            Assert.That(fled, Is.True);
        }

        [Test]
        public void OBotDoDificilJogaOQueEstaAoLado()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -6, MathF.PI) }, k => { var s = StatsRules.ComputeStats(); s.MaxHealth = 50000; k.Stats = s; }, b => { b.Prop("cafe_chair", 0.9, 0, -6, 0).Prop("cafe_chair", -0.9, 0, -6, 0).Prop("cafe_chair", 0, 0, -7, 0).Prop("trash_can", 0, 0, -4.9, 0); });
            var e = a.Sim.Enemies[0]; e.Doctrine = new Doctrine { Caution = 0, NadeFrag = 0, NadeFlash = 0, NadeSmoke = 0 }; e.Health = 5000; e.OnDamaged(a.Sim.Me);
            Assert.That(a.Run(25, () => a.Of<PropThrown>().Any(x => x.By == e.Id)), Is.True);
            a.Run(1); Assert.That(e.Hauling, Is.False);
        }
    }
}
