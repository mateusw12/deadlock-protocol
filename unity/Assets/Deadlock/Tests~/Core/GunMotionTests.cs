using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class GunMotionTests
    {
        private static readonly int[] Rates = { 30, 60, 144, 240 };
        /// <summary>Giro em rad ao longo do tempo: puxada rápida, parada e volta mais lenta, passando de π.</summary>
        private static double YawAt(double t) => 3 + (t < 0.3 ? 1.2 * (1 - Math.Cos(t / 0.3 * Math.PI)) / 2 : t < 0.6 ? 1.2 : 1.2 - 1.5 * (1 - Math.Cos(Math.Min(0.5, t - 0.6) / 0.5 * Math.PI)) / 2);

        /// <summary>Valor em cada 1/30 s, instante comum a todas as taxas (interpolado quando o quadro não cai nele).</summary>
        private static double[] Sample(int hz, double seconds, Func<double, double, double> step)
        {
            var all = new List<double> { 0 };
            for (int i = 1; i <= seconds * hz; i++) all.Add(step(1.0 / hz, (double)i / hz));
            return Enumerable.Range(0, (int)Math.Floor(seconds * 30)).Select(i =>
            {
                double f = i * hz / 30.0; int n = (int)Math.Floor(f + 1e-9);
                return all[n] + ((n + 1 < all.Count ? all[n + 1] : all[n]) - all[n]) * (f - n);
            }).ToArray();
        }
        private static double Peak(double[] a) => a.Max(x => Math.Abs(x));
        private static double Gap(double[] a, double[] b) => a.Select((x, i) => Math.Abs(x - b[i])).Max();

        private static double[] Turn(int hz)
        {
            var s = new TurnSway();
            s.Update(0, (float)YawAt(0), 0);
            return Sample(hz, 1.4, (dt, t) => { s.Update((float)dt, Mathx.WrapAngle((float)YawAt(t)), 0); return s.X; });
        }
        [Test] public void OGiroEOMesmoEmQualquerTaxa()
        {
            var one = Turn(60);
            Assert.That(Peak(one), Is.GreaterThan(2));
            foreach (int hz in Rates) Assert.That(Gap(Turn(hz), one), Is.LessThan(Peak(one) * 0.1), $"{hz} Hz");
        }
        // A web usa folga zero; o float arredonda na última casa.
        [TestCase(1e6, 1e-4)] [TestCase(125, 0.08)]
        public void GiroConstanteA144HzSobeSemDente(double mouse, double slack)
        {
            var s = new TurnSway();
            double last = 0;
            s.Update(0, 0, 0);
            for (int i = 1; i <= 144; i++) { s.Update(1f / 144, (float)(3 * Math.Floor(i / 144.0 * mouse) / mouse), 0); Assert.That(s.X, Is.GreaterThanOrEqualTo(last - slack)); last = s.X; }
            Assert.That(last, Is.EqualTo(3).Within(0.5));
        }
        [Test] public void A60HzContinuaAContaDeAntes()
        {
            var s = new TurnSway();
            double old = 0;
            s.Update(0, 0, 0);
            for (int i = 1; i < 60; i++)
            {
                s.Update(1f / 60, (float)(YawAt(i / 60.0) - 3), 0);
                double v = (YawAt(i / 60.0) - YawAt((i - 1) / 60.0)) * 60;
                old += (Math.Max(-6, Math.Min(6, v)) - old) * (1 - Math.Exp(-10.0 / 60));
                Assert.That(s.X, Is.EqualTo(old).Within(5e-5));
            }
        }
        [Test] public void RenascerNaoContaComoGiroEPausadoNadaAnda()
        {
            var s = new TurnSway();
            s.Update(1f / 60, 2.5f, 0.1f);
            s.Rebase();
            s.Update(1f / 60, -1, 0); s.Update(1f / 60, -1, 0);
            Assert.That((s.X, s.Y), Is.EqualTo((0f, 0f)));
            s.Update(0, 1, 1); s.Update(1f / 60, 1, 1);
            Assert.That((s.X, s.Y), Is.EqualTo((0f, 0f)));
        }

        /// <summary>Rajada a 10 tiros por segundo durante meio segundo.</summary>
        private static double[] Burst(int hz)
        {
            var s = new RecoilSpring { V = 3 };
            return Sample(hz, 1.2, (dt, t) => { s.Update(dt); double shots = Math.Floor(t * 10 + 1e-6) - Math.Floor((t - dt) * 10 + 1e-6); if (t < 0.55) s.V += 3 * shots; return s.X; });
        }
        [Test] public void AMolaA60HzEOPassoDeAntes()
        {
            var s = new RecoilSpring { V = 3 };
            double x = 0, v = 3;
            for (int i = 0; i < 60; i++) { s.Update(1.0 / 60); v += (-190 * x - 19 * v) / 60; x += v / 60; Assert.That(s.X, Is.EqualTo(x).Within(5e-10)); Assert.That(s.V, Is.EqualTo(v).Within(5e-10)); }
        }
        [Test] public void AMolaEAMesmaEmQualquerTaxaENaoDiverge()
        {
            double[] One(int hz) { var q = new RecoilSpring { V = 3 }; return Sample(hz, 0.8, (dt, t) => { q.Update(dt); return q.X; }); }
            var reference = One(60);
            foreach (int hz in new[] { 30, 120, 240 }) Assert.That(Gap(One(hz), reference), Is.LessThan(1e-9), $"{hz} Hz");
            foreach (int hz in Rates) Assert.That(Gap(Burst(hz), Burst(60)), Is.LessThan(Peak(Burst(60)) * 0.12), $"rajada a {hz} Hz");
            var s = new RecoilSpring { V = 3 };
            s.Update(0.25);
            Assert.That(Math.Abs(s.X), Is.LessThan(0.05));
            double held = s.X; s.Update(0);
            Assert.That(s.X, Is.EqualTo(held).Within(5e-13));
        }
    }
}
