using System;
using System.Collections.Generic;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>
    /// Ruas e fachadas da vila: calhas, alpendres, varandas, embasamento de pedra, lampiões, placas, muretas, cercas e arbustos.
    /// Só desenho, sem colisão: não muda linha de visão nem caminho.
    /// </summary>
    public static class AlpineStreet
    {
        private const int IRON = 0x2a2e32, OAK = 0xb8946c, DARK = 0x8a6a4a;
        private static double Hash(double x, double z) { double v = Math.Sin(x * 12.9898 + z * 78.233) * 43758.5453; return v - Math.Floor(v); }
        private static SolidOpts Flat(int tint) => new SolidOpts { Tint = tint, CastShadow = false };

        /// <summary>Uma casa de House(): mesmas medidas; `doors` diz os lados com porta.</summary>
        public static void House(LevelBuilder b, double x0, double z0, double x1, double z1, double y, int floors, string doors)
        {
            double top = y + floors * Alpine.Story + 0.2, t = Math.Tan(0.55);
            bool longX = x1 - x0 >= z1 - z0;
            // Calhas sob os dois beirais e um condutor em cada canto, alternado.
            double half = (longX ? z1 - z0 : x1 - x0) / 2, eave = top - 0.55 * t - 0.03;
            double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            foreach (int k in new[] { -1, 1 })
            {
                double off = k * (half + 0.52);
                b.Deco(longX ? V(cx, eave, cz + off) : V(cx + off, eave, cz), longX ? V(x1 - x0 + 0.9, 0.09, 0.14) : V(0.14, 0.09, z1 - z0 + 0.9), "metalFlat", Flat(IRON));
                double px = longX ? (k < 0 ? x0 - 0.24 : x1 + 0.24) : (k < 0 ? x0 - 0.24 : x1 + 0.24), pz = longX ? (k < 0 ? z0 - 0.24 : z1 + 0.24) : (k < 0 ? z0 - 0.24 : z1 + 0.24);
                b.Deco(V(px, (y + eave) / 2, pz), V(0.09, eave - y, 0.09), "metalFlat", Flat(IRON));
                // Cotovelo até a calha.
                b.Deco(longX ? V(px, eave, (pz + cz + off) / 2) : V((px + cx + off) / 2, eave, pz), longX ? V(0.09, 0.09, Math.Abs(cz + off - pz)) : V(Math.Abs(cx + off - px), 0.09, 0.09), "metalFlat", Flat(IRON));
            }
            foreach (char side in "nswe")
            {
                bool alongX = side == 'n' || side == 's'; int k = side == 'n' || side == 'w' ? -1 : 1;
                double line = alongX ? (k < 0 ? z0 : z1) : (k < 0 ? x0 : x1), mid = alongX ? cx : cz, len = alongX ? x1 - x0 : z1 - z0;
                Vec3 At(double o, double h, double d) => alongX ? V(mid + o, y + h, line + k * d) : V(line + k * d, y + h, mid + o);
                Vec3 Size(double l, double h, double deep) => alongX ? V(l, h, deep) : V(deep, h, l);
                bool door = doors.IndexOf(side) >= 0;
                // Embasamento de pedra, aberto na porta.
                if (door) foreach (int s in new[] { -1, 1 }) b.Deco(At(s * (len / 4 + 0.42), 0.21, 0.17), Size(len / 2 - 0.78, 0.42, 0.08), "stoneRustic");
                else b.Deco(At(0, 0.21, 0.17), Size(len + 0.06, 0.42, 0.08), "stoneRustic");
                Braces(b, side, x0, z0, x1, z1, y, floors);
                if (!door) continue;
                Yard(b, side, x0, z0, x1, z1, y);
                // Alpendre com duas mãos-francesas, neve em cima e lampião.
                b.Deco(At(0, 2.66, 0.55), Size(2.1, 0.08, 0.85), "woodDark");
                b.Deco(At(0, 2.76, 0.55), Size(2.14, 0.12, 0.89), "snow");
                foreach (int s in new[] { -1, 1 }) b.Deco(At(s * 0.92, 2.42, 0.36), Size(0.09, 0.48, 0.09), "wood", Flat(DARK)).Deco(At(s * 0.92, 2.58, 0.55), Size(0.09, 0.09, 0.8), "wood", Flat(DARK));
                b.Deco(At(1.02, 2.02, 0.26), Size(0.2, 0.28, 0.2), "flat", new SolidOpts { Tint = 0xf0b868, Unlit = true, CastShadow = false });
                b.Deco(At(1.02, 2.2, 0.26), Size(0.28, 0.07, 0.28), "metalFlat", Flat(IRON)).Deco(At(1.02, 1.86, 0.26), Size(0.24, 0.05, 0.24), "metalFlat", Flat(IRON));
                // Soleira.
                b.Deco(At(0, 0.04, 0.4), Size(1.7, 0.07, 0.5), "stoneBlocks");
                if (floors < 2 || len < 5) continue;
                // Varanda no andar de cima.
                double w = Math.Min(len - 1, 4.2), floor = Alpine.Story;
                b.Deco(At(0, floor - 0.02, 0.55), Size(w, 0.1, 0.8), "wood", Flat(DARK));
                for (double o = -w / 2 + 0.06; o <= w / 2; o += 0.45) b.Deco(At(o, floor + 0.5, 0.92), Size(0.07, 0.92, 0.05), "wood", Flat(OAK));
                b.Deco(At(0, floor + 1, 0.92), Size(w + 0.08, 0.09, 0.12), "woodDark").Deco(At(0, floor + 1.08, 0.92), Size(w + 0.06, 0.07, 0.14), "snow");
                foreach (int s in new[] { -1, 1 }) b.Deco(At(s * (w / 2), floor + 0.5, 0.55), Size(0.09, 1, 0.8), "wood", Flat(DARK)).Deco(At(s * (w / 2 - 0.1), floor - 0.3, 0.35), Size(0.1, 0.5, 0.1), "woodDark");
            }
        }

        /// <summary>Enxaimel: escoras nos cantos e travessa, só em parte das casas, para cada uma ficar diferente.</summary>
        private static void Braces(LevelBuilder b, char side, double x0, double z0, double x1, double z1, double y, int floors)
        {
            int style = (int)(Hash(x0, z0) * 3);
            if (style == 0) return;
            bool alongX = side == 'n' || side == 's'; int k = side == 'n' || side == 'w' ? -1 : 1;
            double line = (alongX ? (k < 0 ? z0 : z1) : (k < 0 ? x0 : x1)) + k * 0.17, mid = alongX ? (x0 + x1) / 2 : (z0 + z1) / 2, len = alongX ? x1 - x0 : z1 - z0;
            void Beam(double o, double h, double l, double tall, double lean)
            {
                var o2 = new SolidOpts { Tint = 0xffffff, CastShadow = false };
                if (alongX) o2.Rz = lean; else o2.Rx = -lean;
                b.Deco(alongX ? V(mid + o, y + h, line) : V(line, y + h, mid + o), alongX ? V(l, tall, 0.05) : V(0.05, tall, l), "woodDark", o2);
            }
            for (int f = style == 1 ? floors - 1 : 0; f < floors; f++)
            {
                double at = f * Alpine.Story;
                foreach (int s in new[] { -1, 1 }) Beam(s * (len / 2 - 0.62), at + 1.5, 0.13, 3.0, s * 0.36);
                Beam(0, at + 2.62, len, 0.14, 0);
                if (style == 2) for (double o = -len / 2 + 1.9; o < len / 2 - 1.8; o += 3) Beam(o, at + 2.82, 0.12, 0.36, 0);
            }
        }

        /// <summary>Junto da porta: trilha que sai dela, terra aparecendo e o que se deixa encostado.</summary>
        private static void Yard(LevelBuilder b, char side, double x0, double z0, double x1, double z1, double y)
        {
            bool alongX = side == 'n' || side == 's'; int k = side == 'n' || side == 'w' ? -1 : 1;
            double line = alongX ? (k < 0 ? z0 : z1) : (k < 0 ? x0 : x1), mid = alongX ? (x0 + x1) / 2 : (z0 + z1) / 2, len = alongX ? x1 - x0 : z1 - z0;
            Vec3 At(double o, double h, double d) => alongX ? V(mid + o, y + h, line + k * d) : V(line + k * d, y + h, mid + o);
            Vec3 Size(double l, double h, double deep) => alongX ? V(l, h, deep) : V(deep, h, l);
            double turn = alongX ? 0 : Math.PI / 2;
            for (int i = 0; i < 12; i++)
            {
                var p = At((i % 2 == 0 ? 0.13 : -0.13) + Math.Sin(i * 0.5) * 0.25, 0.026 + i * 0.0002, 0.8 + i * 0.4);
                if (!Taken(b, p.X, p.Z, y)) b.Deco(p, V(0.14, 0.003, 0.3), "snowPacked", new SolidOpts { Shape = SolidShape.Cyl, Tint = AlpineSnow.STEP, Ry = turn, CastShadow = false });
            }
            var earth = At(0, 0, 0.9);
            Straw(b, earth.X, y, earth.Z, 1.0);
            double r = Hash(mid, line); int s = r < 0.5 ? -1 : 1; double o2 = s * Math.Min(len / 2 - 0.6, 1.9);
            if (len < 4.5) return;
            if (r < 0.34 || r > 0.83)
            {
                // Trenó: dois esquis curvos e o estrado.
                foreach (double d in new[] { 0.3, 0.72 }) b.Deco(At(o2, 0.07, d), Size(1.2, 0.05, 0.06), "metalFlat", Flat(IRON)).Deco(At(o2 + s * 0.64, 0.14, d), Size(0.05, 0.18, 0.06), "metalFlat", Flat(IRON));
                for (int i = 0; i < 6; i++) b.Deco(At(o2 - 0.45 + i * 0.18, 0.2, 0.51), Size(0.12, 0.04, 0.5), "wood", Flat(OAK));
            }
            else
            {
                // Pá e machado encostados.
                foreach (var (o, head, tint) in new[] { (o2, 0.26, 0x4a5258), (o2 + s * 0.34, 0.16, 0x8a3a2a) })
                {
                    b.Deco(At(o, 0.62, 0.26), Size(0.05, 1.2, 0.05), "wood", Flat(OAK));
                    b.Deco(At(o, head > 0.2 ? 0.14 : 1.16, 0.28), Size(head, head > 0.2 ? 0.28 : 0.12, 0.06), "paintedSteel", Flat(tint));
                }
            }
        }

        /// <summary>Palha caída na neve, perto de porta e de lenha.</summary>
        private static void Straw(LevelBuilder b, double x, double y, double z, double reach)
        {
            for (int i = 0; i < 3; i++)
            {
                double a = Hash(i, x) * 6.28, r = Hash(z, i) * reach;
                b.Deco(V(x + Math.Cos(a) * r, y + 0.03, z + Math.Sin(a) * r), V(0.016, 0.012, 0.2 + Hash(i, z) * 0.2), "flat", new SolidOpts { Ry = a * 3, Tint = i % 3 == 0 ? 0x4a3826 : 0xb89a5a, CastShadow = false });
            }
        }

        private static void Patches(LevelBuilder b)
        {
            for (int i = 0; i < 80; i++)
            {
                double x = -76 + Hash(i, 8.8) * 152, z = -56 + Hash(4.4, i) * 112;
                double y = x < -24 && z < -14 || x > 34 && z < -14 ? 1.4 : 0;
                if (x > 15 && x < 27 || z > 10 && z < 18 || x > -20 && x < 14 && z < -8 && z > -52 || Taken(b, x, z, y)) continue;
                Straw(b, x, y, z, 0.7 + Hash(x, z));
            }
        }

        /// <summary>Pedra e calçamento puxados para o frio da neve.</summary>
        private static void Cool(LevelBuilder b)
        {
            foreach (var s in b.Solids)
                if ((s.Mat.StartsWith("stone", StringComparison.Ordinal) || s.Mat.StartsWith("cobble", StringComparison.Ordinal)) && s.Tint == 0xffffff) s.Tint = 0x9aa8ba;
        }

        /// <summary>Neve nas beiras das ladeiras e da escada; o meio fica pisado.</summary>
        private static void Slopes(LevelBuilder b)
        {
            const double K = 2.4, T = 1.4;
            void Sides(double x, double z, char dir, double width, double y1, double run)
            {
                double ux = dir == 'e' ? 1 : dir == 'w' ? -1 : 0, uz = dir == 's' ? 1 : dir == 'n' ? -1 : 0, ang = Math.Atan2(y1, run);
                // Um monte inteiriço por beira, com a crista na borda da ladeira e o pé para o meio dela.
                foreach (int k in new[] { -1, 1 })
                {
                    double r = Hash(x + k, z), h = 0.16 + r * 0.1, d = 0.9 + r * 0.5, sx = -uz * k, sz = ux * k, off = width / 2 - d / 2 + 0.03, ry = Math.Atan2(-sx, -sz), up = Math.Cos(ry) * ux - Math.Sin(ry) * uz;
                    b.Deco(V(x + ux * run / 2 + sx * off, y1 / 2 + h / 2, z + uz * run / 2 + sz * off), V(JsMath.Hypot(run, y1), h, d), "snow", new SolidOpts { Shape = SolidShape.Heap, Ry = ry, Rz = up * ang, CastShadow = false });
                    // Arrimo de pedra ao lado: sem ele a laje da ladeira parecia uma tábua apoiada no chão.
                    double turn = dir == 'n' ? 0 : dir == 's' ? Math.PI : dir == 'w' ? Math.PI / 2 : -Math.PI / 2, edge = width / 2 + 0.05;
                    b.Deco(V(x + ux * run / 2 + sx * edge, y1 / 2 - 0.26 / Math.Cos(ang), z + uz * run / 2 + sz * edge), V(0.16, 0.44, JsMath.Hypot(run, y1) - 0.1), "stoneRustic", new SolidOpts { Rx = ang, Ry = turn });
                }
            }
            Sides(6, -12, 'n', 6, K, 10); Sides(-8, -56, 's', 4.4, K, 8); Sides(17.4, -40, 'w', 3.4, K, 5.4); Sides(28, -44, 'e', 5, T, 6); Sides(-18, -52, 'w', 5, T, 6);
            foreach (double x in new[] { -62.0, -34.0, 40.0, 64.0 }) Sides(x, -8, 'n', 5, T, 6);
            // Escada de pedra do beco: tufos nos cantos de cada degrau.
            for (int i = 0; i < 12; i++)
                foreach (int k in new[] { -1, 1 })
                {
                    double x = -23.2 + (i + 0.5) * 5.2 / 12, w = 0.3 + Hash(i, k) * 0.35;
                    b.Deco(V(x, (i + 1) * K / 12 + 0.03, -35 + k * (1.3 - w / 2)), V(0.42, 0.07, w), "snow", new SolidOpts { CastShadow = false });
                }
        }

        /// <summary>Contrafortes, vitrais, porta em arco na torre e sino.</summary>
        private static void Church(LevelBuilder b)
        {
            const double y = 2.4;
            foreach (var (wall, out_, at) in new[] { (2.0, 1, new[] { -43.4, -41.0, -31.6, -29.6 }), (-10.0, -1, new[] { -43.4, -39.4, -34.0, -29.6 }) })
                foreach (double z in at)
                {
                    b.Deco(V(wall + out_ * 0.42, y + 1.6, z), V(0.42, 3.2, 0.62), "stoneBlocks", new SolidOpts { Tint = 0x9aa8ba });
                    b.Deco(V(wall + out_ * 0.34, y + 3.7, z), V(0.26, 1.0, 0.56), "stoneBlocks", new SolidOpts { Tint = 0x9aa8ba });
                    b.Deco(V(wall + out_ * 0.42, y + 3.26, z), V(0.5, 0.12, 0.7), "snow");
                }
            int[] glass = { 0x8a2a2a, 0x2a4a8a, 0xb8862a, 0x2a6a4a };
            foreach (var (x, side, at) in new[] { (2.24, 1, new[] { -39.05, -34.05 }), (-10.24, -1, new[] { -41.25, -31.85 }) })
                foreach (double z in at)
                {
                    for (int i = 0; i < 3; i++) for (int k = 0; k < 2; k++)
                        b.Deco(V(x, y + 4.56 + i * 0.24 - (i == 2 ? 0.02 : 0), z - 0.2 + k * 0.4), V(0.03, 0.22, i == 2 ? 0.26 : 0.36), "flat", new SolidOpts { Tint = glass[(i + k * 2) % 4], Unlit = true, CastShadow = false });
                    b.Deco(V(x + side * 0.02, y + 4.45, z), V(0.12, 0.08, 1.05), "stoneRustic").Deco(V(x + side * 0.01, y + 4.82, z), V(0.05, 0.74, 0.04), "stoneRustic");
                    foreach (int k in new[] { -1, 1 }) b.Deco(V(x + side * 0.01, y + 4.82, z + k * 0.46), V(0.06, 0.8, 0.1), "stoneRustic");
                }
            // Porta em arco na frente da torre e rosácea sobre ela.
            b.Deco(V(-4, y + 1.2, -24.57), V(1.5, 2.4, 0.04), "woodDark");
            for (int i = 0; i < 9; i++)
            {
                double a = Math.PI * i / 8;
                b.Deco(V(-4 + Math.Cos(a) * 0.9, y + 2.4 + Math.Sin(a) * 0.9, -24.52), V(0.36, 0.26, 0.16), "stoneRustic", new SolidOpts { Rz = a + Math.PI / 2 });
                if (i < 8) b.Deco(V(-4, y + 2.4, -24.56), V(1.5, 0.12, 0.03), "woodDark", new SolidOpts { Rz = a });
            }
            foreach (double k in new[] { -0.9, 0.9 }) b.Deco(V(-4 + k, y + 1.2, -24.52), V(0.28, 2.4, 0.16), "stoneRustic");
            for (int i = 0; i < 8; i++)
            {
                double a = Math.PI * 2 * i / 8;
                b.Deco(V(-4 + Math.Cos(a) * 0.42, y + 4.4 + Math.Sin(a) * 0.42, -24.55), V(0.3, 0.3, 0.04), "flat", new SolidOpts { Rz = a, Tint = glass[i % 4], Unlit = true, CastShadow = false });
                b.Deco(V(-4 + Math.Cos(a) * 0.7, y + 4.4 + Math.Sin(a) * 0.7, -24.52), V(0.2, 0.58, 0.12), "stoneRustic", new SolidOpts { Rz = a });
            }
            foreach (var (dx, dz) in new[] { (0.0, 2.16), (0.0, -2.16), (2.26, 0.0), (-2.26, 0.0) })
            {
                double x = -4 + dx, z = -26.7 + dz;
                b.Cyl(V(x, y + 9.35, z), 0.74, 0.22, "metalFlat", new SolidOpts { Tint = 0x9a7a38, Collider = SolidCollider.None });
                b.Cyl(V(x, y + 9.68, z), 0.54, 0.46, "metalFlat", new SolidOpts { Tint = 0x9a7a38, Collider = SolidCollider.None });
                b.Cyl(V(x, y + 10.02, z), 0.3, 0.22, "metalFlat", new SolidOpts { Tint = 0x9a7a38, Collider = SolidCollider.None });
                b.Deco(V(x, y + 10.24, z), Math.Abs(dz) > 0 ? V(1.2, 0.14, 0.14) : V(0.14, 0.14, 1.2), "woodDark");
            }
        }

        // ------------------------------------------------------------ placas

        private static readonly Dictionary<char, int> Font = new Dictionary<char, int>
        {
            // 3 x 5, linha de cima nos bits altos.
            ['A'] = 0x2BED, ['B'] = 0x6BAE, ['C'] = 0x3923, ['D'] = 0x6B6E, ['E'] = 0x79A7, ['F'] = 0x79A4, ['G'] = 0x396B, ['H'] = 0x5BED, ['I'] = 0x7497, ['L'] = 0x4927,
            ['M'] = 0x5FED, ['N'] = 0x6B6D, ['O'] = 0x2B6A, ['P'] = 0x6BA4, ['R'] = 0x6BAD, ['S'] = 0x388E, ['T'] = 0x7492, ['U'] = 0x5B6F, ['V'] = 0x5B6A, ['Z'] = 0x72A7,
        };

        /// <summary>Placa de madeira com letras, virada para `face` (n, s, w, e); (x, z) é o meio dela.</summary>
        public static void Sign(LevelBuilder b, string text, double x, double y, double z, char face, int wood = 0x6a4a32)
        {
            const double P = 0.075;
            bool alongX = face == 'n' || face == 's'; int k = face == 'n' || face == 'w' ? -1 : 1;
            // Quem olha de frente lê da esquerda para a direita.
            int dir = face == 's' || face == 'w' ? 1 : -1;
            double width = text.Length * 4 * P + P;
            Vec3 At(double o, double h, double d) => alongX ? V(x + o * dir, y + h, z + k * d) : V(x + k * d, y + h, z + o * dir);
            Vec3 Size(double l, double h, double deep) => alongX ? V(l, h, deep) : V(deep, h, l);
            b.Deco(At(0, 0, 0), Size(width + 0.16, 7 * P, 0.07), "wood", Flat(wood));
            b.Deco(At(0, 4 * P, 0.02), Size(width + 0.24, 0.07, 0.16), "snow");
            for (int i = 0; i < text.Length; i++)
            {
                if (!Font.TryGetValue(text[i], out int glyph)) continue;
                for (int row = 0; row < 5; row++)
                {
                    int bits = glyph >> (12 - row * 3) & 7;
                    for (int col = 0, run = 0; col <= 3; col++)
                    {
                        if (col < 3 && (bits >> (2 - col) & 1) != 0) { run++; continue; }
                        if (run > 0) b.Deco(At(-width / 2 + P * 1.5 + (i * 4 + col - (run + 1) / 2.0) * P, (2 - row) * P, 0.045), Size(P * run, P, 0.02), "flat", Flat(0xe8d8a8));
                        run = 0;
                    }
                }
            }
        }

        // ------------------------------------------------------------ rua

        public static void Dress(LevelBuilder b)
        {
            Cool(b); Slopes(b); Church(b); Patches(b);
            // Placas de comércio inventadas, nas fachadas que dão para a praça e a estrada.
            Sign(b, "PADARIA", -23, 2.95, 3.28, 's');
            Sign(b, "ESTALAGEM", 46, Alpine.Story + 0.2, -24.7, 's', 0x3a5a4a);
            Sign(b, "OFICINA", -40, 3.0, 24.3, 'n', 0x4a4a52);
            Sign(b, "ARMAZEM", 41, 2.95, 20.72, 'n');
            Sign(b, "CORREIO", -8.3, 2.9, -17.5, 'e', 0x6a3a2a);
            // Placas de rumo na estrada.
            foreach (var (x, z, a, c) in new[] { (-62.0, 9.6, "PRACA", "SERRARIA"), (60.0, 18.6, "PONTE", "ESTALAGEM") })
            {
                b.Deco(V(x, 1.2, z), V(0.14, 2.4, 0.14), "woodDark");
                Sign(b, a, x, 2.3, z + 0.1, 's'); Sign(b, c, x, 1.75, z + 0.1, 's', 0x5a3a28);
            }
            // Cercas e muretas baixas à beira da estrada, com vãos.
            for (double x = -64; x < 64; x += 2.2)
            {
                if (x > -26 && x < 27 || Hash(x, 1) < 0.3) continue;
                double z = Hash(x, 2) < 0.5 ? 10.7 : 17.3;
                foreach (double o in new[] { 0.0, 1.0, 1.9 }) b.Deco(V(x + o, 0.34, z), V(0.11, 0.68 + Hash(x + o, z) * 0.18, 0.11), "wood", Flat(DARK));
                b.Deco(V(x + 0.95, 0.52, z), V(2.0, 0.09, 0.05), "wood", new SolidOpts { Tint = OAK, Rz = (Hash(z, x) - 0.5) * 0.12, CastShadow = false });
                b.Deco(V(x + 0.95, 0.58, z), V(1.9, 0.04, 0.08), "snow", new SolidOpts { CastShadow = false });
            }
            // Marcos de pedra com neve nas bordas da praça.
            for (double a = 0; a < 32; a += 2.4)
                foreach (var (x, z) in new[] { (-12.6, -11 + a * 0.62), (10.6, -11 + a * 0.62) })
                {
                    b.Deco(V(x, 0.28, z), V(0.26, 0.56, 0.26), "stoneBlocks");
                    b.Deco(V(x, 0.6, z), V(0.3, 0.09, 0.3), "snow");
                }
            // Arbustos cobertos ao pé dos muros de fora e perto das casas.
            for (int i = 0; i < 90; i++)
            {
                double x = -78 + Hash(i, 5.1) * 156, z = i % 3 == 0 ? (i % 2 == 0 ? -58.6 : 58.6) : -56 + Hash(9.7, i) * 112;
                double y = x < -24 && z < -14 || x > 34 && z < -14 ? 1.4 : 0;
                if (x > 15 && x < 27 || z > 8 && z < 20 || x > -20 && x < 14 && z < -8 && z > -52 || Taken(b, x, z, y)) continue;
                b.Prop(i % 2 == 0 ? "shrub_low" : "bush_a", x, y - 0.05, z, i * 61, i % 2 == 0 ? 0.9 + Hash(x, z) * 0.7 : 0.35 + Hash(z, x) * 0.3);
            }
        }

        private static bool Taken(LevelBuilder b, double x, double z, double y)
        {
            foreach (var s in b.Solids)
            {
                if (s.Collider == SolidCollider.None || s.P.Y - s.S.Y / 2 > y + 1.5 || s.P.Y + s.S.Y / 2 < y + 0.2) continue;
                if (Math.Abs(x - s.P.X) < s.S.X / 2 + 0.5 && Math.Abs(z - s.P.Z) < s.S.Z / 2 + 0.5) return true;
            }
            return false;
        }
    }
}
