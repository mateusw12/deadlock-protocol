using System;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Força do choque e atordoamento (tests/shock.test.ts). Inimigos e jogador na explosão ficam com quem porta a Simulation.</summary>
    public class ShockForceTests
    {
        [Test] public void CaiComADistanciaEQuaseSomeAtrasDeParede()
        {
            float last = 2;
            for (int i = 0; i < 43; i++) { float s = ShockRules.ShockStrength(1.4f + i * 0.3f + 1e-3f); Assert.That(s, Is.LessThan(last).And.LessThanOrEqualTo(1)); last = s; }
            Assert.That(ShockRules.ShockStrength(0), Is.EqualTo(1));
            Assert.That(ShockRules.ShockStrength(14), Is.EqualTo(0));
            Assert.That(ShockRules.ShockStrength(3, 0), Is.LessThan(ShockRules.ShockStrength(3) * 0.3f));
        }
        [Test] public void RaioEForcaMaioresAlcancamMaisLonge()
        {
            var bomb = new Blast(ShockRules.FragBlast.Radius * 2.5f, 2);
            Assert.That(ShockRules.ShockStrength(16), Is.EqualTo(0));
            Assert.That(ShockRules.ShockStrength(16, 1, bomb), Is.GreaterThan(0.4f));
            Assert.That(ShockRules.ThrowSpeed(6, bomb), Is.GreaterThan(ShockRules.ThrowSpeed(6)));
        }
        [Test] public void AtordoaDeMeioSegundoAQuatroEAcaba()
        {
            Assert.That(ShockRules.DazeSeconds(1), Is.EqualTo(4).Within(0.005f));
            Assert.That(ShockRules.DazeSeconds(ShockRules.ShockStrength(10)), Is.LessThan(1.2f));
            Assert.That(ShockRules.DazeSeconds(0.03f), Is.EqualTo(0));
            float last = 2;
            for (int i = 0; i < 40; i++) { float k = ShockRules.DazeLevel(i * 0.1f, 1); Assert.That(k, Is.LessThanOrEqualTo(last)); last = k; }
            Assert.That(ShockRules.DazeLevel(4, 1), Is.EqualTo(0));
        }
        [Test] public void OSoproApontaParaForaEParaCima()
        {
            foreach (var p in new[] { new Vec3(3, 1, 0), new Vec3(-2, 0.9f, -2), new Vec3(0, -1, 4) })
            {
                var d = ShockRules.BlastDir(new Vec3(0, 0.2f, 0), p);
                Assert.That(d.X * p.X + d.Z * p.Z, Is.GreaterThan(0));
                Assert.That(d.Y, Is.GreaterThan(0.2f));
                Assert.That(d.Length, Is.EqualTo(1).Within(0.005f));
            }
            Assert.That(float.IsNaN(ShockRules.BlastDir(Vec3.Zero, Vec3.Zero).Y), Is.False);
        }

        private static float Run(Daze d, float seconds, bool reduce = false)
        {
            float top = 0;
            for (int i = 0; i < seconds * 60; i++) { d.Update(1f / 60, reduce); top = Math.Max(top, Math.Abs(d.Pitch) + Math.Abs(d.Yaw) + Math.Abs(d.Roll)); }
            return top;
        }
        [Test] public void JogaACabecaParaOLadoOpostoEVoltaAZero()
        {
            Daze front = new Daze(), right = new Daze();
            front.Hit(1, new Vec3(0, 0, -2), Vec3.Zero, 0); right.Hit(1, new Vec3(2, 0, 0), Vec3.Zero, 0);
            Run(front, 0.1f); Run(right, 0.1f);
            Assert.That(front.Pitch, Is.GreaterThan(0.05f));
            Assert.That(right.Roll, Is.GreaterThan(0.05f));
            Assert.That(right.Yaw, Is.GreaterThan(0.03f));
            Assert.That(front.Haze, Is.GreaterThan(0.8f));
            Run(front, 6);
            Assert.That((front.Pitch, front.Yaw, front.Roll, front.Haze, front.Blur, front.Muffle, front.Active), Is.EqualTo((0f, 0f, 0f, 0f, 0f, 0f, false)));
        }
        [Test] public void ExplosaoFracaNaoEncurtaAForteEReduzirEfeitosCorta()
        {
            var d = new Daze();
            d.Hit(1, new Vec3(0, 0, -2), Vec3.Zero, 0); Run(d, 1);
            float was = d.Haze;
            d.Hit(0.1f, new Vec3(0, 0, -9), Vec3.Zero, 0); d.Update(1f / 60, false);
            Assert.That(d.Haze, Is.GreaterThan(was * 0.9f));
            Daze full = new Daze(), soft = new Daze();
            foreach (var x in new[] { full, soft }) x.Hit(1, new Vec3(1, 0, -2), Vec3.Zero, 0);
            Assert.That(Run(soft, 0.8f, true), Is.LessThan(Run(full, 0.8f) * 0.25f));
            Assert.That(soft.Blur, Is.EqualTo(0));
        }
        [Test] public void OBalancoSoEntraNaMiraDuranteOPasso()
        {
            var d = new Daze(); var aim = new PlayerInput { Yaw = 1, Pitch = 0.2f };
            d.Through(aim, () => { aim.Yaw = 3; aim.Pitch = 0; });
            Assert.That((aim.Yaw, aim.Pitch), Is.EqualTo((3f, 0f)));
            d.Hit(1, new Vec3(2, 0, -2), Vec3.Zero, 0); Run(d, 0.1f);
            float seen = 0;
            d.Through(aim, () => { seen = aim.Yaw; });
            Assert.That(seen, Is.Not.EqualTo(3f));
            Assert.That((aim.Yaw, aim.Pitch), Is.EqualTo((3f, 0f)));
            d.Through(aim, () => { aim.Yaw = -1; });
            Assert.That((aim.Yaw, aim.Pitch), Is.EqualTo((-1f, 0f)));
        }
    }
}
