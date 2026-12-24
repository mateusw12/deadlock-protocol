using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Kit;
using static Deadlock.Core.Clutter;

namespace Deadlock.Core
{
    /// <summary>
    /// Interior do Edifício Relógio, na Avenida: saguão, expedição, redação, sala do rádio e copa.
    /// Sem sorteio aqui: um número tirado da sequência mudaria o resto da fase.
    /// Sobre móvel que quebra ou se mexe só vai objeto solto; enfeite fixo ficaria no ar.
    /// </summary>
    public static class CityRooms
    {
        private const double G = 0.14, U = 3.85, H = Math.PI / 2;
        private const int Oak = 0x9a6a42, Dark = 0x2a2e30, Steel = 0x8d9395, Paper = 0xe6e2d4, Green = 0x3f5a50;
        private static readonly SolidOpts Lit = new SolidOpts { Unlit = true, CastShadow = false };

        public static void Furnish(LevelBuilder b)
        {
            int first = b.Solids.Count; Walls(b); Floors(b); Ceilings(b); Frame(b); Sun(b); Lobby(b); Dispatch(b); Newsroom(b); RadioRoom(b); Pantry(b); Quiet(b, first);
        }

        /// <summary>Miudeza não projeta sombra: puxador, livro e letra custavam uma passada de sombra cada, sem diferença à vista.</summary>
        internal static void Quiet(LevelBuilder b, int first)
        {
            for (int i = first; i < b.Solids.Count; i++)
            {
                Solid s = b.Solids[i]; if (s.Collider != SolidCollider.None) continue; double x = s.S.X, y = s.S.Y, z = s.S.Z, thin = Math.Min(x, Math.Min(y, z)), wide = Math.Max(x, Math.Max(y, z));
                if (thin < 0.022 || x * y * z / thin < 0.06 || wide < 0.45) s.CastShadow = false;
            }
        }

        // ------------------------------------------------------------ peças

        private static void Flat(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double t, string mat, int tint) =>
            b.Deco(V((x0 + x1) / 2, y + t / 2, (z0 + z1) / 2), V(x1 - x0, t, z1 - z0), mat, new SolidOpts { Tint = tint, CastShadow = false });

        /// <summary>Mesa de escritório com cadeira. Quem senta fica do lado -z, antes de girar `deg`.</summary>
        private static void Desk(LevelBuilder b, double x, double y, double z, double deg, string screen, bool lamp = false, bool chair = true)
        {
            double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            Vec3 at(double w, double h, double d) => V(x + w * c + d * s, y + h, z - w * s + d * c);
            void prop(string id, double w, double h, double d, double r, double k = 1) { var p = at(w, h, d); b.Prop(id, p.X, p.Y, p.Z, deg + r, k); }
            void deco(double w, double h, double d, double sw, double sh, double sd, string mat, int tint, double turn = 0) => b.Deco(at(w, h, d), V(sw, sh, sd), mat, new SolidOpts { Tint = tint, Ry = a + turn });
            prop("metal_office_desk", 0, 0, 0, 0); prop(screen, 0.05, 0.79, 0.05, screen == "television_02" ? 0 : 6);
            if (chair) prop("cafe_chair", 0.05, 0, -0.82, 8);
            deco(-0.55, 0.8, -0.08, 0.22, 0.02, 0.3, "flat", Paper, 0.2); deco(-0.52, 0.82, -0.05, 0.22, 0.02, 0.3, "flat", 0xcfc8b4, -0.1); deco(0.62, 0.81, -0.1, 0.2, 0.04, 0.27, "flat", 0x6b2f26, 0.3);
            if (!lamp) return;
            deco(0.78, 0.8, 0.26, 0.16, 0.02, 0.16, "metalFlat", Dark); deco(0.78, 1.0, 0.28, 0.025, 0.4, 0.025, "metalFlat", Dark); deco(0.7, 1.2, 0.2, 0.22, 0.07, 0.13, "paintedSteel", Green);
            b.Deco(at(0.7, 1.16, 0.2), V(0.18, 0.012, 0.09), "glowWarm", new SolidOpts { Ry = a }.With(Lit)); b.Light(at(0.66, 1.1, 0.12), 0xffd29a, 7, new LightOpts { Range = 4.5 });
        }

        /// <summary>Estante aberta: cada tábua sustenta de verdade o que está nela.</summary>
        private static void Shelving(LevelBuilder b, double x, double y, double z, string face, double w, double depth, params double[] boards)
        {
            var l = new LocalBuilder(b, x, y, z, face); double top = boards[boards.Length - 1] + 0.3;
            foreach (int k in new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) l.Box(k * (w / 2 - 0.025), top / 2, d * (depth / 2 - 0.025), 0.05, top, 0.05, "paintedSteel", 0x4d5f68);
            foreach (double h in boards) { Vec3 p = l.At(0, h - 0.02, 0), s = l.Size(w, 0.04, depth); b.Box(p, s, "metalFlat", new SolidOpts { Tint = Steel }); }
            // Corpo e bot não passam entre as tábuas; a bala passa.
            l.Solid(0, 0, w, top, depth, SolidCollider.Clip);
        }

        private static void Extinguisher(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Box(0, 1.72, 0.012, 0.28, 0.28, 0.015, "flat", 0xb02a1c); l.Cyl(0, 1.0, 0.11, 0.16, 0.5, "h", "paintedSteel", 0xb8281a); l.Cyl(0, 1.29, 0.11, 0.07, 0.09, "h", "metalFlat", 0x202222); l.Box(0, 1.0, 0.02, 0.06, 0.1, 0.05, "metalFlat", Steel);
        }

        /// <summary>Mural com avisos.</summary>
        private static void Board(LevelBuilder b, double x, double y, double z, string face, double w = 1.3)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Box(0, 1.62, 0.02, w, 0.9, 0.04, "wood", 0x7a5636); l.Box(0, 1.62, 0.045, w - 0.1, 0.8, 0.01, "canvas", 0xb08a5a);
            int[] ink = { Paper, 0xd8c98a, 0x9fb8c0, Paper, 0xc88a70, Paper };
            for (int i = 0; i < 6; i++) l.Box(((i % 3) - 1) * (w * 0.29) + (i % 2) * 0.03, 1.8 - i / 3 * 0.38 + (i % 2) * 0.04, 0.054, 0.21, 0.28, 0.004, "flat", ink[i]);
        }

        private static void WallClock(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Cyl(0, 0, 0.03, 0.62, 0.06, "d", "metalFlat", 0x4a4238); l.Cyl(0, 0, 0.065, 0.54, 0.012, "d", "flat", 0xe8e4d4);
            for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; l.Box(Math.Sin(a) * 0.23, Math.Cos(a) * 0.23, 0.074, 0.025, i % 3 == 0 ? 0.045 : 0.025, 0.004, "flat", 0x1c1f20); }
            // 11h05, a hora da fase.
            void hand(double a, double len, double w, double d) => l.Box(Math.Sin(a) * len / 2, Math.Cos(a) * len / 2, d, w, len, 0.004, "flat", 0x1c1f20, new SolidOpts { Rz = face == "s" ? -a : a });
            hand(11.08 / 12 * Math.PI * 2, 0.14, 0.03, 0.077); hand(Math.PI / 6, 0.22, 0.02, 0.081); l.Cyl(0, 0, 0.084, 0.04, 0.01, "d", "metalFlat", 0x8a2a1c);
        }

        /// <summary>Quadro com moldura; as cores são as faixas da pintura, de cima para baixo.</summary>
        private static void Picture(LevelBuilder b, double x, double y, double z, string face, double w, double h, params int[] ink)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Box(0, 0, 0.03, w, h, 0.04, "wood", 0x4a3424); l.Box(0, 0, 0.052, w - 0.08, h - 0.08, 0.006, "flat", Paper); double s = (h - 0.2) / ink.Length;
            for (int i = 0; i < ink.Length; i++) l.Box(0, (h - 0.2) / 2 - s * (i + 0.5), 0.057, w - 0.2, s, 0.004, "flat", ink[i]);
        }

        /// <summary>Estante cheia de livros e pastas, encostada na parede.</summary>
        private static void Bookcase(LevelBuilder b, double x, double y, double z, string face, double w, double h = 2.1)
        {
            var l = new LocalBuilder(b, x, y, z, face); int[] ink = { 0x6b2f26, 0x31485a, 0x8a7a4c, 0x3f5a50, 0xb8ac90, 0x2a2e30, 0x7a4a2c }; int rows = (int)(h / 0.4), k = (int)(Math.Abs(x * 7 + z * 13));
            foreach (int s in new[] { -1, 1 }) l.Box(s * (w / 2 - 0.02), h / 2, 0, 0.04, h, 0.32, "wood", 0x6a4a32); l.Box(0, h / 2, -0.15, w, h, 0.02, "wood", 0x4a3424);
            for (int r = 0; r <= rows; r++)
            {
                double f = 0.06 + r * (h - 0.1) / rows; l.Box(0, f, 0, w - 0.06, 0.035, 0.31, "wood", 0x6a4a32); if (r == rows) break;
                double at = -w / 2 + 0.06; for (int i = 0; at < w / 2 - 0.1; i++) { k = (k * 31 + 17) % 1009; double bw = 0.035 + k % 5 * 0.012, bh = 0.2 + k % 7 * 0.014; if (k % 9 == 0) { at += 0.09; continue; } l.Box(at + bw / 2, f + 0.02 + bh / 2, 0.01 + k % 3 * 0.012, bw - 0.004, bh, 0.22, "flat", ink[k % ink.Length]); at += bw; }
            }
            l.Solid(0, 0, w, h, 0.32);
        }

        /// <summary>Ilha de gaveteiros: a mesma altura e largura do caixote que cobria ali.</summary>
        private static void Drawers(LevelBuilder b, double x, double y, double z, double s, int tint)
        {
            b.Box(V(x, y + s / 2, z), V(s * 0.96, s, s * 0.96), "paintedSteel", new SolidOpts { Tint = tint }); b.Deco(V(x, y + s + 0.012, z), V(s, 0.024, s), "wood", new SolidOpts { Tint = Oak });
            foreach (string f in new[] { "s", "n" })
            {
                var l = new LocalBuilder(b, x, y, z, f);
                foreach (int c in new[] { -1, 1 }) for (int r = 0; r < 3; r++) { double h = 0.08 + (r + 0.5) * (s - 0.12) / 3; l.Box(c * s * 0.235, h, s * 0.485, s * 0.45, (s - 0.12) / 3 - 0.03, 0.02, "paintedSteel", tint); l.Box(c * s * 0.235, h + 0.05, s * 0.5, 0.14, 0.025, 0.025, "metalFlat", Steel); l.Box(c * s * 0.235, h - 0.03, s * 0.497, 0.1, 0.05, 0.006, "flat", Paper); }
            }
            b.Deco(V(x - 0.2, y + s + 0.05, z + 0.1), V(0.24, 0.05, 0.32), "flat", new SolidOpts { Tint = 0x31485a, Ry = 0.3 }); b.Deco(V(x - 0.19, y + s + 0.09, z + 0.11), V(0.22, 0.03, 0.3), "flat", new SolidOpts { Tint = 0x6b2f26, Ry = 0.1 }); b.Deco(V(x + 0.22, y + s + 0.03, z - 0.1), V(0.21, 0.012, 0.3), "flat", new SolidOpts { Tint = Paper, Ry = -0.4 });
        }

        /// <summary>Folhas espalhadas pelo chão.</summary>
        private static void Papers(LevelBuilder b, double x, double z, double y, int n, double r)
        {
            for (int i = 0; i < n; i++) { double a = i * 2.4, d = r * Math.Sqrt((i + 0.5) / n); b.Deco(V(x + Math.Cos(a) * d, y + 0.022 + i % 3 * 0.001, z + Math.Sin(a) * d), V(0.21, 0.004, 0.297), "canvas", new SolidOpts { Tint = i % 4 == 0 ? 0xcfc6a8 : Paper, Ry = i * 1.7, CastShadow = false }); }
        }

        // ------------------------------------------------------------ paredes

        private readonly struct Hole { public readonly double A, B, Y0, Y1; public Hole(double a, double b, double y0, double y1) { A = a; B = b; Y0 = y0; Y1 = y1; } }
        private static Hole Win(double a, double b, double y1 = 2.6) => new Hole(a, b, 0.9, y1);
        private static Hole Way(double a, double b, double y1 = 2.6) => new Hole(a, b, 0, y1);

        /// <summary>Acabamento da parede: barrado até `low`, reboco acima, rodapé, faixa, roda-teto, batente e peitoril em volta dos vãos. Fica 1,5 cm à frente dela e não muda a colisão.</summary>
        private static void Lining(LevelBuilder b, string face, double line, double a0, double a1, double y, double h, double low, string lowMat, int lowTint, string mat, int tint, string shade, params Hole[] holes)
        {
            bool ax = face == "n" || face == "s"; int dir = face == "s" || face == "e" ? 1 : -1; const int trim = 0x6b4a30;
            void Put(double from, double to, double y0, double y1, double back, double t, string m, int c) { if (to - from < 0.005 || y1 - y0 < 0.005) return; double q = line + dir * (back + t / 2), o = (from + to) / 2; b.Deco(ax ? V(o, y + (y0 + y1) / 2, q) : V(q, y + (y0 + y1) / 2, o), ax ? V(to - from, y1 - y0, t) : V(t, y1 - y0, to - from), m, new SolidOpts { Tint = c, CastShadow = false }); }
            void Piece(double from, double to, double y0, double y1)
            {
                if (mat != null) { Put(from, to, y0, Math.Min(y1, low), 0, 0.015, lowMat, lowTint); Put(from, to, Math.Max(y0, low), y1, 0, 0.015, mat, tint); if (low > 0 && y0 < low && y1 > low + 0.05) Put(from, to, low - 0.03, low + 0.03, 0, 0.035, "wood", trim); }
                if (y0 == 0) Put(from, to, 0, 0.12, 0, 0.03, "wood", trim); if (y1 == h) Put(from, to, h - 0.09, h, 0, 0.05, "flat", 0xbdb8a8);
            }
            double at = a0; Array.Sort(holes, (p, q) => p.A.CompareTo(q.A));
            foreach (var o in holes)
            {
                Piece(at, o.A, 0, h); Piece(o.A, o.B, 0, o.Y0); Piece(o.A, o.B, o.Y1, h); at = o.B; bool door = o.Y0 == 0; double w = door ? 0.11 : 0.08;
                Put(o.A - w, o.A, door ? 0 : o.Y0, o.Y1 + w, 0, 0.045, "wood", trim); Put(o.B, o.B + w, door ? 0 : o.Y0, o.Y1 + w, 0, 0.045, "wood", trim); Put(o.A, o.B, o.Y1, o.Y1 + w, 0, 0.045, "wood", trim);
                if (door) { Put(o.B + 0.26, o.B + 0.34, 1.14, 1.26, 0.015, 0.02, "flat", 0xe2dfd2); Put(o.B + 0.29, o.B + 0.31, 1.26, h, 0.015, 0.02, "metalFlat", 0x9a9ea0); continue; }
                Put(o.A - 0.14, o.B + 0.14, o.Y0 - 0.05, o.Y0, 0, 0.17, "wood", trim); Put(o.A - 0.1, o.B + 0.1, o.Y0 - 0.12, o.Y0 - 0.05, 0, 0.04, "wood", trim);
                if (shade == "blind") { Put(o.A - 0.04, o.B + 0.04, o.Y1 - 0.02, o.Y1 + 0.08, 0.045, 0.09, "metalFlat", 0xc9c5b8); for (int i = 0; i < 6; i++) Put(o.A, o.B, o.Y1 - 0.045 - i * 0.042, o.Y1 - 0.03 - i * 0.042, 0.05, 0.06, "flat", 0xb9b19a); Put(o.A, o.B, o.Y1 - 0.3, o.Y1 - 0.275, 0.05, 0.06, "metalFlat", 0xa9a18a); }
                else if (shade != null)
                {
                    int cloth = shade == "red" ? 0x8a3a30 : 0x5a6a50; Put(o.A - 0.5, o.B + 0.5, o.Y1 + 0.14, o.Y1 + 0.17, 0.08, 0.03, "metalFlat", 0x5a4a34);
                    foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { double c = (s < 0 ? o.A - 0.4 : o.B + 0.04) + i * 0.06; Put(c, c + 0.06, o.Y0 - 0.35, o.Y1 + 0.14, i % 2 * 0.03 + 0.05, 0.05, "canvas", cloth); }
                }
            }
            Piece(at, a1, 0, h);
        }

        private static void Walls(LevelBuilder b)
        {
            const double hg = 3.43, hu = 3.36; const string P = "plasterClean";
            // Saguão: barrado de madeira e reboco creme; a parede do balcão fica em tijolo, com rodapé e batentes.
            Lining(b, "e", 10.15, -19.92, -9.15, G, hg, 0, null, 0, null, 0, "red", Win(-18, -15), Win(-13, -10));
            Lining(b, "n", -9.15, 10.15, 25.85, G, hg, 0.86, "wood", Oak, P, 0xe2d6bc, "red", Win(12, 15), Way(17, 19), Win(21, 24));
            Lining(b, "w", 25.85, -21.1, -9.15, G, hg, 0.86, "wood", Oak, P, 0xe2d6bc, null, Way(-21, -19));
            Lining(b, "s", -19.925, 10.15, 18.5, G, hg, 0.86, "wood", Oak, P, 0xe2d6bc, null, Way(14.2, 15.8, 2.3));
            // Expedição: tinta verde até 1,2 m.
            Lining(b, "n", -20.075, 10.15, 18.5, G, hg, 1.2, P, 0x6f8c7a, P, 0xd2d4c4, null, Way(14.2, 15.8, 2.3));
            Lining(b, "e", 10.15, -29.85, -20.08, G, hg, 1.2, P, 0x6f8c7a, P, 0xd2d4c4, "blind", Win(-27, -24), Way(-22, -20.08)); Lining(b, "s", -29.85, 10.15, 25.85, G, hg, 1.2, P, 0x6f8c7a, P, 0xd2d4c4, null, Way(21, 23)); Lining(b, "w", 25.85, -29.85, -21.12, G, hg, 1.2, P, 0x6f8c7a, P, 0xd2d4c4, null);
            // Redação: tinta azul até o peitoril; o fundo da escada fica em tijolo.
            Lining(b, "e", 10.15, -20.88, -9.15, U, hu, 0.86, P, 0x6a8696, P, 0xe0dccf, "blind", Win(-19, -16.4, 2.5), Win(-14.5, -11.9, 2.5)); Lining(b, "n", -9.15, 10.15, 25.85, U, hu, 0.86, P, 0x6a8696, P, 0xe0dccf, "blind", Win(12, 15, 2.5), Win(18, 21, 2.5)); Lining(b, "w", 25.85, -20.2, -9.15, U, hu, 0, null, 0, null, 0, null);
            // Sala do rádio: verde-oliva.
            Lining(b, "e", 10.15, -29.85, -20.88, U, hu, 1.2, P, 0x5f6f54, P, 0xc9c6a8, "green", Win(-28, -25.4, 2.5), Win(-23.5, -20.9, 2.5)); Lining(b, "s", -29.85, 10.15, 16.42, U, hu, 1.2, P, 0x5f6f54, P, 0xc9c6a8, null); Lining(b, "w", 16.425, -29.8, -21, U, hu, 1.2, P, 0x5f6f54, P, 0xc9c6a8, null, Way(-24.3, -22.8, 2.3));
            // Copa: azulejo até 1,35 m.
            Lining(b, "s", -29.85, 16.58, 25.85, U, hu, 1.35, "tilesWhite", 0xdfe6df, P, 0xe6dfc8, null); Lining(b, "w", 25.85, -29.85, -20.2, U, hu, 1.35, "tilesWhite", 0xdfe6df, P, 0xe6dfc8, null); Lining(b, "e", 16.575, -29.8, -21, U, hu, 1.35, "tilesWhite", 0xdfe6df, P, 0xe6dfc8, null, Way(-24.3, -22.8, 2.3));
            // Topo da divisória da sala do rádio e do saguão, com cantoneira.
            b.Deco(V(16.5, U + hu / 2, -20.99), V(0.2, hu, 0.04), "wood", new SolidOpts { Tint = 0x6b4a30 }); b.Deco(V(18.51, G + hg / 2, -20), V(0.04, hg, 0.2), "wood", new SolidOpts { Tint = 0x6b4a30 });
        }

        private static void Floors(LevelBuilder b)
        {
            Flat(b, 10.15, -29.85, 15.6, -20.08, G + 0.002, 0.01, "tilesFloor", 0xe0d2b4); Flat(b, 15.6, -29.85, 25.85, -20.08, G + 0.002, 0.01, "concrete", 0xe2ded2); Flat(b, 15.56, -29.85, 15.64, -20.08, G + 0.012, 0.006, "metalFlat", 0x8a8d8c);
            Flat(b, 10.15, -20.3, 21, -9.15, U + 0.002, 0.01, "woodFloor", 0xffffff); Flat(b, 21, -12.38, 25.85, -9.15, U + 0.002, 0.01, "woodFloor", 0xffffff);
            Flat(b, 10.15, -29.85, 16.42, -20.3, U + 0.002, 0.01, "woodDark", 0xd0c0a8); Flat(b, 16.42, -29.85, 25.85, -20.3, U + 0.002, 0.01, "tilesFloor", 0xc08a6c);
            // Soleiras e a borda da laje no vão da escada.
            foreach (var (x, z, w, d, y) in new[] { (18.0, -9.0, 2.0, 0.34, G), (10.0, -21.0, 0.34, 2.0, G), (26.0, -20.0, 0.34, 2.0, G), (22.0, -30.0, 2.0, 0.34, G), (15.0, -20.0, 1.6, 0.2, G), (16.5, -23.55, 0.2, 1.5, U) }) b.Deco(V(x, y + 0.011, z), V(w, 0.018, d), "stone", new SolidOpts { Tint = 0x8a8478, CastShadow = false });
            b.Deco(V(20.985, 3.72, -16.28), V(0.05, 0.3, 7.8), "wood", new SolidOpts { Tint = 0x6b4a30 }); b.Deco(V(23.4, 3.72, -12.415), V(4.8, 0.3, 0.05), "wood", new SolidOpts { Tint = 0x6b4a30 });
            Papers(b, 15.6, -26.9, G, 7, 0.8); Papers(b, 21.6, -21.6, G, 4, 0.6); Papers(b, 15.6, -13.2, U, 8, 0.9); Papers(b, 12.4, -18.4, U, 6, 0.7); Papers(b, 14.4, -26, U, 7, 0.8); Papers(b, 20.2, -23.4, U, 4, 0.6);
        }

        /// <summary>Estrutura e instalações à vista: vigas, pilastras, dutos.</summary>
        private static void Frame(LevelBuilder b)
        {
            void Beam(double x0, double x1, double z, double top, double floor, bool west, bool east)
            {
                b.Deco(V((x0 + x1) / 2, top - 0.13, z), V(x1 - x0, 0.26, 0.3), "concrete", new SolidOpts { Tint = 0xcdc8ba });
                foreach (var (on, x) in new[] { (west, x0 + 0.08), (east, x1 - 0.08) }) if (on) { b.Deco(V(x, (floor + top) / 2, z), V(0.16, top - floor, 0.4), "concrete", new SolidOpts { Tint = 0xcdc8ba }); b.Deco(V(x, floor + 0.09, z), V(0.2, 0.18, 0.46), "concrete", new SolidOpts { Tint = 0x9a958a }); }
            }
            Beam(10.15, 21, -14, 3.575, G, true, false); Beam(10.15, 25.85, -23, 3.575, G, true, true); Beam(10.15, 25.85, -15.4, 7.222, U, false, true); Beam(10.15, 25.85, -24.4, 7.222, U, true, true);
            void Duct(double x0, double z0, double x1, double z1, double y)
            {
                bool ax = x1 - x0 > z1 - z0; double len = ax ? x1 - x0 : z1 - z0; b.Deco(V((x0 + x1) / 2, y, (z0 + z1) / 2), ax ? V(len, 0.26, 0.4) : V(0.4, 0.26, len), "sheet", new SolidOpts { Tint = 0xa9aeae });
                for (double o = 0.8; o < len; o += 1.9)
                {
                    double x = ax ? x0 + o : x0, z = ax ? z0 : z0 + o; b.Deco(V(x, y, z), ax ? V(0.05, 0.31, 0.45) : V(0.45, 0.31, 0.05), "metalFlat", new SolidOpts { Tint = 0x7f8586 });
                    foreach (int k in new[] { -1, 1 }) b.Deco(ax ? V(x, y + 0.2, z + k * 0.19) : V(x + k * 0.19, y + 0.2, z), V(0.02, 0.22, 0.02), "metalFlat", new SolidOpts { Tint = 0x4a4d4c });
                    b.Deco(ax ? V(x + 0.95, y - 0.135, z) : V(x, y - 0.135, z + 0.95), ax ? V(0.5, 0.012, 0.26) : V(0.26, 0.012, 0.5), "grate", new SolidOpts { Tint = 0x6a6e6e });
                }
            }
            Duct(10.15, -9.62, 25.85, -9.62, 3.24); Duct(17.3, -29.85, 17.3, -9.15, 6.8);
            foreach (double z in new[] { -26.4, -26.55 }) b.Pipe(V(10.15, 3.42, z), V(25.85, 3.42, z), 0.05, z > -26.5 ? 0xa84a34 : 0x8a8f90, "metalFlat");
        }

        // ------------------------------------------------------------ teto e luz

        private static void Ceilings(LevelBuilder b)
        {
            void Panel(double x0, double z0, double x1, double z1, double y)
            {
                Flat(b, x0, z0, x1, z1, y - 0.02, 0.016, "flat", 0xc9c5b8);
                for (double x = Math.Ceiling(x0 / 1.2) * 1.2; x < x1; x += 1.2) Flat(b, x - 0.012, z0, x + 0.012, z1, y - 0.028, 0.01, "flat", 0x8f8c82);
                for (double z = Math.Ceiling(z0 / 1.2) * 1.2; z < z1; z += 1.2) Flat(b, x0, z - 0.012, x1, z + 0.012, y - 0.028, 0.01, "flat", 0x8f8c82);
            }
            Panel(10.15, -29.85, 21, -9.15, 3.6); Panel(21, -29.85, 25.85, -20.2, 3.6); Panel(21, -12.35, 25.85, -9.15, 3.6); Panel(10.15, -29.85, 25.85, -9.15, 7.25);
            b.Tube(21.4, 3.56, -10.8, true, 0xfff0d8, 22).Tube(21.6, 3.56, -24.4, true, 0xfff0d8, 24).Tube(12, 3.56, -27.6, false, 0xfff0d8, 18).Tube(19.2, 7.2, -11.2, true, 0xfff0d8, 22).Tube(24.2, 7.2, -17.8, false, 0xfff0d8, 22);
            // Placas que caíram, com a fiação à mostra, e manchas de infiltração.
            foreach (var (x, z, y) in new[] { (19.2, -18, 3.6), (12, -22.8, 3.6), (22.8, -27.6, 3.6), (18, -19.2, 7.25), (12, -28.8, 7.25), (22.8, -21.6, 7.25) })
            {
                Flat(b, x + 0.02, z + 0.02, x + 1.18, z + 1.18, y - 0.032, 0.003, "flat", 0x0e1011); foreach (int k in new[] { -1, 1 }) b.Deco(V(x + 0.6, y - 0.034, z + 0.6 + k * 0.36), V(1.16, 0.004, 0.05), "metalFlat", new SolidOpts { Tint = 0x4a4d4c, CastShadow = false });
                b.Cyl(V(x + 0.4, y - 0.2, z + 0.7), 0.014, 0.34, "rubber", new SolidOpts { Collider = SolidCollider.None, Tint = 0x202224, Rx = 0.14 }); b.Cyl(V(x + 0.47, y - 0.14, z + 0.66), 0.014, 0.22, "rubber", new SolidOpts { Collider = SolidCollider.None, Tint = 0x8a2a1c, Rz = 0.2 });
            }
            foreach (var (x, z, y, d) in new[] { (20.6, -17.2, 3.6, 0.9), (13.6, -22.2, 3.6, 0.7), (11.2, -12.2, 3.6, 0.6), (23.8, -25.9, 3.6, 0.8), (19.8, -18.2, 7.25, 0.9), (13.7, -28.1, 7.25, 0.8), (24.4, -20.8, 7.25, 0.7), (12.6, -11.4, 7.25, 0.6) }) foreach (var (k, c) in new[] { (1.0, 0xb3a585), (0.8, 0xc4bca4) }) b.Cyl(V(x, y - 0.0305 - (1 - k) * 0.01, z), d * k, 0.003, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = c, CastShadow = false });
            // Pendentes sobre o balcão do saguão e a mesa da copa.
            foreach (double x in new[] { 13.4, 15.6 }) b.HangingLamp(x, 3.58, -13, 0xffd9a0, 46, new LightOpts { Range = 7 });
            b.HangingLamp(21.6, 7.22, -25.6, 0xffd9a0, 46, new LightOpts { Range = 7 });
        }

        /// <summary>Raios pelas janelas da frente: o sol da fase entra por ali e por nenhum outro lado.</summary>
        private static void Sun(LevelBuilder b)
        {
            foreach (var (x, y) in new[] { (12.75, G + 1.75), (14.25, G + 1.75), (21.75, G + 1.75), (23.25, G + 1.75), (12.75, U + 1.7), (14.25, U + 1.7), (18.75, U + 1.7), (20.25, U + 1.7) })
                b.Shaft(V(x, y, -9.2), V(-0.45, -0.72, -0.38), 3.6, 1.35, 1.5, 0xffe6bc, 0.2);
        }

        // ------------------------------------------------------------ térreo

        private static void Lobby(LevelBuilder b)
        {
            // Balcão da recepção: tampo, ripas, filete aceso e o que fica em cima.
            b.Box(V(14.5, 1.27, -13), V(4.16, 0.04, 0.86), "stone", new SolidOpts { Tint = 0x5a5f60 }); b.Box(V(12.6, 1.27, -15.28), V(0.86, 0.04, 3.6), "stone", new SolidOpts { Tint = 0x5a5f60 });
            for (int i = 0; i < 20; i++) b.Deco(V(12.6 + i * 0.2, 0.7, -12.635), V(0.07, 0.96, 0.03), "wood", new SolidOpts { Tint = 0x6b4a30 });
            for (int i = 0; i < 18; i++) b.Deco(V(12.235, 0.7, -16.9 + i * 0.2), V(0.03, 0.96, 0.07), "wood", new SolidOpts { Tint = 0x6b4a30 });
            b.Deco(V(14.5, 1.225, -12.62), V(3.96, 0.03, 0.03), "glowWarm", Lit); b.Deco(V(12.22, 1.225, -15.2), V(0.03, 0.03, 3.56), "glowWarm", Lit);
            b.Prop("classic_laptop", 14, 1.29, -13.05, 8).Prop("planter_pot_clay", 16.2, 1.29, -13, 20).Prop("television_02", 12.6, 1.29, -14.3, 90);
            b.Deco(V(15.1, 1.3, -12.95), V(0.3, 0.02, 0.22), "flat", new SolidOpts { Tint = Paper, Ry = 0.2 }); b.Deco(V(12.6, 1.31, -16), V(0.24, 0.05, 0.32), "flat", new SolidOpts { Tint = 0x31485a, Ry = 0.1 });
            b.Prop("cafe_chair", 14.1, G, -14, 10).Prop("cafe_chair", 15.7, G, -14.2, -16).Prop("trash_can", 13.4, G, -17.2, 0, 0.7);
            // Parede do fundo: lambri, arquivos, relógio, máquina de bebidas e extintor.
            b.Prop("drawer_cabinet", 11.1, G, -19.58, 0).Prop("drawer_cabinet", 12.35, G, -19.58, 0); WallClock(b, 15, 3.0, -19.925, "s"); Vending(b, 17.55, G, -19.45, "s", 0x2f5f63); Extinguisher(b, 16.5, G, -19.86, "s");
            // Espera: ilha de bancos no meio e um banco junto à escada. O chão das janelas fica livre: dá para entrar por elas.
            b.Prop("bench", 25.45, G, -11.05, -90).Prop("bench", 18.72, G, -15.6, -90).Prop("bench", 19.52, G, -15.6, 90);
            b.Prop("potted_plant_02", 10.65, G, -9.7, 0).Prop("potted_plant_02", 25.35, G, -9.65, 60).Prop("potted_plant_02", 19.12, G, -14.15, 30).Prop("potted_plant_02", 19.12, G, -17.05, 120);
            b.Prop("cafe_table", 16, G, -10.35, 0).Prop("cafe_chair", 15.2, G, -10.4, 90).Prop("cafe_chair", 16, G, -11.2, 0).Prop("wetfloorsign_01", 20.3, G, -12.2, 30);
            Flat(b, 16.95, -11.1, 19.05, -9.3, G + 0.014, 0.012, "rubber", 0x4a4640); Flat(b, 12, -11.6, 15.4, -10, G + 0.014, 0.012, "canvas", 0x7a3a2c); Flat(b, 21, -11.6, 24.4, -10, G + 0.014, 0.012, "canvas", 0x7a3a2c);
            Board(b, 16, G, -9.16, "n", 1.2); Picture(b, 11.05, 1.95, -9.17, "n", 0.8, 1.0, 0x8fa8b0, 0xc8b080, 0x5a6a44); Picture(b, 25.83, 1.95, -10.4, "w", 1.2, 0.8, 0xb8c4c8, 0x7a8a90, 0x4a4238); Picture(b, 25.83, 1.95, -17.6, "w", 0.7, 0.9, 0x9a5a3c, 0xd0b88a, 0x3a4a50); b.Prop("bench_wood", 20.6, G, -9.6, 180); Papers(b, 15.2, -14.9, G, 4, 0.4);
            // Corredor da escada: quadro de luz e encomendas embaixo do último lance.
            b.Prop("power_box_01", 25.66, 1.5, -13.4, -90); Extinguisher(b, 25.84, G, -16.2, "w"); b.Prop("cardboard_box_01", 22.95, G, -18.6, 12, 1.2).Prop("cardboard_box_01", 23.6, G, -18.7, 80, 1.1).Prop("cardboard_box_01", 23.2, G + 0.41, -18.65, 30);
        }

        private static void Dispatch(LevelBuilder b)
        {
            // Escritório a oeste.
            Desk(b, 12.4, G, -25, 0, "classic_laptop", true); Desk(b, 12.4, G, -28, 0, "television_02");
            b.Prop("drawer_cabinet", 14.9, G, -29.55, 0).Prop("drawer_cabinet", 16.1, G, -29.55, 0).Prop("trash_can", 10.6, G, -29.5, 90, 0.7).Prop("potted_plant_02", 10.65, G, -23.3, 0); Whiteboard(b, 12.2, G, -20.1, "n"); Board(b, 17.3, G, -20.09, "n");
            // Estantes de encomendas: uma encostada, outra solta no meio, formando corredor.
            Shelving(b, 18.9, G, -29.5, "s", 2.6, 0.6, 0.3, 0.95, 1.6); Shelving(b, 17.4, G, -26, "s", 3, 0.7, 0.3, 0.95, 1.6);
            var lots = new (double X, double Y, double Z, double R, double S, bool Crate)[]
            {
                (17.95, 0.3, -29.5, 8, 1.1, false), (18.7, 0.3, -29.5, 90, 1, false), (19.6, 0.3, -29.5, 0, 1, true), (18.2, 0.95, -29.5, -6, 1, false), (19.1, 0.95, -29.5, 4, 1.1, false), (19.8, 0.95, -29.5, 85, 0.9, false), (18.5, 1.6, -29.5, 90, 1, true), (19.4, 1.6, -29.5, 10, 1, false),
                (16.25, 0.3, -26, 5, 1.15, false), (17.1, 0.3, -26, 92, 1.1, false), (18.3, 0.3, -26, 0, 1, true), (16.5, 0.95, -26, -8, 1, false), (17.3, 0.95, -26, 3, 1.1, false), (18.35, 0.95, -26, 88, 1, false), (16.8, 1.6, -26, 0, 1, true), (18, 1.6, -26, 14, 1.05, false),
            };
            foreach (var p in lots) b.Prop(p.Crate ? "plastic_crate_02" : "cardboard_box_01", p.X, G + p.Y, p.Z, p.R, p.S);
            ArenaKit.Lift(b, G, () => Details.PackingTable(b, 25.36, -24.4, -1)); Lockers(b, 25.55, G, -28.6, "w", 4, 0x4a6a78);
            // Paletes, carrinhos e volumes soltos.
            b.Prop("industrial_storage_cart", 18, G, -23.4, 4).Prop("cardboard_box_01", 15, G, -26.6, 20, 1.3).Prop("cardboard_box_01", 14.95, G + 0.45, -26.6, 40, 1.1).Prop("hand_truck", 15.1, G, -24.8, 200).Prop("plastic_crate_02", 22.4, G, -23.2, 15).Prop("plastic_crate_02", 22.4, G + 0.26, -23.2, 28).Prop("cardboard_box_01", 21.6, G, -23.4, 70, 1.2);
            b.Prop("trashbag", 25.4, G, -22.6, 40).Prop("wooden_crate_01", 24.9, G, -29.5, 0); Extinguisher(b, 20.45, G, -29.84, "s");
        }

        // ------------------------------------------------------------ segundo andar

        private static void Newsroom(LevelBuilder b)
        {
            // Três ilhas de mesas frente a frente, com divisória baixa.
            foreach (var (x, z, lamp) in new[] { (13.7, -15.4, true), (17.2, -12.2, false), (17.5, -18.3, true) })
            {
                Desk(b, x, U, z, 0, "classic_laptop", lamp); Desk(b, x, U, z + 1.02, 180, x < 15 ? "television_02" : "classic_laptop");
                b.Box(V(x, U + 0.62, z + 0.51), V(2.1, 1.24, 0.05), "canvas", new SolidOpts { Tint = 0x54666c }); b.Deco(V(x, U + 1.26, z + 0.51), V(2.14, 0.04, 0.08), "metalFlat", new SolidOpts { Tint = Steel });
            }
            // Estantes entre as janelas, copiadora, bebedouro e plantas.
            Drawers(b, 12, U, -12, 1.1, 0x6a7a80); Drawers(b, 19, U, -16, 1.1, 0x6a7a80); Drawers(b, 13.8, U, -21, 1, 0x5f6f54); Bookcase(b, 10.34, U, -15.45, "e", 1.7); Bookcase(b, 25.66, U, -10.9, "w", 1.6); Picture(b, 25.83, 5.9, -14, "w", 1.6, 1, 0xb8c4c8, 0x8a9aa0, 0x5a4a3c, 0x3a3a34); Picture(b, 25.83, 5.9, -18.6, "w", 1, 1.3, 0xd0b88a, 0x9a5a3c, 0x4a3a34);
            b.Prop("drawer_cabinet", 10.45, U, -20, 90).Prop("potted_plant_02", 10.65, U, -9.7, 0).Prop("potted_plant_02", 16.5, U, -9.75, 80).Prop("trash_can", 15.4, U, -14.1, 0, 0.7);
            var copy = new LocalBuilder(b, 20.45, U, -17.9, "w"); copy.Box(0, 0.45, 0, 0.75, 0.9, 0.62, "flat", 0xc4c6c2); copy.Box(0, 0.98, 0, 0.78, 0.14, 0.64, "flat", 0x3a4044); copy.Box(0, 0.6, 0.32, 0.6, 0.02, 0.03, "flat", Dark); copy.Box(0, 0.34, 0.32, 0.6, 0.02, 0.03, "flat", Dark); copy.Box(0.25, 1.06, 0.2, 0.18, 0.02, 0.12, "glowCyan", 0xffffff, Lit); copy.Box(-0.1, 1.06, 0, 0.21, 0.02, 0.3, "flat", Paper); copy.Solid(0, 0, 0.78, 1.06, 0.66);
            var water = new LocalBuilder(b, 16.5, U, -20.72, "s"); water.Box(0, 0.5, 0, 0.32, 1, 0.32, "flat", 0xd4d6d2); water.Cyl(0, 1.2, 0, 0.27, 0.4, "h", "glowCyan", 0x4a7a94); water.Box(0, 0.78, 0.165, 0.18, 0.14, 0.01, "flat", Dark); water.Solid(0, 0, 0.34, 1.4, 0.34);
            Board(b, 16.5, U, -9.16, "n", 1.4); Extinguisher(b, 25.84, U, -12.05, "w"); b.Prop("bench", 23.2, U, -9.65, 180); b.Prop("potted_plant_02", 21.7, U, -9.75, 40);
            var low = new LocalBuilder(b, 23.2, U, -10.95, "s"); low.Box(0, 0.36, 0, 1.1, 0.05, 0.55, "wood", 0x7a5636); foreach (int k in new[] { -1, 1 }) low.Box(k * 0.48, 0.17, 0, 0.06, 0.34, 0.5, "wood", 0x5a3e28); low.Solid(0, 0, 1.1, 0.385, 0.55); b.Deco(V(23, U + 0.4, -10.9), V(0.22, 0.02, 0.3), "flat", new SolidOpts { Tint = 0xa8432c, Ry = 0.3 }); b.Deco(V(23.45, U + 0.395, -11), V(0.21, 0.012, 0.28), "flat", new SolidOpts { Tint = 0x31485a, Ry = -0.2 });
            // O que a Hélix trouxe para segurar o andar: caixas junto às janelas da frente.
            b.Prop("cardboard_box_01", 13.0, U, -12.05, 15, 1.2).Prop("cardboard_box_01", 12.95, U + 0.41, -12.05, 50).Prop("ammo_crate", 15, U, -10, 8).Prop("ammo_crate", 15, U + 0.3, -10, -4);
            Flat(b, 21.1, -12.2, 25.7, -9.3, U + 0.014, 0.012, "canvas", 0x5a4634);
        }

        private static void RadioRoom(LevelBuilder b)
        {
            // Mesa do rádio na parede sul, com o cabo subindo até a antena do telhado (14, -24).
            Desk(b, 14.9, U, -29.3, 180, "classic_laptop", true); var l = new LocalBuilder(b, 14.3, U + 0.79, -29.4, "s");
            l.Box(0, 0.17, 0, 0.62, 0.34, 0.36, "paintedSteel", Green); l.Box(-0.12, 0.23, 0.185, 0.3, 0.1, 0.01, "glowAmber", 0xffffff, Lit); foreach (double w in new[] { 0.12, 0.2, 0.28 }) l.Cyl(w - 0.02, 0.22, 0.19, 0.05, 0.03, "d", "metalFlat", Dark);
            for (int i = 0; i < 6; i++) l.Box(-0.24 + i * 0.05, 0.08, 0.184, 0.02, 0.1, 0.01, "flat", Dark); l.Box(0.2, 0.08, 0.185, 0.03, 0.03, 0.01, "glowRed", 0xffffff, Lit); l.Box(0, 0.42, 0, 0.5, 0.16, 0.3, "paintedSteel", 0x4a5a50); l.Box(-0.1, 0.42, 0.155, 0.2, 0.05, 0.01, "glowCyan", 0xffffff, Lit);
            b.Deco(V(14.3, 6.2, -29.82), V(0.03, 1.95, 0.03), "rubber", new SolidOpts { Tint = 0x202224 }); b.Deco(V(14.3, 7.18, -26.9), V(0.03, 0.03, 5.85), "rubber", new SolidOpts { Tint = 0x202224 });
            // Mesa de planejamento com o mapa do bairro.
            b.Box(V(12.6, U + 0.84, -24.8), V(1.3, 0.06, 2.4), "crateWood", new SolidOpts { Tint = 0xa07a52 }); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Deco(V(12.6 + x * 0.57, U + 0.405, -24.8 + z * 1.12), V(0.08, 0.81, 0.08), "wood", new SolidOpts { Tint = 0x7a5636 }); b.Clip(11.95, U, -26, 13.25, U + 0.8, -23.6);
            Flat(b, 12.1, -25.7, 13.1, -24.2, U + 0.872, 0.004, "flat", 0xd8cfae); foreach (var (x0, z0, x1, z1, c) in new[] { (12.55, -25.7, 12.63, -24.2, 0x8f9a94), (12.1, -24.9, 13.1, -24.84, 0x8f9a94), (12.2, -25.55, 12.48, -25.05, 0xb08a68), (12.7, -25.6, 12.98, -25.1, 0xb08a68), (12.2, -24.75, 12.48, -24.35, 0xb08a68), (12.72, -24.7, 12.95, -24.4, 0xb8321f) }) Flat(b, x0, z0, x1, z1, U + 0.8765, 0.003, "flat", c);
            b.Prop("television_02", 12.6, U + 0.87, -23.85, 180).Prop("cafe_chair", 13.75, U, -24.6, -100).Prop("cafe_chair", 11.4, U, -25.2, 80); Whiteboard(b, 16.4, U, -27.3, "w"); Board(b, 16.41, U, -21.7, "w", 1.2);
            Lockers(b, 12.1, U, -29.58, "s", 5, 0x4f5f4a); Picture(b, 16.41, 5.85, -28.9, "w", 0.7, 0.9, 0xd8cfae, 0x8f9a94, 0xb08a68);
            b.Prop("ammo_crate", 15.9, U, -25.6, 90).Prop("ammo_crate", 15.9, U + 0.3, -25.6, 84).Prop("wooden_military_crate", 16.05, U, -21.95, 90).Prop("wooden_military_crate", 16.05, U + 0.47, -21.95, 94).Prop("plastic_crate_02", 10.6, U, -20.95, 90).Prop("trashbag", 10.6, U, -28.6, 30);
        }

        private static void Pantry(LevelBuilder b)
        {
            // Bancada com pia, fogareiro, armário suspenso e geladeira.
            var l = new LocalBuilder(b, 22, U, -29.53, "s");
            l.Box(0, 0.44, 0, 2.2, 0.88, 0.58, "flat", 0xb9b4a4); l.Box(0, 0.9, 0.01, 2.24, 0.04, 0.62, "stone", 0x6a6f70); l.Solid(0, 0, 2.24, 0.92, 0.62); for (int i = 0; i < 4; i++) { l.Box(-0.825 + i * 0.55, 0.47, 0.293, 0.52, 0.72, 0.012, "wood", Oak); l.Box(-0.65 + i * 0.55 - (i % 2) * 0.35, 0.72, 0.306, 0.03, 0.12, 0.02, "metalFlat", Steel); }
            l.Box(-0.55, 0.915, 0.02, 0.56, 0.016, 0.4, "metalFlat", 0xaab0b2); l.Box(-0.55, 0.925, 0.02, 0.46, 0.004, 0.3, "flat", 0x30363a); l.Cyl(-0.55, 1.05, -0.2, 0.03, 0.26, "h", "metalFlat", 0xb4babc); l.Box(-0.55, 1.17, -0.12, 0.03, 0.03, 0.18, "metalFlat", 0xb4babc);
            l.Box(0.35, 0.94, 0.02, 0.56, 0.04, 0.34, "metalFlat", Dark); foreach (double w in new[] { 0.21, 0.49 }) l.Cyl(w, 0.966, 0.02, 0.19, 0.012, "h", "flat", 0x101214); l.Box(0, 1.24, -0.285, 2.24, 0.6, 0.012, "tilesWhite", 0xffffff);
            l.Box(0, 1.9, -0.12, 2.2, 0.62, 0.34, "wood", Oak); for (int i = 0; i < 4; i++) l.Box(-0.825 + i * 0.55, 1.9, 0.056, 0.52, 0.58, 0.012, "wood", 0xa87a50);
            l.Box(-1.55, 0.92, 0.02, 0.72, 1.84, 0.64, "flat", 0xd2d4d0); l.Box(-1.55, 1.32, 0.346, 0.7, 0.012, 0.012, "flat", Dark); l.Box(-1.28, 1.5, 0.36, 0.03, 0.24, 0.03, "metalFlat", Steel); l.Box(-1.28, 1.05, 0.36, 0.03, 0.4, 0.03, "metalFlat", Steel); l.Solid(-1.55, 0.02, 0.72, 1.84, 0.64);
            b.Prop("steel_frame_shelves_01", 24.55, U, -29.5, 0); b.Light(V(22, U + 1.5, -29.1), 0xffe2b8, 6, new LightOpts { Range = 3.5 }); b.Deco(V(22, U + 1.575, -29.5), V(1.8, 0.02, 0.05), "glowWarm", Lit);
            // Mesas de refeição, televisão e cantinho de leitura.
            b.Prop("cafe_table", 21.6, U, -25.6, 0, 1.15).Prop("cafe_chair", 20.75, U, -25.6, 90).Prop("cafe_chair", 22.45, U, -25.5, -95).Prop("cafe_chair", 21.6, U, -24.75, 185).Prop("cafe_table", 24.7, U, -25.4, 0, 1.15).Prop("cafe_chair", 24.7, U, -24.55, 180).Prop("cafe_chair", 24.65, U, -26.25, 5);
            Desk(b, 18.4, U, -28.9, 180, "television_02", true); b.Prop("wooden_crate_01", 17.2, U, -25.2, 90).Prop("cardboard_box_01", 17.15, U + 0.36, -25.2, 80).Prop("potted_plant_02", 25.35, U, -20.75, 0).Prop("trash_can", 19.55, U, -29.5, 0, 0.7);
            Vending(b, 25.45, U, -22.3, "w", 0xa8432c); Board(b, 25.84, U, -25.4, "w", 1.4); Picture(b, 19, 5.95, -29.83, "s", 0.9, 0.7, 0xc8b080, 0x8a3a30, 0x4a5a44); Extinguisher(b, 16.59, U, -21.6, "e"); Flat(b, 20.1, -27.2, 25.7, -24, U + 0.014, 0.012, "canvas", 0x4a5a4a);
        }
    }
}
