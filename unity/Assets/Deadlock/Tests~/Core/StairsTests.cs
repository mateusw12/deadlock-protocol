using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/stairs.test.ts
    public class StairsTests
    {
        private const double Dt = 1.0 / 60;
        private const float Edge = -3, Rise = 0.19f, Run = 0.32f;
        private const int Treads = 14;

        /// <summary>Altura do olho acima dos pés sem atraso nenhum: topo do corpo menos 14 cm.</summary>
        private static float Lag(Player p) => p.EyeY - (p.Pos.Y + p.Height - 0.14f);
        private static Action<LevelBuilder> Block(float h) => b => b.Block(-3, 0, -14, 3, h, Edge, "concrete");
        /// <summary>Escada de degraus de verdade, sem a rampa invisível das fases.</summary>
        private static void Steps(LevelBuilder b)
        {
            for (int i = 0; i < Treads; i++) b.Block(-2, 0, Edge - (i + 1) * Run, 2, (i + 1) * Rise, Edge - i * Run, "concrete");
            b.Block(-2, 0, -14, 2, Treads * Rise, Edge - Treads * Run, "concrete");
        }
        /// <summary>Jogador correndo: para -Z a partir do chão, ou para +Z a partir do alto.</summary>
        private static TestArena Runner(Action<LevelBuilder> build, float top = 0)
        {
            var a = new TestArena(build: build);
            if (top != 0) { a.Sim.Player.Pos = new Vec3(0, top + 0.02f, -9); a.Input.Yaw = MathF.PI; }
            a.Run(0.3);
            a.Input.Forward = 1; a.Input.Sprint = true;
            return a;
        }
        private struct Track { public float Feet, Eye, Low, High; }
        /// <summary>Maior variação por passo dos pés e do olho, e os extremos do atraso.</summary>
        private static Track Follow(Player p, Action step, double seconds, Action each = null)
        {
            var t = new Track();
            for (int i = 0; i < (int)Math.Round(seconds / Dt); i++)
            {
                float y = p.Pos.Y, e = p.EyeY;
                step();
                t.Feet = MathF.Max(t.Feet, MathF.Abs(p.Pos.Y - y)); t.Eye = MathF.Max(t.Eye, MathF.Abs(p.EyeY - e));
                t.Low = MathF.Min(t.Low, Lag(p)); t.High = MathF.Max(t.High, Lag(p));
                each?.Invoke();
            }
            return t;
        }
        private static Track Follow(TestArena a, double seconds, Action each = null) => Follow(a.Sim.Player, () => a.Run(Dt), seconds, each);

        [TestCase(0f)]
        [TestCase(0.34f)]
        public void DegrauUnicoOsPesSaltamOOlhoDeslizaEOAtrasoSome(float top)
        {
            float feet = 0, eye = 0;
            // O tamanho do salto depende de onde o passo encontra a quina: várias partidas.
            for (int i = 0; i < 8; i++)
            {
                var a = Runner(Block(0.34f), top); var p = a.Sim.Player;
                p.Pos.Z += i * 0.02f;
                var t = Follow(a, 1.6);
                Assert.That(MathF.Abs(p.Pos.Y - (top != 0 ? 0 : 0.34f)), Is.LessThan(0.03f));
                Assert.That(MathF.Abs(Lag(p)), Is.LessThan(0.005f));
                feet = MathF.Max(feet, t.Feet); eye = MathF.Max(eye, t.Eye);
            }
            Assert.That(feet, Is.GreaterThan(0.18f));
            Assert.That(eye, Is.LessThan(0.07f));
        }

        [Test]
        public void OAtrasoSomeEmAte02DepoisDoDegrau()
        {
            var a = Runner(Block(0.34f), 0.34f); var p = a.Sim.Player;
            Assert.That(a.Run(2, () => Lag(p) > 0.15f), Is.True);
            a.Run(0.2);
            Assert.That(MathF.Abs(Lag(p)), Is.LessThan(0.02f));
        }

        [Test]
        public void EscadaAcimaCorrendoOOlhoSobeEmLinhaQuaseContinua()
        {
            var a = Runner(Steps); var p = a.Sim.Player; var ups = new List<float>();
            float e = p.EyeY;
            var t = Follow(a, 1.8, () => { if (p.Pos.Y > 0.6f && p.Pos.Y < 2.2f) ups.Add(p.EyeY - e); e = p.EyeY; });
            Assert.That(p.Pos.Y, Is.GreaterThan(2.2f));
            Assert.That(t.Feet, Is.GreaterThan(0.08f));
            Assert.That(ups.Min(), Is.GreaterThan(0.01f));
            Assert.That(ups.Max(), Is.LessThan(0.05f));
            Assert.That(t.Low, Is.GreaterThan(-0.2f));
        }

        [Test]
        public void EscadaAbaixoCorrendoOOlhoDesceSemPararNemSaltar()
        {
            var a = Runner(Steps, Treads * Rise); var p = a.Sim.Player; var downs = new List<float>();
            float e = p.EyeY;
            var t = Follow(a, 1.6, () => { if (p.Pos.Y > 0.4f && p.Pos.Y < 2.2f) downs.Add(e - p.EyeY); e = p.EyeY; });
            Assert.That(p.Pos.Y, Is.LessThan(0.1f));
            Assert.That(t.Feet, Is.GreaterThan(0.1f));
            Assert.That(downs.Min(), Is.GreaterThan(0.03f));
            Assert.That(downs.Max(), Is.LessThan(0.08f));
            Assert.That(t.High, Is.LessThan(0.3f));
        }

        [Test]
        public void ComVigaBaixaLogoDepoisDoDegrauOOlhoNaoEntraNela()
        {
            const float under = 1.82f;
            var a = Runner(b => { Block(0.34f)(b); b.Block(-3, under, -2.3, 3, under + 0.4f, 6, "concrete"); }, 0.34f); var p = a.Sim.Player;
            float worst = 0;
            Follow(a, 1.4, () => { if (p.Pos.Z > -2.3f) worst = MathF.Max(worst, p.EyeY); });
            Assert.That(worst, Is.GreaterThan(1.5f));
            Assert.That(worst, Is.LessThan(under - 0.1f));
        }

        // As escadas das fases têm uma rampa invisível como colisão: já são contínuas. Coordenadas do galpão da web.
        [TestCase(0.02f, -19.6f, 0f, TestName = "EscadaDoGalpao12Sobe")]
        [TestCase(3.52f, -28.4f, 3.14159274f, TestName = "EscadaDoGalpao12Desce")]
        public void EscadaDaFase(float y, float z, float yaw)
        {
            var sim = new Simulation(Levels.Classic().First(), new Loadout(), 7); var input = new PlayerInput(); var p = sim.Player; float y0 = y;
            sim.Enemies.Clear();
            p.Pos = new Vec3(-17, y, z); input.Yaw = yaw;
            for (int i = 0; i < 20; i++) sim.Step(input);
            input.Forward = 1; input.Sprint = true;
            var t = Follow(p, () => { sim.Step(input); sim.Drain(); }, 4);
            Assert.That(MathF.Abs(p.Pos.Y - y0), Is.GreaterThan(3));
            Assert.That(MathF.Max(-t.Low, t.High), Is.LessThan(0.03f));
            Assert.That(t.Eye, Is.LessThan(t.Feet + 0.005f));
        }

        [Test]
        public void PuloEAterrissagemNoPlano()
        {
            var a = new TestArena(); var p = a.Sim.Player;
            a.Run(0.3);
            a.Input.Jump = true;
            int air = 0;
            var t = Follow(a, 1.2, () => { a.Input.Jump = false; if (!p.Grounded) air++; });
            Assert.That(air, Is.GreaterThan(30));
            Assert.That(MathF.Max(-t.Low, t.High), Is.LessThan(0.005f));
        }

        [Test]
        public void QuedaNoArOAtrasoSoDiminuiEOPousoChegaSemNenhum()
        {
            var a = Runner(Block(2), 2); var p = a.Sim.Player;
            Assert.That(a.Run(2, () => !p.Grounded), Is.True);
            float was = MathF.Abs(Lag(p));
            a.Run(2, () => { float l = MathF.Abs(Lag(p)); bool fell = l <= was + 1e-6f; was = l; Assert.That(fell, Is.True); return p.Grounded; });
            Assert.That(p.Pos.Y, Is.LessThan(0.15f));
            Assert.That(was, Is.LessThan(0.005f));
            Assert.That(Follow(a, 0.5).High, Is.LessThan(0.01f));
        }

        [Test]
        public void RenascerEOResgateDeQuedaForaDoMapaZeramOAtraso()
        {
            // Logo depois da borda ainda resta atraso do último passo no chão.
            TestArena Mid() { var m = Runner(Block(2), 2); Assert.That(m.Run(2, () => !m.Sim.Player.Grounded), Is.True); Assert.That(Lag(m.Sim.Player), Is.GreaterThan(0.05f)); return m; }
            var a = Mid(); var b = Mid();
            a.Sim.Player.Respawn(new Vec3(0, 0, 5), 0);
            // float: 5 casas em vez das 9 do double da web.
            TestArena.Near(Lag(a.Sim.Player), 0, 5);
            b.Sim.Player.Pos.Y = -20;
            b.Run(Dt);
            Assert.That(b.Sim.Player.Pos.Y, Is.GreaterThan(-1));
            TestArena.Near(Lag(b.Sim.Player), 0, 5);
        }
    }
}
