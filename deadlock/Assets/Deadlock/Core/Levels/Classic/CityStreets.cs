using System;
using System.Collections.Generic;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>Acabamento de rua da Avenida: embasamento, meio-fio, placas de calçada, lojas, fios e sujeira grossa. Nada aqui tem colisão, fora os sacos de lixo.</summary>
    public static class CityStreets
    {
        private const double Walk = 0.14; private const int Stone = 0xb9b2a4, Iron = 0x33383a, Cream = 0xe6dcc6;

        /// <summary>Fração fixa de 0 a 1 para uma posição: não usa o sorteio da fase.</summary>
        private static double H(double a, double c = 0, double k = 0) { double v = Math.Sin(a * 12.9898 + c * 78.233 + k * 37.719) * 43758.5453; return v - Math.Floor(v); }
        private static SolidOpts T(int tint, bool shadow = true) => new SolidOpts { Tint = tint, CastShadow = shadow };

        /// <summary>Gira na parede, no sentido do relógio para quem olha de frente.</summary>
        private static SolidOpts Turn(string face, double a) => face == "s" ? new SolidOpts { Rz = -a } : face == "n" ? new SolidOpts { Rz = a } : face == "e" ? new SolidOpts { Rx = -a } : new SolidOpts { Rx = a };
        /// <summary>Inclina para a frente: a beirada de fora desce.</summary>
        private static SolidOpts Tilt(string face, double a) => face == "s" ? new SolidOpts { Rx = a } : face == "n" ? new SolidOpts { Rx = -a } : face == "e" ? new SolidOpts { Rz = -a } : new SolidOpts { Rz = a };

        private sealed class House { public double X0, Z0, X1, Z1, Floors; public bool Shops; public string Faces; public House(double x0, double z0, double x1, double z1, double floors, bool shops, string faces) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Floors = floors; Shops = shops; Faces = faces; } }
        private static readonly House[] Houses =
        {
            new House(-24, 34, -10, 50, 4, true, "nse"), new House(-22, 20, -10, 31, 3, false, "nse"), new House(-20, 7, -10, 17, 4, true, "nsew"), new House(10, 36, 24, 50, 3, true, "nsw"), new House(10, 22, 22, 33, 5, true, "nsw"),
            new House(-24, -24, -10, -9, 3, true, "nse"), new House(-26, -50, -10, -28, 5, true, "nse"), new House(10, -50, 26, -34, 4, true, "nsw"), new House(-40, 7, -28, 30, 4, false, "nse"), new House(-40, -30, -30, -9, 4, false, "nse"),
            new House(32, -30, 44, -9, 5, false, "nsw"), new House(30, 7, 44, 30, 4, false, "nsw"), new House(-14, -62, 14, -56, 4, true, "s"), new House(-52, -10, -42, 8, 5, true, "e"), new House(46, -10, 56, 8, 4, true, "w"),
            new House(-44, 40, -24.6, 53.6, 3, true, "s"), new House(24.6, 40, 44, 53.6, 4, true, "s"), new House(-54, 53.6, -38, 78, 4, false, "e"), new House(-54, 78, -38, 108, 5, false, "e"), new House(38, 53.6, 54, 80, 5, false, "w"),
            new House(38, 80, 54, 108, 4, false, "w"), new House(-38, 106.4, -9, 120, 4, true, "n"), new House(-9, 106.4, 13, 122, 6, true, "n"), new House(13, 106.4, 38, 120, 4, true, "n"),
        };
        private static readonly string[] Names = { "PADARIA AURORA", "FARMÁCIA", "LIVRARIA", "CAFÉ CENTRAL", "RELOJOARIA", "SAPATARIA", "MERCEARIA", "BARBEARIA", "HOTEL AURORA", "TINTAS", "BAZAR", "ÓTICA" };
        private static readonly int[] Boards = { 0x2f4f46, 0x7a2f24, 0x2a3f58, 0x4a3424 };

        public static void Dress(LevelBuilder b)
        {
            int shop = 0, first = b.Solids.Count;
            foreach (var h in Houses) foreach (char f in h.Faces) Front(b, h, f.ToString(), ref shop);
            Curbs(b); Slabs(b); Asphalt(b); ClockHouse(b); Wires(b); Corners(b); CityRooms.Quiet(b, first);
        }

        // ------------------------------------------------------------ letreiros

        private static readonly Dictionary<char, string> Font = new Dictionary<char, string>
        {
            ['A'] = "0003 0314 1423 2320 0222", ['B'] = "0004 0414 1423 2312 0212 1221 2110 0010", ['C'] = "2414 1403 0301 0110 1020", ['D'] = "0004 0414 1423 2321 2110 1000", ['E'] = "0004 0424 0212 0020", ['F'] = "0004 0424 0212",
            ['G'] = "2414 1403 0301 0110 1021 2122 2212", ['H'] = "0004 2024 0222", ['I'] = "1014", ['J'] = "2421 2110 1001", ['L'] = "0400 0020", ['M'] = "0004 0412 1224 2420", ['N'] = "0004 0420 2024", ['O'] = "1403 0301 0110 1021 2123 2314",
            ['P'] = "0004 0414 1423 2312 1202", ['R'] = "0004 0414 1423 2312 1202 1220", ['S'] = "2414 1403 0312 1221 2110 1000", ['T'] = "0424 1410", ['U'] = "0401 0110 1021 2124", ['V'] = "0410 1024", ['Z'] = "0424 2400 0020",
        };
        private const string Accented = "ÁÉÍÓ", Bare = "AEIO";

        private static void Write(LocalBuilder l, string face, string text, double w, double y, double d, double size, int ink)
        {
            double u = size / 4, step = u * 3, at = w - (text.Length - 1) * step / 2 - u;
            foreach (char raw in text)
            {
                int k = Accented.IndexOf(raw); char c = k < 0 ? raw : Bare[k];
                if (Font.TryGetValue(c, out var strokes)) foreach (string s in strokes.Split(' '))
                {
                    double x0 = s[0] - '0', y0 = s[1] - '0', x1 = s[2] - '0', y1 = s[3] - '0', dx = (x1 - x0) * u, dy = (y1 - y0) * u, a = Math.Atan2(dx, dy);
                    l.Box(at + (x0 + x1) / 2 * u, y + ((y0 + y1) / 2 - 2) * u, d, u * 0.62, Math.Sqrt(dx * dx + dy * dy) + u * 0.5, 0.02, "flat", ink, Turn(face, a).With(new SolidOpts { CastShadow = false }));
                }
                if (k >= 0) l.Box(at + u * 1.2, y + u * 2.85, d, u * 0.5, u * 0.9, 0.02, "flat", ink, Turn(face, 0.6).With(new SolidOpts { CastShadow = false }));
                at += step;
            }
        }

        private static void Sign(LocalBuilder l, string face, string text, double w, double y, double d, double size, int board)
        {
            double len = text.Length * size * 0.75 + size; l.Box(w, y, d, len + 0.08, size * 1.9 + 0.08, 0.06, "flat", 0xb89a5a); l.Box(w, y, d + 0.02, len, size * 1.9, 0.06, "flat", board); Write(l, face, text, w, y - size * 0.06, d + 0.056, size, Cream);
        }

        // ------------------------------------------------------------ fachadas

        private static void Front(LevelBuilder b, House h, string f, ref int shop)
        {
            bool ax = f == "n" || f == "s", mirror = f == "n" || f == "e"; double len = ax ? h.X1 - h.X0 : h.Z1 - h.Z0, cx = (h.X0 + h.X1) / 2, cz = (h.Z0 + h.Z1) / 2;
            var l = new LocalBuilder(b, f == "e" ? h.X1 : f == "w" ? h.X0 : cx, 0, f == "s" ? h.Z1 : f == "n" ? h.Z0 : cz, f); double n = Math.Max(1, Math.Floor(len / 3)), s = len / n, seed = cx * 0.7 + cz * 1.3 + f[0];
            double at(double o) => mirror ? len / 2 - o : o - len / 2; int pipe = n > 2 ? 2 : 1;
            // Embasamento de pedra com pingadeira; onde há vitrine ele para embaixo dela.
            double top = h.Shops ? 0.4 : 0.95; l.Box(0, top / 2, 0.06, len + 0.24, top, 0.12, "stoneBlocks", 0xb4aea2); l.Box(0, top + 0.03, 0.075, len + 0.3, 0.07, 0.15, "concrete", Stone);
            // Sapata e abraçadeiras do tubo de queda.
            l.Box(at(s * pipe), 0.24, 0.2, 0.15, 0.2, 0.2, "metalFlat", 0x4c5150); for (double y = 1.5; y < h.Floors * 3.2; y += 2.1) l.Box(at(s * pipe), y, 0.13, 0.17, 0.06, 0.15, "metalFlat", 0x3f4443);
            // Ar-condicionado entre janelas de cima, com dreno.
            for (int fl = 1; fl < Math.Min(h.Floors, 4); fl++) for (int j = 1; j < n; j++)
            {
                if (j == pipe || H(seed, fl, j) > 0.24) continue; double w = at(j * s), y = fl * 3.2 + 1.35; l.Prop(H(seed, j, fl) < 0.5 ? "aircon" : "aircon_rusted", w, y, 0.24, 0, 0.8);
                foreach (int k in new[] { -1, 1 }) l.Box(w + k * 0.24, y - 0.03, 0.22, 0.04, 0.05, 0.42, "metalFlat", Iron); l.Box(w + 0.36, y - 0.42, 0.07, 0.025, 0.9, 0.025, "flat", 0xc9c5b8);
            }
            if (!h.Shops)
            {
                // Porta de serviço num dos vãos entre janelas.
                int j = n > 2 ? (int)n - 1 : 0; if (j > 0 && j != pipe && !(f == "e" && h.X1 == -28))
                {
                    double w = at(j * s); l.Box(w, 1.16, 0.08, 1.24, 2.32, 0.16, "concrete", Stone); l.Box(w, 1.1, 0.165, 0.98, 2.16, 0.03, "wood", 0x4f5f52); foreach (double y in new[] { 0.62, 1.6 }) foreach (int k in new[] { -1, 1 }) l.Box(w + k * 0.22, y, 0.186, 0.34, 0.78, 0.02, "wood", 0x46554a);
                    l.Cyl(w + 0.4, 1.06, 0.21, 0.05, 0.05, "d", "metalFlat", 0xa98a4a); l.Box(w, 2.42, 0.2, 1.5, 0.12, 0.4, "concrete", Stone); l.Box(w, 0.07, 0.24, 1.3, 0.15, 0.3, "stone", Stone);
                }
                for (int i = 1; i < n; i++) if (i != j && i != pipe && H(seed, i, 5) < 0.4) Posters(l, at(i * s), 1.62, 0.02, seed + i);
                return;
            }
            // Lojas: letreiro, toldo, tapume e cartaz por vão.
            int sign = (int)(H(seed, 3) * n) % (int)n; if (n > 3) sign = 1 + (int)(H(seed, 3) * (n - 2)); int board = Boards[shop % Boards.Length]; string name = Names[shop++ % Names.Length];
            double size = Math.Min(0.3, (len - 0.6) / (name.Length * 0.75 + 1)), room = name.Length * size * 0.75 / 2 + size, mid = Math.Max(-len / 2 + room, Math.Min(len / 2 - room, at((sign + 0.5) * s))); Sign(l, f, name, mid, 3.16, 0.14, size, board);
            for (int i = 0; i < n; i++)
            {
                double w = at((i + 0.5) * s), k = H(seed, i, 9), wide = Math.Min(s - 0.3, 2.7);
                if (i == sign || k < 0.34) Awning(l, f, w, 2.84, wide, i == sign ? shop % 2 == 0 ? 0x8a3a30 : 0x3f5f52 : 0x8a3a30);
                else if (k < 0.48)
                {
                    // Tapume: tábuas desencontradas sobre a vitrine.
                    for (int p = 0; p < 6; p++) { double g = H(seed, i, p); if (g < 0.1) continue; l.Box(w + (g - 0.5) * 0.16, 0.6 + p * 0.33, 0.375, 2.3 + g * 0.2, 0.27, 0.035, "wood", p % 2 == 0 ? 0xa88a62 : 0x8f7350, Turn(f, (g - 0.5) * 0.05)); }
                    foreach (int q in new[] { -1, 1 }) l.Box(w + q * 0.85, 1.45, 0.4, 0.09, 2.2, 0.04, "wood", 0x8f7350); Posters(l, w - 0.4, 1.55, 0.425, seed + i * 3);
                }
                else if (k < 0.62) l.Box(w, 2.62, 0.4, wide, 0.12, 0.8, "concrete", Stone);
                if (i > 0 && i != pipe && H(seed, i, 2) < 0.3) Posters(l, at(i * s), 1.5, 0.02, seed + i * 5);
            }
        }

        /// <summary>Toldo listrado, com babado e braços de ferro.</summary>
        private static void Awning(LocalBuilder l, string f, double w, double y, double wide, int cloth)
        {
            int n = (int)Math.Round(wide / 0.3); double sw = wide / n; const double a = 0.36;
            for (int i = 0; i < n; i++) { double o = w - wide / 2 + (i + 0.5) * sw; int c = i % 2 == 0 ? cloth : Cream; l.Box(o, y - 0.17, 0.5, sw, 0.02, 0.98, "canvas", c, Tilt(f, a)); l.Box(o, y - 0.41, 0.95, sw, 0.16, 0.015, "canvas", c); }
            l.Box(w, y + 0.02, 0.05, wide + 0.06, 0.08, 0.1, "metalFlat", Iron); foreach (int k in new[] { -1, 1 }) l.Box(w + k * (wide / 2 - 0.03), y - 0.33, 0.48, 0.03, 0.03, 0.92, "metalFlat", Iron);
        }

        /// <summary>Cartazes colados, uns por cima dos outros.</summary>
        private static void Posters(LocalBuilder l, double w, double y, double d, double seed)
        {
            int[] ink = { 0x9a3a2a, 0x2f4f63, 0xb08a3a, 0x3f5a46 };
            for (int i = 0; i < 2; i++) { double g = H(seed, i), o = w + (i - 0.5) * 0.46, h = y + (g - 0.5) * 0.24, z = d + i * 0.006; l.Box(o, h, z, 0.44, 0.62, 0.008, "flat", 0xd6cdb4); l.Box(o, h + 0.16, z + 0.005, 0.38, 0.2, 0.006, "flat", ink[(int)(g * 4) % 4]); for (int k = 0; k < 3; k++) l.Box(o - 0.03 * k, h - 0.03 - k * 0.09, z + 0.005, 0.34 - 0.06 * k, 0.035, 0.006, "flat", 0x3a3a36); }
        }

        // ------------------------------------------------------------ chão

        private static void Curbs(LevelBuilder b)
        {
            void run(bool alongX, double q, double a0, double a1, int road)
            {
                // Peças de 1,2 m com junta; algumas afundadas ou lascadas.
                int n = (int)Math.Round((a1 - a0) / 1.2); double s = (a1 - a0) / n;
                for (int i = 0; i < n; i++)
                {
                    double o = a0 + (i + 0.5) * s, g = H(o, q), len = g < 0.07 ? s * 0.6 : s - 0.02, h = 0.165 - (g > 0.9 ? 0.03 : 0), at = q + road * 0.03; b.Deco(alongX ? V(o, h / 2, at) : V(at, h / 2, o), alongX ? V(len, h, 0.24) : V(0.24, h, len), "concrete", T(g > 0.5 ? 0xb4afa4 : 0xa39e94));
                    if (g < 0.07) Rubble(b, alongX ? o + 0.4 : q + road * 0.3, alongX ? q + road * 0.3 : o + 0.4, 0, 4, 0.22, "concrete");
                }
                double m = (a0 + a1) / 2, gut = q + road * 0.33; b.Deco(alongX ? V(m, 0.008, gut) : V(gut, 0.008, m), alongX ? V(a1 - a0, 0.016, 0.38) : V(0.38, 0.016, a1 - a0), "concreteWorn", T(0x8f8b82, false));
                for (double o = a0 + 5; o < a1 - 2; o += 14) { b.Deco(alongX ? V(o, 0.014, gut) : V(gut, 0.014, o), alongX ? V(0.86, 0.02, 0.36) : V(0.36, 0.02, 0.86), "flat", T(0x141616, false)); for (int k = 0; k < 7; k++) { double p = o - 0.36 + k * 0.12; b.Deco(alongX ? V(p, 0.03, gut) : V(gut, 0.03, p), alongX ? V(0.05, 0.024, 0.34) : V(0.34, 0.024, 0.05), "metalFlat", T(0x4a4e4d, false)); } }
            }
            foreach (int s in new[] { -1, 1 }) { run(false, s * 6, 4, 50, -s); run(false, s * 6, -50, -6, -s); run(true, 4, s < 0 ? -40 : 6, s < 0 ? -6 : 40, -1); run(true, -6, s < 0 ? -40 : 6, s < 0 ? -6 : 40, 1); }
        }

        private static void Slabs(LevelBuilder b)
        {
            int[] tone = { 0xc4beb0, 0xb2ac9f, 0xa09b90 };
            void area(double x0, double z0, double x1, double z1)
            {
                int nx = (int)Math.Round((x1 - x0) / 1.33), nz = (int)Math.Round((z1 - z0) / 1.33); double sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
                for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
                {
                    double x = x0 + (i + 0.5) * sx, z = z0 + (k + 0.5) * sz, g = H(x, z), y = Walk + 0.005; int c = tone[(int)(H(z, x) * 3) % 3];
                    if (g < 0.05)
                    {
                        // Placa arrancada: terra, cacos e mato.
                        b.Deco(V(x, Walk + 0.003, z), V(sx - 0.02, 0.006, sz - 0.02), "soil", T(0xffffff, false)); Rubble(b, x + 0.2, z - 0.2, Walk, 4, 0.3, "concrete"); if (g < 0.028) b.Prop("grass_tuft", x - 0.2, Walk, z + 0.15, g * 9000, 0.7);
                    }
                    else if (g < 0.13)
                    {
                        // Placa partida em duas.
                        double cut = 0.35 + H(x, z, 2) * 0.3; b.Deco(V(x - sx / 2 + sx * cut / 2, y, z), V(sx * cut - 0.03, 0.012, sz - 0.02), "concreteWorn", T(c, false)); b.Deco(V(x + sx / 2 - sx * (1 - cut) / 2, y + 0.006, z), V(sx * (1 - cut) - 0.04, 0.014, sz - 0.02), "concreteWorn", new SolidOpts { Tint = c, Rz = 0.012, Ry = 0.02, CastShadow = false });
                    }
                    else b.Deco(V(x, y, z), V(sx - 0.02, 0.012, sz - 0.02), "concreteWorn", T(c, false));
                }
            }
            foreach (int s in new[] { -1, 1 }) { double a = s < 0 ? -10 : 6.15, c = s < 0 ? -6.15 : 10; area(a, 4.15, c, 50); area(a, -50, c, -6.15); area(s < 0 ? -40 : 10, 4.15, s < 0 ? -10 : 40, 7); area(s < 0 ? -40 : 10, -9, s < 0 ? -10 : 40, -6.15); }
        }

        /// <summary>Faixa pintada já gasta, em pedaços.</summary>
        public static void Stripe(LevelBuilder b, double x, double z, double w, double d)
        {
            int[] ink = { 0xcfcabb, 0xb5b1a5, 0x98958c }; bool ax = w > d; double len = ax ? w : d; int n = 5; double s = len / n;
            for (int i = 0; i < n; i++)
            {
                double g = H(x + i * 0.37, z), o = -len / 2 + (i + 0.5) * s; if (g < 0.12) continue; double full = ax ? d : w, across = g < 0.35 ? full * 0.6 : full, off = g < 0.35 ? (H(z, i) - 0.5) * full * 0.35 : 0, l = g > 0.8 ? s : s * (0.7 + g * 0.3);
                b.Deco(ax ? V(x + o, 0.012, z + off) : V(x + off, 0.012, z + o), ax ? V(l, 0.02, across) : V(across, 0.02, l), "flat", T(ink[(int)(H(x, z, i) * 3) % 3], false));
            }
        }

        private static void Asphalt(LevelBuilder b)
        {
            // Remendos com a emenda de piche em volta.
            foreach (var (x, z, w, d, r) in new[] { (-3.2, 44.0, 2.2, 3.4, 0.03), (3.6, 34.6, 2.6, 1.8, -0.04), (-2.6, 24.0, 1.6, 5.2, 0.02), (3.1, 12.6, 3.0, 2.2, 0.06), (-3.4, 2.0, 2.8, 2.0, -0.05), (3.4, -2.4, 2.2, 2.6, 0.04), (-13, -1.4, 4.6, 1.6, 0.02), (-24, -3.6, 2.4, 2.4, -0.03), (15, 2.2, 3.4, 1.8, 0.03), (29, -3, 2.2, 3.4, 0.05), (3.3, -17, 1.8, 4.6, 0.02), (-3.6, -31, 2.4, 2.2, -0.05), (2.9, -40, 2.8, 2.6, 0.04), (-2.8, -46, 2.2, 3, 0.02), (4, 53, 4, 2, 0.02), (-16, 55, 3.4, 2.2, -0.03), (17, 54.6, 2.8, 2.4, 0.05) })
            {
                b.Deco(V(x, 0.004, z), V(w + 0.12, 0.008, d + 0.12), "rubber", new SolidOpts { Tint = 0x2a2b2c, Ry = r, CastShadow = false }); b.Deco(V(x, 0.007, z), V(w, 0.01, d), "asphalt", new SolidOpts { Tint = 0x8c8c8c, Ry = r, CastShadow = false });
            }
            // Rachaduras: linha quebrada que muda de rumo aos poucos.
            foreach (var (x0, z0, a0, n) in new[] { (-5.2, 48.0, 2.9, 14), (4.8, 40.0, 3.4, 12), (0.8, 31.0, 1.2, 9), (-1.2, 19.0, 3.0, 13), (5.0, 9.0, 4.2, 10), (-8.0, -0.6, 4.6, 15), (9.0, -4.6, 1.5, 14), (22.0, 0.4, 1.7, 12), (-30, -1.8, 1.4, 11), (-0.8, -9.8, 3.2, 12), (4.6, -21, 3.0, 13), (-4.8, -34, 3.3, 10), (1.2, -36, 2.6, 13), (10, 57, 1.4, 12), (-8, 52, 1.8, 13) })
            {
                double x = x0, z = z0, a = a0;
                for (int i = 0; i < n; i++) { double g = H(x0, z0, i), len = 0.35 + g * 0.45; a += (g - 0.5) * 1.3; double nx = x + Math.Sin(a) * len, nz = z + Math.Cos(a) * len; b.Deco(V((x + nx) / 2, 0.01, (z + nz) / 2), V(0.022 + 0.02 * H(z0, i), 0.012, len + 0.02), "flat", new SolidOpts { Tint = 0x232425, Ry = a, CastShadow = false }); x = nx; z = nz; }
            }
            foreach (var (x, z) in new[] { (-1.9, 37.0), (2.1, 17.5), (-2.4, -1.2), (12.5, -1.6), (-21, 1.2), (1.8, -14.6), (-1.6, -36.5), (2.4, 56) }) b.Prop("manhole", x, 0, z, x * 31);
        }

        private static void Rubble(LevelBuilder b, double x, double z, double y, int n, double r, string mat)
        {
            for (int i = 0; i < n; i++) { double g = H(x, z, i), a = i * 2.4, d = r * Math.Sqrt((i + 0.4) / n), s = 0.05 + g * 0.1; b.Deco(V(x + Math.Cos(a) * d, y + s * 0.3, z + Math.Sin(a) * d), V(s * 1.5, s * 0.7, s), mat, new SolidOpts { Tint = mat == "brick" ? 0xffffff : 0xb0aa9e, Ry = g * 6, CastShadow = s > 0.1 }); }
        }

        // ------------------------------------------------------------ Edifício Relógio por fora

        private static void ClockHouse(LevelBuilder b)
        {
            // Vãos por parede: (início, fim, base, topo), na coordenada do mundo.
            void wall(string f, double line, double a0, double a1, params (double A, double B, double Y0, double Y1)[] holes)
            {
                bool ax = f == "s" || f == "n"; double mid = (a0 + a1) / 2, len = a1 - a0; var l = new LocalBuilder(b, ax ? mid : line, 0, ax ? line : mid, f); double at(double v) => f == "s" || f == "w" ? v - mid : mid - v;
                void strip(double from, double to, double y0, double y1, double t, string mat, int c) { if (to - from > 0.01) l.Box(at((from + to) / 2), (y0 + y1) / 2, t / 2, to - from, y1 - y0, t, mat, c); }
                double p = a0 - 0.12; foreach (var h in holes) if (h.Y0 == 0) { strip(p, h.A - 0.16, 0, 0.92, 0.12, "stoneBlocks", 0xb4aea2); strip(p, h.A - 0.16, 0.92, 0.99, 0.16, "concrete", Stone); p = h.B + 0.16; }
                strip(p, a1 + 0.12, 0, 0.92, 0.12, "stoneBlocks", 0xb4aea2); strip(p, a1 + 0.12, 0.92, 0.99, 0.16, "concrete", Stone);
                strip(a0 - 0.1, a1 + 0.1, 3.5, 3.86, 0.1, "concrete", Stone); strip(a0 - 0.14, a1 + 0.14, 3.86, 3.94, 0.18, "concrete", Stone); strip(a0 - 0.1, a1 + 0.1, 6.8, 7.06, 0.12, "concrete", Stone); strip(a0 - 0.2, a1 + 0.2, 7.06, 7.25, 0.24, "concrete", Stone);
                foreach (double e in new[] { a0, a1 }) for (int q = 0; q < 11; q++) { double w = q % 2 == 0 ? 0.62 : 0.4, y = q < 5 ? 1.24 + q * 0.5 : 4.2 + (q - 5) * 0.5; strip(e == a0 ? a0 - 0.05 : a1 - w, e == a0 ? a0 + w : a1 + 0.05, y - 0.23, y + 0.23, 0.05, "concrete", Stone); }
                foreach (var h in holes)
                {
                    bool door = h.Y0 == 0; double y0 = door ? 0.14 : h.Y0; strip(h.A - 0.16, h.A, y0, h.Y1, 0.07, "concrete", Stone); strip(h.B, h.B + 0.16, y0, h.Y1, 0.07, "concrete", Stone); strip(h.A - 0.2, h.B + 0.2, h.Y1, h.Y1 + 0.2, 0.09, "concrete", Stone);
                    if (!door) { strip(h.A - 0.2, h.B + 0.2, h.Y0 - 0.09, h.Y0, 0.2, "concrete", Stone); l.Box(at((h.A + h.B) / 2), h.Y1 + 0.12, 0.08, 0.26, 0.32, 0.14, "concrete", Stone); continue; }
                    // Marquise de ferro com tirantes.
                    double c = at((h.A + h.B) / 2), w = h.B - h.A + 0.9; l.Box(c, h.Y1 + 0.26, 0.55, w, 0.07, 1.1, "sheet", 0x5a6462); l.Box(c, h.Y1 + 0.26, 1.1, w + 0.04, 0.14, 0.04, "metalFlat", Iron); foreach (int k in new[] { -1, 1 }) l.Box(c + k * (w / 2 - 0.1), h.Y1 + 0.52, 0.5, 0.025, 0.025, 1.14, "metalFlat", Iron, Tilt(f, 0.46));
                }
            }
            wall("w", 9.85, -30.15, -8.85, (-28, -25.4, 4.75, 6.35), (-27, -24, 1.04, 2.74), (-23.5, -20.9, 4.75, 6.35), (-22, -20, 0, 2.74), (-19, -16.4, 4.75, 6.35), (-18, -15, 1.04, 2.74), (-14.5, -11.9, 4.75, 6.35), (-13, -10, 1.04, 2.74));
            wall("s", -8.85, 9.85, 26.15, (12, 15, 1.04, 2.74), (12, 15, 4.75, 6.35), (17, 19, 0, 2.74), (18, 21, 4.75, 6.35), (21, 24, 1.04, 2.74)); wall("e", 26.15, -30.15, -8.85, (-21, -19, 0, 2.74)); wall("n", -30.15, 9.85, 26.15, (21, 23, 0, 2.74));
            var w = new LocalBuilder(b, 9.85, 0, -21, "w"); Sign(w, "w", "EDIFÍCIO RELÓGIO", 0, 3.68, 0.14, 0.26, 0x2a3f58); var s = new LocalBuilder(b, 18, 0, -8.85, "s"); Sign(s, "s", "EDIFÍCIO RELÓGIO", 0, 3.68, 0.14, 0.26, 0x2a3f58);
            // Fundos: janelas fechadas com veneziana, aparelhos de ar e tubo de queda.
            foreach (var (f, x, z) in new[] { ("e", 26.15, -12.5), ("e", 26.15, -16.5), ("e", 26.15, -24.5), ("n", 13.5, -30.15), ("n", 18, -30.15) })
            {
                var l = new LocalBuilder(b, x, 0, z, f); l.Box(0, 5.5, 0.03, 1.5, 1.7, 0.06, "concrete", Stone); foreach (int k in new[] { -1, 1 }) { l.Box(k * 0.33, 5.5, 0.07, 0.62, 1.5, 0.04, "wood", 0x4f5f52); for (int i = 0; i < 9; i++) l.Box(k * 0.33, 4.9 + i * 0.15, 0.095, 0.5, 0.05, 0.02, "wood", 0x46554a); } l.Box(0, 4.6, 0.1, 1.7, 0.09, 0.2, "concrete", Stone);
            }
            foreach (var (f, x, z) in new[] { ("e", 26.15, -14.5), ("e", 26.15, -26.6), ("n", 15.7, -30.15) }) new LocalBuilder(b, x, 0, z, f).Prop("aircon_rusted", 0, 4.5, 0.26, 0, 0.9);
            foreach (var (f, x, z) in new[] { ("w", 9.85, -23), ("e", 26.15, -22.6), ("s", 16, -8.85), ("n", 20, -30.15) }) { var l = new LocalBuilder(b, x, 0, z, f); l.Box(0, 3.5, 0.17, 0.11, 6.6, 0.11, "metalFlat", 0x5a5f5e); for (double y = 0.8; y < 7; y += 1.9) l.Box(0, y, 0.15, 0.17, 0.06, 0.17, "metalFlat", 0x3f4443); }
        }

        // ------------------------------------------------------------ ônibus

        /// <summary>Ônibus urbano abandonado. A caixa invisível é a cobertura de sempre: 9,5 × 2,7 × 2,5 m; a frente aponta para +X antes do giro.</summary>
        public static void Bus(LevelBuilder b, double cx, double cz, double ry)
        {
            const int paint = 0xb0782e, cream = 0xd9d0b8, dark = 0x1b1d1e; double cos = Math.Cos(ry), sin = Math.Sin(ry); b.Box(V(cx, 1.75, cz), V(9.5, 2.7, 2.5), "paintedSteel", new SolidOpts { Ry = ry, Visible = false });
            Vec3 at(double x, double y, double z) => V(cx + x * cos + z * sin, y, cz - x * sin + z * cos);
            void box(double x, double y, double z, double sx, double sy, double sz, string mat, int c, double rz = 0) => b.Deco(at(x, y, z), V(sx, sy, sz), mat, new SolidOpts { Tint = c, Ry = ry, Rz = rz });
            void disc(double x, double y, double z, double dia, double len, string mat, int c, bool side = true) => b.Cyl(at(x, y, z), dia, len, mat, new SolidOpts { Collider = SolidCollider.None, Tint = c, Ry = ry, Rx = side ? Math.PI / 2 : 0, Rz = side ? 0 : Math.PI / 2 });
            // Chassi, saia, friso, faixa clara, testeira e teto.
            box(0, 0.42, 0, 8.6, 0.3, 2.0, "flat", dark); box(0, 1.08, 0, 9.46, 1.0, 2.46, "paintedSteel", paint); box(0, 1.66, 0, 9.48, 0.2, 2.48, "paintedSteel", cream); box(0, 0.98, 0, 9.5, 0.05, 2.5, "metalFlat", 0x8f9391); box(0, 2.74, 0, 9.46, 0.36, 2.46, "paintedSteel", paint); box(0, 2.98, 0, 9.3, 0.14, 2.28, "paintedSteel", cream); box(0, 3.07, 0, 9.0, 0.06, 1.9, "paintedSteel", cream);
            foreach (double x in new[] { -2.6, 0.4, 3.0 }) box(x, 3.11, 0, 0.7, 0.07, 0.7, "metalFlat", 0x7c817f);
            // Janelas: vidro recuado, colunas, caixilho; algumas com cortina ou tábua no lugar do vidro.
            box(0, 2.16, 0, 9.3, 0.82, 2.34, "windowDark", 0xffffff); for (int i = 0; i <= 8; i++) foreach (int s in new[] { -1, 1 }) box(-4.67 + i * 1.1675, 2.16, s * 1.19, 0.13, 0.82, 0.09, "paintedSteel", paint);
            for (int i = 0; i < 8; i++) foreach (int s in new[] { -1, 1 })
            {
                double x = -4.086 + i * 1.1675, g = H(i, s, 11); if (s > 0 && (i == 3 || i == 7)) continue;
                box(x, 2.33, s * 1.185, 1.04, 0.035, 0.05, "metalFlat", 0x9a9e9c); box(x, 1.785, s * 1.2, 1.04, 0.04, 0.07, "metalFlat", 0x9a9e9c); box(x, 2.54, s * 1.2, 1.04, 0.03, 0.07, "metalFlat", 0x9a9e9c); box(x, 2.06, s * 1.185, 0.03, 0.5, 0.05, "metalFlat", 0x9a9e9c);
                if (g < 0.18) foreach (int k in new[] { 0, 1, 2 }) box(x, 1.92 + k * 0.25, s * 1.225, 1.2, 0.2, 0.03, "wood", 0xa88a62, (g - 0.09) * 0.6); else if (g < 0.42) box(x - 0.26, 2.15, s * 1.176, 0.44, 0.7, 0.012, "flat", 0x8c8672);
            }
            // Duas portas de folha dupla no lado da calçada.
            foreach (double x in new[] { 4.086, -0.584 })
            {
                box(x, 1.5, 1.225, 1.08, 2.0, 0.05, "flat", dark); box(x, 0.44, 1.2, 1.1, 0.06, 0.14, "metalFlat", 0x5a5e5d);
                foreach (int k in new[] { -1, 1 }) { double o = x + k * 0.26; box(o, 1.5, 1.25, 0.49, 1.94, 0.03, "paintedSteel", cream); foreach (double y in new[] { 1.02, 1.98 }) box(o, y, 1.268, 0.36, 0.8, 0.01, "windowDark", 0xffffff); box(x + k * 0.03, 1.5, 1.27, 0.035, 1.9, 0.02, "rubber", 0x2a2c2d); }
            }
            // Rodas: vão da caixa, pneu, aro e cubo; a dianteira esquerda está murcha.
            foreach (double x in new[] { 2.75, -2.75 }) foreach (int s in new[] { -1, 1 })
            {
                double y = x > 0 && s < 0 ? 0.42 : 0.48; disc(x, 0.62, s * 1.17, 1.2, 0.17, "flat", 0x0f1011); disc(x, y, s * 1.12, 0.96, 0.29, "rubber", 0x3a3b3c); disc(x, y, s * 1.2, 0.56, 0.15, "metalFlat", 0x8a8d8a); disc(x, y, s * 1.215, 0.4, 0.14, "metalFlat", 0x3c4040); disc(x, y, s * 1.23, 0.17, 0.16, "metalFlat", 0x8a8d8a);
                for (int k = 0; k < 6; k++) { double a = k * Math.PI / 3; box(x + Math.Cos(a) * 0.23, y + Math.Sin(a) * 0.23, s * 1.28, 0.04, 0.04, 0.03, "metalFlat", 0x55524a); }
            }
            // Frente: para-brisa em duas folhas, letreiro, grade, faróis, setas, para-choque, placa, limpadores e espelhos.
            foreach (int s in new[] { -1, 1 })
            {
                box(4.735, 2.06, s * 0.56, 0.05, 0.98, 1.06, "windowDark", 0xffffff); box(4.77, 1.72, s * 0.5, 0.02, 0.025, 0.7, "rubber", 0x2a2c2d); disc(4.74, 0.98, s * 0.92, 0.27, 0.07, "metalFlat", 0x9a9e9c, false); disc(4.755, 0.98, s * 0.92, 0.21, 0.08, "flat", 0xe6e2d0, false); box(4.745, 1.2, s * 0.96, 0.04, 0.08, 0.2, "flat", 0xc87a26);
                box(4.85, 2.5, s * 1.16, 0.26, 0.03, 0.03, "metalFlat", 0x2c3031); box(4.95, 2.28, s * 1.18, 0.07, 0.42, 0.2, "rubber", 0x2a2c2d); box(-4.745, 1.05, s * 1.02, 0.04, 0.34, 0.16, "flat", 0x8a2a1c); box(-4.75, 1.3, s * 1.02, 0.04, 0.12, 0.16, "flat", 0xc87a26);
            }
            box(4.75, 2.06, 0, 0.05, 1.0, 0.06, "paintedSteel", paint); box(4.745, 2.74, 0, 0.04, 0.24, 1.7, "flat", dark); foreach (var (z, w) in new[] { (-0.56, 0.08), (-0.34, 0.2), (-0.1, 0.12), (0.12, 0.2), (0.36, 0.14), (0.58, 0.1) }) box(4.768, 2.74, z, 0.006, 0.13, w, "flat", 0xc8963a);
            for (int k = 0; k < 5; k++) box(4.745, 0.84 + k * 0.08, 0, 0.03, 0.035, 1.2, "metalFlat", 0x3c4040); box(4.8, 0.55, 0, 0.16, 0.26, 2.44, "metalFlat", 0x777b79); box(4.885, 0.55, 0, 0.012, 0.13, 0.42, "flat", 0xc9c6b8);
            // Traseira: vigia, tampa do motor com aletas e para-choque.
            box(-4.735, 2.1, 0, 0.04, 0.72, 1.7, "windowDark", 0xffffff); for (int k = 0; k < 6; k++) box(-4.745, 0.86 + k * 0.09, 0, 0.03, 0.04, 1.5, "metalFlat", 0x3c4040); box(-4.79, 0.52, 0, 0.14, 0.22, 2.4, "metalFlat", 0x777b79);
            // Ferrugem na barra da saia, embaixo das janelas e no teto.
            for (int i = 0; i < 26; i++)
            {
                double g = H(i, 3, 7), q = H(i, 5, 2), x = -4.4 + i % 13 * 0.73; int s = i < 13 ? -1 : 1; if (Math.Abs(Math.Abs(x) - 2.75) < 0.8 || s > 0 && (Math.Abs(x - 4.09) < 0.8 || Math.Abs(x + 0.58) < 0.8)) continue;
                double w = 0.25 + g * 0.5, h = 0.06 + q * 0.2; box(x, 0.59 + h / 2, s * 1.231, w, h, 0.006, "rust", 0xffffff); if (g > 0.45) box(x + 0.1, 1.5 - q * 0.14, s * 1.232, 0.05 + q * 0.06, 0.16 + q * 0.24, 0.006, "rust", 0xffffff);
            }
            foreach (var (x, z, w, d) in new[] { (-3.6, 0.4, 0.9, 0.7), (1.7, -0.5, 1.2, 0.5), (4.0, 0.3, 0.5, 0.9) }) box(x, 3.102, z, w, 0.006, d, "rust", 0xffffff);
        }

        // ------------------------------------------------------------ fios e cantos

        /// <summary>Fio com barriga, ao longo de X ou de Z.</summary>
        private static void Cable(LevelBuilder b, Vec3 p, Vec3 q, double sag)
        {
            bool ax = Math.Abs(q.X - p.X) > Math.Abs(q.Z - p.Z); const int n = 7; Vec3 at(double t) => V(p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t - sag * 4 * t * (1 - t), p.Z + (q.Z - p.Z) * t);
            for (int i = 0; i < n; i++) { Vec3 u = at(i / (double)n), v = at((i + 1) / (double)n); double run = ax ? v.X - u.X : v.Z - u.Z, up = v.Y - u.Y, len = Math.Sqrt(run * run + up * up) + 0.02, a = Math.Atan(up / run); b.Deco(V((u.X + v.X) / 2, (u.Y + v.Y) / 2, (u.Z + v.Z) / 2), ax ? V(len, 0.024, 0.024) : V(0.024, 0.024, len), "flat", new SolidOpts { Tint = 0x17191a, Rz = ax ? a : 0, Rx = ax ? 0 : -a, CastShadow = false }); }
        }

        private static void Wires(LevelBuilder b)
        {
            foreach (double z in new[] { 46.6, 22.6, -10.4, -31.4 })
            {
                foreach (double o in new[] { -0.9, -0.3, 0.3, 0.9 }) b.Cyl(V(-9.2 + o, 7.52, z), 0.07, 0.14, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x7a3f2c }); b.Deco(V(-9.2, 6.7, z), V(1.3, 0.1, 0.1), "wood"); b.Deco(V(-9.2, 0.3, z), V(0.27, 0.34, 0.27), "concrete", T(Stone));
                Cable(b, V(-8.3, 7.5, z), V(9.9, 6.9, z), 0.7);
            }
            foreach (double z in new[] { 22.6, -31.4 }) { b.Cyl(V(-8.82, 6.05, z), 0.44, 0.8, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = 0x7f8a88 }); foreach (int k in new[] { -1, 1 }) b.Cyl(V(-8.82 + k * 0.12, 6.52, z), 0.06, 0.16, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x7a3f2c }); b.Deco(V(-9.06, 6.05, z), V(0.2, 0.1, 0.3), "metalFlat", T(Iron)); }
            foreach (var (z0, z1) in new[] { (46.6, 22.6), (22.6, -10.4), (-10.4, -31.4) }) { Cable(b, V(-9.5, 6.72, z0), V(-9.5, 6.72, z1), 0.55); Cable(b, V(-8.8, 6.72, z0), V(-8.8, 6.72, z1), 0.7); }
        }

        /// <summary>Entulho, sacos e mato no pé das paredes, sempre fora da passagem.</summary>
        private static void Corners(LevelBuilder b)
        {
            foreach (var (x, z, y, brick) in new[] { (-9.6, 33.0, Walk, true), (9.6, 34.6, Walk, true), (-9.6, 18.6, Walk, false), (9.6, 20.6, Walk, true), (-9.6, -26.4, Walk, true), (9.6, -32.2, Walk, true), (-19.6, 31.6, 0.03, true), (-27.6, 16.4, 0.03, false), (26.6, -11.6, 0.03, true), (31.6, -25.8, 0.03, false), (-23.4, -49.6, 0.05, true), (15.2, -55.4, 0.05, false) }) { Rubble(b, x, z, y, 12, 0.5, brick ? "brick" : "concrete"); Rubble(b, x, z, y + 0.07, 5, 0.22, brick ? "brick" : "concrete"); }
            foreach (var (x, z, y, r) in new[] { (-9.62, 33.6, Walk, 10.0), (9.55, 37.6, Walk, 60), (9.62, 35.4, Walk, 200), (-27.4, 14.6, 0.03, 20) }) b.Prop("trashbag", x, y, z, r);
            // Mato nas juntas da parede com a calçada e na sarjeta.
            for (int i = 0; i < 34; i++) { double z = -48 + i * 2.9, g = H(z, 4); int s = i % 2 == 0 ? -1 : 1; if (z > -6.5 && z < 7.5 || z > 50 || s > 0 && z < -8 && z > -31 && (z > -23 && z < -19)) continue; bool wall = g < 0.6; b.Prop(g < 0.12 ? "fern" : g < 0.24 ? "shrub_low" : "grass_tuft", wall ? s * 9.78 : s * 5.72, wall ? Walk : 0.01, z, g * 360, g < 0.12 ? 0.45 : 0.45 + g * 0.5); }
            foreach (var (x, z, y) in new[] { (-27.7, 9.0, 0.03), (-27.6, 18.2, 0.03), (-27.7, 24.4, 0.03), (-20.3, 8.4, 0.03), (-20.2, 15.8, 0.03), (-22.3, 27.0, 0.03), (31.7, -12.2, 0.03), (31.7, -19.0, 0.03), (26.4, -24.6, 0.03), (26.4, -31.8, 0.03), (-25.6, -52.0, 0.05), (27.6, -52.4, 0.05), (-37.7, 60, 0.1), (-37.7, 74, 0.1), (-37.7, 92, 0.1), (37.7, 66, 0.1), (37.7, 88, 0.1), (-20, 106.1, 0.1), (22, 106.1, 0.1) }) { double g = H(x, z); b.Prop(g < 0.3 ? "fern" : g < 0.55 ? "shrub_low" : "grass_tuft", x, y, z, g * 360, 0.6 + g * 0.4); }
        }
    }
}
