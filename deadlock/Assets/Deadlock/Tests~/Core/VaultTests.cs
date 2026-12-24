using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class VaultTests
    {
        private static TestArena Run(Action<LevelBuilder> build, float start = 0.9f, double seconds = 1.5)
        {
            var a = new TestArena(build: build); a.Sim.Player.Pos = new Vec3(0, 0.02f, start); a.Run(0.2); a.Events.Clear();
            a.Input.Forward = 1; a.Run(0.1); a.Input.Jump = true; a.Run(0.05); a.Input.Jump = false; a.Run(seconds); return a;
        }
        private static Action<LevelBuilder> Wall(double h, double thick) => b => b.Block(-4, 0, -thick, 4, h, 0, "concrete");

        [Test]
        public void MuroBaixoPassaPorCimaEAltoNao()
        {
            var a = Run(Wall(1.2, 0.2)); Assert.That(a.Of<Vault>().Count, Is.EqualTo(1)); Assert.That(a.Of<Jump>(), Is.Empty);
            Assert.That(a.Sim.Player.Pos.Z, Is.LessThan(-1)); Assert.That(a.Sim.Player.Pos.Y, Is.LessThan(0.1f)); Assert.That(a.Sim.Player.Crouched, Is.False);
            a = Run(Wall(1.6, 0.2)); Assert.That(a.Of<Vault>(), Is.Empty); Assert.That(a.Of<Jump>().Count, Is.EqualTo(1)); Assert.That(a.Sim.Player.Pos.Z, Is.GreaterThan(0));
        }

        [Test]
        public void PuloAdiantadoAindaAgarra()
        {
            var a = Run(Wall(1.2, 0.2), 1.6f); Assert.That(a.Of<Jump>().Count, Is.EqualTo(1)); Assert.That(a.Of<Vault>().Count, Is.EqualTo(1)); Assert.That(a.Sim.Player.Pos.Z, Is.LessThan(-1));
        }

        [Test]
        public void SobeNaCaixaLarga()
        {
            var a = Run(Wall(1.1, 6), seconds: 0.9); Assert.That(a.Of<Vault>().Count, Is.EqualTo(1));
            Assert.That(a.Sim.Player.Pos.Y, Is.EqualTo(1.1f).Within(0.06f)); Assert.That(a.Sim.Player.Grounded, Is.True);
        }

        [Test]
        public void JanelaDeixaPassarMasTetoBaixoNao()
        {
            Action<LevelBuilder> window(double head) => b => { Wall(1, 0.3)(b); b.Block(-4, head, -0.3, 4, 3.2, 0, "concrete"); };
            var a = Run(window(2.2)); Assert.That(a.Of<Vault>().Count, Is.EqualTo(1)); Assert.That(a.Sim.Player.Pos.Z, Is.LessThan(-1));
            a = Run(window(1.8)); Assert.That(a.Of<Vault>(), Is.Empty); Assert.That(a.Sim.Player.Pos.Z, Is.GreaterThan(0));
        }

        [Test]
        public void ParadoOuDeCostasSoPula()
        {
            var a = new TestArena(build: Wall(1, 0.2)); a.Sim.Player.Pos = new Vec3(0, 0.02f, 0.6f); a.Run(0.2); a.Events.Clear();
            a.Input.Jump = true; a.Run(0.5); Assert.That(a.Of<Jump>().Count, Is.EqualTo(1)); Assert.That(a.Of<Vault>(), Is.Empty);
        }

        [Test]
        public void NaoAtiraNoMeioDoPulo()
        {
            var a = new TestArena(build: Wall(1.2, 0.2)); a.Sim.Player.Pos = new Vec3(0, 0.02f, 0.8f); a.Run(0.6); a.Events.Clear();
            a.Input.Forward = 1; a.Input.Jump = true; a.Run(0.05); Assert.That(a.Sim.Player.Climbing, Is.True); a.Input.Jump = false;
            a.Events.Clear(); a.Input.Fire = true; a.Run(0.3); Assert.That(a.Of<PlayerShot>(), Is.Empty);
        }

        [Test]
        public void BotPulaOMuroEmVezDeDarAVolta()
        {
            // Muro de 26 m: a volta é bem mais longa que o pulo.
            var a = new TestArena(new[] { TestArena.Foe(0, -5, patrol: new[] { new Vec3(0, 0, 5), new Vec3(0, 0, -5) }) }, build: b => b.Block(-13, 0, 0, 13, 1.1, 0.3, "concrete"));
            var path = a.Sim.Nav.FindPath(new Vec3(0, 0, -5), new Vec3(0, 0, 5)); float len = 0; for (int i = 1; i < path.Count; i++) len += Vec3.Flat(path[i], path[i - 1]);
            Assert.That(len, Is.LessThan(12));
            var e = a.Sim.Enemies[0]; a.Sim.Player.Pos = new Vec3(18, 0.02f, -18);
            float peak = 0; a.AfterStep = () => peak = MathF.Max(peak, e.Pos.Y);
            Assert.That(a.Run(14, () => e.Pos.Z > 1), Is.True, "não chegou ao outro lado"); a.Run(0.5);
            Assert.That(a.Of<Vault>().Any(v => v.Id == e.Id), Is.True); Assert.That(peak, Is.InRange(1, 1.4f)); Assert.That(e.Pos.Y, Is.LessThan(0.2f)); Assert.That(e.Climbing, Is.False);
        }
    }
}
