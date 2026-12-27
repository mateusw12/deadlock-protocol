using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;

namespace Deadlock.Core
{
    /// <summary>Peças da Cidade destruída: entulho com forma, crateras, prédios partidos com andares à mostra, carcaças queimadas, postes tortos e fiação caída.</summary>
    public static class RuinsKit
    {
        private static readonly int[] Sides = { -1, 1 };
        public const int DUST = 0xa89c8a, SOOT = 0x2a2622, REBAR = 0x5a3a2a, DARK = 0x14120f, WOOD = 0x7a6248, TRIM = 0x948b7e;
        /// <summary>Restos de papel de parede e tinta dos cômodos abertos.</summary>
        private static readonly int[] Papers = { 0x7f9aa0, 0xb89a62, 0x9a6f62, 0x88987a, 0xb0a48c, 0x8a7f98 };

        public static double Hash(double x, double z = 0, double k = 0) { double v = Math.Sin(x * 12.9898 + z * 78.233 + k * 37.719) * 43758.5453; return v - Math.Floor(v); }
        private static SolidOpts Flat(int tint) => new SolidOpts { Tint = tint, CastShadow = false };
        private static string Stone(double h) => h < 0.4 ? "concreteWorn" : h < 0.72 ? "brick" : "concrete";

        // ------------------------------------------------------------ entulho e chão

        /// <summary>Pedaços miúdos tombados em qualquer ângulo.</summary>
        public static void Bits(LevelBuilder b, double x, double z, int n, double r, double size = 0.3, double y = 0)
        {
            for (int i = 0; i < n; i++)
            {
                double a = Hash(x, z, i) * Math.PI * 2, d = Math.Sqrt(Hash(z, x, i)) * r, w = size * (0.45 + Hash(i, x, z));
                b.Deco(V(x + Math.Cos(a) * d, y + w * 0.16, z + Math.Sin(a) * d), V(w * 1.5, w * 0.5, w), Stone(Hash(i, z, x)), new SolidOpts { Ry = a * 3, Rx = (Hash(i, x) - 0.5) * 0.9, Rz = (Hash(i, z) - 0.5) * 0.7, Tint = DUST, CastShadow = w > 0.3 });
            }
        }

        /// <summary>Rampa de pó e cascalho encostada em (x, z), que desce para `face`; pedaços maiores por cima.</summary>
        public static void Slope(LevelBuilder b, double x, double z, double len, char face, double h = 0.55, double d = 1.1, int bits = 5)
        {
            const double th = 0.22; double ang = Math.Atan2(h, d), ux = face == 'e' ? 1 : face == 'w' ? -1 : 0, uz = face == 's' ? 1 : face == 'n' ? -1 : 0, ry = face == 's' ? 0 : face == 'n' ? Math.PI : face == 'e' ? Math.PI / 2 : -Math.PI / 2;
            void Bank(double o, double l, double hh, double dd) { double g = Math.Atan2(hh, dd); b.Deco(V(x + ux * dd / 2 + (uz != 0 ? o : 0), hh / 2 - th / 2 / Math.Cos(g), z + uz * dd / 2 + (ux != 0 ? o : 0)), V(l, th, JsMath.Hypot(hh, dd)), "gravel", new SolidOpts { Rx = g, Ry = ry, Tint = 0xc8bca8 }); }
            Bank(-len * 0.12, len * 0.76, h, d); Bank(len * 0.18, len * 0.64, h * 0.66, d * 1.25);
            for (int i = 0; i < bits; i++)
            {
                double o = (Hash(x, z, i) - 0.5) * len * 0.9, t = 0.15 + Hash(z, x, i) * 0.8, w = 0.24 + Hash(i, x, z) * 0.34;
                b.Deco(V(x + ux * d * t + (uz != 0 ? o : 0), Math.Max(0.05, h * (1 - t) + 0.02), z + uz * d * t + (ux != 0 ? o : 0)), V(w * 1.5, w * 0.42, w), Stone(Hash(i, z, x)), new SolidOpts { Ry = Hash(i, z) * 6, Rx = ry == 0 ? ang : 0.3, Rz = (Hash(i, x) - 0.5) * 0.8, Tint = DUST });
            }
        }

        /// <summary>Vergalhões tortos que saem de (x, y, z) para a direção `yaw`.</summary>
        public static void Rebars(LevelBuilder b, double x, double y, double z, double width, double yaw, int n, double len = 0.6)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw);
            for (int i = 0; i < n; i++)
            {
                double o = ((i + 0.5) / n - 0.5) * width, l = len * (0.6 + Hash(x + i, z, y) * 0.8), droop = 0.15 + Hash(z + i, x, y) * 0.9;
                b.Deco(V(x + c * o + s * l * 0.42 * Math.Cos(droop), y - Math.Sin(droop) * l * 0.42, z - s * o + c * l * 0.42 * Math.Cos(droop)), V(0.026, 0.026, l), "metalFlat", new SolidOpts { Ry = yaw, Rx = droop, Tint = REBAR, CastShadow = false });
            }
        }

        /// <summary>Monte alto que tapa a vista: miolo de cascalho, lajes tombadas dos dois lados, blocos de alvenaria e ferro.</summary>
        public static void Mound(LevelBuilder b, double x, double z, bool alongX)
        {
            Vec3 At(double o, double h, double d) => alongX ? V(x + o, h, z + d) : V(x + d, h, z - o); Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l); double turn = alongX ? 0 : Math.PI / 2;
            void Chunk(double o, double h, double d, double l, double t, double w, string mat, double rx, double rz, double ry = 0, int tint = DUST) => b.Deco(At(o, h, d), V(l, t, w), mat, new SolidOpts { Ry = turn + ry, Rx = rx, Rz = rz, Tint = tint });
            b.Box(At(0, 0.55, 0), Size(6.6, 1.1, 1.8), "gravel", Tint(0xb8ac98)); b.Box(At(-0.1, 1.6, 0), Size(6.0, 1.0, 1.3), "gravel", Tint(0xa89c88)); b.Box(At(0.3, 2.42, 0), Size(2.6, 0.7, 0.8), "gravel", Tint(0x9c907e));
            foreach (int k in Sides)
            {
                // Taludes por cima dos degraus do miolo; nas pontas também.
                Chunk(0, 1.02, k * 0.92, 6.7, 0.2, 2.25, "gravel", k * 1.22, 0, 0, 0xb8ac98); Chunk(0.3, 2.42, k * 0.42, 3.0, 0.16, 0.95, "gravel", k * 0.95, 0, 0, 0xa89c88); Chunk(k * 3.35, 0.95, 0, 2.2, 0.2, 1.9, "gravel", 0, -k * 1.2, 0, 0xb0a490);
                // Lajes escoradas no monte, com o ferro à mostra na ponta de cima.
                for (int i = 0; i < 3; i++)
                {
                    double o = -2.2 + i * 2.2 + (Hash(x + i, z, k) - 0.5) * 0.7, a = 0.85 + Hash(z + i, x, k) * 0.4, l = 1.5 + Hash(i, x, z + k) * 0.7, w = 1.5 + Hash(k, z, x + i) * 0.6; bool wall = Hash(x, k, z + i) < 0.4;
                    Chunk(o, 0.72 + w * 0.12, k * 1.12, l, wall ? 0.24 : 0.18, w, wall ? "brick" : i == 1 ? "concrete" : "concreteWorn", k * a, 0, (Hash(i, k, x) - 0.5) * 0.4);
                    Chunk(o + 0.5, 1.8, k * 0.78, l * 0.7, 0.2, w * 0.66, i == 1 ? "plaster" : "concrete", k * (0.6 + Hash(o, z) * 0.4), 0.1, (Hash(x, i, k) - 0.5) * 0.7, i == 1 ? 0xb8a890 : DUST);
                }
                Chunk(k * 3.0, 0.75, 0, 1.7, 0.24, 1.7, "concreteWorn", 0.08, -k * 0.95); Chunk(k * 2.5, 1.95, 0.1 * k, 1.3, 0.3, 0.9, "brick", 0.3 * k, -k * 0.5); Chunk(0.3 + k * 1.0, 2.62, 0, 0.9, 0.34, 0.8, "concrete", 0.3, -k * 0.45);
                var top = At(k * 1.3, 2.6, k * 0.3); Rebars(b, top.X, top.Y, top.Z, 0.9, turn + (k > 0 ? 0 : Math.PI), 4, 0.8);
                var foot = At(k * 1.6, 0, k * 1.5); Bits(b, foot.X, foot.Z, 5, 1.6, 0.34);
            }
            // Viga de aço atravessada e uma porta velha.
            Chunk(0.2, 2.35, 0.1, 4.2, 0.2, 0.12, "rustSteel", 0, 0.26, 0.25, 0x6a5444); Chunk(-1.5, 2.2, -0.2, 0.8, 0.05, 1.9, "wood", 0.35, 0.3, 0.8, WOOD);
        }

        /// <summary>Resto de parede de fachada: panos quebrados em degraus, janelas tapadas, tocos de laje com ferro, contraforte e entulho no pé.</summary>
        public static void Facade(LevelBuilder b, double x, double z, bool alongX, string mat, int tint)
        {
            double[] heights = { 3.4, 2.7, 4.2, 2.5 }; double seed = Hash(x, z); int first = (int)Math.Abs(x + z);
            Vec3 At(double o, double h, double d = 0) => alongX ? V(x + o, h, z + d) : V(x + d, h, z + o); Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l);
            for (int i = 0; i < 4; i++)
            {
                double o = -2.625 + i * 1.75, h = heights[(i + first) % 4], bite = 0.35 + Hash(o, x, z) * 0.6; int k = Hash(z, o, x) < 0.5 ? -1 : 1;
                b.Box(At(o, h / 2), Size(1.75, h, 0.45), mat, Tint(tint));
                b.Deco(At(o + k * 0.42, h + bite / 2), Size(0.88, bite, 0.43), mat, Tint(tint)); b.Deco(At(o + k * 0.62, h + bite + 0.12), Size(0.42, 0.24, 0.41), "brick", Tint(0xa8988a));
                if (h > 3)
                {
                    bool boards = Hash(o, z, 3) < 0.5;
                    foreach (int s in Sides)
                    {
                        b.Deco(At(o, 2.2, s * 0.226), Size(1.0, 1.2, 0.02), boards ? "windowDark" : "brick", Flat(boards ? 0xffffff : 0x8c7a6c)); b.Deco(At(o, 1.55, s * 0.28), Size(1.24, 0.1, 0.14), "concrete", Tint(TRIM)); b.Deco(At(o, 2.87, s * 0.25), Size(1.24, 0.16, 0.08), "concrete", Tint(TRIM));
                        if (boards) for (int q = 0; q < 2; q++) b.Deco(At(o, 1.95 + q * 0.5, s * (0.25 + q * 0.004)), Size(1.16, 0.26, 0.03), "wood", new SolidOpts { Tint = WOOD, Rz = alongX ? (Hash(o, q, s) - 0.5) * 0.3 : 0, Rx = alongX ? 0 : (Hash(o, q, s) - 0.5) * 0.3 });
                        ;
                    }
                }
                else b.Deco(At(o - k * 0.3, h - 0.5, k * 0.23), Size(0.8, 0.6, 0.02), "brick", Flat(0xb0a090));
            }
            b.Deco(At(0, 0.2), Size(7.04, 0.4, 0.55), "concreteDark", Tint(0xaaa498));
            // Toco de laje do andar de cima, com ferro, e contraforte do outro lado.
            int out1 = seed < 0.5 ? -1 : 1; b.Deco(At(-0.6, 2.42, out1 * 0.42), Size(2.3, 0.18, 0.5), "concreteWorn", Tint(DUST)); var tip = At(-0.6, 2.42, out1 * 0.66); Rebars(b, tip.X, tip.Y, tip.Z, 2.0, alongX ? (out1 > 0 ? 0 : Math.PI) : out1 * Math.PI / 2, 4, 0.5);
            foreach (int s in Sides) { var p = At(s * 1.9, 0, s * 0.22); Slope(b, p.X, p.Z, 2.6, alongX ? (s > 0 ? 's' : 'n') : (s > 0 ? 'e' : 'w'), 0.42 + Hash(x, s, z) * 0.25, 0.85, 3); }
        }

        /// <summary>Cratera de bomba: miolo escuro, asfalto levantado em volta e terra jogada para fora. Só desenho.</summary>
        public static void Crater(LevelBuilder b, double x, double z, double r)
        {
            b.Deco(V(x, 0.0115, z), V(r * 2.6, 0.006, r * 2.6), "soil", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0x8a7a68, CastShadow = false }); b.Deco(V(x, 0.017, z), V(r * 1.7, 0.006, r * 1.7), "soil", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0x4a4036, CastShadow = false });
            b.Deco(V(x + r * 0.1, 0.022, z - r * 0.08), V(r * 0.95, 0.006, r * 0.95), "flat", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0x231e19, CastShadow = false });
            int n = (int)(r * 7);
            for (int i = 0; i < n; i++)
            {
                double a = i * Math.PI * 2 / n + Hash(x, z, i) * 0.3, w = 0.4 + Hash(z, i, x) * 0.5, d = r * (0.86 + Hash(i, x, z) * 0.16);
                b.Deco(V(x + Math.Sin(a) * d, 0.07, z + Math.Cos(a) * d), V(w, 0.09, 0.42 + w * 0.3), "asphalt", new SolidOpts { Ry = a, Rx = -0.22 - Hash(i, z) * 0.3, Tint = 0xa09a90 });
            }
            Bits(b, x, z, 7, r * 1.7, 0.2);
        }

        // ------------------------------------------------------------ carcaças

        private static Action<double, double, double, double, double, double, string, int, double> Shape(LevelBuilder b, double x, double z, double yaw)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw);
            return (l, h, w, sl, sh, sw, mat, tint, rz) => b.Deco(V(x + l * c + w * s, h, z - l * s + w * c), V(sl, sh, sw), mat, new SolidOpts { Ry = yaw, Rz = rz, Tint = tint });
        }
        private static void Wheel(LevelBuilder b, double x, double z, double yaw, double l, double w, double d, bool tyre)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw); Vec3 at(double q) => V(x + l * c + q * s, d * 0.46, z - l * s + q * c); var o = new SolidOpts { Collider = SolidCollider.None, Ry = yaw, Rx = Math.PI / 2 }; int k = w < 0 ? -1 : 1;
            if (tyre) b.Cyl(at(w), d, 0.26, "rubber", o.With(new SolidOpts { Tint = 0x2c2a28 })); b.Cyl(at(w + k * 0.02), d * 0.6, 0.26, "rustSteel", o.With(new SolidOpts { Tint = 0x7a5a44 })); b.Cyl(at(w + k * 0.03), d * 0.2, 0.28, "metalFlat", o.With(new SolidOpts { Tint = 0x3a3430 }));
        }

        /// <summary>Ônibus (`kind` 0), caminhão baú (1) ou ambulância (2) queimados: 6,4 m, tapam a vista e a bala.</summary>
        public static void Wreck(LevelBuilder b, double x, double z, bool alongX, int kind, int body)
        {
            double yaw = (alongX ? 0 : Math.PI / 2) + (Hash(x, z) < 0.5 ? Math.PI : 0); const double L = 6.4, W = 2.4; var put = Shape(b, x, z, yaw);
            Vec3 Size(double h) => alongX ? V(L, h, W) : V(W, h, L); b.Box(V(x, 1.3, z), Size(2.6), "flat", new SolidOpts { Visible = false });
            put(0, 0.5, 0, L - 0.3, 0.3, W - 0.4, "flat", DARK, 0);
            if (kind == 1)
            {
                // Baú corrugado amassado e cabine à frente.
                put(-0.95, 1.65, 0, 4.4, 2.0, W, "container", body, 0); put(-0.95, 2.67, 0, 4.44, 0.08, W + 0.04, "rustSteel", 0x7a5a48, 0.012); foreach (int k in Sides) { put(-0.95 + k * 2.2, 1.65, 0, 0.1, 2.06, W + 0.06, "rustSteel", 0x6a4c3c, 0); put(-0.95, 0.68, k * 1.18, 4.4, 0.12, 0.08, "rustSteel", 0x6a4c3c, 0); }
                put(1.1, 1.65, 1.205, 0.3, 1.9, 0.012, "flat", SOOT, 0.03); put(0.7, 1.75, 1.204, 0.6, 1.6, 0.012, "rust", 0x5a4438, 0.12); put(-1.8, 1.5, -1.21, 1.7, 1.1, 0.012, "rust", 0x9a6a50, 0);
                put(2.25, 1.0, 0, 1.8, 0.9, W - 0.1, "rustSteel", 0x8a5a42, 0); put(2.05, 1.85, 0, 1.3, 0.85, W - 0.3, "flat", DARK, 0); put(2.0, 2.33, 0, 1.4, 0.12, W - 0.16, "rustSteel", 0x7a5240, -0.03);
                foreach (int k in Sides) { put(2.66, 1.86, k * 1.05, 0.1, 0.9, 0.1, "rustSteel", 0x6a4c3c, 0.2); put(1.4, 1.86, k * 1.07, 0.12, 0.9, 0.1, "rustSteel", 0x6a4c3c, 0); put(3.16, 0.95, k * 0.8, 0.04, 0.24, 0.3, "flat", DARK, 0); }
                put(3.17, 1.0, 0, 0.05, 0.5, 1.1, "metalFlat", 0x3a302a, 0); put(3.16, 0.5, 0, 0.16, 0.22, W - 0.1, "rustSteel", 0x6a5a50, 0.06);
            }
            else
            {
                bool van = kind == 2; double top = van ? 2.5 : 2.62;
                put(0, 1.05, 0, L - 0.1, 0.95, W, "rustSteel", body, 0); put(0, top, 0, L - 0.25, 0.14, W - 0.06, "rustSteel", van ? body : 0x7a5442, 0.014); put(0, 1.95, 0, L - 0.5, 0.95, W - 0.5, "flat", DARK, 0);
                int n = van ? 4 : 7; for (int i = 0; i < n; i++) foreach (int k in Sides) { double o = -L / 2 + 0.2 + i * (L - 0.4) / (n - 1); put(o, 2.0, k * (W / 2 - 0.06), 0.13, 1.0, 0.09, "rustSteel", 0x6a4c3c, (Hash(i, x, k) - 0.5) * 0.12); }
                if (van) foreach (int k in Sides) { put(-1.1, 1.95, k * 1.17, 3.9, 1.0, 0.05, "rustSteel", body, 0); put(-0.2, 1.3, k * 1.205, 6.0, 0.2, 0.02, "paintedSteel", 0x9a3428, 0); put(-1.1, 1.95, k * 1.2, 0.24, 0.7, 0.02, "paintedSteel", 0x9a3428, 0); put(-1.1, 1.95, k * 1.202, 0.7, 0.24, 0.02, "paintedSteel", 0x9a3428, 0); put(1.5, 1.6, k * 1.21, 0.7, 1.3, 0.012, "rust", 0x5a4438, 0.08); }
                else foreach (int k in Sides) { put(-0.4 * k, 1.5, k * 1.21, 5.2, 0.12, 0.02, "flat", 0xa89c80, 0); put(1.2 * k, 1.42, k * 1.206, 2.0, 0.24, 0.012, "flat", SOOT, 0.05); put(1.0 * k, 1.2, k * 1.205, 1.2, 0.4, 0.012, "rust", 0x5a4438, 0.12); put(-1.9 * k, 0.85, k * 1.206, 1.3, 0.5, 0.012, "rust", 0xffffff, 0); put(-0.9 * k, 2.1, k * 1.16, 0.8, 0.5, 0.03, "sheet", 0x5a544c, 0.3); }
                if (van) { put(-0.2, 2.64, 0, 0.3, 0.14, 1.5, "paintedSteel", 0x6a2420, 0); put(2.6, 1.0, 0, 1.2, 0.5, W + 0.02, "rustSteel", 0x8a7a70, 0); } else { put(1.4, 2.72, 0.2, 0.8, 0.1, 0.8, "metalFlat", 0x4a423a, 0.1); put(-0.6, 1.5, 0.5, 0.5, 0.9, 0.5, "canvas", 0x3a302a, 0); }
                foreach (int k in Sides) { put(k * (L / 2 - 0.04), 0.52, 0, 0.16, 0.24, W, "rustSteel", 0x5a4a40, 0); foreach (int q in Sides) put(k * (L / 2 - 0.03), 0.95, q * 0.9, 0.06, 0.24, 0.3, "flat", DARK, 0); put(k * (L / 2 - 0.05), 2.0, 0, 0.04, 0.9, W - 0.5, "flat", DARK, 0); }
            }
            foreach (double l in new[] { -2.1, 2.1 }) foreach (int k in Sides) Wheel(b, x, z, yaw, l, k * 1.08, 0.94, Hash(x + l, z, k) < 0.55);
            b.Deco(V(x, 0.016, z), alongX ? V(L + 1.8, 0.004, W + 1.7) : V(W + 1.7, 0.004, L + 1.8), "flat", Flat(0x38332d)); double e = Hash(z, x) < 0.5 ? -1 : 1; Bits(b, x + (alongX ? 2 : e * 1.7), z + (alongX ? e * 1.7 : 2), 4, 0.7, 0.2);
        }

        /// <summary>Pilha de escombro do tamanho de dois caixotes: abrigo de agachado ou, com `tall`, de pé.</summary>
        public static void Pile(LevelBuilder b, double x, double z, bool alongX, bool tall)
        {
            double turn = alongX ? 0 : Math.PI / 2; Vec3 At(double o, double h, double d) => alongX ? V(x + o, h, z + d) : V(x + d, h, z - o); Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l);
            void Chunk(double o, double h, double d, double l, double t, double w, string mat, double rx, double rz, double ry = 0) => b.Deco(At(o, h, d), V(l, t, w), mat, new SolidOpts { Ry = turn + ry, Rx = rx, Rz = rz, Tint = DUST });
            b.Box(At(0, 0.6, 0), Size(2.5, 1.2, 1.15), "gravel", Tint(0xb0a490)); if (tall) b.Box(At(-0.2, 1.7, 0), Size(1.3, 1.0, 0.75), "brick", Tint(0xa89888));
            foreach (int k in Sides) { double r = Hash(x, z, k); Chunk(-0.5, 0.62, k * 0.7, 1.5, 0.18, 1.35, r < 0.5 ? "concrete" : "concreteWorn", k * 1.1, 0, r * 0.3); Chunk(0.7, 0.55, k * 0.68, 1.1, 0.24, 1.15, r < 0.6 ? "brick" : "plaster", k * 1.0, 0.08, -r * 0.4); Chunk(k * 1.35, 0.55, 0, 1.2, 0.2, 1.1, "concreteWorn", 0.1, -k * 1.1, r * 0.3); }
            Chunk(0.3, 1.25, 0.05, 1.7, 0.2, 1.1, "concrete", 0.08, 0.12, 0.3); if (tall) { Chunk(-0.1, 2.25, 0, 1.4, 0.2, 0.9, "concreteWorn", 0.1, -0.16, 0.4); Chunk(0.75, 1.75, 0.1, 1.3, 0.18, 0.8, "concrete", 0, -0.95, 0.1); }
            var top = At(0.8, tall ? 2.2 : 1.3, 0); Rebars(b, top.X, top.Y, top.Z, 0.7, turn + Math.PI / 2, 3, 0.6); var foot = At(1.1, 0, 1.0); Bits(b, foot.X, foot.Z, 4, 0.7, 0.24);
        }

        /// <summary>Carro queimado: abrigo de agachado de 4 m.</summary>
        public static void Car(LevelBuilder b, double x, double z, bool alongX, int body = 0x7a5a48)
        {
            double yaw = (alongX ? 0 : Math.PI / 2) + (Hash(x, z, 5) < 0.5 ? Math.PI : 0); var put = Shape(b, x, z, yaw); bool open = Hash(z, x, 5) < 0.5;
            b.Clip(x - (alongX ? 2 : 0.85), 0, z - (alongX ? 0.85 : 2), x + (alongX ? 2 : 0.85), 1.35, z + (alongX ? 0.85 : 2), SolidCollider.World);
            put(0, 0.42, 0, 3.9, 0.24, 1.5, "flat", DARK, 0); put(0, 0.68, 0, 4.0, 0.42, 1.68, "rustSteel", body, 0); put(1.4, 0.94, 0, 1.15, 0.1, 1.5, open ? "flat" : "rustSteel", open ? DARK : body, -0.05); put(-1.6, 0.96, 0, 0.8, 0.1, 1.5, "rustSteel", body, 0.04);
            if (open) put(0.95, 1.25, 0, 0.06, 0.95, 1.44, "rustSteel", 0x6a4a3a, -0.35);
            put(-0.3, 1.1, 0, 1.9, 0.42, 1.3, "flat", DARK, 0); put(-0.35, 1.38, 0, 1.5, 0.07, 1.4, "rustSteel", 0x7a5240, 0.03);
            foreach (int k in Sides) { put(0.62, 1.14, k * 0.7, 0.08, 0.56, 0.07, "rustSteel", 0x6a4a3a, 0.65); put(-1.18, 1.14, k * 0.7, 0.08, 0.56, 0.07, "rustSteel", 0x6a4a3a, -0.55); put(-0.3, 1.14, k * 0.72, 0.09, 0.5, 0.06, "rustSteel", 0x6a4a3a, 0); put(-0.3, 0.7, k * 0.845, 0.02, 0.4, 0.012, "flat", DARK, 0); put(0.4, 0.74, k * 0.846, 1.4, 0.34, 0.01, "flat", SOOT, 0.08); put(1.96, 0.72, k * 0.6, 0.06, 0.16, 0.26, "flat", DARK, 0); foreach (double l in new[] { -1.25, 1.25 }) Wheel(b, x, z, yaw, l, k * 0.72, 0.62, Hash(x + l, k, z) < 0.45); }
            foreach (int k in Sides) put(k * 2.0, 0.5, 0, 0.12, 0.18, 1.62, "rustSteel", 0x5a4a40, k * 0.05);
            b.Deco(V(x, 0.016, z), alongX ? V(5.2, 0.004, 2.9) : V(2.9, 0.004, 5.2), "flat", Flat(0x38332d));
        }

        // ------------------------------------------------------------ rua

        /// <summary>Fio com barriga entre dois pontos quaisquer.</summary>
        public static void Cable(LevelBuilder b, Vec3 p, Vec3 q, double sag, int n = 5)
        {
            double dx = q.X - p.X, dz = q.Z - p.Z, flat = JsMath.Hypot(dx, dz), yaw = Math.Atan2(dx, dz); Vec3 at(double t) => V(p.X + dx * t, p.Y + (q.Y - p.Y) * t - sag * 4 * t * (1 - t), p.Z + dz * t);
            for (int i = 0; i < n; i++) { Vec3 u = at(i / (double)n), v = at((i + 1) / (double)n); double run = flat / n, up = v.Y - u.Y; b.Deco((u + v) * 0.5f, V(0.035, 0.035, JsMath.Hypot(run, up) + 0.03), "metalFlat", new SolidOpts { Ry = yaw, Rx = -Math.Atan2(up, run), Tint = 0x1c1a18, CastShadow = false }); }
        }

        /// <summary>Poste de madeira torto, com cruzetas e isoladores; devolve a ponta, para prender os fios.</summary>
        public static Vec3 Pole(LevelBuilder b, double x, double z, double lean, double yaw, double h = 7.4)
        {
            // Inclina em torno do pé: o meio e a ponta seguem o mesmo ângulo.
            double s = Math.Sin(lean), c = Math.Cos(lean), ux = Math.Sin(yaw), uz = Math.Cos(yaw); Vec3 up(double t, double side = 0) => V(x + ux * s * t + uz * side, c * t, z + uz * s * t - ux * side);
            b.Cyl(up(h / 2 - 0.1), 0.26, h, "wood", new SolidOpts { Collider = SolidCollider.None, Ry = yaw, Rx = lean, Tint = 0x6a5844 }); b.Clip(x - 0.15, 0, z - 0.15, x + 0.15, 2.6, z + 0.15, SolidCollider.World);
            foreach (double t in new[] { h - 0.35, h - 1.05 }) { b.Deco(up(t), V(1.7, 0.1, 0.1), "wood", new SolidOpts { Ry = yaw, Rx = lean, Tint = 0x5a4a3a }); foreach (double q in new[] { -0.7, 0.7 }) b.Cyl(up(t + 0.12, q), 0.09, 0.14, "plasterClean", new SolidOpts { Collider = SolidCollider.None, Tint = 0x8a9a94 }); }
            b.Cyl(up(h - 1.7, 0.3), 0.42, 0.7, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Ry = yaw, Rx = lean, Tint = 0x6a6e6a }); Bits(b, x, z, 4, 0.5, 0.18); return up(h - 0.3);
        }

        /// <summary>Calçada partida com meio-fio em volta de um prédio. Só desenho.</summary>
        public static void Walk(LevelBuilder b, double x0, double z0, double x1, double z1, double w = 1.5)
        {
            void Strip(double a0, double c0, double a1, double c1)
            {
                bool ax = a1 - a0 > c1 - c0; double len = ax ? a1 - a0 : c1 - c0; int n = (int)Math.Max(1, len / 2.6); double s = len / n;
                for (int i = 0; i < n; i++)
                {
                    double q = Hash(a0 + i, c0, len); if (q < 0.1) continue; double o = (i + 0.5) * s, lift = q > 0.8 ? 0.012 : 0;
                    b.Deco(ax ? V(a0 + o, 0.028 + lift, (c0 + c1) / 2) : V((a0 + a1) / 2, 0.028 + lift, c0 + o), ax ? V(s - 0.03, 0.03, c1 - c0) : V(a1 - a0, 0.03, s - 0.03), "pavers", new SolidOpts { Tint = q < 0.4 ? 0xa89e90 : q < 0.7 ? 0x9c9284 : 0xb4aa9c, CastShadow = false, Rx = !ax && q > 0.8 ? 0.012 : 0, Rz = ax && q > 0.8 ? 0.012 : 0 });
                }
            }
            Strip(x0 - w, z0 - w, x1 + w, z0); Strip(x0 - w, z1, x1 + w, z1 + w); Strip(x0 - w, z0, x0, z1); Strip(x1, z0, x1 + w, z1);
            foreach (int k in Sides)
            {
                double kz = k < 0 ? z0 - w - 0.08 : z1 + w + 0.08, kx = k < 0 ? x0 - w - 0.08 : x1 + w + 0.08, cut = 0.25 + Hash(kx, kz) * 0.4;
                void Kerb(double a, double c, bool ax, double line) { double len = c - a; b.Deco(ax ? V(a + len * cut / 2 - 0.15, 0.05, line) : V(line, 0.05, a + len * cut / 2 - 0.15), ax ? V(len * cut - 0.3, 0.1, 0.16) : V(0.16, 0.1, len * cut - 0.3), "concrete", Flat(0xb0a89a)); b.Deco(ax ? V(c - len * (1 - cut) / 2 + 0.1, 0.045, line) : V(line, 0.045, c - len * (1 - cut) / 2 + 0.1), ax ? V(len * (1 - cut) - 0.4, 0.09, 0.16) : V(0.16, 0.09, len * (1 - cut) - 0.4), "concrete", Flat(0xa49c8e)); }
                Kerb(x0 - w, x1 + w, true, kz); Kerb(z0 - w, z1 + w, false, kx);
            }
        }

        // ------------------------------------------------------------ prédios maciços

        /// <summary>
        /// Prédio que não se entra: uma parte inteira, com fachada marcada de bala e fogo, e outra que desabou e deixa ver lajes, pilares, papel de parede e móveis.
        /// `faces` são os lados que alguém enxerga; `from` corta o detalhe abaixo dessa altura (fachada atrás de muro).
        /// </summary>
        public static void Hulk(LevelBuilder b, double x0, double z0, double x1, double z1, int floors, string mat, int tint, string faces = "nsew", bool shops = false, double from = 0)
        {
            const double F = 3.2; double seed = Hash(x0, z1), W = x1 - x0, D = z1 - z0, H = floors * F + 0.4, G = F + 0.2, cz = (z0 + z1) / 2; bool left = seed < 0.5; double part = 0.58 + Hash(z0, x1) * 0.12;
            double cut = left ? x1 - W * part : x0 + W * part, a0 = left ? cut : x0, a1 = left ? x1 : cut, d0 = left ? x0 : cut, d1 = left ? cut : x1, dir = left ? -1 : 1, dw = d1 - d0, cd = (d0 + d1) / 2;
            b.Block(a0, 0, z0, a1, H, z1, mat, Tint(tint)); b.Block(d0, 0, z0, d1, G, z1, mat, Tint(tint));
            // Parte aberta: cada laje recua um pouco mais que a de baixo.
            for (int k = 1; k < floors; k++)
            {
                double y = k * F + 0.2, reach = dw * (1 - 0.24 * (k - 1) - Hash(k, x0, z0) * 0.16), edge = cut + dir * reach, mid = (cut + edge) / 2, back = z0 + D * 0.5; int paper = Papers[(int)(Hash(x0, k, z0) * Papers.Length)];
                b.Deco(V(mid, y - 0.1, cz), V(reach, 0.22, D - 0.1 - k * 0.5), "concreteWorn", Tint(DUST)); foreach (int s in Sides) b.Deco(V(mid, y - 0.32, cz + s * (D * 0.5 - 0.5 - k * 0.25)), V(reach - 0.1, 0.24, 0.24), "concrete", Tint(0x9a9284));
                Rebars(b, edge, y - 0.1, cz, D * 0.8, dir * Math.PI / 2, from > 0 ? 4 : 7, 0.7);
                b.Deco(V(cut + dir * reach * 0.36, y + 1.32, back), V(reach * 0.72, 2.64, 0.16), "plaster", Tint(paper)); b.Deco(V(cut + dir * reach * 0.62, y + 0.7, back), V(reach * 0.4, 1.4, 0.15), "brick", Tint(0xa89888)); b.Deco(V(cut + dir * 0.03, y + 1.4, cz), V(0.05, 2.6, D - 0.5), "plaster", Tint(paper));
                if (k < floors - 1) foreach (int s in Sides) b.Deco(V(edge - dir * (0.5 + Hash(k, s) * 0.8), y + F / 2 - 0.1, cz + s * (D * 0.5 - 0.6)), V(0.34, F - 0.2, 0.34), "concrete", Tint(0xa0988a));
                // Mobília esquecida no andar.
                if (from <= 0) foreach (int s in Sides) { double q = Hash(k, s, x1), mx = cut + dir * (0.9 + q * 1.2), mz = back + s * 1.3; if (Math.Abs(mz - cz) > D / 2 - 0.8) continue; if (q < 0.4) { b.Deco(V(mx, y + 0.3, mz), V(1.0, 0.4, 1.9), "canvas", Tint(0x8a7a68)); b.Deco(V(mx, y + 0.55, mz - 0.9), V(1.0, 0.9, 0.08), "wood", Tint(WOOD)); } else if (q < 0.7) b.Deco(V(mx, y + 0.95, back + s * 0.4), V(1.2, 1.9, 0.5), "wood", Tint(WOOD)); else b.Deco(V(mx, y + 0.42, mz), V(1.3, 0.8, 0.7), "paintedSteel", Tint(0x8a8c84)); }
                if (Hash(k, z1) < 0.6) b.Deco(V(edge - dir * 0.25, y - 1.0, cz - D * 0.2), V(0.16, 1.7, 1.6), "concreteWorn", new SolidOpts { Rz = dir * 0.35, Tint = DUST }); else b.Deco(V(edge - dir * 0.4, y + F * 0.62, cz + D * 0.12), V(0.04, 1.5, 1.4), "canvas", new SolidOpts { Tint = 0x8a4a3a, Rx = 0.08 });
            }
            b.Deco(V(cd, G + 0.06, cz), V(dw, 0.12, D), "gravel", Tint(0xa89c88)); if (from <= 0) foreach (int s in Sides) { b.Deco(V(d1 - dw * 0.5 + dir * dw * 0.3, G + 0.3, cz + s * D * 0.3), V(1.6, 0.24, 1.3), "concrete", new SolidOpts { Ry = s, Rz = 0.4, Tint = DUST }); Bits(b, cd, cz + s * D * 0.3, 4, 1.4, 0.4, G); }
            // Coroa quebrada da parte inteira e telhado sujo.
            b.Deco(V((a0 + a1) / 2, H + 0.05, cz), V(a1 - a0 - 0.5, 0.1, D - 0.5), "gravel", Tint(0x8c8274));
            void Crown(bool ax, double line, double c0, double c1) { int n = (int)Math.Max(2, (c1 - c0) / 1.9); double s = (c1 - c0) / n; for (int i = 0; i < n; i++) { double h = Hash(c0 + i, line, x0) * 1.9 - 0.25, o = c0 + (i + 0.5) * s; if (h < 0.15) continue; b.Deco(ax ? V(o, H + h / 2, line) : V(line, H + h / 2, o), ax ? V(s, h, 0.3) : V(0.3, h, s), Hash(i, line) < 0.3 ? "brick" : mat, Tint(tint)); } }
            if (faces.IndexOf('n') >= 0) Crown(true, z0 + 0.15, a0, a1); if (faces.IndexOf('s') >= 0) Crown(true, z1 - 0.15, a0, a1); if (from <= 0) Crown(false, left ? x1 - 0.15 : x0 + 0.15, z0, z1); Crown(false, cut + (left ? 0.15 : -0.15), z0, z1);
            foreach (char f in faces)
            {
                bool ax = f == 'n' || f == 's'; double L = ax ? W : D; var l = new LocalBuilder(b, ax ? (x0 + x1) / 2 : f == 'w' ? x0 : x1, 0, ax ? (f == 'n' ? z0 : z1) : cz, f.ToString());
                // Lado de l em que ficou a parte aberta.
                double sign = l.At(1, 0, 0).X - l.At(0, 0, 0).X, wc = ax ? (cut - (x0 + x1) / 2) * sign : 0; bool openHigh = ax && (left ? sign < 0 : sign > 0), low = !ax && (f == 'w') == left;
                Front(l, L, floors, x => low ? 1 : ax && (openHigh ? x > wc : x < wc) ? 1 : floors, mat, shops, from, Hash(x0, z0, f));
            }
        }

        /// <summary>Fachada: embasamento, faixas entre andares, janelas quebradas, tapadas ou queimadas, rombos e reboco caído.</summary>
        private static void Front(LocalBuilder l, double L, int floors, Func<double, int> tall, string mat, bool shops, double from, double seed)
        {
            const double F = 3.2; int n = (int)Math.Max(1, Math.Floor(L / 2.9)); double s = L / n;
            if (from <= 0) { l.Box(0, 0.28, 0.03, L + 0.1, 0.56, 0.12, "concreteDark", 0xa09a8e); l.Box(0, 0.6, 0.06, L + 0.1, 0.09, 0.18, "concrete", TRIM); }
            // Uma faixa por andar, só no trecho que ficou de pé.
            for (int k = 1; k < floors; k++)
            {
                double a = double.NaN, c = 0; for (int i = 0; i < n; i++) { double o = -L / 2 + (i + 0.5) * s; if (tall(o) <= k) continue; if (double.IsNaN(a)) a = o - s / 2; c = o + s / 2; }
                if (!double.IsNaN(a) && k * F + 0.4 > from) l.Box((a + c) / 2, k * F + 0.3, 0.04, c - a, 0.16, 0.12, "concrete", TRIM);
            }
            for (int i = 0; i < n; i++)
            {
                double o = -L / 2 + (i + 0.5) * s; int up = tall(o);
                for (int k = 0; k < up; k++)
                {
                    double y = k * F + 1.95, h = Hash(i, k, seed * 9); if (y + 1 < from) continue;
                    if (k == 0 && shops)
                    {
                        // Loja saqueada: porta de enrolar torta, vão escuro com tábuas ou vitrine arrombada, letreiro caído.
                        if (h < 0.45) l.Prop(h < 0.2 ? "shutter_window_graffiti" : "shutter_window", o, 0.62, 0.18); else { l.Box(o, 1.55, 0.02, 2.1, 1.9, 0.05, "flat", DARK); for (int q = 0; q < 3; q++) l.Box(o, 0.95 + q * 0.55, 0.07 + q * 0.004, 2.3, 0.24, 0.04, "wood", WOOD, Roll(l, (Hash(q, i, seed) - 0.5) * 0.3)); }
                        l.Box(o, 2.82, 0.12, s - 0.4, 0.42, 0.1, "paintedSteel", new[] { 0x4a5a54, 0x7a4034, 0x3a4a5a, 0x6a5a3a }[(int)(h * 40) % 4], Roll(l, h > 0.6 ? 0.12 : 0)); continue;
                    }
                    if (h > 0.9)
                    {
                        // Rombo de obus.
                        l.Box(o, y, 0.012, 1.9, 1.8, 0.03, "flat", DARK); for (int q = 0; q < 6; q++) { double a = q * Math.PI / 3 + h * 5; l.Box(o + Math.Cos(a) * 1.0, y + Math.Sin(a) * 0.95, 0.03, 0.9, 0.5, 0.06, "brick", 0xa08c7c, Roll(l, a + 1.4)); }
                        continue;
                    }
                    l.Box(o, y, 0.004, 1.2, 1.5, 0.02, "windowDark", 0xffffff); l.Box(o, y - 0.8, 0.09, 1.5, 0.11, 0.24, "concrete", TRIM); if (from <= 0) l.Box(o, y + 0.82, 0.05, 1.42, 0.16, 0.14, "concrete", TRIM);
                    if (h < 0.3) { l.Box(o + 0.05, y + 1.05, 0.011, 1.25, 0.4, 0.012, "flat", SOOT, Roll(l, 0.05)); l.Box(o + 0.12, y + 1.4, 0.0105, 0.8, 0.5, 0.012, "flat", 0x453e36, Roll(l, 0.12)); }
                    else if (h < 0.5) for (int q = 0; q < 2; q++) l.Box(o, y - 0.3 + q * 0.6, 0.04 + q * 0.004, 1.4, 0.24, 0.04, "wood", WOOD, Roll(l, (Hash(q, k, i) - 0.5) * 0.4));
                    else if (h < 0.68) { l.Box(o, y, 0.03, 0.06, 1.5, 0.05, "wood", 0x8a7c68); l.Box(o, y + 0.2, 0.03, 1.2, 0.06, 0.05, "wood", 0x8a7c68); l.Box(o - 0.3, y - 0.3, 0.02, 0.5, 0.8, 0.012, "flat", 0x54626a, Roll(l, 0.5)); }
                    else if (h < 0.8) l.Box(o + 0.2, y + 0.1, 0.05, 0.7, 1.4, 0.03, "canvas", 0x8a8070, Roll(l, 0.06));
                    if (k > 0 && h > 0.7) { l.Box(o, y - 0.95, 0.5, 1.9, 0.14, 1.0, "concrete", TRIM, Roll(l, h > 0.8 ? 0.16 : 0)); for (int q = 0; q < 6; q++) if (Hash(q, i, k + seed) > 0.25) l.Box(o - 0.85 + q * 0.34, y - 0.45, 0.96, 0.03, 0.9, 0.03, "metalFlat", 0x2c2824); }
                }
                // Reboco caído com o tijolo à mostra e furos de bala.
                double g = Hash(i, seed * 7); int fl = (int)(g * 97) % Math.Max(1, up); if (g > 0.35 && fl * F + 1 > from - 1 && mat != "brick") { l.Box(o + s * 0.5, fl * F + 1.2 + g, 0.006, 0.8 + g * 0.5, 0.55, 0.012, "brick", 0xa89484, Roll(l, g * 0.7)); l.Box(o + s * 0.44, fl * F + 1.62 + g, 0.007, 0.62, 0.6, 0.012, "brick", 0xa89484, Roll(l, -g * 0.8)); if (from <= 0) l.Box(o + s * 0.55, fl * F + 0.85 + g, 0.0065, 0.4, 0.42, 0.012, "brick", 0xa89484, Roll(l, g * 1.9)); }
            }
        }
        /// <summary>Giro no plano da fachada, para qualquer lado.</summary>
        private static SolidOpts Roll(LocalBuilder l, double a) { Vec3 d = l.At(0, 0, 1) - l.At(0, 0, 0); return Math.Abs(d.Z) > 0.5 ? new SolidOpts { Rz = a } : new SolidOpts { Rx = a }; }
    }
}
