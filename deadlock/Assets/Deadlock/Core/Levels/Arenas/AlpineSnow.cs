using System;
using System.Collections.Generic;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;

namespace Deadlock.Core
{
    /// <summary>
    /// Vestida de inverno da vila: neve acumulada, montes ao pé das paredes, trilhas pisadas, marcas de pneu, mato seco,
    /// lenha, placas, fios e acabamento das janelas. Nada aqui colide: não muda linha de visão nem caminho.
    /// </summary>
    public static class AlpineSnow
    {
        private static double Hash(double x, double z) { double v = Math.Sin(x * 12.9898 + z * 78.233) * 43758.5453; return v - Math.Floor(v); }
        private static SolidOpts Flat(int tint) => new SolidOpts { Tint = tint, CastShadow = false };

        /// <summary>Caixilho, travessas e floreira de uma parede de casa; vãos medidos a partir da ponta menor.</summary>
        public static void Windows(LevelBuilder b, double x0, double z0, double x1, double z1, double y, int floor, List<Gap> gaps)
        {
            bool ax = z0 == z1; double start = ax ? Math.Min(x0, x1) : Math.Min(z0, z1), line = ax ? z0 : x0;
            foreach (var g in gaps)
            {
                if (g.Y0 == null) continue;
                double c = start + (g.A + g.B) / 2, w = g.B - g.A, lo = y + g.Y0.Value, hi = y + g.Y1.Value;
                void Bar(double o, double h, double l, double tall, double t, string mat, int tint) => b.Deco(ax ? V(c + o, h, line) : V(line, h, c + o), ax ? V(l, tall, t) : V(t, tall, l), mat, Flat(tint));
                foreach (int k in new[] { -1, 1 }) Bar(k * (w / 2 - 0.04), (lo + hi) / 2, 0.08, hi - lo, 0.36, "wood", 0xd8c4a0);
                Bar(0, hi - 0.05, w, 0.1, 0.37, "wood", 0xd8c4a0); Bar(0, hi + 0.07, w + 0.24, 0.12, 0.4, "woodDark", 0xffffff);
                if (!g.Bare) { Bar(0, (lo + hi) / 2, 0.05, hi - lo - 0.1, 0.09, "wood", 0xd8c4a0); Bar(0, (lo + hi) / 2 + 0.1, w - 0.1, 0.05, 0.09, "wood", 0xd8c4a0); }
                if (floor == 0 || Hash(c, line) < 0.45) continue;
                Bar(0, lo - 0.16, w - 0.1, 0.2, 0.62, "wood", 0x8a5a3a);
                foreach (int face in new[] { -1, 1 })
                    for (int i = 0; i < 4; i++)
                    {
                        double o = -w / 2 + 0.18 + i * (w - 0.36) / 3, h = 0.08 + Hash(i, c) * 0.14;
                        b.Deco(ax ? V(c + o, lo - 0.06 + h / 2, line + face * 0.24) : V(line + face * 0.24, lo - 0.06 + h / 2, c + o), V(0.05, h, 0.05), "flat", Flat(i % 3 == 0 ? 0xa02c24 : 0x4a5a34));
                    }
            }
        }

        /// <summary>Pingentes espaçados num beiral.</summary>
        public static void Icicles(LevelBuilder b, double x0, double z0, double x1, double z1, double y)
        {
            bool ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0); double len = ax ? x1 - x0 : z1 - z0;
            for (double o = 0.3; o < len - 0.2; o += 0.75)
            {
                double at = (ax ? x0 : z0) + o + Hash(o, y) * 0.3, x = ax ? at : x0, z = ax ? z0 : at, h = 0.12 + Hash(at, x0 + z0) * 0.3;
                b.Cyl(V(x, y - h / 2, z), 0.045, h, "ice", new SolidOpts { Collider = SolidCollider.None, CastShadow = false, Tint = 0xd8ecf4 });
            }
        }

        private delegate bool Cover(double x, double z, double y, Solid skip = null);

        public static void Dress(LevelBuilder b)
        {
            var solids = b.Solids.ToArray();
            // Altura do que cobre o ponto: telhados inclinados contam pela ponta alta.
            bool Covered(double x, double z, double y, Solid skip = null)
            {
                foreach (var s in solids)
                {
                    if (s == skip || !s.Visible) continue;
                    bool turned = Math.Abs(Math.Sin(s.Ry)) > 0.5; double hx = (turned ? s.S.Z : s.S.X) / 2, hz = (turned ? s.S.X : s.S.Z) / 2;
                    if (Math.Abs(x - s.P.X) > hx || Math.Abs(z - s.P.Z) > hz) continue;
                    double top = s.P.Y + s.S.Y / 2 + Math.Abs(Math.Sin(s.Rx)) * s.S.Z / 2;
                    if (top > y + 0.02) return true;
                }
                return false;
            }
            Caps(b, solids, Covered);
            Drifts(b, solids, Covered);
            Trails(b, Covered);
            Scatter(b, Covered);
            Extras(b, solids, Covered);
        }

        private static bool Wintry(string m) => m.StartsWith("snow", StringComparison.Ordinal) || m == "ice";

        /// <summary>Neve em cima de muros, degraus, caixas e barris a céu aberto: lombadas arredondadas, de altura variada, com falhas.</summary>
        private static void Caps(LevelBuilder b, Solid[] solids, Cover covered)
        {
            foreach (var s in solids)
            {
                if (!s.Visible || s.Collider == SolidCollider.None || s.Shape != SolidShape.Box || s.Rx != 0 || s.Rz != 0 || Wintry(s.Mat)) continue;
                double top = s.P.Y + s.S.Y / 2, thin = Math.Min(s.S.X, s.S.Z), len = Math.Max(s.S.X, s.S.Z);
                if (top < 0.3 || top > 9 || thin < 0.2 || len > 12.5 || s.S.Y < 0.12 || covered(s.P.X, s.P.Z, top, s)) continue;
                bool alongX = s.S.X >= s.S.Z;
                if (thin > 1.4 || s.Ry != 0) { b.Deco(V(s.P.X, top + 0.05, s.P.Z), V(s.S.X + 0.04, 0.09, s.S.Z + 0.04), "snow", new SolidOpts { Ry = s.Ry }); if (s.Ry != 0) continue; }
                int n = (int)Math.Max(1, JsMath.Round(len / 0.8));
                double part = len / n, wide = Math.Min(thin, 1.3);
                for (int i = 0; i < n; i++)
                {
                    double o = -len / 2 + (i + 0.5) * part, x = s.P.X + (alongX ? o : 0), z = s.P.Z + (alongX ? 0 : o), r = Hash(x, z + top);
                    if (n > 2 && r < 0.13) continue;
                    double h = 0.05 + Hash(z, x) * 0.1, w = wide * (0.86 + r * 0.22), l = Math.Min(part * (1.02 + r * 0.25), len);
                    b.Deco(V(x, top, z), alongX ? V(2 * h, l, w) : V(w, l, 2 * h), "snow", new SolidOpts { Shape = SolidShape.Cyl, Rz = alongX ? Math.PI / 2 : 0, Rx = alongX ? 0 : Math.PI / 2 });
                }
            }
            foreach (var p in b.Props.ToArray())
            {
                if (!p.Id.StartsWith("barrel", StringComparison.Ordinal) && !p.Id.StartsWith("wooden", StringComparison.Ordinal)) continue;
                var info = Props.Get(p.Id); double top = p.P.Y + info.Size.Y * p.Scale;
                if (covered(p.P.X, p.P.Z, top + 0.1)) continue;
                double d = Math.Min(info.Size.X, info.Size.Z) * p.Scale * 0.86;
                b.Deco(V(p.P.X, top + 0.02, p.P.Z), V(d, 0.05, d), "snow", new SolidOpts { Shape = SolidShape.Cyl });
                b.Deco(V(p.P.X + d * 0.08, top + 0.06, p.P.Z), V(d * 0.6, 0.05, d * 0.66), "snow", new SolidOpts { Shape = SolidShape.Cyl });
            }
        }

        /// <summary>Montes encostados nas paredes e muros que dão para fora.</summary>
        private static void Drifts(LevelBuilder b, Solid[] solids, Cover covered)
        {
            foreach (var s in solids)
            {
                if (!s.Visible || s.Collider == SolidCollider.None || s.Shape != SolidShape.Box || s.Rx != 0 || s.Rz != 0 || s.Ry != 0 || Wintry(s.Mat)) continue;
                double thin = Math.Min(s.S.X, s.S.Z), len = Math.Max(s.S.X, s.S.Z), foot = s.P.Y - s.S.Y / 2;
                if (thin > 0.8 || len < 1.1 || s.S.Y < 0.9 || !(Math.Abs(foot) < 0.05 || Math.Abs(foot - 1.4) < 0.05 || Math.Abs(foot - 2.4) < 0.05)) continue;
                bool alongX = s.S.X > s.S.Z;
                foreach (int k in new[] { -1, 1 })
                {
                    double face = (alongX ? s.P.Z : s.P.X) + k * thin / 2, px = alongX ? s.P.X : face + k * 0.45, pz = alongX ? face + k * 0.45 : s.P.Z;
                    if (covered(px, pz, foot + 0.5) || Math.Abs(px) > 79 || Math.Abs(pz) > 59) continue;
                    char f = alongX ? (k > 0 ? 's' : 'n') : (k > 0 ? 'e' : 'w');
                    double r = Hash(px, pz), h = 0.2 + r * 0.26, d = 0.55 + r * 0.45;
                    Heap(b, alongX ? s.P.X : face, foot, alongX ? face : s.P.Z, len - 0.15 - r * 0.3, alongX, h, d, f);
                }
            }
        }

        /// <summary>Neve juntada ao pé da parede: rampa baixa e contínua, torrões ao longo dela e montes mais altos nos cantos.</summary>
        private static void Heap(LevelBuilder b, double x, double y, double z, double len, bool alongX, double h, double d, char face)
        {
            double ox = face == 'e' ? 1 : face == 'w' ? -1 : 0, oz = face == 's' ? 1 : face == 'n' ? -1 : 0;
            Lift(b, y, () =>
            {
                Polar.Drift(b, x, z, len, face, h * 0.34, d * 0.55);
                for (double o = -len / 2; o <= len / 2; o += 0.95)
                {
                    bool corner = Math.Abs(o) > len / 2 - 0.9;
                    double px = x + (alongX ? o : 0), pz = z + (alongX ? 0 : o), r = Hash(px, pz);
                    if (!corner && r < 0.45) continue;
                    double tall = corner ? 0.2 + r * 0.16 : 0.07 + r * 0.1, part = 0.55 + Hash(pz, px) * 0.7, deep = corner ? 0.42 + r * 0.2 : 0.22 + r * 0.22;
                    double cx = x + (alongX ? Math.Max(-len / 2 + part / 2, Math.Min(len / 2 - part / 2, o)) : 0), cz = z + (alongX ? 0 : Math.Max(-len / 2 + part / 2, Math.Min(len / 2 - part / 2, o)));
                    Polar.Drift(b, cx, cz, part, face, tall, deep);
                    b.Deco(V(px + ox * deep * 0.45, 0, pz + oz * deep * 0.45), alongX ? V(tall * 0.9, part * 0.8, deep * 0.9) : V(deep * 0.9, part * 0.8, tall * 0.9), "snow",
                        new SolidOpts { Shape = SolidShape.Cyl, Rz = alongX ? Math.PI / 2 : 0, Rx = alongX ? 0 : Math.PI / 2, CastShadow = false });
                }
            });
        }

        /// <summary>Pegadas pelas rotas, rodas na estrada e torrões de neve na beira.</summary>
        private static void Trails(LevelBuilder b, Cover covered)
        {
            int n = 0;
            foreach (var lane in ArenaVillage.Plan.Lanes)
                for (int i = 1; i < lane.Via.Length; i++)
                {
                    Vec3 a = lane.Via[i - 1], c = lane.Via[i]; if (Math.Abs(a.Y - c.Y) > 0.1) continue;
                    double len = Vec3.Flat(a, c), ux = (c.X - a.X) / len, uz = (c.Z - a.Z) / len, turn = Math.Atan2(ux, uz);
                    for (double t = 0; t < len; t += 0.85)
                    {
                        // Duas fileiras de passos, pé direito e esquerdo.
                        foreach (var (side, wander) in new[] { (0.0, 0.7) })
                        {
                            double foot = side + (n % 2 == 0 ? 0.11 : -0.11) + Math.Sin(t * 0.45 + side) * wander, x = a.X + ux * t + uz * foot, z = a.Z + uz * t - ux * foot;
                            n++;
                            if (x > 17 && x < 25 || Hash(x, z) < 0.12 || covered(x, z, a.Y + 0.3)) continue;
                            b.Deco(V(x, a.Y + 0.024 + (n % 7) * 0.0004, z), V(0.12, 0.004, 0.27), "snowPacked", new SolidOpts { Ry = turn + (Hash(z, x) - 0.5) * 0.3, CastShadow = false });
                        }
                    }
                }
            // Estrada principal (z 11,5 a 16,5): sulcos de pneu rentes e torrões na beira.
            foreach (var (from, to) in new[] { (-66.0, -24.0), (-9.0, 17.5), (24.5, 66.0) })
                for (double x = from; x < to; x += 0.7)
                {
                    // Sulcos em trechos longos, para não virar centenas de peças.
                    if ((int)Math.Round((x - from) / 0.7) % 4 == 0 && x + 2.8 < to + 0.7)
                        foreach (double z in new[] { 13.1, 14.9 }) b.Deco(V(x + 1.4, 0.021 + (n++ % 5) * 0.0004, z + Math.Sin(x * 0.21) * 0.25), V(2.84, 0.004, 0.26), "snowPacked", Flat(0xe0dcd8));
                    foreach (double edge in new[] { 11.5, 16.5 })
                        for (int k = 0; k < 2; k++)
                        {
                            double w = 0.04 + Hash(x + k, edge) * 0.09, px = x + Hash(k, x) * 0.7, pz = edge + (Hash(edge + k, x) - 0.5) * 0.8;
                            b.Deco(V(px, w * 0.12, pz), V(w, w * 0.34, w * 0.75), "snow", new SolidOpts { Ry = w * 17, Rz = (Hash(px, pz) - 0.5) * 0.5, CastShadow = false });
                        }
                }
        }

        /// <summary>Pedras e capim seco saindo da neve.</summary>
        private static void Scatter(LevelBuilder b, Cover covered)
        {
            for (int i = 0; i < 380; i++)
            {
                double x = -78 + Hash(i, 3.3) * 156, z = -58 + Hash(7.1, i) * 116;
                double y = x < -24 && z < -14 || x > 34 && z < -14 ? 1.4 : 0;
                if (x > 16 && x < 26 || z > 10.5 && z < 17.5 || x > -20 && x < 14 && z < -10 && z > -52 || covered(x, z, y + 0.25)) continue;
                if (i % 6 == 0) { b.Prop(i % 12 == 0 ? "rock_d" : "rock_e", x, y - 0.08, z, i * 47, 0.2 + Hash(x, z) * 0.28); continue; }
                for (int k = 0; k < 4; k++)
                {
                    double a = k * 1.05 + Hash(i, k), h = 0.16 + Hash(k, i) * 0.26;
                    b.Deco(V(x + Math.Cos(a) * 0.09, y + h * 0.42, z + Math.Sin(a) * 0.09), V(0.015, h, 0.015), "flat", new SolidOpts { Rx = Math.Sin(a) * 0.45, Rz = -Math.Cos(a) * 0.45, Tint = k % 2 == 0 ? 0xa89058 : 0x8a7444, CastShadow = false });
                }
            }
        }

        /// <summary>Lenha encostada nas casas, placas penduradas e fiação entre os postes.</summary>
        private static void Extras(LevelBuilder b, Solid[] solids, Cover covered)
        {
            int signs = 0;
            foreach (var s in solids)
            {
                if (!s.Visible || s.Collider == SolidCollider.None || s.Rx != 0 || s.Rz != 0 || s.Ry != 0) continue;
                double thin = Math.Min(s.S.X, s.S.Z), len = Math.Max(s.S.X, s.S.Z), foot = s.P.Y - s.S.Y / 2;
                if (thin > 0.35 || len < 2.4 || s.S.Y < 2.6 || foot > 2.5 || foot < -0.1) continue;
                bool alongX = s.S.X > s.S.Z;
                int k = Hash(s.P.X, s.P.Z) < 0.5 ? -1 : 1;
                Vec3 At(double o, double h, double d) => alongX ? V(s.P.X + o, foot + h, s.P.Z + k * (thin / 2 + d)) : V(s.P.X + k * (thin / 2 + d), foot + h, s.P.Z + o);
                var probe = At(0, 0.6, 0.5); if (covered(probe.X, probe.Z, foot + 0.6)) continue;
                double r = Hash(s.P.Z, s.P.X);
                if (r < 0.22)
                {
                    // Toras deitadas, com o topo do corte para fora.
                    for (int row = 0; row < 4; row++) for (int i = 0; i < 9 - row; i++)
                        b.Deco(At((i - (8 - row) / 2.0) * 0.21, 0.1 + row * 0.18, 0.25), V(0.19, 0.44, 0.19), "wood", new SolidOpts { Shape = SolidShape.Cyl, Rx = alongX ? Math.PI / 2 : 0, Rz = alongX ? 0 : Math.PI / 2, Tint = i % 2 == 0 ? 0xc4a47c : 0xa8865c });
                    b.Deco(At(0, 0.83, 0.25), alongX ? V(1.5, 0.1, 0.5) : V(0.5, 0.1, 1.5), "snow");
                }
                else if (r > 0.8 && signs < 14)
                {
                    signs++;
                    b.Deco(At(len * 0.3, 2.62, 0.4), alongX ? V(0.06, 0.06, 0.8) : V(0.8, 0.06, 0.06), "metalFlat", Flat(0x2a2c2e));
                    b.Deco(At(len * 0.3, 2.28, 0.55), alongX ? V(0.06, 0.5, 0.7) : V(0.7, 0.5, 0.06), "wood", Flat(signs % 2 == 0 ? 0x6a3a2a : 0x3a5a4a));
                    b.Deco(At(len * 0.3, 2.28, 0.55), alongX ? V(0.075, 0.12, 0.46) : V(0.46, 0.12, 0.075), "flat", Flat(0xd8c890));
                }
            }
            var posts = b.Props.FindAll(p => p.Id == "street_lamp_01");
            for (int i = 1; i < posts.Count; i++)
            {
                Vec3 a = posts[i - 1].P, c = posts[i].P; double len = Vec3.Flat(a, c); if (len > 32 || len < 4) continue;
                const int N = 10; double turn = Math.Atan2(c.X - a.X, c.Z - a.Z);
                for (int k = 0; k < N; k++)
                {
                    double f = (k + 0.5) / N, sag = 0.25 * 4 * f * (1 - f);
                    b.Deco(V(a.X + (c.X - a.X) * f, a.Y + 3.75 - sag, a.Z + (c.Z - a.Z) * f), V(0.012, 0.012, len / N + 0.02), "flat", new SolidOpts { Ry = turn, Rx = 0.25 * 4 * (1 - 2 * f) / len, Tint = 0x17181a, CastShadow = false });
                }
            }
        }
    }
}
