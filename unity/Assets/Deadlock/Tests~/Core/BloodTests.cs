using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Parte pura de tests/blood.test.ts.</summary>
    public class BloodTests
    {
        private static float Bleed(float dealt = 25, bool head = false, bool killed = false, bool armored = false) => BloodRules.Bleed(new Wound { Dealt = dealt, Head = head, Killed = killed, Armored = armored });

        [Test] public void CresceComODanoNaCabecaENoAbate()
        {
            Assert.That(Bleed(50), Is.GreaterThan(Bleed()));
            Assert.That(Bleed(head: true), Is.GreaterThan(Bleed()));
            Assert.That(Bleed(killed: true), Is.GreaterThan(Bleed()));
            Assert.That(Bleed(armored: true), Is.LessThan(Bleed() / 2));
            Assert.That(BloodRules.SplatsOf(Bleed(12, armored: true)), Is.EqualTo(0));
            Assert.That(BloodRules.SplatsOf(Bleed(90, true, true)), Is.EqualTo(3));
        }
        [Test] public void SemVidaPerdidaNaoSangraEHaUmTeto()
        {
            foreach (float dealt in new[] { 0, -5, float.NaN }) Assert.That(Bleed(dealt, true), Is.EqualTo(0));
            Assert.That(Bleed(9999, true, true), Is.LessThanOrEqualTo(2));
        }
        [Test] public void AcompanhaAQualidadeECaiComEfeitosReduzidos()
        {
            // Partículas e marcas dos níveis baixo e alto da versão web.
            BloodCaps low = BloodRules.BloodLimits(120, 40, false), high = BloodRules.BloodLimits(420, 160, false), less = BloodRules.BloodLimits(420, 160, true);
            int[] A(BloodCaps c) => new[] { c.Drops, c.Mist, c.Splats, c.Pools };
            Assert.That(A(low), Is.EqualTo(new[] { 72, 18, 24, 5 }));
            for (int i = 0; i < 4; i++) { Assert.That(A(low)[i], Is.LessThan(A(high)[i]).And.GreaterThan(0)); Assert.That(A(less)[i], Is.LessThan(A(high)[i])); }
        }
    }
}
