using System.Linq;
using Deadlock.Core;
using NUnit.Framework;

namespace Deadlock.Tests
{
    /// <summary>Duas faces no mesmo plano, viradas para o mesmo lado, disputam o pixel: a textura pisca quando a câmera anda.</summary>
    public sealed class FlickerTests
    {
        private static string[] Ids => Levels.All().Select(l => l.Id).ToArray();

        [TestCaseSource(nameof(Ids))] public void NenhumaTexturaPisca(string id)
        {
            var solids = Levels.All().First(l => l.Id == id).Solids; int before = Planes.Clashes(solids).Count; var drawn = Planes.Apart(solids); var left = Planes.Clashes(drawn);
            TestContext.WriteLine($"{id}: {before} pares em disputa, {left.Count} depois"); Assert.That(drawn.Count, Is.EqualTo(solids.Count));
            Assert.That(left.Count, Is.LessThanOrEqualTo(before / 50), string.Join("\n", left.Take(8).Select(c => $"{drawn[c.A.Solid].Mat} {drawn[c.A.Solid].P} {drawn[c.A.Solid].S} e {drawn[c.B.Solid].Mat} {drawn[c.B.Solid].P} {drawn[c.B.Solid].S}")));
        }

        [Test] public void AMenorAvancaEAColisaoNaoMuda()
        {
            var wall = new Solid { P = new Vec3(0, 0.5f, 0), S = new Vec3(4, 1, 0.3f), Mat = "brick" }; var sill = new Solid { P = new Vec3(0, 0.95f, 0), S = new Vec3(1, 0.1f, 0.5f), Mat = "concrete" };
            var drawn = Planes.Apart(new[] { wall, sill }); Assert.That(drawn[0], Is.SameAs(wall)); Assert.That(sill.S.Y, Is.EqualTo(0.1f)); Assert.That(drawn[1].P.Y + drawn[1].S.Y / 2, Is.EqualTo(1 + Planes.Step).Within(1e-5)); Assert.That(drawn[1].P.Y - drawn[1].S.Y / 2, Is.EqualTo(0.9).Within(1e-5));
        }
    }
}
