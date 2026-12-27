using System;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>
    /// Interiores da vila, conforme o uso de cada casa. Móvel grande segura bala e fica nos cantos, longe das portas e da escada;
    /// miudeza é só desenho; louça, cadeiras, mesas e caixas quebram (Breakables).
    /// </summary>
    public static class AlpineRooms
    {
        private const int OAK = 0xb8946c, DARK = 0x7a5c40, IRON = 0x2a2e32, LINEN = 0xd8d4c8;
        private static double Hash(double x, double z) { double v = Math.Sin(x * 12.9898 + z * 78.233) * 43758.5453; return v - Math.Floor(v); }
        private static SolidOpts Flat(int tint) => new SolidOpts { Tint = tint, CastShadow = false };

        /// <summary>Canto de uma sala: (X, Z) é a quina por dentro; Sx e Sz apontam para o meio dela.</summary>
        private struct Corner
        {
            public double X, Z, Y; public int Sx, Sz;
            /// <summary>Não há canto livre para esta peça: ela fica de fora.</summary>
            public bool Gone;
            public Vec3 At(double a, double h, double c) => V(X + Sx * a, Y + h, Z + Sz * c);
        }

        private static void Box(LevelBuilder b, Corner k, double a, double h, double c, double l, double tall, double deep, string mat, int tint) { if (!k.Gone) b.Deco(k.At(a, h, c), V(l, tall, deep), mat, Flat(tint)); }
        private static void Hard(LevelBuilder b, Corner k, double a0, double c0, double a1, double c1, double h)
        {
            if (k.Gone) return;
            Vec3 p = k.At(a0, 0, c0), q = k.At(a1, h, c1);
            b.Clip(Math.Min(p.X, q.X), p.Y, Math.Min(p.Z, q.Z), Math.Max(p.X, q.X), q.Y, Math.Max(p.Z, q.Z), SolidCollider.World);
        }
        private static void Prop(LevelBuilder b, Corner k, string id, double a, double h, double c, double turn = 0, double scale = 1)
        { if (k.Gone) return; var p = k.At(a, h, c); b.Prop(id, p.X, p.Y, p.Z, turn, scale); }

        // ------------------------------------------------------------ móveis

        /// <summary>Lareira de pedra no canto, com fogo, panela e a luz da sala.</summary>
        private static void Hearth(LevelBuilder b, Corner k)
        {
            if (k.Gone) return;
            foreach (double a in new[] { 0.12, 1.28 }) Box(b, k, a, 0.6, 0.28, 0.24, 1.2, 0.56, "stoneRustic", 0x9aa0a8);
            Box(b, k, 0.7, 1.28, 0.3, 1.5, 0.16, 0.64, "stoneBlocks", 0x9aa0a8); Box(b, k, 0.7, 2.15, 0.2, 0.9, 1.6, 0.4, "stoneRustic", 0x9aa0a8);
            Box(b, k, 0.7, 0.6, 0.04, 0.95, 1.2, 0.08, "flat", 0x14100e); Box(b, k, 0.7, 0.04, 0.34, 0.95, 0.08, 0.5, "flat", 0x2a2420);
            for (int i = 0; i < 5; i++) b.Deco(k.At(0.45 + i * 0.12, 0.14 + i % 2 * 0.07, 0.3), V(0.09, 0.14 + i % 3 * 0.07, 0.09), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false });
            Box(b, k, 0.7, 0.11, 0.34, 0.7, 0.08, 0.1, "wood", DARK); Box(b, k, 0.7, 0.62, 0.3, 0.28, 0.22, 0.28, "metalFlat", IRON);
            foreach (double a in new[] { 0.3, 0.62, 1.1 }) Box(b, k, a, 1.46, 0.3, 0.14, 0.2, 0.14, "flat", a > 1 ? 0x4a6a7a : 0x9a5a3c);
            Hard(b, k, 0, 0, 1.4, 0.56, 1.36);
            b.Light(k.At(0.9, 1.3, 1.1), 0xffb878, 24, new LightOpts { Range = 8, Flicker = true });
        }

        /// <summary>Lampião pendurado no meio da sala.</summary>
        private static void Lantern(LevelBuilder b, double x, double ceiling, double z)
        {
            b.Deco(V(x, ceiling - 0.2, z), V(0.02, 0.4, 0.02), "metalFlat", Flat(IRON)).Deco(V(x, ceiling - 0.42, z), V(0.24, 0.06, 0.24), "metalFlat", Flat(IRON));
            b.Deco(V(x, ceiling - 0.56, z), V(0.16, 0.22, 0.16), "flat", new SolidOpts { Tint = 0xffe0b0, Unlit = true, CastShadow = false });
            b.Deco(V(x, ceiling - 0.69, z), V(0.2, 0.04, 0.2), "metalFlat", Flat(IRON));
            b.Light(V(x, ceiling - 0.75, z), 0xffdcb4, 22, new LightOpts { Range = 8 });
        }

        /// <summary>Estante encostada na parede do lado X, com potes, pães ou caixas.</summary>
        private static void Shelves(LevelBuilder b, Corner k, int[] load, double tall = 1.9)
        {
            foreach (double c in new[] { 0.06, 1.34 }) Box(b, k, 0.2, tall / 2, c, 0.36, tall, 0.07, "wood", DARK);
            for (int row = 0; row < 3; row++)
            {
                double h = 0.45 + row * (tall - 0.65) / 2;
                Box(b, k, 0.2, h, 0.7, 0.36, 0.05, 1.3, "wood", OAK);
                for (int i = 0; i < 4; i++)
                {
                    double r = Hash(k.X + row, k.Z + i); if (r < 0.2) continue;
                    Box(b, k, 0.2, h + 0.03 + 0.06 + r * 0.05, 0.22 + i * 0.32, 0.2, 0.12 + r * 0.1, 0.2, "flat", load[(i + row) % load.Length]);
                }
            }
            Hard(b, k, 0, 0, 0.4, 1.4, tall);
        }

        private static void Bed(LevelBuilder b, Corner k, int blanket)
        {
            Box(b, k, 1.05, 0.22, 0.55, 2.0, 0.3, 1.0, "wood", DARK); Box(b, k, 1.05, 0.44, 0.55, 1.92, 0.16, 0.92, "canvas", LINEN);
            Box(b, k, 1.35, 0.54, 0.55, 1.3, 0.07, 0.96, "canvas", blanket); Box(b, k, 0.34, 0.57, 0.55, 0.36, 0.13, 0.6, "canvas", 0xeeeae0);
            Box(b, k, 0.06, 0.55, 0.55, 0.1, 1.0, 1.06, "woodDark", 0xffffff); Box(b, k, 2.04, 0.4, 0.55, 0.1, 0.7, 1.06, "woodDark", 0xffffff);
            Hard(b, k, 0, 0, 2.1, 1.08, 0.6);
        }

        private static void Table(LevelBuilder b, Corner k, double a, double c)
        {
            Prop(b, k, "cafe_table", a, 0, c);
            Prop(b, k, "cafe_chair", a + 0.75, 0, c, -90 * k.Sx); Prop(b, k, "cafe_chair", a, 0, c + 0.75, k.Sz > 0 ? 180 : 0);
            Box(b, k, a, 0.76, c, 0.26, 0.05, 0.26, "flat", 0xd8d4c8); Box(b, k, a + 0.14, 0.8, c - 0.1, 0.09, 0.13, 0.09, "flat", 0x7a8a9a);
        }

        private static void Rug(LevelBuilder b, double x, double y, double z, double w, double d, int tint)
        {
            b.Deco(V(x, y + 0.036, z), V(w, 0.008, d), "canvas", Flat(tint));
            b.Deco(V(x, y + 0.042, z), V(w - 0.3, 0.006, d - 0.3), "canvas", Flat(0xb8a888));
            b.Deco(V(x, y + 0.047, z), V(w - 0.6, 0.005, d - 0.6), "canvas", Flat(tint));
        }

        /// <summary>Bancada com ferramentas na parede.</summary>
        private static void Bench(LevelBuilder b, Corner k)
        {
            Box(b, k, 0.4, 0.88, 0.9, 0.74, 0.09, 1.7, "wood", OAK);
            foreach (double c in new[] { 0.14, 1.66 }) foreach (double a in new[] { 0.12, 0.68 }) Box(b, k, a, 0.42, c, 0.1, 0.84, 0.1, "woodDark", 0xffffff);
            Box(b, k, 0.45, 0.98, 0.5, 0.24, 0.12, 0.34, "paintedSteel", 0x4a5a66); Box(b, k, 0.4, 0.96, 1.2, 0.08, 0.07, 0.5, "metalFlat", 0x8a9094);
            for (int i = 0; i < 6; i++) Box(b, k, 0.03, 1.55 + i % 2 * 0.1, 0.25 + i * 0.27, 0.04, 0.42 - i % 3 * 0.08, 0.07, i % 2 == 0 ? "metalFlat" : "wood", i % 2 == 0 ? 0x6a7074 : OAK);
            Hard(b, k, 0, 0, 0.8, 1.8, 0.94);
        }

        private static void Sacks(LevelBuilder b, Corner k, int n)
        {
            if (k.Gone) return;
            for (int i = 0; i < n; i++)
            {
                double r = Hash(k.X + i, k.Z), a = 0.3 + i % 3 * 0.46, c = 0.28 + i / 3 * 0.44, h = 0.46 + r * 0.14;
                b.Deco(k.At(a, h / 2, c), V(0.44, h, 0.4), "canvas", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0xb8a47c, CastShadow = false });
                b.Deco(k.At(a, h + 0.04, c), V(0.2, 0.1, 0.18), "canvas", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0xa08c64, CastShadow = false });
            }
            Hard(b, k, 0, 0, Math.Min(n, 3) * 0.46 + 0.06, (n > 3 ? 2 : 1) * 0.46, 0.55);
        }

        private static void Counter(LevelBuilder b, Corner k, int[] goods)
        {
            Box(b, k, 0.95, 0.52, 1.25, 1.9, 1.04, 0.55, "wood", DARK); Box(b, k, 0.95, 1.07, 1.25, 2.02, 0.07, 0.68, "wood", OAK);
            for (int i = 0; i < 6; i++) Box(b, k, 0.25 + i * 0.28, 1.17 + i % 2 * 0.02, 1.2 + i % 3 * 0.09, 0.22, 0.12, 0.15, "flat", goods[i % goods.Length]);
            Hard(b, k, 0, 0.95, 1.95, 1.55, 1.1);
        }

        // ------------------------------------------------------------ casas

        private static readonly int[] Jars = { 0x9a5a3c, 0x4a6a7a, 0xc8b890, 0x5a6a42 }, Bread = { 0xb8823c, 0xc89a54, 0x9a6a30 }, Parcels = { 0x9a7a52, 0x8a6a46, 0xb8a47c, 0x7a3a2a };

        /// <summary>Uma casa de House(): `stair` é a parede da escada (espaço em térrea).</summary>
        public static void Furnish(LevelBuilder b, double x0, double z0, double x1, double z1, double y, int floors, char stair)
        {
            double a = x0 + 0.17, c = z0 + 0.17, d = x1 - 0.17, e = z1 - 0.17, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            var all = new[] { new Corner { X = a, Z = c, Y = y, Sx = 1, Sz = 1 }, new Corner { X = d, Z = c, Y = y, Sx = -1, Sz = 1 }, new Corner { X = a, Z = e, Y = y, Sx = 1, Sz = -1 }, new Corner { X = d, Z = e, Y = y, Sx = -1, Sz = -1 } };
            // Os cantos da parede da escada ficam vazios se ela for curta.
            bool Free(Corner k) => !(stair == 'n' && k.Sz > 0 && x1 - x0 < 9 || stair == 's' && k.Sz < 0 && x1 - x0 < 9 || stair == 'w' && k.Sx > 0 && z1 - z0 < 9 || stair == 'e' && k.Sx < 0 && z1 - z0 < 9);
            // Canto onde já há coisa (carroça, fardo, anteparo) fica como está.
            bool Empty(Corner k)
            {
                double px = k.X + k.Sx * 1.15, pz = k.Z + k.Sz * 1.15;
                return !b.Solids.Exists(q => q.Collider != SolidCollider.None && q.P.Y + q.S.Y / 2 > k.Y + 0.1 && q.P.Y - q.S.Y / 2 < k.Y + 1.5 && Math.Abs(q.P.X - px) < q.S.X / 2 + 1.05 && Math.Abs(q.P.Z - pz) < q.S.Z / 2 + 1.05);
            }
            var spots = Array.FindAll(all, k => Free(k) && Empty(k));
            if (spots.Length == 0) { Lantern(b, cx, y + Alpine.Story - 0.12, cz); return; }
            Corner K(int i) { if (i < spots.Length) return spots[i]; var gone = spots[0]; gone.Gone = true; return gone; }

            int use = x0 == -28 && z0 == -12 ? 5 : x0 == -16.5 && z0 == -21 ? 6 : x0 == 42 && z0 == -48 ? 7 : x0 == 37 && z0 == 21 ? 8 : (int)(Hash(x0, z0) * 5);
            Lantern(b, cx, y + Alpine.Story - 0.12, cz);
            switch (use)
            {
                case 0: // Sala.
                    Hearth(b, K(0)); Table(b, K(1), 1.0, 1.0); Rug(b, cx, y, cz, 2.6, 1.9, 0x7a3a34);
                    Prop(b, K(0), "bench_wood", 0.9, 0, 1.6); Prop(b, K(1), "potted_plant_02", 0.4, 0, 2.2);
                    break;
                case 1: // Cozinha.
                    Hearth(b, K(0)); Shelves(b, K(1), Jars); Table(b, K(2), 1.0, 1.0);
                    Prop(b, K(0), "bucket_wood", 1.8, 0, 0.35); Prop(b, K(1), "planter_pot_clay", 0.3, 0, 1.7);
                    break;
                case 2: // Quarto.
                    Bed(b, K(0), 0x5a6a8a); Prop(b, K(1), "drawer_cabinet", 0.6, 0, 0.27); Rug(b, cx, y, cz, 2.2, 1.6, 0x4a5a6a);
                    Prop(b, K(2), "cafe_chair", 0.6, 0, 0.6, 40); Prop(b, K(2), "potted_plant_02", 1.3, 0, 0.45);
                    break;
                case 3: // Oficina.
                    Bench(b, K(0)); Shelves(b, K(1), new[] { 0x4a5258, 0x8a3a2a, 0x6a7074 }); Prop(b, K(2), "barrel_wood_small", 0.45, 0, 0.45);
                    Prop(b, K(2), "wooden_crate_01", 1.25, 0, 0.35); Prop(b, K(2), "bucket_wood", 0.5, 0, 1.2); Prop(b, K(0), "ladder_wood", 0.3, 0, 2.3, 90);
                    break;
                case 4: // Despensa.
                    Sacks(b, K(0), 5); Shelves(b, K(1), Jars); Prop(b, K(2), "barrel_wood_small", 0.45, 0, 0.45); Prop(b, K(2), "barrel_wood_small", 1.3, 0, 0.45, 40);
                    Prop(b, K(2), "wooden_crate_01", 0.5, 0, 1.2, 80); Prop(b, K(3), "cardboard_box_01", 0.5, 0, 0.5, 20);
                    break;
                case 5: // Padaria: forno, balcão e pão nas prateleiras.
                    Hearth(b, K(0)); Counter(b, K(1), Bread); Shelves(b, K(2), Bread); Sacks(b, K(3), 3);
                    break;
                case 6: // Correio.
                    Counter(b, K(0), Parcels); Shelves(b, K(1), Parcels); Shelves(b, K(2), new[] { 0xd8d0b8, 0xc8bca0 }); Prop(b, K(3), "cardboard_box_01", 0.45, 0, 0.45); Prop(b, K(3), "cardboard_box_01", 1.0, 0, 0.5, 30); Prop(b, K(3), "cardboard_box_01", 0.7, 0.35, 0.45, 70);
                    break;
                case 7: // Estalagem: balcão, lareira e mesas.
                    Hearth(b, K(0)); Counter(b, K(1), new[] { 0x5a3a22, 0x7a8a9a, 0x9a5a3c }); Shelves(b, K(1), new[] { 0x2a4a2a, 0x5a2a1a, 0xc8b890 });
                    Table(b, K(2), 1.4, 1.4); Table(b, K(3), 1.4, 1.4); Rug(b, cx, y, cz, 4.4, 2.8, 0x6a2a2a);
                    Prop(b, K(0), "bench_wood", 1.0, 0, 1.7); Prop(b, K(2), "potted_plant_02", 0.4, 0, 0.4);
                    break;
                default: // Armazém.
                    Shelves(b, K(0), Parcels, 2.3); Shelves(b, K(1), Jars, 2.3); Sacks(b, K(2), 6); Counter(b, K(3), Parcels);
                    break;
            }
            // Quadro e cabide, para nenhuma parede ficar lisa.
            Box(b, K(1), 0.03, 1.7, 1.9, 0.04, 0.5, 0.64, "wood", DARK); Box(b, K(1), 0.055, 1.7, 1.9, 0.02, 0.38, 0.5, "flat", 0x6a8090);
            Box(b, K(2), 1.9, 1.75, 0.04, 0.9, 0.1, 0.06, "wood", DARK); Box(b, K(2), 1.7, 1.4, 0.08, 0.3, 0.6, 0.1, "canvas", 0x3a4a3a);
            if (floors < 2 || K(3).Gone && spots.Length < 2) return;
            // Em cima: uma cama e um baú no canto que não tem escada.
            var up = all[Array.FindLastIndex(all, k => Free(k))]; up.Y = y + Alpine.Story;
            Bed(b, up, 0x7a3a34); Box(b, up, 2.55, 0.25, 0.3, 0.7, 0.5, 0.5, "woodDark", 0xffffff); Prop(b, up, "cardboard_box_01", 0.3, 0, 1.6, 15);
        }

        // ------------------------------------------------------------ igreja, celeiro, serraria, estábulo e portão

        public static void Dress(LevelBuilder b)
        {
            const double K = 2.4, T = 1.4;
            // Igreja: passadeira, púlpito, velas, pia e estandartes.
            b.Deco(V(-4, K + 0.038, -36), V(1.6, 0.008, 13), "canvas", Flat(0x7a2a2a));
            foreach (double s in new[] { -0.72, 0.72 }) b.Deco(V(-4 + s, K + 0.045, -36), V(0.09, 0.005, 13), "canvas", Flat(0xc8a040));
            b.Deco(V(-4, K + 1.14, -42.9), V(2.5, 0.06, 1.1), "canvas", Flat(LINEN));
            foreach (double x in new[] { -5.0, -4.6, -3.4, -3.0, -6.2, -1.8 })
            {
                double h = x < -5.5 || x > -2.2 ? K + 0.02 : K + 1.17, tall = x < -5.5 || x > -2.2 ? 1.3 : 0.24;
                b.Deco(V(x, h + tall / 2, -42.9), V(0.06, tall, 0.06), "metalFlat", Flat(0x9a7a38));
                b.Deco(V(x, h + tall + 0.1, -42.9), V(0.05, 0.16, 0.05), "flat", Flat(LINEN));
                b.Deco(V(x, h + tall + 0.21, -42.9), V(0.035, 0.07, 0.035), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false });
            }
            b.Cyl(V(-8.6, K + 0.45, -31), 0.3, 0.9, "stoneBlocks").Cyl(V(-8.6, K + 0.98, -31), 0.8, 0.2, "stoneBlocks");
            foreach (var (x, tint) in new[] { (-9.74, 0x2a4a7a), (1.74, 0x7a2a2a) })
                foreach (double z in new[] { -38.6, -34.2 })
                {
                    b.Deco(V(x, K + 3.4, z), V(0.04, 1.9, 0.8), "canvas", Flat(tint)); b.Deco(V(x, K + 4.4, z), V(0.07, 0.07, 1.0), "woodDark");
                    b.Deco(V(x + (x < 0 ? 0.03 : -0.03), K + 3.6, z), V(0.01, 0.6, 0.1), "flat", Flat(0xd8b860)); b.Deco(V(x + (x < 0 ? 0.03 : -0.03), K + 3.7, z), V(0.01, 0.1, 0.4), "flat", Flat(0xd8b860));
                }
            b.Shaft(V(-9.6, K + 4.2, -37), V(0.62, -0.55, -0.3), 6, 0.9, 2.2, 0xdce8ff, 0.07);
            // Celeiro: cochos, ferramentas na parede, sacaria e palha no chão.
            foreach (double z in new[] { -43.5, -38.5 })
            {
                b.Deco(V(-50.5, T + 0.55, z), V(0.6, 0.3, 2.2), "wood", Flat(DARK)).Deco(V(-50.5, T + 0.7, z), V(0.48, 0.08, 2.05), "canvas", Flat(0xc8a850));
                foreach (double o in new[] { -0.9, 0.9 }) b.Deco(V(-50.5, T + 0.2, z + o), V(0.5, 0.4, 0.1), "woodDark");
            }
            for (int i = 0; i < 8; i++)
            {
                double x = -49.6 + i * 0.34;
                b.Deco(V(x, T + 1.9, -45.8), V(0.05, 1.2 - i % 3 * 0.2, 0.05), "wood", Flat(OAK)); b.Deco(V(x, T + 2.52 - i % 3 * 0.1, -45.78), V(0.2, i % 2 == 0 ? 0.24 : 0.08, 0.05), "metalFlat", Flat(0x6a7074));
            }
            Sacks(b, new Corner { X = -37.3, Z = -45.8, Y = T, Sx = -1, Sz = 1 }, 6);
            for (int i = 0; i < 90; i++)
                b.Deco(V(-50 + Hash(i, 1) * 12, T + 0.036, -45 + Hash(2, i) * 8), V(0.02, 0.006, 0.34), "flat", new SolidOpts { Ry = i * 2.1, Tint = 0xc8a850, CastShadow = false });
            // Serraria: tábuas empilhadas, serra em cavalete e serragem.
            for (int row = 0; row < 6; row++) b.Deco(V(-44.2 + row % 2 * 0.08, 0.06 + row * 0.1, 34.2), V(2.6, 0.07, 0.9), "wood", Flat(row % 2 == 0 ? 0xd8b884 : OAK));
            b.Clip(-45.5, 0, 33.75, -42.9, 0.62, 34.65, SolidCollider.World);
            foreach (var (x, z) in new[] { (-40.0, 37.4), (-38.0, 38.6), (-42.6, 38.8), (-41.0, 35.6) }) b.Deco(V(x, 0.02 + (x + 45) * 0.0005, z), V(1.3, 0.008, 1.0), "canvas", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0xd8b070, CastShadow = false });
            b.Prop("bucket_wood", -38, 0, 41.2).Prop("barrel_wood_small", -37.2, 0, 41.3).Prop("wooden_crate_01", -45.2, 0, 41.2, 20).Prop("ladder_wood", -41.6, 0, 41.4, 90);
            // Estábulo: baias, baldes e arreios.
            foreach (double x in new[] { 63.6, 67.4 }) foreach (double h in new[] { 0.5, 0.95 }) b.Deco(V(x, T + h, -29.2), V(0.08, 0.14, 2.8), "wood", Flat(DARK));
            foreach (double x in new[] { 61.6, 65.4, 69.2 }) b.Deco(V(x, T + 1.8, -30.82), V(0.5, 0.5, 0.06), "rubber", Flat(0x3a2a1c)).Deco(V(x, T + 1.8, -30.8), V(0.3, 0.3, 0.07), "woodSiding");
            b.Prop("bucket_wood", 62.4, T, -27.2).Prop("bucket_wood", 68.4, T, -27.4);
            // Mercado coberto do portão: bancas baixas.
            b.Prop("cafe_table", -19.6, 0, 17.4).Prop("plastic_crate_02", -19.6, 0.73, 17.4).Prop("wooden_crate_01", -14.2, 0, 12.6, 30).Prop("barrel_wood_small", -19.8, 0, 12.6);
        }

        // ------------------------------------------------------------ chaminés

        /// <summary>Bocas das chaminés (topo da tampa de neve), para o efeito de fumaça.</summary>
        public static System.Collections.Generic.List<Vec3> Chimneys(LevelDef level)
        {
            var list = new System.Collections.Generic.List<Vec3>();
            foreach (var s in level.Solids)
                if (s.Mat == "snow" && Math.Abs(s.S.X - 0.8f) < 0.001f && Math.Abs(s.S.Z - 0.8f) < 0.001f && Math.Abs(s.S.Y - 0.14f) < 0.001f) list.Add(V(s.P.X, s.P.Y + 0.07, s.P.Z));
            return list;
        }
    }
}
