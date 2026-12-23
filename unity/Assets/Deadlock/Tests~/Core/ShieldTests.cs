using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class ShieldTests
    {
        private static Vec3 At(float x, float y, float z) => new Vec3(x, y, z);
        private static Bearer Man(float yaw = 0, bool crouched = false, float guard = 1) => new Bearer(Vec3.Zero, yaw, 0, crouched, guard);
        /// <summary>Tiro de from até to, no eixo do mundo: frente é -Z.</summary>
        private static ShieldHit? Shot(Bearer b, Vec3 from, Vec3 to) => ShieldRules.ShieldHit(b, from, (to - from).Normalized, Vec3.Distance(to, from));

        [Test] public void LevantadoParaOTiroDeFrenteAntesDoCorpo()
        {
            var h = Shot(Man(), At(0, 1.4f, -10), At(0, 1.2f, 0));
            Assert.That(h, Is.Not.Null);
            Assert.That(h.Value.Dist, Is.LessThan(10 - 0.34f));
            Assert.That(h.Value.N.Z, Is.EqualTo(-1).Within(5e-6));
        }
        [Test] public void NaoProtegeAsCostasNemOsLados()
        {
            Assert.That(Shot(Man(), At(0, 1.4f, 10), At(0, 1.2f, 0)), Is.Null);
            Assert.That(Shot(Man(), At(10, 1.4f, 0), At(0, 1.2f, 0)), Is.Null);
            Assert.That(Shot(Man(), At(-10, 1.4f, 0.2f), At(0, 1.2f, 0)), Is.Null);
        }
        [Test] public void AcompanhaOGiroDeQuemCarrega()
        {
            Assert.That(Shot(Man(Mathx.Pi / 2), At(-10, 1.4f, 0), At(0, 1.2f, 0)), Is.Not.Null);
            Assert.That(Shot(Man(Mathx.Pi / 2), At(0, 1.4f, -10), At(0, 1.2f, 0)), Is.Null);
        }
        [Test] public void EmPeDeixaAsCanelasAgachadoCobreAteOChao()
        {
            Assert.That(Shot(Man(), At(0, 0.3f, -10), At(0, 0.3f, 0)), Is.Null);
            Assert.That(Shot(Man(crouched: true), At(0, 0.3f, -10), At(0, 0.3f, 0)), Is.Not.Null);
            Assert.That(Shot(Man(crouched: true), At(0, 1.1f, -10), At(0, 1.0f, 0)), Is.Not.Null);
        }
        [Test] public void AbaixadoSoOFlancoEsquerdoTemCobertura()
        {
            Assert.That(Shot(Man(guard: 0), At(0, 1.3f, -10), At(0, 1.2f, 0)), Is.Null);
            Assert.That(Shot(Man(guard: 0), At(-10, 0.9f, 0), At(0, 0.8f, 0)), Is.Not.Null);
            Assert.That(Shot(Man(guard: 0), At(10, 0.9f, 0), At(0, 0.8f, 0)), Is.Null);
        }
        [Test] public void SoContaComoLevantadoDepoisDeBoaParteDoMovimento() => Assert.That(ShieldRules.GuardUp, Is.GreaterThan(0.5f));
        [Test] public void DizEmQuePontoDaPlacaBateu()
        {
            var h = Shot(Man(), At(0.2f, 1.6f, -10), At(0.2f, 1.6f, 0)).Value;
            Assert.That(h.U, Is.GreaterThan(0.4f));
            Assert.That(h.V, Is.GreaterThan(0.5f));
        }
        [Test] public void ORicocheteVoltaParaFora()
        {
            var r = ShieldRules.Ricochet(At(0, 0, 1), At(0, 0, -1), 0.5f, 1, -0.5f);
            Assert.That(r.Z, Is.LessThan(-0.8f));
            Assert.That(r.Length, Is.EqualTo(1).Within(1e-6));
        }
    }
}
