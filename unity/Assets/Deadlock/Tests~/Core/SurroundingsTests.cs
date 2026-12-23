using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/surroundings.test.ts: ninguém enxerga o vazio.
    public class SurroundingsTests
    {
        private struct Volume { public double Cx, Cy, Cz, Hx, Hy, Hz, Rx, Ry, Rz; }

        /// <summary>Leva o vetor para o espaço da caixa: inverso da rotação YXZ.</summary>
        private static void Local(in Volume b, ref double x, ref double y, ref double z)
        {
            double c, s, a, d;
            c = Math.Cos(b.Ry); s = Math.Sin(b.Ry); a = c * x - s * z; d = s * x + c * z; x = a; z = d;
            c = Math.Cos(b.Rx); s = Math.Sin(b.Rx); a = c * y + s * z; d = -s * y + c * z; y = a; z = d;
            c = Math.Cos(b.Rz); s = Math.Sin(b.Rz); a = c * x + s * y; d = -s * x + c * y; x = a; y = d;
        }

        private static void Slab(double at, double to, double h, ref double near, ref double far)
        {
            double i = 1 / (to == 0 ? 1e-9 : to), a = (-h - at) * i, c = (h - at) * i;
            near = Math.Max(near, Math.Min(a, c)); far = Math.Min(far, Math.Max(a, c));
        }

        private static bool Clear(List<Volume> list, double px, double py, double pz, double ux, double uy, double uz)
        {
            foreach (var b in list)
            {
                double x = px - b.Cx, y = py - b.Cy, z = pz - b.Cz, dx = ux, dy = uy, dz = uz;
                if (b.Rx != 0 || b.Ry != 0 || b.Rz != 0) { Local(b, ref x, ref y, ref z); Local(b, ref dx, ref dy, ref dz); }
                double near = 0, far = 900;
                Slab(x, dx, b.Hx, ref near, ref far); Slab(y, dy, b.Hy, ref near, ref far); Slab(z, dz, b.Hz, ref near, ref far);
                if (near <= far) return false;
            }
            return true;
        }

        /// <summary>Pontos onde o jogador chega a pé, um a cada 8 m.</summary>
        private static List<Vec3> Reachable(LevelDef lv)
        {
            var nav = new NavGrid(new ManagedPhysics(lv), lv);
            var region = (int[])typeof(NavGrid).GetField("_region", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(nav);
            int home = region[nav.Nearest(lv.StartP, 3, 3)];
            var seen = new HashSet<(double, double, double)>(); var list = new List<Vec3>();
            for (int i = 0; i < region.Length; i++)
            {
                if (region[i] != home) continue;
                var p = nav.Point(i);
                if (seen.Add((Math.Round(p.X / 8.0), Math.Round(p.Y / 8.0), Math.Round(p.Z / 8.0)))) list.Add(p);
            }
            return list;
        }

        private static IEnumerable<int> All() => Enumerable.Range(0, Levels.Count);

        [TestCaseSource(nameof(All))]
        public void NinguemEnxergaOVazio(int index)
        {
            var lv = Levels.Get(index);
            var around = SurroundingsRules.SurroundingsOf(lv.Id);
            // Portas e vidros não contam como parede: podem estar abertos ou quebrados.
            var list = lv.Solids.Where(s => s.Visible && (Materials.Get(s.Mat).Transparent ?? 0) == 0 && Math.Max(s.S.X, Math.Max(s.S.Y, s.S.Z)) > 0.6f)
                .Select(s => new Volume { Cx = s.P.X, Cy = s.P.Y, Cz = s.P.Z, Hx = s.S.X / 2.0, Hy = s.S.Y / 2.0, Hz = s.S.Z / 2.0, Rx = s.Rx, Ry = s.Ry, Rz = s.Rz }).ToList();
            if (around != null) foreach (var p in around.Pieces) if (p.Form != "blob") list.Add(new Volume { Cx = p.P.X, Cy = p.P.Y, Cz = p.P.Z, Hx = p.S.X / 2.0, Hy = p.S.Y / 2.0, Hz = p.S.Z / 2.0, Ry = p.Ry, Rz = p.Rz });
            var bad = new List<string>();
            // A céu aberto basta tapar até 2 graus acima do horizonte; em fase fechada, tudo.
            var elevations = around != null ? new[] { 0, 0.03 } : new[] { -0.5, 0, 0.4, 1.2 };
            foreach (var p in Reachable(lv))
                for (int a = 0; a < 24; a++)
                    foreach (double e in elevations)
                    {
                        double t = a / 24.0 * Math.PI * 2;
                        if (around != null && Math.Tan(e) * SurroundingsRules.RIDGE < SurroundingsRules.Ridge(t, around.Hills.H) - 3) continue;
                        if (Clear(list, p.X, p.Y + 1.65, p.Z, Math.Cos(t) * Math.Cos(e), Math.Sin(e), Math.Sin(t) * Math.Cos(e))) bad.Add($"{p.X:0},{p.Y:0},{p.Z:0} para {Math.Round(t * 57.3)}°, {e}");
                    }
            Assert.That(bad, Is.Empty, lv.Name);
        }

        [Test]
        public void FasesACeuAbertoTemEntornoEAsFechadasNao()
        {
            foreach (var lv in Levels.All()) Assert.That(SurroundingsRules.SurroundingsOf(lv.Id) != null, Is.EqualTo(!string.IsNullOrEmpty(lv.Env.Sky)), lv.Id);
        }

        [Test]
        public void NaCidadeNaoDaParaSairPorTrasDosPredios()
        {
            var city = Levels.All().First(l => l.Id == "city");
            Assert.That(Reachable(city).Where(p => Math.Abs(p.X) > 45 || (p.Z < 29 && p.X < -42.5f) || p.Z < -56.5f), Is.Empty);
        }
    }
}
