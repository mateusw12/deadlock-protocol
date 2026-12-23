using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/shock.test.ts (força e atordoamento estão em ShockForceTests; o corpo mole é só da apresentação)
    public class ShockPlayTests
    {
        private const double Dt = 1.0 / 60;

        /// <summary>Estoura já: sem pavio, ninguém tem tempo de fugir.</summary>
        private static void Boom(TestArena a, float x, float z, float y = 0.2f) { a.Sim.Grenades.Throw(GrenadeId.Frag, new Vec3(x, 1, z), new Vec3(x, y, z), Vec3.Zero).Fuse = 0; a.Run(Dt); }
        private static void Tough(TestArena a) { foreach (var e in a.Sim.Enemies) e.Health = 1e6f; a.Sim.Player.Health = 1e6f; }

        [Test]
        public void QuemMorreEArremessadoParaLongeDoCentro()
        {
            var a = new TestArena(new[] { TestArena.Foe(1.5f, -10), TestArena.Foe(-3.6f, -10), TestArena.Foe(0, -7) });
            foreach (var e in a.Sim.Enemies) e.Health = 1;
            Boom(a, 0, -10);
            var dead = a.Of<EnemyDeath>();
            Assert.That(dead.Count, Is.EqualTo(3));
            foreach (var d in dead) { Assert.That(d.Blast, Is.True); Assert.That(d.Dir.X * d.P.X + d.Dir.Z * (d.P.Z + 10), Is.GreaterThan(0.5f)); Assert.That(d.Dir.Y, Is.GreaterThan(0.2f)); }
            Assert.That(dead[0].Power, Is.GreaterThan(dead[1].Power));
            Assert.That(dead[1].Power, Is.GreaterThan(4.5f));
        }

        [Test]
        public void QuemSobreviveEEmpurradoEVoltaALutar()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10, MathF.PI) }); var e = a.Sim.Enemies[0];
            Assert.That(a.Run(4, () => e.State == AIState.Attack), Is.True);
            Tough(a);
            float x = e.Pos.X, z = e.Pos.Z;
            Boom(a, x, z + 2.5f);
            float seconds = a.Of<EnemyStunned>()[0].Seconds;
            Assert.That(seconds, Is.GreaterThan(0.8f));
            Assert.That(e.Reel, Is.GreaterThan(0.5f));
            a.Events.Clear();
            a.Run(seconds - 0.1);
            Assert.That(a.Of<EnemyShot>().Count, Is.EqualTo(0));
            Assert.That(z - e.Pos.Z, Is.GreaterThan(0.6f));
            Assert.That(z - e.Pos.Z, Is.LessThan(3));
            Assert.That(a.Run(4, () => e.State == AIState.Attack), Is.True);
            Assert.That(a.Run(4, () => a.Of<EnemyShot>().Count > 0), Is.True);
            Assert.That(e.Reel, Is.EqualTo(0));
        }

        [Test]
        public void NaoSaiDoPisoCaminhavelNemFicaPreso()
        {
            // Quarto apertado: paredes finas, uma caixa no meio e o vazio do outro lado.
            var a = new TestArena(new[] { TestArena.Foe(0, -10) }, build: b => b.Wall(-2, -12, 2, -12, 0, 3, "concrete").Wall(2, -12, 2, -8, 0, 3, "concrete").Wall(-2, -12, -2, -8, 0, 3, "concrete").Block(0.5, 0, -11, 1.1, 1, -10.4, "concrete"));
            var e = a.Sim.Enemies[0]; var nav = a.Sim.Nav;
            Tough(a);
            for (int k = 0; k < 24; k++)
            {
                float t = k * 2.4f;
                Boom(a, e.Pos.X + MathF.Cos(t) * 0.6f, e.Pos.Z + MathF.Sin(t) * 0.6f);
                for (int i = 0; i < 40; i++)
                {
                    a.Run(Dt);
                    Assert.That(nav.Walkable(e.Pos), Is.True, $"estouro {k}");
                    if (e.Pos.Z < -8.3f) Assert.That(MathF.Abs(e.Pos.X), Is.LessThan(1.8f));
                    Assert.That(e.Pos.Z, Is.GreaterThan(-11.8f));
                }
                Assert.That(nav.FindPath(e.Pos, new Vec3(0, 0, -3)).Count, Is.GreaterThan(1), $"saída {k}");
            }
            a.Run(3);
            Assert.That(e.Stunned, Is.EqualTo(0));
        }

        [Test]
        public void ParedeProtegeDoEmpurrao()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10) }, build: b => b.Wall(-4, -9, 4, -9, 0, 3, "concrete")); var e = a.Sim.Enemies[0]; float z = e.Pos.Z;
            Boom(a, 0, -8);
            Assert.That(e.Reel, Is.EqualTo(0));
            Assert.That(a.Of<EnemyStunned>().Count, Is.EqualTo(0));
            TestArena.Near(e.Pos.Z, z, 1);
        }

        // A web força `friendly` num campo de campanha; aqui o aliado vem de uma Partida Livre em piso vazio.
        [TestCase(false)]
        [TestCase(true)]
        public void SemFogoAmigoAliadoNaoSenteNada(bool friendly)
        {
            var b = new LevelBuilder();
            b.Floor(-20, -20, 20, 20, "concrete");
            var level = MatchConfigRules.FreeLevel(Levels.Get(0), BotSkill.Normal).Clone();
            level.Solids = b.Solids; level.Props = b.Props; level.Fixtures = b.Fixtures; level.Lights = new System.Collections.Generic.List<LevelLight>(); level.Shafts = new System.Collections.Generic.List<LightShaft>(); level.Pickups = new System.Collections.Generic.List<PickupDef>();
            level.BoundsMin = new Vec3(-20, -2, -20); level.BoundsMax = new Vec3(20, 6, 20); level.StartP = Vec3.Zero; level.StartYaw = 0;
            var sim = new Simulation(level, new Loadout(), 9, new MatchConfig { PerTeam = 2, FriendlyFire = friendly });
            var ally = sim.Enemies.First(q => q.Team == 0);
            var foes = sim.Enemies.Where(q => q.Team == 1).ToList();
            foreach (var f in foes) { f.Frozen = true; f.Pos = new Vec3(f == foes[0] ? -18 : 18, 0, 18); f.Sync(); }
            sim.Player.Pos = new Vec3(0, 0.02f, 10);
            ally.Pos = new Vec3(0, 0, -10); ally.Yaw = 0; ally.Safe = false; ally.Sync();
            ally.Health = 1e6f;
            sim.Drain();
            float z = ally.Pos.Z;
            sim.Grenades.Throw(GrenadeId.Frag, new Vec3(0, 1, -8), new Vec3(0, 0.2f, -8), Vec3.Zero).Fuse = 0;
            var input = new PlayerInput(); int stunned = 0;
            for (int i = 0; i < 25; i++) { sim.Step(input); stunned += sim.Drain().OfType<EnemyStunned>().Count(); }
            Assert.That(ally.Health < 1e6f, Is.EqualTo(friendly));
            Assert.That(stunned > 0, Is.EqualTo(friendly));
            Assert.That(z - ally.Pos.Z > 0.3f, Is.EqualTo(friendly));
        }

        [Test]
        public void BarrilTambemArremessa()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10) }, build: b => b.Prop("barrel_01", 0, 0, -8));
            a.Sim.Enemies[0].Health = 1;
            Boom(a, 0, -4.6f); a.Run(0.6);
            Assert.That(a.Of<GrenadeBurst>().Count, Is.GreaterThan(1));
            Assert.That(a.Of<EnemyDeath>().FirstOrDefault()?.Blast, Is.True);
        }

        [Test]
        public void JogadorEEmpurradoParaLongeEPousa()
        {
            var a = new TestArena(); var p = a.Sim.Player;
            Tough(a); a.Run(0.2);
            Boom(a, 0, -3); a.Run(0.1);
            Assert.That(p.Pos.Y, Is.GreaterThan(0.1f));
            a.Run(1.5);
            Assert.That(p.Pos.Z, Is.GreaterThan(0.8f));
            Assert.That(p.Pos.Z, Is.LessThan(5));
            Assert.That(p.Grounded, Is.True);
            Assert.That(Mathx.Hypot(p.Vel.X, p.Vel.Z), Is.LessThan(0.1f));
        }

        [Test]
        public void JogadorNaoAtravessaParedeFina()
        {
            var a = new TestArena(build: b => b.Wall(-4, 0.8, 4, 0.8, 0, 4, "concrete"));
            Tough(a);
            for (int i = 0; i < 6; i++) { Boom(a, 0, a.Sim.Player.Pos.Z - 0.8f); a.Run(0.05); Assert.That(a.Sim.Player.Pos.Z, Is.LessThan(0.8f)); }
            a.Run(1);
            Assert.That(a.Sim.Player.Pos.Z, Is.LessThan(0.8f));
        }

        [Test]
        public void AvisaAIntensidade()
        {
            float Felt(float d, bool wall = false)
            {
                var a = new TestArena(build: b => { if (wall) b.Wall(-4, -1, 4, -1, 0, 4, "concrete"); }); Tough(a); Boom(a, 0, -d); a.Run(0.3);
                if (wall) Assert.That(MathF.Abs(a.Sim.Player.Pos.Z), Is.LessThan(0.02f));
                return a.Of<Shocked>().FirstOrDefault()?.Strength ?? 0;
            }
            Assert.That(Felt(1.5f), Is.GreaterThan(0.9f));
            Assert.That(Felt(9), Is.LessThan(0.3f));
            Assert.That(Felt(9), Is.GreaterThan(0));
            Assert.That(Felt(16), Is.EqualTo(0));
            Assert.That(Felt(2.5f, true), Is.LessThan(Felt(2.5f) * 0.35f));
        }

        [Test]
        public void MesmaEntradaMesmoResultado()
        {
            string Go()
            {
                var a = new TestArena(new[] { TestArena.Foe(1, -9), TestArena.Foe(-2, -11) }); Tough(a); Boom(a, 0, -4); a.Run(2);
                var p = a.Sim.Player.Pos;
                return $"{p.X:R} {p.Y:R} {p.Z:R} " + string.Join(" ", a.Sim.Enemies.Select(e => $"{e.Pos.X:R} {e.Pos.Y:R} {e.Pos.Z:R}"));
            }
            Assert.That(Go(), Is.EqualTo(Go()));
        }
    }
}
