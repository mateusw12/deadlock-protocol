using System;
using System.Collections.Generic;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;

namespace Deadlock.Core
{
    /// <summary>Peças de base polar: módulos aquecidos, neve acumulada, veículos de esteira e a mobília de quem mora no gelo. Nada aqui sorteia.</summary>
    public static class Polar
    {
        public const int ORANGE = 0xb4552f, NAVY = 0x35546e, PALE = 0xc6cbc8, STEEL = 0x8f9698, DARK = 0x2b3033, YELLOW = 0xc79a22, OAK = 0xc8a47a;
        private static readonly SolidOpts Lit = new SolidOpts { Unlit = true, CastShadow = false };
        private static double Hash(double x, double z) { double v = Math.Sin(x * 12.9898 + z * 78.233) * 43758.5453; return v - Math.Floor(v); }

        // ------------------------------------------------------------ vãos em coordenadas do mapa: `c` é o meio, `w` a largura

        public static Gap Pass(double c, double w = 2.2, double h = 2.6) => new Gap { A = c - w / 2, B = c + w / 2, Y1 = h, Bare = true };
        public static Gap Leaf(double c, double w = 1.6, string style = "steel") => new Gap { A = c - w / 2, B = c + w / 2, Y1 = 2.4, Ajar = true, Door = style };
        public static Gap Pane(double c, double w = 1.8, double y0 = 1.05, double y1 = 2.2) => new Gap { A = c - w / 2, B = c + w / 2, Y0 = y0, Y1 = y1 };
        public static Gap Slit(double c, double w = 1.5) => new Gap { A = c - w / 2, B = c + w / 2, Y0 = 1.05, Y1 = 2.2, Bare = true };

        /// <summary>Parede com os vãos dados em coordenadas do mapa.</summary>
        public static void Stretch(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double h, string mat, int tint, double t, params Gap[] gaps)
        {
            double from = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0) ? Math.Min(x0, x1) : Math.Min(z0, z1);
            b.Wall(x0, z0, x1, z1, y, h, mat, new SolidOpts { T = t, Tint = tint, Gaps = Array.ConvertAll(gaps, g => g.Shift(-from)) });
        }
        /// <summary>Forro fino, só desenho, com os mesmos vãos; `low` guarda só as portas, para rodapé e barrado.</summary>
        private static void Skin(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double h, string mat, int tint, double t, Gap[] gaps, bool low)
        {
            double from = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0) ? Math.Min(x0, x1) : Math.Min(z0, z1); var list = new List<Gap>();
            foreach (var g in gaps) if (!low || g.Y0 == null) { var q = g.Shift(-from); q.Bare = true; if (low) q.Y1 = h; list.Add(q); }
            b.Wall(x0, z0, x1, z1, y, h, mat, new SolidOpts { T = t, Tint = tint, Collider = SolidCollider.None, Gaps = list.ToArray() });
        }

        /// <summary>
        /// Módulo aquecido: casca de chapa, forro por dentro, rodapé, barrado, piso, teto com vigas, telhado com neve e gelo nos beirais.
        /// `drifts`: lados ("nswe") em que a neve encosta. `sky`: claraboia no telhado (x0, z0, x1, z1).
        /// </summary>
        public static void Module(LevelBuilder b, double x0, double z0, double x1, double z1, double h, int tint, string lining, int inner, string floor, int floorTint, Gap[] n, Gap[] s, Gap[] w, Gap[] e, string drifts, double[] sky = null, bool flat = false, string shell = "sheet")
        {
            const double T = 0.3, I = 0.18; double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, W = x1 - x0, D = z1 - z0;
            b.Deco(V(cx, 0.014, cz), V(W - 0.3, 0.028, D - 0.3), floor, new SolidOpts { Tint = floorTint, CastShadow = false });
            foreach (var (g, z, k, side) in new[] { (n, z0, 1, 'n'), (s, z1, -1, 's') })
            {
                if (g == null) continue;
                Stretch(b, x0 - T / 2, z, x1 + T / 2, z, 0, h, shell, tint, T, g); Skin(b, x0 - 0.2, z, x1 + 0.2, z, 0, 0.34, "concreteDark", 0xb4b6b2, T + 0.1, g, true);
                Skin(b, x0 + 0.15, z + k * I, x1 - 0.15, z + k * I, 0, h, lining, inner, 0.05, g, false); Skin(b, x0 + 0.15, z + k * (I + 0.03), x1 - 0.15, z + k * (I + 0.03), 0, 0.12, "metalFlat", STEEL, 0.03, g, true);
                if (drifts.IndexOf(side) >= 0) Drifts(b, x0, x1, z - k * T / 2, side, g);
            }
            foreach (var (g, x, k, side) in new[] { (w, x0, 1, 'w'), (e, x1, -1, 'e') })
            {
                if (g == null) continue;
                Stretch(b, x, z0 + T / 2, x, z1 - T / 2, 0, h, shell, tint, T, g); Skin(b, x, z0 + 0.2, x, z1 - 0.2, 0, 0.34, "concreteDark", 0xb4b6b2, T + 0.1, g, true);
                Skin(b, x + k * I, z0 + 0.15, x + k * I, z1 - 0.15, 0, h, lining, inner, 0.05, g, false); Skin(b, x + k * (I + 0.03), z0 + 0.2, x + k * (I + 0.03), z1 - 0.2, 0, 0.12, "metalFlat", STEEL, 0.03, g, true);
                if (drifts.IndexOf(side) >= 0) Drifts(b, z0, z1, x - k * T / 2, side, g);
            }
            foreach (double x in new[] { x0, x1 }) foreach (double z in new[] { z0, z1 }) b.Deco(V(x, h / 2, z), V(0.42, h, 0.42), "paintedSteel", Tint(0x59626a));
            // Vigas do teto, no sentido curto.
            bool longX = W >= D; double len = longX ? W : D;
            for (double o = 1.4; o < len - 0.6; o += 2.6)
            {
                double q = (longX ? x0 : z0) + o; if (sky != null && q > (longX ? sky[0] : sky[1]) - 0.2 && q < (longX ? sky[2] : sky[3]) + 0.2) continue;
                b.Deco(longX ? V(q, h - 0.09, cz) : V(cx, h - 0.09, q), longX ? V(0.14, 0.18, D - 0.4) : V(W - 0.4, 0.18, 0.14), "paintedSteel", Tint(0x8a9294));
            }
            if (!flat) Lid(b, x0 - 0.35, z0 - 0.35, x1 + 0.35, z1 + 0.35, h, sky);
        }

        /// <summary>Telhado plano com beiral, neve em cima e gelo pendurado.</summary>
        public static void Lid(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double[] sky = null, bool ice = true)
        {
            if (sky == null) { b.Block(x0, y, z0, x1, y + 0.2, z1, "sheet", Tint(0x8d9598)); b.Deco(V((x0 + x1) / 2, y + 0.36, (z0 + z1) / 2), V(x1 - x0 + 0.1, 0.32, z1 - z0 + 0.1), "snow"); }
            else
            {
                foreach (var (a, c, d, e) in new[] { (x0, z0, x1, sky[1]), (x0, sky[3], x1, z1), (x0, sky[1], sky[0], sky[3]), (sky[2], sky[1], x1, sky[3]) })
                    if (d - a > 0.1 && e - c > 0.1) { b.Block(a, y, c, d, y + 0.2, e, "sheet", Tint(0x8d9598)); b.Deco(V((a + d) / 2, y + 0.36, (c + e) / 2), V(d - a + 0.08, 0.32, e - c + 0.08), "snow"); }
                Clerestory(b, sky[0], sky[1], sky[2], sky[3], y + 0.2);
            }
            foreach (double z in new[] { z0, z1 }) b.Deco(V((x0 + x1) / 2, y + 0.1, z), V(x1 - x0 + 0.06, 0.26, 0.08), "paintedSteel", Tint(0x4d5659));
            foreach (double x in new[] { x0, x1 }) b.Deco(V(x, y + 0.1, (z0 + z1) / 2), V(0.08, 0.26, z1 - z0 + 0.06), "paintedSteel", Tint(0x4d5659));
            if (ice) { Icicles(b, x0, z0, x1, z0, y - 0.03); Icicles(b, x0, z1, x1, z1, y - 0.03); }
        }

        /// <summary>Claraboia: quatro lados de vidro e tampa com neve, por onde o sol entra em faixas.</summary>
        public static void Clerestory(LevelBuilder b, double x0, double z0, double x1, double z1, double y)
        {
            double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; bool longX = x1 - x0 >= z1 - z0; double len = longX ? x1 - x0 : z1 - z0; int n = (int)Math.Max(2, JsMath.Round(len / 1.6));
            foreach (double z in new[] { z0, z1 }) { b.Deco(V(cx, y + 0.1, z), V(x1 - x0 + 0.12, 0.24, 0.12), "paintedSteel", Tint(0x59626a)); b.Box(V(cx, y + 0.58, z), V(x1 - x0, 0.72, 0.02), "glass"); }
            foreach (double x in new[] { x0, x1 }) { b.Deco(V(x, y + 0.1, cz), V(0.12, 0.24, z1 - z0), "paintedSteel", Tint(0x59626a)); b.Box(V(x, y + 0.58, cz), V(0.02, 0.72, z1 - z0), "glass"); }
            for (int i = 0; i <= n; i++) foreach (int k in new[] { 0, 1 }) { double o = i * len / n; b.Block(longX ? x0 + o - 0.05 : (k == 0 ? x0 : x1) - 0.05, y - 0.1, longX ? (k == 0 ? z0 : z1) - 0.05 : z0 + o - 0.05, longX ? x0 + o + 0.05 : (k == 0 ? x0 : x1) + 0.05, y + 0.96, longX ? (k == 0 ? z0 : z1) + 0.05 : z0 + o + 0.05, "paintedSteel", Tint(0x59626a)); }
            for (int i = 0; i <= n; i++) { double o = i * len / n; b.Deco(longX ? V(x0 + o, y + 0.9, cz) : V(cx, y + 0.9, z0 + o), longX ? V(0.08, 0.1, z1 - z0) : V(x1 - x0, 0.1, 0.08), "paintedSteel", Tint(0x59626a)); }
            b.Block(x0 - 0.2, y + 0.96, z0 - 0.2, x1 + 0.2, y + 1.06, z1 + 0.2, "sheet", Tint(0x8d9598)); b.Deco(V(cx, y + 1.17, cz), V(x1 - x0 + 0.44, 0.22, z1 - z0 + 0.44), "snow");
        }

        // ------------------------------------------------------------ neve e gelo

        /// <summary>Neve encostada na parede: rampa baixa; (x, z) é o meio dela ao pé da parede e `face` é para onde ela desce.</summary>
        public static void Drift(LevelBuilder b, double x, double z, double len, char face, double h = 0.45, double d = 0.9)
        {
            const double th = 0.24; double ang = Math.Atan2(h, d), ux = face == 'e' ? 1 : face == 'w' ? -1 : 0, uz = face == 's' ? 1 : face == 'n' ? -1 : 0;
            double ry = face == 's' ? 0 : face == 'n' ? Math.PI : face == 'e' ? Math.PI / 2 : -Math.PI / 2;
            b.Deco(V(x + ux * d / 2, h / 2 - th / 2 / Math.Cos(ang), z + uz * d / 2), V(len, th, JsMath.Hypot(h, d)), "snow", new SolidOpts { Rx = ang, Ry = ry });
        }
        private static void Drifts(LevelBuilder b, double from, double to, double line, char face, Gap[] gaps)
        {
            var list = new List<Gap>(); foreach (var g in gaps) if (g.Y0 == null) list.Add(g);
            list.Sort((p, q) => p.A.CompareTo(q.A)); list.Add(new Gap { A = to + 0.35, B = to }); double at = from - 0.35;
            foreach (var g in list)
            {
                double a = at + 0.35, c = g.A - 0.35, len = c - a, half = len / 2; at = g.B;
                if (len < 0.8) continue;
                // Dois montes desiguais por trecho, para a linha não ficar reta.
                foreach (int k in new[] { 0, 1 })
                {
                    double m = a + half * (k + 0.5), r = Hash(m, line); bool ax = face == 'n' || face == 's';
                    Drift(b, ax ? m : line, ax ? line : m, half + (k == 0 ? 0.12 : 0), face, 0.36 + r * 0.46, 0.72 + r * 0.5);
                }
            }
        }
        /// <summary>Banco de neve empurrado pela lâmina: abrigo de agachado.</summary>
        public static void Berm(LevelBuilder b, double x, double z, double len, bool alongX, double h = 1)
        {
            double d = h * 0.85; foreach (int k in new[] { -1, 1 }) Drift(b, x, z, len - (k > 0 ? 0.1 : 0), alongX ? (k > 0 ? 's' : 'n') : (k > 0 ? 'e' : 'w'), h, d);
            foreach (int k in new[] { -1, 1 }) foreach (var (f, w) in new[] { (0.22, 1.3), (0.5, 0.75), (0.8, 0.34) }) { double o = k * (len / 2 - 0.05); b.Deco(alongX ? V(x + o, h * f * 0.9, z) : V(x, h * f * 0.9, z + o), alongX ? V(0.5 - f * 0.3, h * 0.36, w * h) : V(w * h, h * 0.36, 0.5 - f * 0.3), "snow", new SolidOpts { Ry = k * 0.12 }); }
            b.Clip(x - (alongX ? len / 2 : d * 0.55), 0, z - (alongX ? d * 0.55 : len / 2), x + (alongX ? len / 2 : d * 0.55), h - 0.05, z + (alongX ? d * 0.55 : len / 2), SolidCollider.World);
        }
        /// <summary>Fileira de pingentes de gelo ao longo de um beiral.</summary>
        public static void Icicles(LevelBuilder b, double x0, double z0, double x1, double z1, double y)
        {
            bool ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0); double len = ax ? Math.Abs(x1 - x0) : Math.Abs(z1 - z0), a = ax ? Math.Min(x0, x1) : Math.Min(z0, z1);
            for (double o = 0.3; o < len - 0.2; o += 0.42)
            {
                double at = a + o + Hash(o, a) * 0.2, r = Hash(at, y + z0 + x0); if (r < 0.42) continue; double h = 0.08 + (r - 0.42) * 0.62, x = ax ? at : x0, z = ax ? z0 : at;
                b.Cyl(V(x, y - h / 2, z), 0.045, h, "ice", new SolidOpts { Collider = SolidCollider.None, CastShadow = false, Tint = 0xd8ecf4 }); b.Cyl(V(x, y - h - h * 0.25, z), 0.022, h * 0.5, "ice", new SolidOpts { Collider = SolidCollider.None, CastShadow = false, Tint = 0xd8ecf4 });
            }
        }
        /// <summary>Blocos de gelo cortados, empilhados: abrigo que segura bala.</summary>
        public static void IceBlocks(LevelBuilder b, double x, double z, bool alongX, bool tall = false)
        {
            void Cube(double o, double y, double s, double turn) => b.Box(alongX ? V(x + o, y + s * 0.4, z) : V(x, y + s * 0.4, z + o), V(s, s * 0.8, s), "ice", new SolidOpts { Ry = turn, Tint = 0xb4d4e0 });
            Cube(-0.58, 0, 1.1, 0.05); Cube(0.58, 0, 1.12, -0.07); if (tall) { Cube(-0.4, 0.88, 1.0, -0.12); Cube(0.52, 0.89, 0.8, 0.16); } double top = tall ? 1.68 : 0.9;
            b.Deco(alongX ? V(x - 0.4, top + 0.03, z) : V(x, top + 0.03, z - 0.4), V(0.9, 0.08, 0.9), "snow", new SolidOpts { Ry = -0.1 });
        }

        // ------------------------------------------------------------ veículos e máquinas

        private static Action<double, double, double, double, double, double, string, int, bool> Frame(LevelBuilder b, double x, double z, bool alongZ) => (lx, ly, lz, sx, sy, sz, mat, tint, solid) =>
            b.Box(alongZ ? V(x + lx, ly, z + lz) : V(x + lz, ly, z - lx), alongZ ? V(sx, sy, sz) : V(sz, sy, sx), mat, new SolidOpts { Tint = tint, Collider = solid ? SolidCollider.World : SolidCollider.None, Unlit = mat.StartsWith("glow", StringComparison.Ordinal) ? true : (bool?)null });

        /// <summary>Trator de neve sobre esteiras, com lâmina na frente (lado negativo do eixo).</summary>
        public static void Snowcat(LevelBuilder b, double x, double z, bool alongZ, int tint = ORANGE)
        {
            var P = Frame(b, x, z, alongZ);
            foreach (int k in new[] { -1, 1 })
            {
                P(k * 0.98, 0.46, 0.1, 0.62, 0.9, 4.5, "rubber", 0x3a3d3f, true); for (int i = 0; i < 12; i++) foreach (double h in new[] { 0.02, 0.93 }) P(k * 0.98, h, -2.05 + i * 0.39, 0.7, 0.05, 0.1, "metalFlat", 0x6a7072, false);
                for (int i = 0; i < 5; i++) { P(k * 1.3, 0.42, -1.6 + i * 0.85, 0.04, 0.56, 0.56, "metalFlat", STEEL, false); P(k * 1.33, 0.42, -1.6 + i * 0.85, 0.03, 0.2, 0.2, "paintedSteel", tint, false); }
                P(k * 0.98, 1.0, 0.1, 0.74, 0.06, 4.6, "paintedSteel", DARK, false); P(k * 0.72, 1.12, -2.18, 0.26, 0.18, 0.06, "glowWarm", 0xffffff, false); P(k * 1.18, 2.3, -1.7, 0.05, 0.4, 0.05, "metalFlat", DARK, false); P(k * 1.3, 2.06, -1.72, 0.2, 0.32, 0.05, "windowDark", 0xffffff, false);
                P(k * 0.7, 0.55, -2.65, 0.12, 0.14, 1.0, "paintedSteel", DARK, false);
            }
            P(0, 1.05, 0.05, 2.2, 0.34, 4.4, "paintedSteel", tint, true); P(0, 1.95, -0.85, 2.1, 1.5, 2.0, "paintedSteel", tint, true); P(0, 2.12, -0.85, 2.14, 0.72, 1.62, "windowDark", 0xffffff, false); P(0, 2.12, -1.87, 1.8, 0.76, 0.03, "windowDark", 0xffffff, false); P(0, 2.12, 0.17, 1.6, 0.6, 0.03, "windowDark", 0xffffff, false);
            foreach (int k in new[] { -1, 1 }) P(k * 0.35, 2.1, -1.89, 0.03, 0.7, 0.02, "rubber", DARK, false);
            P(0, 2.76, -0.85, 2.24, 0.12, 2.16, "paintedSteel", 0xd8dad4, false); foreach (double w in new[] { -0.7, -0.25, 0.25, 0.7 }) P(w, 2.88, -1.75, 0.26, 0.16, 0.12, "glowWarm", 0xffffff, false); P(0.8, 2.92, 0, 0.16, 0.2, 0.16, "glowAmber", 0xffffff, false);
            P(0, 1.62, 1.35, 2.0, 0.8, 1.7, "paintedSteel", 0x4a5356, true); for (int i = 0; i < 6; i++) P(0, 1.42 + i * 0.1, 2.22, 1.6, 0.04, 0.04, "metalFlat", DARK, false); P(0, 2.07, 1.35, 1.9, 0.12, 1.6, "snow", 0xffffff, false); P(-0.75, 2.3, 0.55, 0.12, 0.7, 0.12, "metalFlat", 0x3a3230, false);
            P(0, 0.62, -3.1, 3.0, 0.95, 0.14, "paintedSteel", YELLOW, true); P(0, 0.17, -3.2, 3.0, 0.12, 0.12, "metalFlat", STEEL, false); foreach (int k in new[] { -1, 1 }) P(k * 1.3, 0.62, -3.24, 0.36, 0.9, 0.12, "paintedSteel", YELLOW, false); P(0, 0.32, -3.4, 2.6, 0.5, 0.4, "snow", 0xffffff, false);
        }

        /// <summary>Moto de neve.</summary>
        public static void Sled(LevelBuilder b, double x, double z, bool alongZ, int tint = NAVY, bool covered = false)
        {
            var P = Frame(b, x, z, alongZ); double hx = alongZ ? 0.45 : 1.25, hz = alongZ ? 1.25 : 0.45; b.Clip(x - hx, 0, z - hz, x + hx, 0.95, z + hz, SolidCollider.World);
            if (covered) { P(0, 0.5, 0.05, 0.95, 0.86, 2.3, "canvas", 0x6f7a72, false); P(0, 0.98, -0.45, 0.8, 0.24, 0.9, "canvas", 0x6f7a72, false); P(0, 0.97, 0.6, 0.8, 0.1, 1.1, "snow", 0xffffff, false); foreach (double o in new[] { -0.6, 0.5 }) P(0, 0.52, o, 0.98, 0.9, 0.04, "flat", 0x2a2c2a, false); return; }
            P(0, 0.22, 0.45, 0.42, 0.38, 1.55, "rubber", DARK, false); P(0, 0.5, 0.15, 0.52, 0.28, 1.95, "paintedSteel", tint, false); P(0, 0.73, 0.6, 0.38, 0.2, 1.05, "rubber", 0x3a3d3f, false); P(0, 0.72, -0.55, 0.72, 0.36, 0.8, "paintedSteel", tint, false); P(0, 0.76, -0.97, 0.4, 0.14, 0.04, "glowWarm", 0xffffff, false);
            P(0, 1.02, -0.4, 0.5, 0.28, 0.03, "windowDark", 0xffffff, false); P(0, 1.02, -0.12, 0.72, 0.04, 0.04, "metalFlat", DARK, false); P(0, 0.93, -0.14, 0.05, 0.2, 0.05, "metalFlat", DARK, false); P(0, 0.91, -0.56, 0.6, 0.02, 0.12, "flat", 0xe6e2d8, false);
            foreach (int k in new[] { -1, 1 }) { P(k * 0.44, 0.05, -0.65, 0.13, 0.04, 1.25, "paintedSteel", DARK, false); P(k * 0.44, 0.24, -0.6, 0.05, 0.36, 0.05, "metalFlat", STEEL, false); P(k * 0.3, 0.42, -0.6, 0.3, 0.05, 0.05, "metalFlat", STEEL, false); }
        }

        /// <summary>Tanque de combustível deitado sobre berços, com boca, válvula e faixa.</summary>
        public static void FuelTank(LevelBuilder b, double x, double z, double len, bool alongX, int tint = 0xc4c8c2)
        {
            const double D = 2.0; Vec3 At(double o, double y, double s = 0) => alongX ? V(x + o, y, z + s) : V(x + s, y, z + o); Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l);
            SolidOpts Lie(int t, SolidCollider c = SolidCollider.None) => new SolidOpts { Rz = alongX ? Math.PI / 2 : 0, Rx = alongX ? 0 : Math.PI / 2, Tint = t, Collider = c };
            b.Cyl(At(0, 1.4), D, len, "paintedSteel", Lie(tint, SolidCollider.World)); foreach (int k in new[] { -1, 1 }) { b.Cyl(At(k * (len / 2 + 0.05), 1.4), D * 0.86, 0.14, "paintedSteel", Lie(tint)); b.Cyl(At(k * len * 0.3, 1.4), D + 0.03, 0.09, "metalFlat", Lie(STEEL)); b.Box(At(k * len * 0.3, 0.3), Size(0.34, 0.6, 1.7), "concrete"); }
            b.Cyl(At(0, 1.4), D + 0.025, 0.42, "paintedSteel", Lie(ORANGE)); b.Cyl(At(0.5, 2.46), 0.5, 0.18, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = STEEL }); b.Deco(At(-len * 0.24, 2.4), Size(len * 0.4, 0.1, 0.7), "snow");
            b.Cyl(At(len / 2 - 0.3, 0.3, 0.55), 0.09, 0.6, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = YELLOW }); b.Cyl(At(len / 2 - 0.3, 0.6, 0.72), 0.24, 0.04, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Rx = alongX ? Math.PI / 2 : 0, Rz = alongX ? 0 : Math.PI / 2, Tint = 0xb8432a });
            foreach (double s in new[] { -0.17, 0.17 }) b.Deco(At(-len / 2 + 0.6 + s, 1.25, 1.12), Size(0.03, 2.5, 0.03), "metalFlat", Tint(STEEL)); for (double y = 0.3; y < 2.4; y += 0.3) b.Deco(At(-len / 2 + 0.6, y, 1.12), Size(0.34, 0.025, 0.025), "metalFlat", Tint(STEEL));
        }

        /// <summary>Grupo gerador com painel aceso e escape até o teto.</summary>
        public static void Genset(LevelBuilder b, double x, double z, string face, double ceiling, int tint = 0x5d7a5a)
        {
            var l = new LocalBuilder(b, x, 0, z, face); l.Solid(0, 0, 3.0, 1.55, 1.15);
            l.Box(0, 0.12, 0, 3.0, 0.24, 1.1, "paintedSteel", YELLOW); l.Box(-0.35, 0.82, 0, 1.4, 1.1, 0.86, "paintedSteel", tint); l.Cyl(0.75, 0.78, 0, 0.86, 0.9, "w", "metalFlat", STEEL); l.Box(1.36, 0.9, 0, 0.2, 1.25, 1.05, "paintedSteel", tint); for (int i = 0; i < 8; i++) l.Box(1.47, 0.42 + i * 0.13, 0, 0.03, 0.05, 0.92, "metalFlat", DARK);
            for (int i = 0; i < 5; i++) l.Cyl(-0.85 + i * 0.25, 1.42, 0, 0.17, 0.12, "h", "metalFlat", DARK); l.Box(-1.28, 1.0, 0.1, 0.32, 0.9, 0.7, "paintedSteel", 0xc4c6bd); l.Box(-1.28, 1.24, 0.46, 0.24, 0.18, 0.02, "glowCyan", 0x9fd2e0, Lit); foreach (var (o, m) in new[] { (-0.07, "glowAmber"), (0.0, "glowRed"), (0.07, "glowCyan") }) l.Box(-1.28 + o, 1.04, 0.46, 0.04, 0.04, 0.02, m, 0xffffff, Lit);
            l.Cyl(-0.35, 1.5, -0.2, 0.22, 0.24, "h", "metalFlat", 0x4a4340); l.Cyl(-0.35, (1.6 + ceiling) / 2, -0.2, 0.15, ceiling - 1.6, "h", "metalFlat", 0x5a504a); l.Cyl(-0.35, 2.3, -0.2, 0.34, 0.7, "h", "metalFlat", 0x6a625c); l.Box(-0.35, 0.8, 0.44, 0.7, 0.3, 0.05, "metalFlat", DARK); l.Cyl(0.1, 0.5, 0.45, 0.05, 1.2, "w", "metalFlat", 0xb0703a);
        }

        /// <summary>Cúpula do radar sobre base redonda.</summary>
        public static void Radome(LevelBuilder b, double x, double y, double z, double d)
        {
            b.Cyl(V(x, y + 0.45, z), d * 0.82, 0.9, "sheet", Tint(PALE)); b.Cyl(V(x, y + 0.94, z), d * 0.9, 0.1, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = ORANGE }); const int N = 14; double r = d / 2, low = -0.55;
            for (int i = 0; i < N; i++) { double a = low + (Math.PI / 2 - low) * i / N, c = low + (Math.PI / 2 - low) * (i + 1) / N, m = (a + c) / 2, y0 = Math.Sin(a) * r, y1 = Math.Sin(c) * r; b.Cyl(V(x, y + 0.98 + r * Math.Sin(-low) + (y0 + y1) / 2, z), Math.Cos(m) * d, y1 - y0 + 0.01, "plasterClean", new SolidOpts { Collider = SolidCollider.None, Tint = i % 3 == 2 ? 0xd4d8d8 : 0xe4e8e8 }); }
        }

        /// <summary>Torre treliçada de antena com luz vermelha.</summary>
        public static void Antenna(LevelBuilder b, double x, double y, double z, double h)
        {
            foreach (int kx in new[] { -1, 1 }) foreach (int kz in new[] { -1, 1 }) b.Block(x + kx * 0.4 - 0.04, y, z + kz * 0.4 - 0.04, x + kx * 0.4 + 0.04, y + h, z + kz * 0.4 + 0.04, "paintedSteel", Tint(ORANGE));
            for (double o = 0.6; o < h; o += 0.8) { int t = (int)(o / 1.6) % 2 == 0 ? ORANGE : 0xd8dad4; foreach (int k in new[] { -1, 1 }) { b.Deco(V(x, y + o, z + k * 0.4), V(0.8, 0.05, 0.05), "paintedSteel", Tint(t)); b.Deco(V(x + k * 0.4, y + o, z), V(0.05, 0.05, 0.8), "paintedSteel", Tint(t)); b.Deco(V(x, y + o + 0.4, z + k * 0.4), V(1.1, 0.03, 0.03), "metalFlat", new SolidOpts { Tint = STEEL, Rz = k * 0.79 }); } }
            foreach (var (o, d) in new[] { (0.62, 0.9), (0.8, 0.6) }) b.Cyl(V(x, y + h * o, z + 0.6), d, 0.14, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Rx = Math.PI / 2, Tint = 0xd8dad4 }); b.Cyl(V(x, y + h + 0.9, z), 0.05, 1.8, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = STEEL }); b.Deco(V(x, y + h + 0.1, z), V(0.16, 0.2, 0.16), "glowRed", Lit);
        }

        // ------------------------------------------------------------ mobília

        /// <summary>Beliche de aço: cobertor dobrado, travesseiro e escadinha. O comprido fica na parede.</summary>
        public static void Bunk(LevelBuilder b, double x, double y, double z, string face, int blanket = NAVY)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Solid(0, 0.5, 2.06, 1.72, 0.94); foreach (int w in new[] { -1, 1 }) foreach (double d in new[] { 0.06, 0.94 }) l.Box(w * 1.0, 0.92, d, 0.05, 1.84, 0.05, "paintedSteel", 0x59626a);
            foreach (double h in new[] { 0.42, 1.36 })
            {
                l.Box(0, h, 0.5, 2.0, 0.06, 0.9, "metalFlat", STEEL); l.Box(0, h + 0.11, 0.5, 1.96, 0.16, 0.86, "canvas", 0xd8d4c8); l.Box(0.28, h + 0.2, 0.5, 1.36, 0.05, 0.9, "canvas", blanket); l.Box(-0.42, h + 0.215, 0.5, 0.16, 0.05, 0.9, "canvas", 0xe0dcd0); l.Box(-0.78, h + 0.24, 0.5, 0.36, 0.12, 0.6, "canvas", 0xe8e6de);
                l.Box(0.28, h + 0.08, 0.96, 1.36, 0.24, 0.02, "canvas", blanket); foreach (int w in new[] { -1, 1 }) l.Box(w * 1.0, h + 0.3, 0.5, 0.03, 0.03, 0.9, "metalFlat", STEEL);
            }
            foreach (double w in new[] { 0.62, 0.92 }) l.Box(w, 0.9, 0.99, 0.03, 1.4, 0.03, "metalFlat", STEEL); for (int i = 0; i < 4; i++) l.Box(0.77, 0.36 + i * 0.3, 0.99, 0.3, 0.03, 0.03, "metalFlat", STEEL); l.Box(-0.5, 0.17, 0.6, 0.8, 0.3, 0.5, "wood", 0x7a7a5a);
        }

        /// <summary>Cama de enfermaria com rodas, cabeceira na parede.</summary>
        public static void Cot(LevelBuilder b, double x, double z, string face)
        {
            var l = new LocalBuilder(b, x, 0, z, face); l.Solid(0, 1.05, 0.96, 0.7, 2.0); foreach (int w in new[] { -1, 1 }) foreach (double d in new[] { 0.15, 1.95 }) { l.Box(w * 0.42, 0.3, d, 0.04, 0.46, 0.04, "metalFlat", STEEL); l.Cyl(w * 0.42, 0.06, d, 0.12, 0.05, "w", "rubber", DARK); }
            l.Box(0, 0.5, 1.05, 0.92, 0.06, 1.96, "metalFlat", 0xc4c8c8); l.Box(0, 0.6, 1.05, 0.86, 0.15, 1.9, "canvas", 0xe8e8e2); l.Box(0, 0.69, 1.35, 0.92, 0.05, 1.24, "canvas", 0x9ab4b8); l.Box(0, 0.72, 0.35, 0.56, 0.12, 0.36, "canvas", 0xf0eeea); l.Box(0, 0.8, 0.09, 0.92, 0.66, 0.04, "metalFlat", 0xc4c8c8); l.Box(0, 0.7, 2.06, 0.92, 0.4, 0.04, "metalFlat", 0xc4c8c8);
            l.Cyl(0.62, 0.95, 0.2, 0.03, 1.9, "h", "metalFlat", STEEL); l.Box(0.62, 1.86, 0.2, 0.26, 0.03, 0.03, "metalFlat", STEEL); l.Box(0.72, 1.68, 0.2, 0.11, 0.24, 0.05, "ice", 0xd8e8ec);
        }

        /// <summary>Mesa de refeitório com bancos e bandejas.</summary>
        public static void MessTable(LevelBuilder b, double x, double z, double len, bool alongX)
        {
            Vec3 At(double o, double y, double s) => alongX ? V(x + o, y, z + s) : V(x + s, y, z + o); Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l);
            b.Deco(At(0, 0.75, 0), Size(len, 0.05, 0.8), "wood", Tint(OAK)); b.Deco(At(0, 0.71, 0), Size(len - 0.1, 0.05, 0.7), "metalFlat", Tint(STEEL)); foreach (int k in new[] { -1, 1 }) { b.Deco(At(k * (len / 2 - 0.35), 0.36, 0), Size(0.06, 0.7, 0.62), "metalFlat", Tint(0x59626a)); b.Deco(At(0, 0.44, k * 0.72), Size(len, 0.05, 0.3), "wood", Tint(OAK)); foreach (int j in new[] { -1, 1 }) b.Deco(At(j * (len / 2 - 0.35), 0.21, k * 0.72), Size(0.05, 0.42, 0.26), "metalFlat", Tint(0x59626a)); }
            for (double o = -len / 2 + 0.45; o < len / 2 - 0.2; o += 0.85) foreach (int k in new[] { -1, 1 })
                if (Hash(x + o, z + k) > 0.35) { b.Deco(At(o, 0.785, k * 0.2), Size(0.4, 0.02, 0.28), "flat", Tint(k > 0 ? 0xb8683a : 0x7f8a8c)); b.Cyl(At(o - 0.08, 0.805, k * 0.2), 0.19, 0.03, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xe8e6de }); b.Cyl(At(o + 0.14, 0.84, k * 0.26), 0.07, 0.1, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = ORANGE }); }
            double hx = alongX ? len / 2 : 0.4, hz = alongX ? 0.4 : len / 2; b.Clip(x - hx, 0, z - hz, x + hx, 0.78, z + hz, SolidCollider.World); foreach (int k in new[] { -1, 1 }) { Vec3 c = At(0, 0, k * 0.72); double bx = alongX ? len / 2 : 0.15, bz = alongX ? 0.15 : len / 2; b.Clip(c.X - bx, 0, c.Z - bz, c.X + bx, 0.46, c.Z + bz); }
        }

        /// <summary>Balcão de inox. `kind`: stove, sink, plain.</summary>
        public static void Counter(LevelBuilder b, double x, double z, string face, double w, string kind)
        {
            var l = new LocalBuilder(b, x, 0, z, face); l.Solid(0, 0.36, w, 0.94, 0.7); l.Box(0, 0.45, 0.35, w, 0.82, 0.64, "metalFlat", 0xb4babb); l.Box(0, 0.9, 0.36, w + 0.04, 0.05, 0.72, "metalFlat", 0xd0d6d6); l.Box(0, 0.05, 0.36, w - 0.06, 0.1, 0.62, "flat", DARK); int n = (int)Math.Max(1, JsMath.Round(w / 0.7));
            for (int i = 0; i < n; i++) { double o = (i + 0.5) * w / n - w / 2; l.Box(o, 0.46, 0.675, w / n - 0.05, 0.66, 0.02, "metalFlat", 0xc4caca); l.Box(o, 0.72, 0.695, w / n * 0.5, 0.025, 0.02, "metalFlat", DARK); }
            if (kind == "stove")
            {
                for (int i = 0; i < n * 2; i++) foreach (double d in new[] { 0.2, 0.52 }) l.Cyl((i + 0.5) * w / n / 2 - w / 2, 0.935, d, 0.24, 0.03, "h", "metalFlat", DARK); l.Cyl(-w / 2 + 0.36, 1.06, 0.36, 0.36, 0.26, "h", "metalFlat", STEEL); l.Cyl(w / 2 - 0.5, 1.0, 0.3, 0.3, 0.13, "h", "metalFlat", 0xb0703a);
                l.Box(0, 2.2, 0.4, w + 0.1, 0.4, 0.8, "metalFlat", 0xc4caca); l.Box(0, 2.75, 0.26, 0.5, 0.8, 0.4, "sheet", 0xb4babb); l.Box(0, 1.99, 0.4, w - 0.2, 0.02, 0.5, "glowWarm", 0xffe0b0, Lit);
            }
            else if (kind == "sink") foreach (int k in new[] { -1, 1 }) { l.Box(k * w * 0.2, 0.93, 0.36, 0.5, 0.012, 0.4, "flat", 0x50585a); l.Cyl(k * w * 0.2, 1.08, 0.1, 0.035, 0.3, "h", "metalFlat", STEEL); l.Cyl(k * w * 0.2, 1.22, 0.2, 0.03, 0.22, "d", "metalFlat", STEEL); }
            else for (int i = 0; i < n; i++) { double o = (i + 0.5) * w / n - w / 2, r = Hash(x + i, z); if (r < 0.3) l.Cyl(o, 1.0, 0.36, 0.26, 0.15, "h", "metalFlat", STEEL); else if (r < 0.7) for (int s = 0; s < 5; s++) l.Cyl(o, 0.935 + s * 0.022, 0.36, 0.24, 0.016, "h", "flat", 0xe8e6de); else l.Box(o, 0.98, 0.36, 0.34, 0.12, 0.24, "wood", OAK); }
        }

        /// <summary>Estante de testemunhos de gelo.</summary>
        public static void IceRack(LevelBuilder b, double x, double z, string face, double w)
        {
            var l = new LocalBuilder(b, x, 0, z, face); l.Solid(0, 0.26, w, 2.1, 0.52); int n = (int)Math.Max(1, JsMath.Round(w / 1.05)); double s = w / n;
            for (int i = 0; i <= n; i++) foreach (double d in new[] { 0.03, 0.49 }) l.Box(i * s - w / 2, 1.05, d, 0.05, 2.1, 0.05, "metalFlat", STEEL);
            for (int r = 0; r < 5; r++)
            {
                double y = 0.22 + r * 0.42; l.Box(0, y, 0.26, w, 0.03, 0.48, "metalFlat", 0xb4babb);
                for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) { if (Hash(i + r * 3.1 + x, k + z) < 0.22) continue; double c = (i + 0.5) * s - w / 2; l.Cyl(c, y + 0.075, 0.1 + k * 0.16, 0.12, s - 0.16, "w", "ice", (i + k + r) % 3 == 0 ? 0xd8ecf4 : 0xb4d8e6); l.Box(c - s * 0.3, y + 0.075, 0.1 + k * 0.16, 0.05, 0.126, 0.126, "flat", (r + k) % 2 == 0 ? ORANGE : 0xe8e6de); }
            }
        }

        /// <summary>Canteiro de estufa ao longo de X, com folhagem de verdade e lâmpada de cultivo.</summary>
        public static void GrowBed(LevelBuilder b, double x, double z, double len, double light)
        {
            b.Clip(x - len / 2, 0, z - 0.5, x + len / 2, 0.78, z + 0.5, SolidCollider.World); b.Deco(V(x, 0.58, z), V(len, 0.4, 1.0), "paintedSteel", Tint(0xd4d8d4)); b.Deco(V(x, 0.77, z), V(len - 0.1, 0.05, 0.9), "soil"); b.Deco(V(x, 0.18, z), V(len - 0.2, 0.04, 0.8), "grate");
            for (double o = -len / 2 + 0.12; o <= len / 2; o += (len - 0.24) / 3) foreach (int k in new[] { -1, 1 }) b.Deco(V(x + o, 0.2, z + k * 0.44), V(0.06, 0.4, 0.06), "metalFlat", Tint(STEEL)); foreach (int k in new[] { -1, 1 }) b.Pipe(V(x - len / 2, 0.86, z + k * 0.42), V(x + len / 2, 0.86, z + k * 0.42), 0.035, 0x23282a, "rubber");
            string[] kinds = { "fern", "shrub_low", "flowers_yellow", "bush_c", "grass_tuft", "fern", "flowers_violet", "bush_a" }; double[] sizes = { 0.7, 0.9, 0.7, 0.36, 0.9, 0.6, 0.8, 0.4 }; int i = (int)Math.Abs(x);
            for (double o = -len / 2 + 0.35; o < len / 2 - 0.2; o += 0.48, i++) foreach (int k in new[] { -1, 1 }) { int q = (i * 3 + (k > 0 ? 1 : 0)) % kinds.Length; b.Prop(kinds[q], x + o, 0.78, z + k * 0.2, i * 67 + k * 40, sizes[q]); }
            foreach (double o in new[] { -len * 0.25, len * 0.25 }) { b.Tube(x + o, light, z, true, 0xffe0f4, 24); foreach (int k in new[] { -1, 1 }) b.Deco(V(x + o + k * 0.7, light + 0.3, z), V(0.012, 0.6, 0.012), "metalFlat", Tint(DARK)); }
        }

        /// <summary>Aquecedor de parede em gomos, com cano.</summary>
        public static void Radiator(LevelBuilder b, double x, double z, string face, double y = 0, double w = 1.1)
        {
            var l = new LocalBuilder(b, x, y, z, face); int n = (int)JsMath.Round(w / 0.11); for (int i = 0; i < n; i++) l.Box((i + 0.5) * 0.11 - w / 2, 0.42, 0.09, 0.085, 0.56, 0.12, "paintedSteel", 0xe4e4dc);
            foreach (double h in new[] { 0.2, 0.64 }) l.Cyl(0, h, 0.09, 0.05, w, "w", "metalFlat", 0xc8c8c0); l.Cyl(w / 2 + 0.05, 0.1, 0.09, 0.04, 0.24, "h", "metalFlat", 0xb0703a); l.Cyl(w / 2 + 0.05, 0.66, 0.09, 0.09, 0.05, "h", "flat", 0xb8432a);
        }

        /// <summary>Cabides com casacos pesados e botas embaixo.</summary>
        public static void Coats(LevelBuilder b, double x, double z, string face, int n, double y = 0)
        {
            var l = new LocalBuilder(b, x, y, z, face); double w = n * 0.42; l.Box(0, 1.78, 0.03, w, 0.12, 0.04, "wood", OAK); l.Box(0, 0.12, 0.18, w, 0.03, 0.34, "metalFlat", STEEL); int[] cloth = { ORANGE, 0x3a4a58, 0xb8682a, 0x4a5a48, 0x8a3428 };
            for (int i = 0; i < n; i++)
            {
                double o = (i + 0.5) * 0.42 - w / 2; int q = (int)(Hash(x + i, z) * 5); l.Box(o, 1.76, 0.09, 0.03, 0.03, 0.1, "metalFlat", DARK); if (q == 4 && i % 2 == 0) continue;
                l.Box(o, 1.3, 0.14, 0.32, 0.8, 0.16, "canvas", cloth[q]); l.Box(o, 1.66, 0.13, 0.22, 0.14, 0.18, "canvas", 0xb8a88a); foreach (int k in new[] { -1, 1 }) { l.Box(o + k * 0.18, 1.32, 0.14, 0.08, 0.66, 0.12, "canvas", cloth[q]); l.Box(o + k * 0.07, 0.24, 0.16, 0.1, 0.22, 0.12, "rubber", DARK); l.Box(o + k * 0.07, 0.17, 0.24, 0.1, 0.09, 0.22, "rubber", DARK); } l.Box(o, 1.3, 0.225, 0.02, 0.76, 0.01, "flat", 0xe0dcc8);
            }
        }

        /// <summary>Bancada de rádio: aparelhos com mostradores, microfone e fones.</summary>
        public static void RadioDesk(LevelBuilder b, double x, double z, string face, double w)
        {
            var l = new LocalBuilder(b, x, 0, z, face); l.Solid(0, 0.4, w, 0.8, 0.8); l.Box(0, 0.76, 0.4, w, 0.05, 0.8, "wood", OAK); foreach (int k in new[] { -1, 1 }) l.Box(k * (w / 2 - 0.2), 0.37, 0.4, 0.36, 0.74, 0.7, "paintedSteel", 0x6a7470); int n = (int)Math.Max(2, Math.Floor(w / 0.62));
            for (int i = 0; i < n; i++) for (int r = 0; r < 2; r++)
            {
                double o = (i + 0.5) * w / n - w / 2, y = 0.94 + r * 0.32; bool on = (i + r) % 3 != 1; l.Box(o, y, 0.24, w / n - 0.05, 0.3, 0.42, "paintedSteel", (i + r) % 2 == 0 ? 0x4a5650 : 0x3a4246); l.Box(o - 0.1, y + 0.05, 0.455, 0.2, 0.1, 0.01, on ? "glowAmber" : "flat", on ? 0xffd090 : 0x15191b, Lit);
                foreach (double k in new[] { 0.08, 0.17 }) l.Cyl(o + k, y + 0.04, 0.465, 0.055, 0.03, "d", "metalFlat", STEEL); for (int s = 0; s < 4; s++) l.Box(o - 0.15 + s * 0.07, y - 0.07, 0.46, 0.03, 0.05, 0.02, "flat", s == 1 ? 0xb8432a : 0xd8d8cc);
            }
            l.Cyl(-0.3, 0.8, 0.62, 0.12, 0.03, "h", "metalFlat", DARK); l.Cyl(-0.3, 0.92, 0.6, 0.02, 0.22, "h", "metalFlat", STEEL); l.Cyl(-0.3, 1.04, 0.58, 0.06, 0.08, "h", "metalFlat", DARK); l.Box(0.3, 0.79, 0.62, 0.3, 0.012, 0.22, "flat", 0xe8e4d4);
        }

        /// <summary>Mapa ou carta na parede.</summary>
        public static void Chart(LevelBuilder b, double x, double y, double z, string face, double w, double h)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Box(0, 0, 0.02, w, h, 0.03, "wood", OAK); l.Box(0, 0, 0.04, w - 0.1, h - 0.1, 0.01, "flat", 0xb8ccd4); foreach (var (o, p, s, q) in new[] { (-0.2, 0.1, 0.34, 0.4), (0.0, -0.08, 0.42, 0.36), (0.2, 0.12, 0.26, 0.3) }) l.Box(o * w, p * h, 0.047, s * w, q * h, 0.004, "flat", 0xe8ecec);
            foreach (var (o, p) in new[] { (-0.25, 0.18), (0.05, -0.1), (0.24, 0.05) }) l.Box(o * w, p * h, 0.053, 0.035, 0.035, 0.012, "flat", 0xb8322a); l.Box(-0.1 * w, 0.04 * h, 0.051, 0.34 * w, 0.01, 0.003, "flat", 0xb8322a);
        }

        /// <summary>Canos isolados correndo alto numa parede; `face` é para onde ela olha.</summary>
        public static void Pipes(LevelBuilder b, double x0, double z0, double x1, double z1, double y, int color = 0xc8ccc8)
        {
            b.Pipe(V(x0, y, z0), V(x1, y, z1), 0.17, color); b.Pipe(V(x0, y - 0.22, z0), V(x1, y - 0.22, z1), 0.1, ORANGE); bool ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0); double len = ax ? Math.Abs(x1 - x0) : Math.Abs(z1 - z0);
            for (double o = 0.7; o < len; o += 1.9) b.Deco(ax ? V(Math.Min(x0, x1) + o, y - 0.08, z0) : V(x0, y - 0.08, Math.Min(z0, z1) + o), ax ? V(0.05, 0.42, 0.24) : V(0.24, 0.42, 0.05), "metalFlat", Tint(0x59626a));
        }

        /// <summary>Refletor de parede com braço, aceso.</summary>
        public static void WallLamp(LevelBuilder b, double x, double y, double z, string face, double intensity = 40)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Box(0, 0.12, 0.14, 0.05, 0.05, 0.28, "metalFlat", DARK); l.Box(0, 0.06, 0.3, 0.3, 0.12, 0.2, "paintedSteel", 0x4a5356); l.Box(0, -0.01, 0.3, 0.24, 0.03, 0.15, "glowWarm", 0xffffff, Lit); b.Light(l.At(0, -0.1, 0.42), 0xffc27a, intensity, new LightOpts { Range = 8 });
        }
    }
}
