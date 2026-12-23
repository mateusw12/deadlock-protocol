using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class CameraMotionTests
    {
        private const float Deg = 180 / Mathx.Pi;
        private static Walker Go(float x, float z, bool sprinting = false, float yaw = 0, float aim = 0, bool grounded = true) => new Walker { Vel = new Vec3(x, 0, z), Sprinting = sprinting, Yaw = yaw, Aim = aim, Grounded = grounded };
        private static readonly Walker Still = Walker.Still, Walk = Go(0, -4.4f), Sprint = Go(0, -6.5f, true), Right = Go(4.4f, 0);
        private struct Span { public float Up, Low, Side, Roll; }

        /// <summary>Roda seconds a hz e devolve os extremos do trecho.</summary>
        private static Span Run(CameraMotion m, float seconds, Walker p, bool reduce = false, int hz = 60)
        {
            var r = new Span { Up = -1, Low = 1 };
            for (int i = 0; i < (int)MathF.Round(seconds * hz); i++)
            {
                m.Update(1f / hz, p, reduce);
                r.Up = Math.Max(r.Up, m.Y); r.Low = Math.Min(r.Low, m.Y);
                r.Side = Math.Max(r.Side, Mathx.Hypot(m.X, m.Z)); r.Roll = Math.Max(r.Roll, Math.Abs(m.Roll) * Deg);
            }
            return r;
        }
        private static CameraMotion After(float seconds, Walker p, bool reduce = false) { var m = new CameraMotion(); Run(m, seconds, p, reduce); return m; }
        private static float Fall(float speed, float aim = 0, bool reduce = false) { var m = new CameraMotion(); m.Land(speed, aim); return -Run(m, 1, Still, reduce, 240).Low; }
        private static void IsStill(CameraMotion m, float tol) { foreach (float n in new[] { m.X, m.Y, m.Z, m.Roll }) Assert.That(Math.Abs(n), Is.LessThan(tol)); }

        [Test] public void DaOMesmoA30A60E144()
        {
            List<float> At(int hz)
            {
                var m = new CameraMotion(); var o = new List<float>();
                // Diagonal, queda no meio e parada; amostras a cada 1/6 s, que cai em quadro inteiro nas três taxas.
                for (int i = 0; i < 18; i++) { if (i == 9) m.Land(9, 0); Run(m, 1f / 6, i < 12 ? Go(3, -3.2f) : Still, false, hz); o.AddRange(new[] { m.X, m.Y, m.Z, m.Roll }); }
                return o;
            }
            var one = At(60);
            foreach (int hz in new[] { 30, 144 }) Assert.That(At(hz), Is.EqualTo(one).Within(2e-4f));
        }
        [Test] public void UmPassoPorPisadaComOPontoBaixoNaPisada()
        {
            foreach (var (p, stride) in new[] { (Walk, 1.9f), (Sprint, 2.5f) })
            {
                const int hz = 240;
                var m = After(1, p); float speed = Mathx.Hypot(p.Vel.X, p.Vel.Z), a = m.Y, b = m.Y; int lows = 0;
                for (int i = 0; i < 10 * hz; i++) { m.Update(1f / hz, p, false); if (b < a && b < m.Y) lows++; a = b; b = m.Y; }
                Assert.That(Math.Abs(lows - 10 * speed / stride), Is.LessThanOrEqualTo(1));
                // Som de passo a contratempo: a câmera vai até ele sem voltar atrás nem saltar.
                for (int i = 0; i < 12; i++) { m.Step(); float y = m.Y; m.Update(1f / hz, p, false); Assert.That(Math.Abs(m.Y - y), Is.LessThan(0.002f)); Run(m, stride / speed - 1f / hz, p, false, hz); }
                float foot = m.Y;
                Assert.That(foot, Is.LessThan(Run(m, stride / speed, p, false, hz).Low + 0.001f));
            }
        }
        [Test] public void CorrerBalancaMaisQueAndarDentroDoLimite()
        {
            Span walk = Run(After(2, Walk), 3, Walk), sprint = Run(After(2, Sprint), 3, Sprint);
            Assert.That(walk.Up, Is.GreaterThan(0.005f));
            Assert.That(sprint.Up, Is.GreaterThan(walk.Up * 1.3f));
            Assert.That(sprint.Side, Is.GreaterThan(walk.Side * 1.3f));
            // Arremessado por explosão ou com queda junto, nada passa do limite.
            var m = new CameraMotion();
            for (int i = 0; i < 6; i++)
            {
                m.Land(40, 0);
                var r = Run(m, 0.15f, Go(30, -30));
                Assert.That(r.Up, Is.LessThan(0.0111f)); Assert.That(r.Low, Is.GreaterThan(-0.0761f)); Assert.That(r.Side, Is.LessThan(0.0081f)); Assert.That(r.Roll, Is.LessThan(0.8f));
            }
        }
        [Test] public void MirandoQuaseSome()
        {
            Walker aim = Go(0, -4.4f, aim: 1), side = Go(4.4f, 0, aim: 1);
            Span hip = Run(After(2, Walk), 2, Walk), sight = Run(After(2, aim), 2, aim);
            Assert.That(sight.Up, Is.LessThan(hip.Up * 0.1f));
            Assert.That(Run(After(2, Right), 1, side).Roll, Is.LessThan(0.7f));
            Assert.That(Math.Abs(After(2, side).Roll), Is.LessThan(Math.Abs(After(2, Right).Roll) * 0.35f));
        }
        [Test] public void ParadoVoltaAZeroNoArSomeEPausadoNadaAnda()
        {
            var m = After(2, Go(4, -4)); Run(m, 1.5f, Still); IsStill(m, 1e-5f);
            var air = After(2, Sprint); Run(air, 1.5f, Go(0, -6.5f, true, grounded: false)); IsStill(air, 1e-5f);
            var held = After(0.7f, Go(4, -4)); held.Land(9, 0);
            var was = (held.X, held.Y, held.Z, held.Roll);
            for (int i = 0; i < 50; i++) held.Update(0, Sprint, false);
            Assert.That((held.X, held.Y, held.Z, held.Roll), Is.EqualTo(was));
        }
        [Test] public void ComATelaA144AInclinacaoAndaEmTodoQuadro()
        {
            var m = new CameraMotion();
            float last = 0, vx = 0; double acc = 0;
            for (int i = 0; i < 40; i++)
            {
                for (acc += 1.0 / 144; acc >= 1.0 / 60; acc -= 1.0 / 60) vx += (4.4f - vx) * 0.2f;
                m.Update(1f / 144, Go(vx, 0), false);
                if (i > 3) { Assert.That(last - m.Roll, Is.GreaterThan(0)); Assert.That((last - m.Roll) * Deg, Is.LessThan(0.03f)); }
                last = m.Roll;
            }
        }
        [Test] public void EntraESaiSemSalto()
        {
            var m = new CameraMotion();
            foreach (var p in new[] { Sprint, Still, Right, Go(-4.4f, 0), Go(0, -6.5f, true, grounded: false), Walk })
                for (int i = 0; i < 40; i++)
                {
                    var was = new Vec3(m.X, m.Y, m.Z); float roll = m.Roll;
                    m.Update(1f / 60, p, false);
                    Assert.That(Vec3.Distance(new Vec3(m.X, m.Y, m.Z), was), Is.LessThan(0.004f));
                    Assert.That(Math.Abs(m.Roll - roll) * Deg, Is.LessThan(0.15f));
                }
        }
        [Test] public void InclinaParaOLadoDoMovimentoEmRelacaoAoOlhar()
        {
            Assert.That(After(1, Right).Roll * Deg, Is.EqualTo(-0.6f).Within(0.05f));
            Assert.That(After(1, Go(-4.4f, 0)).Roll * Deg, Is.EqualTo(0.6f).Within(0.05f));
            Assert.That(Math.Abs(After(1, Walk).Roll), Is.LessThan(1e-6f));
            // De costas para -Z, a direita do mundo é a esquerda do jogador; o desvio lateral gira junto.
            Assert.That(After(1, Go(4.4f, 0, yaw: Mathx.Pi)).Roll, Is.GreaterThan(0.009f));
            Assert.That(Math.Abs(After(1.1f, Go(-4.4f, 0, yaw: Mathx.Pi / 2)).X), Is.LessThan(1e-9f));
        }
        [Test] public void AfundaConformeAVelocidadeDaQueda()
        {
            Assert.That(Fall(5.5f), Is.EqualTo(0.0175f).Within(5e-4f));
            Assert.That(Fall(11), Is.EqualTo(0.056f).Within(5e-4f));
            Assert.That(Fall(60), Is.EqualTo(0.065f).Within(5e-4f));
            Assert.That(Fall(11, 1), Is.EqualTo(0.028f).Within(5e-4f));
            var m = new CameraMotion(); m.Land(11, 0); Run(m, 0.5f, Still);
            Assert.That(m.Y, Is.GreaterThan(-0.003f));
        }
        [Test] public void ReduzirCortaTudoAMenosDeUmQuinto()
        {
            var p = Go(4, -4);
            Span full = Run(After(2, p), 2, p), soft = Run(After(2, p, true), 2, p, true);
            foreach (var (s, f) in new[] { (soft.Up, full.Up), (soft.Side, full.Side), (soft.Roll, full.Roll) }) Assert.That(s, Is.LessThan(f * 0.2f).And.GreaterThan(0));
            Assert.That(Fall(11, 0, true), Is.LessThan(0.01f));
        }
        [Test] public void RenascerApagaTudo()
        {
            var m = After(1.3f, Go(4, -4)); m.Land(12, 0); m.Step(); Run(m, 0.05f, Sprint);
            m.Clear();
            IsStill(m, 1e-12f);
            // Sem resto da vida anterior: anda igual a uma câmera nova.
            var fresh = new CameraMotion();
            for (int i = 0; i < 30; i++) { m.Update(1f / 60, Sprint, false); fresh.Update(1f / 60, Sprint, false); Assert.That((m.X, m.Y, m.Z, m.Roll), Is.EqualTo((fresh.X, fresh.Y, fresh.Z, fresh.Roll))); }
        }
    }
}
