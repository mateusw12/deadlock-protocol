using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>
    /// Faces de peças diferentes no mesmo plano disputam o pixel, e a textura pisca quando a câmera anda. Aqui a peça menor avança alguns milímetros sobre a maior.
    /// Só para o desenho: a colisão usa as peças originais.
    /// </summary>
    public static class Planes
    {
        public const double Step = 0.002; private const double Near = 0.0011, Bin = 0.01;
        /// <summary>Retângulo de uma face; Axis é eixo * 2, mais 1 no sentido positivo.</summary>
        public struct Face { public int Solid, Axis; public double At, A0, A1, B0, B1; }

        /// <summary>Caixa opaca alinhada aos eixos; as outras não disputam plano.</summary>
        private static bool Square(Solid s, out bool turn)
        {
            double q = s.Ry / (Math.PI / 2), r = Math.Round(q); turn = Math.Abs(r) % 2 == 1;
            return s.Visible && s.Shape == SolidShape.Box && s.Model < 0 && s.Mat != "crateWood" && s.Mat != "crateFrame" && Math.Abs(s.Rx) < 1e-4 && Math.Abs(s.Rz) < 1e-4 && Math.Abs(q - r) < 1e-4;
        }

        private static Face Of(Solid s, int i, bool turn, int axis, int side)
        {
            double C(int a) => a == 0 ? s.P.X : a == 1 ? s.P.Y : s.P.Z; double H(int a) => (a == 1 ? s.S.Y : a == 0 ^ turn ? s.S.X : s.S.Z) / 2.0; int u = (axis + 1) % 3, v = (axis + 2) % 3;
            return new Face { Solid = i, Axis = axis * 2 + (side > 0 ? 1 : 0), At = C(axis) + side * H(axis), A0 = C(u) - H(u), A1 = C(u) + H(u), B0 = C(v) - H(v), B1 = C(v) + H(v) };
        }

        /// <summary>Área comum das duas faces, em m²; zero se é fresta.</summary>
        public static double Shared(Face a, Face b) { double w = Math.Min(a.A1, b.A1) - Math.Max(a.A0, b.A0), h = Math.Min(a.B1, b.B1) - Math.Max(a.B0, b.B0); return w <= 0.007 || h <= 0.007 ? 0 : w * h; }

        /// <summary>Pares de faces em disputa. A mesma superfície com a mesma tinta fica de fora no piso: a textura segue o mundo e as duas são iguais.</summary>
        public static List<(Face A, Face B)> Clashes(IReadOnlyList<Solid> solids)
        {
            var found = new List<(Face, Face)>(); var bins = new Dictionary<(int, long), List<Face>>();
            for (int i = 0; i < solids.Count; i++)
            {
                var s = solids[i]; if (!Square(s, out bool turn)) continue;
                for (int f = 0; f < 6; f++) if (f != 2) Try(Of(s, i, turn, f / 2, f % 2 == 1 ? 1 : -1)); // a face de baixo ninguém vê
            }
            void Try(Face face)
            {
                long k = (long)Math.Floor(face.At / Bin);
                for (long q = k - 1; q <= k + 1; q++)
                    if (bins.TryGetValue((face.Axis, q), out var near)) foreach (var o in near)
                        if (Math.Abs(o.At - face.At) < Near && Shared(o, face) > 0.003 && !(face.Axis == 3 && solids[o.Solid].Mat == solids[face.Solid].Mat && solids[o.Solid].Tint == solids[face.Solid].Tint)) found.Add((o, face));
                if (!bins.TryGetValue((face.Axis, k), out var list)) bins[(face.Axis, k)] = list = new List<Face>(); list.Add(face);
            }
            return found;
        }

        /// <summary>A mesma lista, na mesma ordem, com cópias no lugar das peças que avançam.</summary>
        public static List<Solid> Apart(IReadOnlyList<Solid> solids)
        {
            // Quem avança pode parar no plano de outra; mais uma ou duas voltas resolvem.
            var now = new List<Solid>(solids); for (int k = 0; k < 4; k++) { var pairs = Clashes(now); if (pairs.Count == 0) break; now = Move(now, solids, pairs); } return now;
        }

        private static List<Solid> Move(List<Solid> solids, IReadOnlyList<Solid> source, List<(Face A, Face B)> pairs)
        {
            var done = new List<Solid>(solids); var rivals = new Dictionary<(int, int), List<int>>(); double Bulk(int i) { var s = solids[i].S; return (double)s.X * s.Y * s.Z; }
            void Tie(int i, int axis, int o) { if (!rivals.TryGetValue((i, axis), out var l)) rivals[(i, axis)] = l = new List<int>(); l.Add(o); }
            foreach (var (a, b) in pairs) { bool first = Bulk(a.Solid) < Bulk(b.Solid); Tie(first ? a.Solid : b.Solid, a.Axis, first ? b.Solid : a.Solid); }
            // Da maior para a menor: cada uma fica um degrau acima da mais alta que encosta nela.
            var keys = new List<(int I, int Axis)>(rivals.Keys); var bulk = new Dictionary<int, double>(); foreach (var k in keys) bulk[k.I] = Bulk(k.I);
            keys.Sort((p, q) => { int c = bulk[q.I].CompareTo(bulk[p.I]); return c != 0 ? c : p.I != q.I ? p.I.CompareTo(q.I) : p.Axis.CompareTo(q.Axis); }); var level = new Dictionary<(int, int), int>();
            foreach (var k in keys)
            {
                var used = new HashSet<int>(); foreach (int o in rivals[k]) used.Add(level.TryGetValue((o, k.Axis), out int n) ? n : 0); int at = 1; while (used.Contains(at)) at++; level[k] = at;
                var s = done[k.I]; if (ReferenceEquals(s, source[k.I])) done[k.I] = s = s.Clone(); int axis = k.Axis / 2, side = k.Axis % 2 == 1 ? 1 : -1; double grow = at * Step; bool turn = Math.Abs(Math.Round(s.Ry / (Math.PI / 2))) % 2 == 1;
                s.P = new Vec3((float)(s.P.X + (axis == 0 ? side * grow / 2 : 0)), (float)(s.P.Y + (axis == 1 ? side * grow / 2 : 0)), (float)(s.P.Z + (axis == 2 ? side * grow / 2 : 0)));
                bool x = axis == 0 ^ turn; s.S = axis == 1 ? new Vec3(s.S.X, (float)(s.S.Y + grow), s.S.Z) : x ? new Vec3((float)(s.S.X + grow), s.S.Y, s.S.Z) : new Vec3(s.S.X, s.S.Y, (float)(s.S.Z + grow));
            }
            return done;
        }
    }
}
