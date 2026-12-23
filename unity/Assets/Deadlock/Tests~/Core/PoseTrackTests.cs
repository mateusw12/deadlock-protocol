using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Trilha de poses e câmera no arremesso (tests/throwPose.test.ts) e a pose do braço em primeira pessoa.</summary>
    public class PoseTrackTests
    {
        private static readonly PoseKey[] Keys = { new PoseKey(0.1f, 1, -2), new PoseKey(0.3f, 3, 0) };

        [Test] public void PassaPelosQuadrosChaveEParaNoUltimo()
        {
            var p = new PoseTrack(new float[2]);
            p.Play(Keys);
            p.Update(0.1f); Assert.That(p.At, Is.EqualTo(Keys[0].Pose).Within(5e-7f));
            p.Update(5); Assert.That(p.At, Is.EqualTo(new float[] { 3, 0 }));
        }
        [Test] public void TrocaDeTrilhaSemSaltoERepetirNaoReinicia()
        {
            var p = new PoseTrack(new float[2]);
            p.Play(Keys); p.Update(0.15f);
            var was = p.At.ToArray();
            p.Play(Keys); p.Update(0); Assert.That(p.At, Is.EqualTo(was));
            p.Play(new[] { new PoseKey(0.2f, 9, 9) }); p.Update(0); Assert.That(p.At, Is.EqualTo(was));
        }
        [Test] public void DaOMesmoEmQualquerTaxaDeQuadros()
        {
            float[] At(int hz) { var p = new PoseTrack(new float[2]); p.Play(Keys); for (int i = 0; i < hz / 5; i++) p.Update(1f / hz); return p.At; }
            Assert.That(At(30), Is.EqualTo(At(120)).Within(1e-5f));
        }
        [Test] public void ACameraRecuaAoArmarAvancaAoSoltarEVolta()
        {
            (float back, float front, float end) Run(bool reduce)
            {
                var m = new CameraMotion(); const int hz = 120;
                float[] Go(HandPhase phase, float seconds) => Enumerable.Range(0, (int)(seconds * hz)).Select(i =>
                {
                    var p = Walker.Still; p.Hand = phase; p.How = ThrowKind.Long; p.HandT = (float)i / hz;
                    m.Update(1f / hz, p, reduce);
                    return m.Z;
                }).ToArray();
                return (Go(HandPhase.Ready, 1).Max(), Go(HandPhase.Throw, GrenadesRules.ThrowTime).Min(), Math.Abs(Go(HandPhase.Idle, 1).Last()));
            }
            var full = Run(false); var soft = Run(true);
            Assert.That(full.back, Is.GreaterThan(0.03f)); Assert.That(full.front, Is.LessThan(-0.02f)); Assert.That(full.end, Is.LessThan(1e-3f));
            Assert.That(soft.back, Is.LessThan(full.back * 0.2f));
        }
        [Test] public void OBracoPuxaOPinoArmaESolta([Values] ThrowKind how)
        {
            var hold = new GrenadeHold(); var hand = new GrenadeHand();
            hold.Show(GrenadeId.Frag);
            HoldFrame f = default; Vec3 pos = default, rot = default;
            void Go(float seconds, bool held) { for (int i = 0; i < seconds * 60; i++) { hand.Update(1f / 60, held && how == ThrowKind.Long, held && how == ThrowKind.Short); pos = rot = Vec3.Zero; f = hold.Pose(1f / 60, hand, Vec3.Zero, ref pos, ref rot); } }
            Go(0.1f, true);
            Assert.That(f.Pull, Is.InRange(0.01f, 0.99f)); Assert.That(f.Free, Is.Null); Assert.That(hold.PinVisible && hold.InHand, Is.True);
            Go(0.6f, true);
            Assert.That(f.Free, Is.Not.Null); Assert.That(hold.PinVisible, Is.False); Assert.That(hold.InHand && hold.LeftVisible, Is.True);
            Assert.That(pos.Z, Is.GreaterThan(-0.4f + 0.05f), "braço para trás");
            Go(GrenadesRules.ReleaseTime + 0.04f, false);
            Assert.That(hold.InHand, Is.False); Assert.That(pos.Z, Is.LessThan(-0.4f - 0.1f), "braço à frente");
        }
        [Test] public void OEscudoChegaAoLugarETremeNoTiro()
        {
            var s = new ShieldHold();
            for (int i = 0; i < 60; i++) s.Update(1f / 60, 1, false, 0, 0, 0, 0);
            Assert.That(Vec3.Distance(s.Pos, new Vec3(-0.02f, -0.47f, -0.36f)), Is.LessThan(1e-3f));
            s.Hit(0.5f, 0.5f); s.Update(1f / 60, 1, false, 0, 0, 0, 0);
            Assert.That(s.Pos.Z, Is.GreaterThan(-0.36f)); Assert.That(s.Euler.Y, Is.GreaterThan(0));
            for (int i = 0; i < 120; i++) s.Update(1f / 60, 1, false, 0, 0, 0, 0);
            Assert.That(s.Euler.Length, Is.LessThan(1e-3f));
            Assert.That((s.CrackAt(0, 0.66f, out _), s.CrackAt(0, 0, out _)), Is.EqualTo((true, false)));
        }
    }
}
