using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class TreadTests
    {
        [Test]
        public void AndarNaNeveMarcaUmPeDeCadaVez()
        {
            var a = new TestArena(build: b => b.Floor(-6, -20, 6, 20, "snow", 0.02));
            a.Input.Forward = 1;
            a.Run(2);
            var prints = a.Of<SnowPrint>();
            Assert.That(prints.Count, Is.GreaterThan(4));
            for (int i = 0; i < prints.Count; i++)
            {
                // Olhando para -Z, o pé esquerdo fica em x negativo e o bico aponta para a frente.
                Assert.That(prints[i].Left, Is.EqualTo(i % 2 == 0));
                Assert.That(Math.Sign(prints[i].P.X), Is.EqualTo(prints[i].Left ? -1 : 1));
                Assert.That(prints[i].Dir.Z, Is.LessThan(-0.99f));
                if (i > 0) Assert.That(prints[i - 1].P.Z - prints[i].P.Z, Is.InRange(0.55f, 1.4f));
            }
        }

        [Test]
        public void ConcretoNaoGuardaPisada()
        {
            var a = new TestArena();
            a.Input.Forward = 1;
            a.Run(2);
            Assert.That(a.Of<Footstep>().Any());
            Assert.That(a.Of<SnowPrint>(), Is.Empty);
        }
    }
}
