using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;

namespace Deadlock.Core
{
    /// <summary>Peças de feira e cidade velha: bancas, toldos, tapetes, temperos, cerâmica, cobre e mobília. Nada aqui sorteia: a posição decide as variações.</summary>
    public static class Bazaar
    {
        public const int CREAM = 0xe4d8bc, WINE = 0x8a2f2c, INDIGO = 0x2f4a72, SAFFRON = 0xc98a2a, OLIVE = 0x6b7340, CLAY = 0xb0673f, COPPER = 0xb8693a, TEAL = 0x2f6b68, OAK = 0x8a6040;
        public static readonly int[] Cloths = { WINE, INDIGO, SAFFRON, OLIVE, TEAL, 0xa8552e };
        private static readonly SolidOpts Lit = new SolidOpts { Unlit = true, CastShadow = false };
        private static int Pick(double x, double z, int n) => (int)(Math.Abs(x * 7.3 + z * 3.1) * 10 % n);
        /// <summary>Giro da peça inclinada que cai para o lado de `face`.</summary>
        private static double Fall(string face) => face == "s" ? 0 : face == "n" ? Math.PI : face == "e" ? Math.PI / 2 : -Math.PI / 2;

        // ------------------------------------------------------------ tecido

        /// <summary>Toldo listrado preso na parede, com sanefa e mãos-francesas.</summary>
        public static void Awning(LevelBuilder b, double x, double y, double z, string face, double w, double depth, int tint)
        {
            const double Pitch = 0.36; var l = new LocalBuilder(b, x, y, z, face);
            int n = (int)Math.Max(3, JsMath.Round(w / 0.42)); double drop = depth * Math.Tan(Pitch), sw = w / n;
            for (int i = 0; i < n; i++)
            {
                double o = -w / 2 + (i + 0.5) * sw; int c = i % 2 == 0 ? tint : CREAM;
                b.Deco(l.At(o, -drop / 2, depth / 2), V(sw, 0.03, depth / Math.Cos(Pitch)), "canvas", new SolidOpts { Rx = Pitch, Ry = Fall(face), Tint = c });
                l.Box(o, -drop - 0.1, depth, sw * 0.94, i % 2 == 0 ? 0.2 : 0.16, 0.02, "canvas", c);
            }
            l.Box(0, 0.02, 0.04, w + 0.06, 0.07, 0.08, "woodDark", 0xffffff); l.Box(0, -drop - 0.02, depth - 0.02, w, 0.04, 0.04, "metalFlat", 0x3a3d3e);
            foreach (int k in new[] { -1, 1 }) b.Deco(l.At(k * (w / 2 - 0.05), -drop - 0.16, depth / 2), V(0.03, 0.03, depth), "metalFlat", new SolidOpts { Ry = Fall(face), Tint = 0x3a3d3e });
        }

        /// <summary>Pano esticado entre as paredes de um beco, com barriga. O vão é em X; `z0..z1` é a largura do pano.</summary>
        public static void Sail(LevelBuilder b, double x0, double x1, double z0, double z1, double y, int tint)
        {
            double w = (x1 - x0) / 4, c = (z0 + z1) / 2, d = z1 - z0; double[] sag = { 0, 0.24, 0.32, 0.24, 0 };
            for (int i = 0; i < 4; i++)
            {
                double dy = sag[i] - sag[i + 1], a = Math.Atan2(dy, w);
                b.Deco(V(x0 + (i + 0.5) * w, y - (sag[i] + sag[i + 1]) / 2, c), V(w / Math.Cos(a) + 0.02, 0.02, d - i % 2 * 0.05), "canvas", new SolidOpts { Rz = a, Tint = tint });
            }
            foreach (double z in new[] { z0 + 0.06, z1 - 0.06 }) foreach (double x in new[] { x0 + 0.04, x1 - 0.04 }) b.Deco(V(x, y + 0.02, z), V(0.1, 0.06, 0.06), "metalFlat", Tint(0x2c2f30));
        }

        /// <summary>Varal com roupas entre as paredes do beco.</summary>
        public static void Laundry(LevelBuilder b, double x0, double x1, double z, double y)
        {
            b.Deco(V((x0 + x1) / 2, y, z), V(x1 - x0, 0.015, 0.015), "metalFlat", Tint(0x2c2f30)); int n = (int)((x1 - x0 - 0.6) / 0.62), v = Pick(x0, z, 5);
            int[] ink = { 0xd8d4c8, 0x7a8a9a, 0xb8a888, 0x9a4a40, 0xe0dccf, 0x55697a };
            for (int i = 0; i < n; i++) { double h = 0.55 + (i * 3 + v) % 4 * 0.13; b.Deco(V(x0 + 0.5 + i * 0.62, y - h / 2, z), V(0.48, h, 0.02), "canvas", Tint(ink[(i * 5 + v) % 6])); }
        }

        /// <summary>Tapete no chão: barra, campo, faixa e medalhão.</summary>
        public static void Rug(LevelBuilder b, double x, double z, double w, double d, int tint, double y = 0)
        {
            int two = tint == WINE ? INDIGO : WINE; double at = y + 0.022;
            void F(double sw, double sd, int c, double turn = 0) { b.Deco(V(x, at, z), V(sw, 0.012, sd), "canvas", new SolidOpts { Tint = c, CastShadow = false, Ry = turn }); at += 0.004; }
            F(w, d, tint); F(w - 0.2, d - 0.2, CREAM); F(w - 0.28, d - 0.28, two); F(w - 0.62, d - 0.62, tint); double m = Math.Min(w, d) * 0.42; F(m, m, CREAM, Math.PI / 4); F(m * 0.8, m * 0.8, two, Math.PI / 4); F(m * 0.4, m * 0.4, SAFFRON);
            bool ax = w >= d; foreach (int k in new[] { -1, 1 }) b.Deco(ax ? V(x + k * (w / 2 + 0.05), y + 0.015, z) : V(x, y + 0.015, z + k * (d / 2 + 0.05)), ax ? V(0.1, 0.008, d - 0.1) : V(w - 0.1, 0.008, 0.1), "canvas", new SolidOpts { Tint = CREAM, CastShadow = false });
        }

        /// <summary>Tapete pendurado na parede.</summary>
        public static void HungRug(LevelBuilder b, double x, double y, double z, string face, double w, double h, int tint)
        {
            var l = new LocalBuilder(b, x, y, z, face); int two = tint == WINE ? INDIGO : WINE;
            l.Cyl(0, h / 2 + 0.03, 0.05, 0.05, w + 0.2, "w", "woodDark", 0xffffff); l.Box(0, 0, 0.03, w, h, 0.02, "canvas", tint); l.Box(0, 0, 0.042, w - 0.16, h - 0.16, 0.012, "canvas", CREAM); l.Box(0, 0, 0.05, w - 0.24, h - 0.24, 0.012, "canvas", two);
            for (int i = 0; i < 3; i++) { double o = (i - 1) * h * 0.26; l.Box(0, o, 0.058, w * 0.5, h * 0.17, 0.012, "canvas", tint); l.Box(0, o, 0.066, w * 0.26, h * 0.09, 0.012, "canvas", SAFFRON); }
            l.Box(0, -h / 2 - 0.05, 0.03, w - 0.06, 0.1, 0.008, "canvas", CREAM);
        }

        /// <summary>Tapetes enrolados e empilhados.</summary>
        public static void Rolls(LevelBuilder b, double x, double z, string face, double y = 0, double len = 1.9)
        {
            var l = new LocalBuilder(b, x, y, z, face); int v = Pick(x, z, 6); double[,] at = { { 0.17, 0.16 }, { 0.17, 0.49 }, { 0.17, 0.82 }, { 0.44, 0.32 }, { 0.44, 0.65 }, { 0.71, 0.48 } };
            for (int i = 0; i < 6; i++) { l.Cyl((i * 7 % 3 - 1) * 0.04, at[i, 0], at[i, 1], 0.32, len, "w", "canvas", Cloths[(i + v) % 6]); l.Cyl((i * 7 % 3 - 1) * 0.04, at[i, 0], at[i, 1], 0.17, len + 0.02, "w", "canvas", CREAM); }
            l.Solid(0, 0.49, len, 0.86, 0.98);
        }

        /// <summary>Prateleiras de tecido dobrado ou de potes, encostadas na parede.</summary>
        public static void Shelves(LevelBuilder b, double x, double y, double z, string face, double w, string load, double h = 2.1)
        {
            const double D = 0.42; var l = new LocalBuilder(b, x, y, z, face); int v = Pick(x, z, 6), rows = (int)Math.Floor((h - 0.1) / 0.48);
            foreach (int k in new[] { -1, 1 }) l.Box(k * (w / 2 - 0.02), h / 2, D / 2, 0.04, h, D, "wood", OAK);
            l.Box(0, h / 2, 0.02, w - 0.08, h, 0.02, "woodDark", 0xffffff); l.Box(0, h - 0.02, D / 2, w + 0.06, 0.04, D + 0.04, "wood", OAK);
            for (int r = 0; r < rows; r++)
            {
                double at = 0.1 + r * 0.48; l.Box(0, at, D / 2, w - 0.08, 0.03, D - 0.02, "wood", OAK); int n = (int)Math.Max(1, Math.Floor((w - 0.16) / (load == "cloth" ? 0.46 : 0.24)));
                for (int i = 0; i < n; i++)
                {
                    double o = -((n - 1) / 2.0) * ((w - 0.16) / n) + i * ((w - 0.16) / n); int q = (i * 5 + r * 3 + v) % 7; if (q == 6) continue;
                    if (load == "cloth") for (int s = 0; s < 2 + q % 3; s++) l.Box(o + (s % 2) * 0.015, at + 0.055 + s * 0.08, D / 2, 0.38, 0.07, 0.3, "canvas", Cloths[(q + s) % 6]);
                    else if (load == "bread") l.Cyl(o, at + 0.075, D / 2, 0.13, 0.3, "d", "canvas", q % 2 == 0 ? 0xc08a4a : 0xa87038);
                    else if (load == "copper") { l.Cyl(o, at + 0.1, D / 2, 0.19, 0.17, "h", "metalFlat", q % 2 == 0 ? COPPER : 0xc9a24a); l.Cyl(o, at + 0.2, D / 2, 0.1, 0.05, "h", "metalFlat", 0x8a4a28); }
                    else if (load == "medicine") l.Box(o, at + 0.1 + q % 2 * 0.02, D / 2, 0.14, 0.16 + q % 2 * 0.05, 0.12, "flat", new[] { 0xe8e6de, 0x7aa0a8, 0xc84a3a, 0xe8e6de, 0x4a7a5a, 0xd8c26a }[q]);
                    else { l.Cyl(o, at + 0.11, D / 2, 0.17, 0.19, "h", load == "clay" ? "flat" : "ice", load == "clay" ? CLAY : new[] { 0xc8501e, 0xd8a020, 0x8a9a3a, 0xa03020, 0x6a4028, 0xe0c070 }[q]); l.Cyl(o, at + 0.225, D / 2, 0.13, 0.05, "h", "wood", OAK); }
                }
            }
            l.Solid(0, D / 2, w, h, D);
        }

        // ------------------------------------------------------------ banca

        private static readonly int[][] Fruit = { new[] { 0xd8741e, 0xe08a2a }, new[] { 0x7a9a30, 0x8aa83a }, new[] { 0xb02a20, 0xc03828 }, new[] { 0xe0bc3a, 0xd8a828 }, new[] { 0x5a2a48, 0x6a3452 }, new[] { 0x3f6a2c, 0x4a7834 } };
        private static readonly int[] Spice = { 0xc4481c, 0xd89a1c, 0x8a3a1c, 0xb8a040, 0x5f6a2a, 0xe0c890 };

        /// <summary>Banca de feira: balcão que segura bala, tabuleiros inclinados e cobertura. `kind`: fruit, spice, cloth, copper, clay.</summary>
        public static void Stand(LevelBuilder b, double x, double z, string face, string kind, int tint, bool roof = true, double y = 0)
        {
            const double W = 2.4, D = 1.0; var l = new LocalBuilder(b, x, y, z, face); int v = Pick(x, z, 6); double turn = Fall(face);
            l.Solid(0, 0, W, 0.86, D); l.Box(0, 0.42, 0, W - 0.1, 0.8, D - 0.12, "woodDark", 0xffffff); l.Box(0, 0.84, 0, W, 0.05, D, "wood", OAK);
            for (int i = 0; i < 8; i++) l.Box(-W / 2 + 0.16 + i * 0.297, 0.44, D / 2 - 0.05, 0.26, 0.74, 0.03, "wood", i % 3 == v % 3 ? 0x9a7450 : OAK);
            l.Box(0, 0.68, D / 2 - 0.02, W - 0.1, 0.24, 0.02, "canvas", tint);
            for (int i = 0; i < 3; i++) for (int r = 0; r < 2; r++)
            {
                double o = (i - 1) * 0.78, d = 0.24 - r * 0.46, h = 0.95 + r * 0.13; int q = (i * 2 + r + v) % 6;
                if (kind == "cloth") { for (int s = 0; s < 3 + (q + r) % 3; s++) l.Box(o + s % 2 * 0.02, 0.9 + s * 0.075, d, 0.6, 0.07, 0.36, "canvas", Cloths[(q + s) % 6]); continue; }
                if (kind == "copper") { double t = 0.24 + q % 3 * 0.05; int m = q % 2 == 0 ? COPPER : 0xc9a24a; l.Cyl(o - 0.17, 0.87 + t / 2, d, t, t, "h", "metalFlat", m); l.Cyl(o - 0.17, 0.9 + t, d, t * 0.55, 0.07, "h", "metalFlat", 0x8a4a28); l.Cyl(o + 0.19, 0.95, d, 0.3, 0.16, "h", "metalFlat", m == COPPER ? 0xc9a24a : COPPER); continue; }
                if (kind == "clay") { l.Cyl(o - 0.16, 0.99, d, 0.26, 0.24, "h", "flat", q % 2 == 0 ? CLAY : INDIGO); l.Cyl(o - 0.16, 1.15, d, 0.13, 0.12, "h", "flat", q % 2 == 0 ? CLAY : INDIGO); l.Cyl(o + 0.19, 0.91, d, 0.32, 0.07, "h", "flat", q % 3 == 0 ? CREAM : 0x3f7a86); continue; }
                b.Deco(l.At(o, h - 0.03, d), V(0.72, 0.1, 0.44), "wood", new SolidOpts { Rx = 0.22, Ry = turn, Tint = 0x9a7a54 });
                if (kind == "spice") { l.Cyl(o, h + 0.05, d, 0.38, 0.08, "h", "flat", Spice[q]); l.Cyl(o, h + 0.11, d, 0.26, 0.07, "h", "flat", Spice[q]); l.Cyl(o, h + 0.17, d, 0.13, 0.06, "h", "flat", Spice[q]); continue; }
                for (int k = 0; k < 10; k++) l.Cyl(o - 0.27 + k % 5 * 0.135, h + 0.07 + (k * 7 + q) % 3 * 0.012 + (k < 5 ? -0.02 : 0.03), d + (k < 5 ? 0.1 : -0.1), 0.125, 0.115, "h", "flat", Fruit[q][k % 2]);
            }
            if (!roof) return;
            foreach (int k in new[] { -1, 1 }) foreach (double d in new[] { -D / 2 + 0.05, D / 2 + 0.25 }) l.Box(k * (W / 2 + 0.06), 1.15 + (d < 0 ? 0.16 : 0), d, 0.06, 2.3 + (d < 0 ? 0.32 : 0), 0.06, "woodDark", 0xffffff);
            Awning(b, l.At(0, 0, -D / 2).X, y + 2.62, l.At(0, 0, -D / 2).Z, face, W + 0.3, 1.45, tint);
            l.Box(0, 1.98, D / 2 + 0.1, 0.5, 0.2, 0.02, "wood", 0x2f3a34); b.Deco(l.At(-0.7, 1.86, 0.1), V(0.13, 0.2, 0.13), "glowWarm", Lit); l.Box(-0.7, 2.02, 0.1, 0.015, 0.2, 0.015, "metalFlat", 0x2c2f30);
        }

        /// <summary>Quiosque de jornal e café no meio da rua: maciço, 2,2 m de largura por 1,5 m de fundo.</summary>
        public static void Kiosk(LevelBuilder b, double x, double z, string face, int tint)
        {
            var l = new LocalBuilder(b, x, 0, z, face); l.Solid(0, 0, 2.2, 2.6, 1.5); l.Box(0, 0.5, 0, 2.2, 1.0, 1.5, "wood", tint); l.Box(0, 1.8, -0.1, 2.12, 1.6, 1.26, "woodDark", 0xffffff); l.Box(0, 0.06, 0, 2.3, 0.12, 1.6, "stone", 0xffffff);
            l.Box(0, 1.04, 0.02, 2.3, 0.07, 1.6, "wood", OAK); l.Box(0, 2.66, 0, 2.6, 0.12, 1.9, "wood", tint); l.Box(0, 2.78, 0, 2.2, 0.14, 1.5, "wood", CREAM); foreach (int k in new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) l.Box(k * 1.05, 1.82, d * 0.7, 0.08, 1.6, 0.08, "wood", tint);
            int[] ink = { CREAM, 0xc84a3a, 0x7aa0a8, SAFFRON, CREAM, 0x4a7a5a };
            foreach (int d in new[] { -1, 1 }) for (int i = 0; i < 12; i++) l.Box(-0.82 + i % 6 * 0.33, 1.42 + i / 6 * 0.46, d < 0 ? -0.745 : 0.545, 0.26, 0.36, 0.02, "flat", ink[(i * 5 + (d < 0 ? 2 : 0)) % 6]);
            for (int i = 0; i < 5; i++) l.Box(-0.8 + i * 0.4, 1.1 + i % 3 * 0.02, 0.66, 0.3, 0.05 + i % 3 * 0.04, 0.22, "flat", ink[i]); b.Deco(l.At(0, 2.45, 0.56), l.Size(1.8, 0.06, 0.06), "glowWarm", Lit);
            Awning(b, l.At(0, 0, 0.76).X, 2.56, l.At(0, 0, 0.76).Z, face, 2.3, 0.8, tint);
        }

        /// <summary>Sacos abertos de tempero e grão, em fila.</summary>
        public static void Sacks(LevelBuilder b, double x, double z, string face, int n, double y = 0)
        {
            var l = new LocalBuilder(b, x, y, z, face); int v = Pick(x, z, 6);
            for (int i = 0; i < n; i++)
            {
                double o = (i - (n - 1) / 2.0) * 0.56, h = 0.5 + (i + v) % 3 * 0.06; int c = Spice[(i + v) % 6];
                l.Cyl(o, h / 2, 0.28, 0.5, h, "h", "canvas", 0xb8a47c); l.Cyl(o, h, 0.28, 0.54, 0.07, "h", "canvas", 0xc8b68e); l.Cyl(o, h + 0.03, 0.28, 0.44, 0.06, "h", "flat", c); l.Cyl(o, h + 0.09, 0.28, 0.24, 0.07, "h", "flat", c);
            }
            l.Solid(0, 0.28, n * 0.56, 0.58, 0.56);
        }

        /// <summary>Ânfora de barro, de pé.</summary>
        public static void Jar(LevelBuilder b, double x, double z, double s = 1, double y = 0, int tint = CLAY)
        {
            foreach (var (h, d, t) in new[] { (0.1, 0.34, 0.2), (0.35, 0.52, 0.32), (0.6, 0.42, 0.2), (0.74, 0.22, 0.12), (0.82, 0.3, 0.05) }) b.Cyl(V(x, y + h * s, z), d * s, t * s, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = tint });
            b.Clip(x - 0.22 * s, y, z - 0.22 * s, x + 0.22 * s, y + 0.84 * s, z + 0.22 * s, SolidCollider.World);
        }

        /// <summary>Carrinho de mão de feirante, carregado.</summary>
        public static void Barrow(LevelBuilder b, double x, double z, bool alongX, int tint, double y = 0)
        {
            string f = alongX ? "s" : "e"; var l = new LocalBuilder(b, x, y, z, f);
            l.Box(0, 0.72, 0, 1.9, 0.08, 1.0, "wood", OAK); l.Box(0, 0.88, 0.48, 1.9, 0.26, 0.04, "wood", 0x9a7450); l.Box(0, 0.88, -0.48, 1.9, 0.26, 0.04, "wood", 0x9a7450); l.Box(0.93, 0.88, 0, 0.04, 0.26, 0.96, "wood", 0x9a7450);
            foreach (int k in new[] { -1, 1 }) { l.Cyl(0.3, 0.36, k * 0.56, 0.72, 0.06, "d", "woodDark", 0xffffff); l.Cyl(0.3, 0.36, k * 0.56, 0.16, 0.1, "d", "metalFlat", 0x4a4d4e); l.Box(-1.25, 0.76, k * 0.4, 0.8, 0.05, 0.05, "wood", OAK); l.Box(-0.8, 0.36, k * 0.4, 0.06, 0.7, 0.06, "wood", OAK); }
            for (int i = 0; i < 6; i++) l.Box(-0.62 + i % 3 * 0.55, 0.92 + i / 3 * 0.24, (i % 2 - 0.5) * 0.3, 0.5, 0.3, 0.56, "canvas", i % 2 == 0 ? tint : 0xb8a47c);
            l.Solid(0, 0, 1.9, 1.3, 1.04);
        }

        // ------------------------------------------------------------ casa

        /// <summary>Preenche o alto de um vão reto para virar arco. `c` é o meio do vão; `line`, a parede.</summary>
        public static void Arch(LevelBuilder b, bool alongX, double c, double line, double w, double spring, double top, double t, string mat, int tint = 0xffffff, double y = 0)
        {
            const int N = 7; double sh = (top - spring) / N;
            for (int i = 0; i < N; i++)
            {
                double f = (i + 0.5) / N, half = w / 2 * Math.Sqrt(1 - f * f), fill = w / 2 - half; if (fill < 0.02) continue;
                foreach (int k in new[] { -1, 1 }) { double o = c + k * (half + fill / 2); b.Deco(alongX ? V(o, y + spring + (i + 0.5) * sh, line) : V(line, y + spring + (i + 0.5) * sh, o), alongX ? V(fill, sh + 0.002, t - 0.01) : V(t - 0.01, sh + 0.002, fill), mat, Tint(tint)); }
            }
            // Ombreiras e impostas de pedra.
            foreach (int k in new[] { -1, 1 }) { double o = c + k * (w / 2 + 0.11); b.Deco(alongX ? V(o, y + spring / 2, line) : V(line, y + spring / 2, o), alongX ? V(0.2, spring, t + 0.08) : V(t + 0.08, spring, 0.2), "stoneBlocks"); b.Deco(alongX ? V(o, y + spring + 0.05, line) : V(line, y + spring + 0.05, o), alongX ? V(0.32, 0.12, t + 0.16) : V(t + 0.16, 0.12, 0.32), "stone"); }
        }

        /// <summary>Janela cega com venezianas e floreira, só desenho.</summary>
        public static void Shutters(LevelBuilder b, double x, double y, double z, string face, int tint, bool open = true, double w = 0.95)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Box(0, 0, 0.01, w + 0.2, 1.5, 0.05, "stone", 0xffffff); l.Box(0, 0, 0.03, w, 1.3, 0.04, "windowDark", 0xffffff);
            foreach (int k in new[] { -1, 1 })
            {
                double o = open ? k * (w * 0.78) : k * w / 4; l.Box(o, 0, 0.07, w / 2 - 0.01, 1.3, 0.04, "wood", tint);
                for (int i = 0; i < 6; i++) l.Box(o, -0.52 + i * 0.21, 0.095, w / 2 - 0.1, 0.05, 0.02, "wood", tint);
            }
            l.Box(0, -0.8, 0.1, w + 0.3, 0.08, 0.24, "stone", 0xffffff);
        }

        /// <summary>Platibanda em volta de um telhado plano, com tampo.</summary>
        public static void Parapet(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double h, string mat, int tint = 0xffffff)
        {
            foreach (double z in new[] { z0, z1 }) { b.Deco(V((x0 + x1) / 2, y + h / 2, z), V(x1 - x0 + 0.3, h, 0.24), mat, Tint(tint)); b.Deco(V((x0 + x1) / 2, y + h + 0.03, z), V(x1 - x0 + 0.42, 0.08, 0.36), "stone"); }
            foreach (double x in new[] { x0, x1 }) { b.Deco(V(x, y + h / 2, (z0 + z1) / 2), V(0.24, h, z1 - z0 - 0.24), mat, Tint(tint)); b.Deco(V(x, y + h + 0.03, (z0 + z1) / 2), V(0.36, 0.076, z1 - z0 - 0.36), "stone"); }
        }

        /// <summary>O que se junta em cima de um telhado: caixa-d'água, antena e parabólica.</summary>
        public static void RoofJunk(LevelBuilder b, double x, double z, double y)
        {
            var o = new SolidOpts { Collider = SolidCollider.None }; int v = Pick(x, z, 3);
            foreach (int k in new[] { -1, 1 }) b.Deco(V(x + k * 0.45, y + 0.25, z), V(0.12, 0.5, 1.1), "concrete");
            b.Cyl(V(x, y + 1.1, z), 1.25, 1.2, "paintedSteel", new SolidOpts { Tint = v == 0 ? 0x2f5f8a : 0xb8bab4 }.With(o)); b.Cyl(V(x, y + 1.74, z), 0.6, 0.1, "paintedSteel", new SolidOpts { Tint = 0x55595a }.With(o));
            b.Deco(V(x + 1.5, y + 1.3, z + 0.6), V(0.04, 2.6, 0.04), "metalFlat", Tint(0x55595a)); for (int i = 0; i < 4; i++) b.Deco(V(x + 1.5, y + 1.9 + i * 0.2, z + 0.6), V(0.9 - i * 0.15, 0.02, 0.02), "metalFlat", Tint(0x55595a));
            b.Cyl(V(x - 1.5, y + 0.7, z - 0.5), 0.9, 0.05, "paintedSteel", new SolidOpts { Rx = 0.9, Ry = 0.5, Tint = 0xc4c6bd }.With(o)); b.Deco(V(x - 1.5, y + 0.32, z - 0.5), V(0.06, 0.64, 0.06), "metalFlat", Tint(0x55595a));
        }

        /// <summary>Lanterna de latão com luz de verdade, pendurada no teto.</summary>
        public static void Lantern(LevelBuilder b, double x, double ceiling, double z, double drop = 0.8, double intensity = 26, double range = 7)
        {
            double y = ceiling - drop; b.Deco(V(x, ceiling - drop / 2 + 0.1, z), V(0.02, drop - 0.2, 0.02), "metalFlat", Tint(0x2c2f30));
            foreach (var (h, d, t) in new[] { (0.17, 0.12, 0.06), (0.12, 0.3, 0.05), (-0.17, 0.26, 0.05), (-0.23, 0.12, 0.07) }) b.Cyl(V(x, y + h, z), d, t, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xa8803a });
            b.Cyl(V(x, y - 0.02, z), 0.2, 0.26, "glowAmber", new SolidOpts { Collider = SolidCollider.None }.With(Lit));
            for (int i = 0; i < 4; i++) { double a = i * Math.PI / 2 + 0.4; b.Deco(V(x + Math.Cos(a) * 0.12, y - 0.02, z + Math.Sin(a) * 0.12), V(0.02, 0.28, 0.02), "metalFlat", Tint(0xa8803a)); }
            b.Light(V(x, y - 0.35, z), 0xffb468, intensity, new LightOpts { Range = range });
        }

        /// <summary>Cordão de lâmpadas entre dois pontos, com barriga.</summary>
        public static void Bulbs(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double sag = 0.4)
        {
            double len = JsMath.Hypot(x1 - x0, z1 - z0), turn = -Math.Atan2(z1 - z0, x1 - x0); int n = (int)Math.Max(4, JsMath.Round(len / 0.7));
            for (int i = 0; i < n; i++)
            {
                double f = (i + 0.5) / n, d = 4 * sag * f * (1 - f), x = x0 + (x1 - x0) * f, z = z0 + (z1 - z0) * f;
                b.Deco(V(x, y - d, z), V(len / n + 0.03, 0.014, 0.014), "metalFlat", new SolidOpts { Tint = 0x232627, Ry = turn, CastShadow = false });
                b.Deco(V(x, y - d - 0.1, z), V(0.07, 0.1, 0.07), "glowWarm", Lit); b.Deco(V(x, y - d - 0.035, z), V(0.045, 0.05, 0.045), "metalFlat", new SolidOpts { Tint = 0x232627, CastShadow = false });
            }
        }

        /// <summary>Fonte de pedra com duas bacias e água.</summary>
        public static void Fountain(LevelBuilder b, double x, double z, double d = 3.6)
        {
            var g = new SolidOpts { Collider = SolidCollider.None };
            b.Cyl(V(x, 0.06, z), d + 0.7, 0.12, "stone", g); b.Cyl(V(x, 0.36, z), d, 0.72, "stoneBlocks"); b.Cyl(V(x, 0.74, z), d + 0.16, 0.1, "stone", g);
            b.Cyl(V(x, 0.78, z), d - 0.6, 0.04, "ice", new SolidOpts { Tint = 0x3f7f86 }.With(g)); b.Cyl(V(x, 1.15, z), 0.5, 0.9, "stone"); b.Cyl(V(x, 1.62, z), 1.7, 0.16, "stone"); b.Cyl(V(x, 1.71, z), 1.4, 0.04, "ice", new SolidOpts { Tint = 0x5a9aa0 }.With(g)); b.Cyl(V(x, 1.95, z), 0.22, 0.5, "stone", g); b.Cyl(V(x, 2.22, z), 0.36, 0.12, "stone", g);
            for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 + 0.2; b.Deco(V(x + Math.Cos(a) * 0.72, 1.2, z + Math.Sin(a) * 0.72), V(0.025, 0.86, 0.025), "ice", new SolidOpts { Tint = 0xbfdfe2, CastShadow = false }); }
            for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8; b.Deco(V(x + Math.Cos(a) * (d / 2 + 0.005), 0.42, z + Math.Sin(a) * (d / 2 + 0.005)), V(0.03, 0.34, 0.3), "flat", new SolidOpts { Ry = -a, Tint = i % 2 == 0 ? INDIGO : 0x3f7a86 }); }
        }

        /// <summary>Forno de pão: boca acesa, chaminé e pá.</summary>
        public static void Oven(LevelBuilder b, double x, double z, string face, double ceiling, double y = 0)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Solid(0, 0.6, 2.4, 2.1, 1.2); l.Box(0, 1.05, 0.6, 2.4, 2.1, 1.2, "brick", 0xffffff); l.Box(0, 2.14, 0.6, 2.5, 0.1, 1.3, "stone", 0xffffff); l.Box(0, (2.18 + ceiling) / 2, 0.45, 0.8, ceiling - 2.18, 0.7, "brick", 0xffffff);
            l.Box(0, 1.2, 1.19, 1.06, 0.6, 0.05, "flat", 0x15110e); l.Box(0, 1.53, 1.19, 0.74, 0.1, 0.05, "flat", 0x15110e); b.Deco(l.At(0, 1.02, 1.205), l.Size(0.9, 0.16, 0.04), "glowAmber", Lit); l.Box(0, 0.86, 1.3, 1.5, 0.08, 0.3, "stone", 0xffffff);
            foreach (int k in new[] { -1, 1 }) l.Box(k * 0.62, 1.22, 1.21, 0.16, 0.72, 0.06, "stoneBlocks", 0xffffff); l.Box(0, 1.66, 1.21, 1.4, 0.18, 0.06, "stoneBlocks", 0xffffff);
            l.Box(1.02, 1.0, 1.26, 0.04, 1.9, 0.04, "wood", OAK); l.Box(1.02, 1.85, 1.26, 0.24, 0.36, 0.02, "wood", OAK); b.Light(l.At(0, 1.2, 1.6), 0xff8a3a, 22, new LightOpts { Range = 6, Flicker = true });
        }

        /// <summary>Mesa baixa ou bancada de madeira, com o tampo claro.</summary>
        public static void Table(LevelBuilder b, double x, double z, double w, double d, double h = 0.78, double y = 0, int tint = OAK)
        {
            b.Deco(V(x, y + h - 0.03, z), V(w, 0.06, d), "wood", Tint(tint)); b.Deco(V(x, y + h - 0.11, z), V(w - 0.12, 0.1, d - 0.12), "woodDark");
            foreach (int k in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) b.Deco(V(x + k * (w / 2 - 0.07), y + (h - 0.06) / 2, z + j * (d / 2 - 0.07)), V(0.08, h - 0.06, 0.08), "woodDark");
            b.Clip(x - w / 2, y, z - d / 2, x + w / 2, y + h, z + d / 2, SolidCollider.World);
        }

        /// <summary>Divã de alvenaria com almofadas, ao longo da parede.</summary>
        public static void Divan(LevelBuilder b, double x, double z, string face, double w, int tint, double y = 0)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Solid(0, 0.36, w, 0.46, 0.72); l.Box(0, 0.16, 0.36, w, 0.32, 0.7, "plasterWhitewash", 0xffffff); l.Box(0, 0.39, 0.36, w - 0.04, 0.14, 0.72, "canvas", tint); int n = (int)Math.Max(2, Math.Floor(w / 0.7));
            for (int i = 0; i < n; i++) l.Box(-w / 2 + (i + 0.5) * w / n, 0.62, 0.11, w / n - 0.07, 0.36, 0.17, "canvas", Cloths[(i * 2 + Pick(x, z, 6)) % 6]);
        }

        /// <summary>Tear com a trama começada.</summary>
        public static void Loom(LevelBuilder b, double x, double z, string face, int tint, double y = 0)
        {
            var l = new LocalBuilder(b, x, y, z, face); foreach (int k in new[] { -1, 1 }) { l.Box(k * 0.95, 1.05, 0, 0.12, 2.1, 0.14, "wood", OAK); l.Box(k * 0.95, 0.06, 0.05, 0.14, 0.12, 0.9, "wood", OAK); }
            foreach (double h in new[] { 0.35, 2.0 }) l.Cyl(0, h, 0, 0.14, 1.8, "w", "wood", 0x9a7450);
            for (int i = 0; i < 24; i++) l.Box(-0.8 + i * 0.07, 1.2, 0.05, 0.012, 1.6, 0.012, "canvas", CREAM);
            l.Box(0, 0.72, 0.055, 1.66, 0.66, 0.03, "canvas", tint); l.Box(0, 0.62, 0.075, 1.3, 0.14, 0.01, "canvas", CREAM); l.Box(0, 0.84, 0.075, 1.3, 0.1, 0.01, "canvas", SAFFRON); l.Solid(0, 0, 2.02, 2.1, 0.24); Table(b, l.At(0, 0, 0.75).X, l.At(0, 0, 0.75).Z, l.Size(1.4, 1, 0.3).X, l.Size(1.4, 1, 0.3).Z, 0.44, y);
        }

        /// <summary>Quadro ou aviso emoldurado na parede.</summary>
        public static void Frame(LevelBuilder b, double x, double y, double z, string face, double w, double h, int tint)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Box(0, 0, 0.02, w, h, 0.03, "woodDark", 0xffffff); l.Box(0, 0, 0.038, w - 0.08, h - 0.08, 0.01, "flat", CREAM); l.Box(0, h * 0.08, 0.045, w - 0.2, h * 0.5, 0.008, "flat", tint);
        }

        /// <summary>Placa de loja em ferro, perpendicular à parede.</summary>
        public static void Sign(LevelBuilder b, double x, double y, double z, string face, int tint, int mark = CREAM)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Box(0, 0.42, 0.45, 0.03, 0.03, 0.9, "metalFlat", 0x25282a); foreach (double d in new[] { 0.25, 0.75 }) l.Box(0, 0.36, d, 0.015, 0.12, 0.015, "metalFlat", 0x25282a);
            l.Box(0, 0, 0.5, 0.05, 0.6, 0.8, "wood", tint); l.Box(0, 0, 0.5, 0.06, 0.5, 0.7, "wood", 0x2a2522); l.Box(0, 0.05, 0.5, 0.07, 0.2, 0.42, "flat", mark); l.Box(0, -0.15, 0.5, 0.07, 0.05, 0.5, "flat", mark);
        }
    }
}
