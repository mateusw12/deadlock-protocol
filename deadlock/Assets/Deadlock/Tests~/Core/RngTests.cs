using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class RngTests
    {
        // Valores tirados de src/core/rng.ts com a mesma semente.
        [Test] public void MesmaSequenciaDaVersaoWeb()
        {
            var r = new Rng(7);
            double[] web = { RngWeb.A, RngWeb.B, RngWeb.C };
            foreach (double v in web) Assert.That(r.Next(), Is.EqualTo(v).Within(1e-12));
        }
    }
}
