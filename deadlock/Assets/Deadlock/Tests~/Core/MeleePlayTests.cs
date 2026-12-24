using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/melee.test.ts (o ritmo está em MeleeRhythmTests)
    public class MeleePlayTests
    {
        /// <summary>Yaw π olha para o jogador (+Z); 0, de costas.</summary>
        private const float Front = MathF.PI, Back = 0;

        private static float Hurt(TestArena a) { var e = a.Sim.Enemies[0]; return e.Def.Health + e.Def.Armor - e.Health - e.Armor; }
        private static TestArena One(EnemyKind kind = EnemyKind.Scout, WeaponId melee = WeaponId.Knife) => new TestArena(new[] { TestArena.Foe(0, -8, Back, kind) }, k => k.Melee = melee).Draw();

        [Test]
        public void CorteDeFrenteTira40EAEstocada65()
        {
            var a = One().Face(1.5f, Front); a.Slash();
            TestArena.Near(Hurt(a), 40);
            var b = One().Face(1.4f, Front); b.Stab();
            TestArena.Near(Hurt(b), 65);
        }

        [Test]
        public void AEstocadaAlcancaMenosQueOCorte()
        {
            float At(float d, bool stab, WeaponId melee = WeaponId.Knife) { var a = One(melee: melee).Face(d, Front); if (stab) a.Stab(); else a.Slash(); return Hurt(a); }
            // O corpo tem 0,32 m de raio e a cabeça 0,17: a distância é até o centro.
            Assert.That(At(1.8f, false), Is.GreaterThan(0));
            Assert.That(At(1.8f, true), Is.EqualTo(0));
            Assert.That(At(2.4f, false), Is.EqualTo(0));
            Assert.That(At(1.85f, false, WeaponId.Karambit), Is.EqualTo(0));
        }

        /// <summary>Inimigo que não reage, a `d` metros, deslizando a `vx` para o lado e `vz` para longe, com a mira no peito. Devolve o dano.</summary>
        private static float Drift(bool stab, float d, float vx = 0, float vz = 0, float off = 0)
        {
            var a = One(EnemyKind.Heavy); var e = a.Sim.Enemies[0];
            e.Frozen = true;
            a.Face(d, Front); e.Pos = new Vec3(e.Pos.X + off, e.Pos.Y, e.Pos.Z); e.Sync(); a.Sim.Phys.Step(SimulationRules.FixedDt);
            a.Input.Pitch = MathF.Atan2(-0.4f, d);
            a.AfterStep = () => { e.Pos = new Vec3(e.Pos.X + vx * SimulationRules.FixedDt, e.Pos.Y, e.Pos.Z - vz * SimulationRules.FixedDt); e.Sync(); };
            if (stab) a.Stab(); else a.Slash();
            return Hurt(a);
        }

        [Test]
        public void EstocadaNaMiraAcertaQuemAndaDeLadoOuRecua()
        {
            foreach (float v in new[] { -4.6f, -3, 3, 4.6f }) foreach (float d in new[] { 0.9f, 1.2f, 1.5f }) Assert.That(Drift(true, d, v), Is.EqualTo(65).Within(0.005), $"{v} m/s a {d} m");
            TestArena.Near(Drift(true, 1.2f, 0, 3), 65);
        }

        [Test]
        public void QuemEntraNoArcoComALaminaAindaPassandoEFeridoUmaVez()
        {
            TestArena.Near(Drift(false, 1.4f, -6, 0, 1.45f), 40);
            Assert.That(Drift(false, 1.4f, 0, 0, 1.45f), Is.EqualTo(0));
        }

        [Test]
        public void ContinuaSendoAtaqueDePerto()
        {
            Assert.That(Drift(false, 2.1f), Is.GreaterThan(0));
            Assert.That(Drift(false, 2.4f), Is.EqualTo(0));
            Assert.That(Drift(true, 1.75f), Is.GreaterThan(0));
            Assert.That(Drift(true, 2), Is.EqualTo(0));
        }

        [Test]
        public void SegurarOCorteNaoInterrompeACorrida()
        {
            var a = new TestArena().Draw();
            a.Input.Forward = 1; a.Input.Sprint = true; a.Input.Fire = true; a.Run(0.5);
            Assert.That(a.Sim.Player.Sprinting, Is.True);
            a.Input.Slot = SlotPick.Sidearm; a.Run(0.5);
            Assert.That(a.Sim.Player.Sprinting, Is.False);
        }

        [Test]
        public void ParedeProtegeFazBarulhoDeLaminaENaoGastaMunicao()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -8, Back) }, build: b => b.Block(-2, 0, -7.2, 2, 3, -7.1, "corrugated")).Draw().Face(1.5f, Front);
            a.Slash(); a.Input.Aim = false; a.Run(1); a.Stab();
            Assert.That(Hurt(a), Is.EqualTo(0));
            Assert.That(a.Of<Impact>().Select(i => (i.Blade, i.Surface)), Is.EqualTo(new[] { (true, SurfaceKind.Metal), (true, SurfaceKind.Metal) }));
            Assert.That(a.Sim.Player.Slots[1].Ammo, Is.EqualTo(14));
        }

        [Test]
        public void GolpeNoVazioNaoAcertaNada()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, 5, Front) }).Draw(); a.Slash();
            Assert.That((a.Of<SwingStart>().Count, a.Of<Impact>().Count, a.Of<EnemyHit>().Count), Is.EqualTo((1, 0, 0)));
        }

        [Test]
        public void EstocadaPelasCostasMataInimigoComumMasACouracaResiste()
        {
            foreach (var kind in new[] { EnemyKind.Scout, EnemyKind.Marksman })
            {
                var a = new TestArena(new[] { TestArena.Foe(0, -8, Back, kind) }, health: 1.2f).Draw().Face(1.4f, Back); a.Stab();
                Assert.That(a.Sim.Enemies[0].Alive, Is.False, kind.ToString());
            }
            var h = One(EnemyKind.Heavy).Face(1.4f, Back); h.Stab();
            Assert.That(h.Sim.Enemies[0].Alive, Is.True);
            Assert.That(h.Sim.Enemies[0].Health, Is.LessThan(50));
        }

        [Test]
        public void CortePelasCostasDobraODaGarraPassaDisso()
        {
            float BackCut(WeaponId melee) { var a = One(EnemyKind.Heavy, melee).Face(1.4f, Back); a.Slash(); return Hurt(a); }
            TestArena.Near(BackCut(WeaponId.Knife), 80);
            TestArena.Near(BackCut(WeaponId.Karambit), 36 * 2.8);
        }

        [Test]
        public void MirarNaoAbreAMiraComAFaca()
        {
            var a = new TestArena().Draw();
            a.Input.Aim = true; a.Run(0.5);
            Assert.That(a.Sim.Player.Aim, Is.EqualTo(0));
            a.Input.Aim = false; a.Input.Forward = 1; a.Run(1);
            float knife = Mathx.Hypot(a.Sim.Player.Vel.X, a.Sim.Player.Vel.Z);
            a.Input.Slot = SlotPick.Sidearm; a.Run(1);
            Assert.That(knife, Is.GreaterThan(Mathx.Hypot(a.Sim.Player.Vel.X, a.Sim.Player.Vel.Z) * 1.05f));
        }

        [Test]
        public void FacaNaoAlertaQuemEstaLongeTiroAlerta()
        {
            EnemySpawn[] Spawns() => new[] { TestArena.Foe(0, -8, Back), TestArena.Foe(6, -13, Back) };
            var a = new TestArena(Spawns()).Draw().Face(1.4f, Back); a.Stab(); a.Run(1);
            Assert.That(a.Sim.Enemies.Select(e => (e.Alive, e.State)), Is.EqualTo(new[] { (false, AIState.Dead), (true, AIState.Patrol) }));
            var g = new TestArena(Spawns()); g.Input.Fire = true; g.Run(0.1);
            Assert.That(g.Sim.Enemies[1].State, Is.EqualTo(AIState.Alert));
        }

        /// <summary>Segue agachado atrás de um guarda em patrulha até ficar ao alcance.</summary>
        private static TestArena Sneak(bool crouch, params Vec3[] patrol)
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -6, Back, EnemyKind.Scout, patrol) }).Draw(); var p = a.Sim.Player; var e = a.Sim.Enemies[0];
            a.Input.Crouch = crouch; a.Input.Forward = 1;
            a.Run(14, () =>
            {
                a.Input.Yaw = MathF.Atan2(-(e.Pos.X - p.Pos.X), -(e.Pos.Z - p.Pos.Z));
                a.Input.Pitch = MathF.Atan2(e.Pos.Y + 1.3f - p.EyeY, Vec3.Flat(e.Pos, p.Pos));
                return e.Awareness > 0 || Vec3.Flat(e.Pos, p.Pos) < 1.35f;
            });
            a.Stab();
            return a;
        }

        [Test]
        public void DaParaChegarAgachadoPorTrasEMatarSemSerVisto()
        {
            foreach (var patrol in new[] { new Vec3[0], new[] { new Vec3(0, 0, -17) } })
            {
                var a = Sneak(true, patrol);
                Assert.That(a.Of<EnemyDeath>().Count, Is.EqualTo(1), $"patrulha {patrol.Length}");
                Assert.That(a.Of<EnemySpotted>(), Is.Empty);
            }
        }

        // tests/blood.test.ts: o que a simulação informa (o resto é desenho).
        [Test]
        public void OAcertoInformaRumoEVidaPerdidaProtegidoNaoGeraAcerto()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -5) }); var e = a.Sim.Enemies[0]; var at = e.Pos; float life = e.Health; var z = new Vec3(0, 0, -1);
            e.Safe = true; a.Sim.HurtEnemy(0, 20, false, at, z);
            Assert.That(a.Sim.Drain().OfType<EnemyHit>().Any(), Is.False);
            e.Safe = false; a.Sim.HurtEnemy(0, 20, false, at, z);
            var hit = a.Sim.Drain().OfType<EnemyHit>().First();
            Assert.That((hit.Dir, hit.Dealt), Is.EqualTo((z, life - e.Health)));
            Assert.That(e.Health, Is.LessThan(life));
        }

        [Test]
        public void FacaEExplosaoTambemSangramNoRumoDoGolpe()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -5) }, health: 4).Draw().Face(1.2f, 0); var e = a.Sim.Enemies[0];
            a.Slash();
            var cut = a.Of<EnemyHit>()[0];
            Assert.That(cut.Dealt, Is.GreaterThan(0)); Assert.That(cut.Dir.Z, Is.LessThan(-0.9f));
            typeof(Simulation).GetMethod("Blast", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(a.Sim, new object[] { new Vec3(e.Pos.X - 2, 0.3f, e.Pos.Z), new Author(a.Sim.Me, GrenadeId.Frag), ShockRules.FragBlast });
            var boom = a.Sim.Drain().OfType<EnemyHit>().FirstOrDefault();
            Assert.That(boom?.Dealt, Is.GreaterThan(0)); Assert.That(boom?.Dir.X, Is.GreaterThan(0.8f));
        }

        [Test]
        public void TeclasEscolhemOEspacoEEspacoVazioNaoFazNada()
        {
            var a = new TestArena(); var p = a.Sim.Player;
            a.Input.Slot = SlotPick.Primary; a.Run(0.1); Assert.That(p.Active, Is.EqualTo(1));
            a.Input.Slot = SlotPick.Melee; a.Run(0.6); Assert.That(p.Weapon.Def.Id, Is.EqualTo(WeaponId.Knife));
            var b = new TestArena(loadout: k => { k.Primary = WeaponId.Smg; k.Melee = WeaponId.Karambit; });
            foreach (var (slot, id) in new[] { (SlotPick.Melee, WeaponId.Karambit), (SlotPick.Sidearm, WeaponId.Pistol), (SlotPick.Primary, WeaponId.Smg) }) { b.Input.Slot = slot; b.Run(0.1); Assert.That(b.Sim.Player.Weapon.Def.Id, Is.EqualTo(id)); }
        }

        [Test]
        public void ARodaDaAVoltaEQVoltaAoAnterior()
        {
            var b = new TestArena(loadout: k => k.Primary = WeaponId.Smg); var p = b.Sim.Player; var seen = new List<int>();
            foreach (var s in new[] { SlotPick.Next, SlotPick.Next, SlotPick.Next, SlotPick.Prev, SlotPick.Last, SlotPick.Last }) { b.Input.Slot = s; b.Run(0.05); seen.Add(p.Active); }
            Assert.That(seen, Is.EqualTo(new[] { 1, 2, 0, 2, 0, 2 }));
            var a = new TestArena(); a.Input.Slot = SlotPick.Next; a.Run(0.05); a.Input.Slot = SlotPick.Next; a.Run(0.05);
            Assert.That(a.Sim.Player.Active, Is.EqualTo(1));
        }

        [Test]
        public void CliqueNoFimDoSaqueSaiQuandoAFacaChega()
        {
            var a = new TestArena(); a.Input.Slot = SlotPick.Melee; a.Run(0.3);
            a.Input.Fire = true; a.Run(0.05); a.Input.Fire = false;
            Assert.That(a.Of<SwingStart>().Count, Is.EqualTo(0));
            a.Run(0.5);
            Assert.That(a.Of<SwingStart>().Count, Is.EqualTo(1));
        }

        [Test]
        public void NaoGolpeiaDuranteOSaqueNemAtiraComAFaca()
        {
            var a = new TestArena(); a.Input.Slot = SlotPick.Melee; a.Input.Fire = true; a.Run(0.3);
            Assert.That(a.Of<SwingStart>().Count, Is.EqualTo(0));
            a.Run(0.5);
            Assert.That(a.Of<SwingStart>().Count, Is.GreaterThan(0));
            Assert.That(a.Of<PlayerShot>().Count, Is.EqualTo(0));
        }
    }
}
