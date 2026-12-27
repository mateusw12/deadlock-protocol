using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;
using static Deadlock.Core.RuinsKit;

namespace Deadlock.Core
{
    public enum RuinUse { Home, Office, Shop, Depot, Clinic, Cafe, Workshop, School }

    /// <summary>Prédios arruinados em que se entra na Cidade destruída: casca com acabamento, restos do andar de cima e móveis quebrados conforme o uso.</summary>
    public static class RuinsRooms
    {
        private const double H = 3.2, T = 0.3;
        private static readonly int[] Sides = { -1, 1 };
        private static SolidOpts Flat(int tint) => new SolidOpts { Tint = tint, CastShadow = false };

        /// <summary>Térreo aberto por quatro vãos com janelas sem vidro; em cima, paredes em pedaços, dois cantos de laje com ferro e um canto que ainda tem o segundo andar.</summary>
        public static void Shell(LevelBuilder b, double x0, double z0, double x1, double z1, string mat, int tint, RuinUse use)
        {
            double lx = x1 - x0, lz = z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; int kind = (int)use;
            Gap[] Side(double len)
            {
                var door = new Gap { A = len / 2 - 1.2, B = len / 2 + 1.2, Y1 = 2.5, Bare = true };
                return len < 11 ? new[] { Sill(1.2, 2.6), door, Sill(len - 2.6, len - 1.2) } : new[] { Sill(1.4, 3.2), door, Sill(len - 3.2, len - 1.4) };
            }
            b.Room(x0, z0, x1, z1, 0, H, mat, new RoomGaps { N = Side(lx), S = Side(lx), W = Side(lz), E = Side(lz) }, Tint(tint));
            int paper = new[] { 0xa89a78, 0xa8aca4, 0xb0a48c, 0x9a968c, 0x9fb0a8, 0xa8785c, 0x8c9088, 0xa8a878 }[kind], dado = new[] { 0x7a6248, 0x6a7a80, 0x8a5a44, 0x7a7a74, 0x5f8a80, 0x5a3f30, 0x5a5f58, 0x5f7a5a }[kind];
            foreach (var (alongX, line, inward, start, len) in new[] { (true, z0, 1, x0, lx), (true, z1, -1, x0, lx), (false, x0, 1, z0, lz), (false, x1, -1, z0, lz) })
            {
                Vec3 At(double o, double y, double d) => alongX ? V(start + o, y, line + inward * d) : V(line + inward * d, y, start + o); Vec3 Size(double l, double h, double t) => alongX ? V(l, h, t) : V(t, h, l);
                var gaps = Side(len);
                // Reboco e barrado por dentro, com os mesmos vãos; embasamento e rodapé fora das portas.
                double inner = line + inward * (T / 2 + 0.02); var skin = new SolidOpts { T = 0.04, Tint = paper, Collider = SolidCollider.None, Gaps = Array.ConvertAll(gaps, g => g.Shift(-T / 2)) };
                if (alongX) b.Wall(x0 + T / 2, inner, x1 - T / 2, inner, 0, 2.94, "plaster", skin); else b.Wall(inner, z0 + T / 2, inner, z1 - T / 2, 0, 2.94, "plaster", skin);
                foreach (var (a, c) in new[] { (-0.18, gaps[1].A), (gaps[1].B, len + 0.18) })
                {
                    double m = (a + c) / 2, w = c - a; b.Deco(At(m, 0.24, -T / 2 - 0.03), Size(w, 0.48, 0.08), "concreteDark", Tint(0xa8a296)); b.Deco(At(m, 0.51, -T / 2 - 0.04), Size(w, 0.07, 0.12), "concrete", Tint(TRIM));
                    b.Deco(At(m, 0.46, T / 2 + 0.045), Size(w - 0.4, 0.86, 0.014), "paintedSteel", Flat(dado)); 
                }
                foreach (var g in gaps)
                {
                    double m = (g.A + g.B) / 2, w = g.B - g.A, r = Hash(start + m, line);
                    if (g.Y0 == null) { var p = At(m, 0, 0); ArenaFinish.Frame(b, p.X, p.Z, w, 2.5, alongX, 0, 0.38); continue; }
                    b.Deco(At(m, 1.0, 0), Size(w + 0.24, 0.1, T + 0.2), "concrete", Tint(TRIM)); b.Deco(At(m, 2.29, 0), Size(w + 0.3, 0.18, T + 0.12), "concrete", Tint(TRIM));
                    // O que ficou do caixilho; fogo por cima de algumas.
                    b.Deco(At(m - w * 0.22, 1.62, 0), Size(0.05, 1.1, 0.06), "wood", Tint(WOOD)); if (r < 0.5) b.Deco(At(m + w * 0.18, 1.98, 0), Size(w * 0.55, 0.05, 0.06), "wood", new SolidOpts { Tint = WOOD, Rz = alongX ? 0.2 : 0, Rx = alongX ? 0 : 0.2 });
                    if (r > 0.6) b.Deco(At(m, 2.75, -T / 2 - 0.008), Size(w + 0.4, 0.8, 0.012), "flat", Flat(SOOT));
                }
                // Reboco caído por fora e por dentro.
                foreach (int k in Sides) { double o = len / 2 + k * (len * 0.5 - 0.62), r = Hash(o, line, start); if (r < 0.65) b.Deco(At(o, 1.5 + r * 1.6, -T / 2 - 0.006), Size(0.9, 0.7 + r, 0.012), "brick", Flat(0xa89484)); if (r > 0.3) b.Deco(At(o, 1.2 + r, T / 2 + 0.046), Size(0.7, 0.9, 0.012), "brick", Flat(0xa08c7c)); }
                Ragged(b, alongX, line, start - (alongX ? T / 2 : -T / 2), start + len + (alongX ? T / 2 : -T / 2), mat, tint);
                if (inward > 0) { var out1 = At(len * 0.5 + (Hash(line, start) < 0.5 ? -1 : 1) * len * 0.34, 0, -T / 2); Slope(b, out1.X, out1.Z, 2.4, alongX ? (inward > 0 ? 'n' : 's') : (inward > 0 ? 'w' : 'e'), 0.5, 0.95, 4); }
            }
            Slabs(b, x0, z0, x1, z1, mat, tint, paper);
            string floor = new[] { "woodFloor", "tilesOld", "tilesFloor", "concreteWorn", "tilesWhite", "tilesOld", "concreteWorn", "woodFloor" }[kind];
            b.Deco(V(cx, 0.014, cz), V(lx - T, 0.012, lz - T), floor, new SolidOpts { Tint = 0x9c948a, CastShadow = false });
            // Pó e cacos no chão, mais grossos debaixo do rombo.
            foreach (var (u, v, w) in new[] { (0.26, 0.4, 1.2), (0.7, 0.74, 1.6), (0.64, 0.8, 1.0) }) b.Deco(V(x0 + lx * u, 0.0225 + u * 0.002, z0 + lz * v), V(w, 0.004, w), "gravel", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0xa89c88, CastShadow = false });
            Bits(b, cx + lx * 0.2, cz + lz * 0.24, 7, 1.1, 0.3); Bits(b, cx - lx * 0.24, cz - lz * 0.1, 5, 0.8, 0.2);
            Furnish(b, x0 + T / 2 + 0.06, z0 + T / 2 + 0.06, x1 - T / 2 - 0.06, z1 - T / 2 - 0.06, use);
            // Luz do céu pelo rombo e uma lâmpada pendurada pelo fio sob a laje.
            b.Shaft(V(cx + lx * 0.15, 4.2, cz + lz * 0.1), V(-0.45, -0.85, -0.25), 4.6, 1.6, 2.6, 0xffdcb0, 0.07);
            double lamp = z0 + lz * 0.18; b.Deco(V(cx, 2.72, lamp), V(0.02, 0.44, 0.02), "metalFlat", Flat(DARK)); b.Deco(V(cx, 2.45, lamp), V(0.13, 0.15, 0.13), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false }); b.Cyl(V(cx, 2.56, lamp), 0.3, 0.08, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = 0x4a5450 });
            b.Light(V(cx, 2.3, lamp), 0xffc890, 15, new LightOpts { Range = 7.5, Flicker = kind % 2 == 0 });
        }

        /// <summary>Alto quebrado de uma parede: pedaços de 2 m em alturas diferentes, alguns com vão de janela, topo em degraus de tijolo.</summary>
        private static void Ragged(LevelBuilder b, bool alongX, double line, double a, double z, string mat, int tint)
        {
            int n = (int)Math.Max(1, (z - a) / 2); double w = (z - a) / n;
            for (int i = 0; i < n; i++)
            {
                double o = a + (i + 0.5) * w, h = Hash(o, line) * 3.6; if (h < 0.7) { Piece(o - w * 0.2, w * 0.5, H, H + 0.3 + h * 0.4, false); continue; }
                void Piece(double at, double len, double y0, double y1, bool hard = true) => b.Box(alongX ? V(at, (y0 + y1) / 2, line) : V(line, (y0 + y1) / 2, at), alongX ? V(len, y1 - y0, T) : V(T, y1 - y0, len), hard ? mat : "brick", new SolidOpts { Tint = hard ? tint : 0xa89888, Collider = hard ? SolidCollider.World : SolidCollider.None });
                if (i % 2 == 1 && h > 2.3) { Piece(o - w * 0.36, w * 0.28, H, H + h); Piece(o + w * 0.36, w * 0.28, H, H + h); Piece(o, w * 0.44, H, H + 0.9); Piece(o, w * 0.44, H + 2.2, H + h); b.Deco(alongX ? V(o, H + 0.92, line) : V(line, H + 0.92, o), alongX ? V(w * 0.52, 0.08, T + 0.16) : V(T + 0.16, 0.08, w * 0.52), "concrete", Tint(TRIM)); }
                else { Piece(o, w, H, H + h); Piece(o - w * 0.18, w * 0.42, H + h, H + h + 0.34, false); }
            }
            b.Deco(alongX ? V((a + z) / 2, H - 0.06, line) : V(line, H - 0.06, (a + z) / 2), alongX ? V(z - a + 0.06, 0.16, T + 0.1) : V(T + 0.1, 0.16, z - a + 0.06), "concrete", Tint(TRIM));
        }

        private static void Slabs(LevelBuilder b, double x0, double z0, double x1, double z1, string mat, int tint, int paper)
        {
            double lx = x1 - x0, lz = z1 - z0, edge = z0 + lz * 0.3; bool west = Hash(x0, z1) < 0.5; int k = west ? 1 : -1; double corner = west ? x0 : x1;
            b.Block(x0 + 0.15, 2.96, z0 + 0.15, x1 - 0.15, 3.16, edge, "concreteWorn", Tint(0xa8a298)); Rebars(b, (x0 + x1) / 2, 3.04, edge, lx - 1, 0, (int)(lx * 0.9), 0.6);
            for (double x = x0 + 1.6; x < x1 - 1; x += 2.4) b.Deco(V(x, 2.84, (z0 + edge) / 2 + 0.08), V(0.2, 0.24, edge - z0 - 0.2), "concrete", Tint(0x9a9488));
            // Pedaço de laje dobrado para baixo e fios soltos.
            b.Deco(V(x0 + lx * 0.7, 2.55, edge + 0.34), V(1.7, 0.18, 1.1), "concreteWorn", new SolidOpts { Rx = 0.95, Tint = DUST }); Cable(b, V(x0 + lx * 0.3, 2.94, edge), V(x0 + lx * 0.36, 1.7, edge + 0.7), 0.1, 3);
            // Canto oposto: laje menor, com o cômodo de cima ainda de pé.
            double a = corner + k * 0.15, c = corner + k * lx * 0.34, back = z1 - 0.15, front = z1 - lz * 0.32;
            b.Block(Math.Min(a, c), 2.96, front, Math.Max(a, c), 3.16, back, "concreteWorn", Tint(0xa8a298)); Rebars(b, c, 3.04, (front + back) / 2, back - front - 0.4, k * Math.PI / 2, 4, 0.6); Rebars(b, (a + c) / 2, 3.04, front, lx * 0.3, Math.PI, 4, 0.5);
            b.Deco(V(corner, H + 1.5, (front + z1) / 2 + 0.1), V(0.34, 3, z1 - front - 0.2), mat, Tint(tint)); b.Deco(V((a + c) / 2, H + 1.3, z1), V(lx * 0.32, 2.6, 0.34), mat, Tint(tint)); b.Deco(V(corner + k * 0.6, H + 2.75, z1), V(1.1, 0.4, 0.33), "brick", Tint(0xa89888)); b.Deco(V(corner, H + 3.2, z1 - 0.7), V(0.33, 0.5, 1.3), "brick", Tint(0xa89888));
            int upper = Hash(x1, z0) < 0.5 ? 0x7f9aa0 : 0xb08a6a; b.Deco(V(corner + k * 0.19, H + 1.3, (front + z1) / 2 + 0.05), V(0.03, 2.5, z1 - front - 0.4), "plaster", Tint(upper)); b.Deco(V((a + c) / 2, H + 1.2, z1 - 0.19), V(lx * 0.3, 2.3, 0.03), "plaster", Tint(upper));
            b.Deco(V(corner + k * 0.22, H + 1.4, (front + z1) / 2), V(0.03, 1.1, 0.9), "windowDark"); b.Deco(V(corner + k * 0.85, H + 0.3, z1 - 1.2), V(1.0, 0.4, 1.8), "canvas", Tint(0x8a7a68)); b.Deco(V(corner + k * 0.85, H + 0.45, z1 - 0.3), V(1.0, 0.8, 0.07), "wood", Tint(WOOD)); if (lx > 9) b.Deco(V(corner + k * 2.2, H + 0.85, z1 - 0.48), V(1.0, 1.7, 0.5), "wood", new SolidOpts { Tint = WOOD, Rz = 0.05 });
            // Cortina rasgada na borda.
            b.Deco(V(c - k * 0.05, 2.35, front + 0.6), V(0.03, 1.2, 0.9), "canvas", new SolidOpts { Tint = 0x7a4a3c, Rz = 0.05 });
        }

        // ------------------------------------------------------------ mobília

        /// <summary>Canto do cômodo: `U` corre ao longo de X e `V` ao longo de Z, sempre para dentro.</summary>
        private sealed class Corner
        {
            private readonly LevelBuilder _b; private readonly double _x, _z; public readonly int Sx, Sz; public readonly double Seed;
            public Corner(LevelBuilder b, double x, double z, int sx, int sz) { _b = b; _x = x; _z = z; Sx = sx; Sz = sz; Seed = Hash(x, z); }
            public void Box(double u, double y, double v, double su, double sy, double sv, string mat, int tint, double tip = 0, double ry = 0, bool shadow = true) => _b.Deco(V(_x + Sx * u, y, _z + Sz * v), V(su, sy, sv), mat, new SolidOpts { Tint = tint, Rz = tip * Sx, Ry = ry, CastShadow = shadow });
            public void Pitch(double u, double y, double v, double su, double sy, double sv, string mat, int tint, double tip) => _b.Deco(V(_x + Sx * u, y, _z + Sz * v), V(su, sy, sv), mat, new SolidOpts { Tint = tint, Rx = tip * Sz });
            public void Cyl(double u, double y, double v, double d, double h, string mat, int tint, bool flat = false) => _b.Cyl(V(_x + Sx * u, y, _z + Sz * v), d, h, mat, new SolidOpts { Collider = SolidCollider.None, Tint = tint, Rx = flat ? Math.PI / 2 : 0 });
            public void Hard(double u0, double v0, double u1, double v1, double h) { double x0 = _x + Sx * u0, x1 = _x + Sx * u1, z0 = _z + Sz * v0, z1 = _z + Sz * v1; _b.Clip(Math.Min(x0, x1), 0, Math.Min(z0, z1), Math.Max(x0, x1), h, Math.Max(z0, z1), SolidCollider.World); }
            public void Prop(string id, double u, double v, double deg = 0, double y = 0) => _b.Prop(id, _x + Sx * u, y, _z + Sz * v, deg);
            /// <summary>Giro para um objeto com as costas na parede do lado Z.</summary>
            public double BackZ => Sz > 0 ? 0 : 180;
            public double BackX => Sx > 0 ? 90 : -90;
        }

        private static readonly string[] Sets = { "kitchen bed living bed", "desk files desk meeting", "shelves till shelves store", "store store bench store", "ward desk ward wait", "tables bar tables kitchen", "bench tyres store files", "class class files class" };

        private static void Furnish(LevelBuilder b, double x0, double z0, double x1, double z1, RuinUse use)
        {
            string[] set = Sets[(int)use].Split(' '); int turn = (int)(Hash(x0, z1) * 4);
            for (int i = 0; i < 4; i++) { int sx = i % 2 == 0 ? 1 : -1, sz = i < 2 ? 1 : -1; Set(new Corner(b, sx > 0 ? x0 : x1, sz > 0 ? z0 : z1, sx, sz), set[(i + turn) % 4]); }
        }

        private static void Set(Corner c, string kind)
        {
            const int STEEL = 0x7c8482, WHITE = 0xc4c2b6; double s = c.Seed;
            switch (kind)
            {
                case "kitchen":
                    // Bancada ao longo de Z, fogão, pia e armário que despencou.
                    c.Hard(0, 0.1, 0.62, 2.3, 0.92); c.Box(0.31, 0.44, 0.85, 0.6, 0.88, 1.5, "wood", 0x9a8a6c); c.Box(0.32, 0.9, 0.85, 0.66, 0.05, 1.56, "stone", 0xb0aca0); c.Box(0.33, 0.93, 0.7, 0.4, 0.02, 0.5, "metalFlat", 0x4a4e4e); c.Box(0.12, 1.06, 0.7, 0.04, 0.26, 0.04, "metalFlat", STEEL);
                    c.Box(0.31, 0.45, 1.95, 0.6, 0.9, 0.62, "paintedSteel", WHITE); c.Box(0.625, 0.4, 1.95, 0.02, 0.5, 0.46, "flat", SOOT); foreach (int k in Sides) foreach (int q in Sides) c.Cyl(0.31 + k * 0.14, 0.915, 1.95 + q * 0.15, 0.17, 0.02, "metalFlat", 0x2a2a28);
                    c.Box(1.1, 0.26, 0.5, 0.8, 0.5, 0.36, "wood", 0x9a8a6c, 0.5, 0.4); c.Prop("cafe_table", 1.75, 2.3, s * 40); c.Prop("cafe_chair", 2.4, 1.6, 200); c.Prop("bucket_wood", 1.0, 1.5); break;
                case "bed":
                    c.Hard(0.05, 0.15, 1.15, 2.2, 0.55); foreach (double v in new[] { 0.12, 2.18 }) c.Box(0.6, 0.5, v, 1.12, v < 1 ? 1.0 : 0.6, 0.06, "metalFlat", 0x4a4038); c.Box(0.6, 0.3, 1.15, 1.06, 0.1, 2.0, "metalFlat", 0x5a4a40); c.Pitch(0.62, 0.45, 1.2, 1.0, 0.2, 1.9, "canvas", 0x9a8c78, 0.03); c.Box(0.6, 0.6, 0.42, 0.7, 0.12, 0.4, "canvas", 0xb0a690, 0.06); c.Box(0.95, 0.42, 1.75, 0.7, 0.36, 1.0, "canvas", 0x5a4a52, 0.12);
                    c.Hard(1.75, 0, 2.75, 0.5, 1.9); c.Box(2.25, 0.95, 0.26, 1.0, 1.9, 0.5, "wood", WOOD); c.Box(2.25, 1.0, 0.52, 0.9, 1.7, 0.02, "flat", DARK); c.Box(2.75, 0.95, 0.76, 0.04, 1.75, 0.46, "wood", 0x8a7050); c.Box(1.7, 0.16, 0.95, 0.5, 0.06, 0.34, "wood", 0x8a7050, 0.2, 0.7); c.Box(2.2, 0.05, 1.3, 0.8, 0.06, 0.5, "canvas", 0x6a5a62, 0, 1.1, false); c.Prop("cardboard_box_01", 1.5, 0.35, 30); break;
                case "living":
                    c.Hard(0.05, 0.1, 0.95, 2.1, 0.6); c.Box(0.5, 0.26, 1.1, 0.86, 0.34, 1.96, "canvas", 0x6a5648); c.Box(0.16, 0.6, 1.1, 0.22, 0.62, 1.96, "canvas", 0x5a483c); foreach (int k in Sides) c.Box(0.5, 0.42, 1.1 + k * 0.96, 0.86, 0.4, 0.2, "canvas", 0x5a483c); c.Box(0.55, 0.5, 0.7, 0.66, 0.15, 0.8, "canvas", 0x7a6656, 0.1); c.Box(1.0, 0.12, 1.75, 0.66, 0.15, 0.75, "canvas", 0x7a6656, 0.3, 0.5);
                    c.Box(1.6, 0.0235, 1.3, 1.7, 0.006, 2.2, "canvas", 0x7a4238, 0, 0.1, false); c.Prop("wooden_crate_01", 2.4, 0.45); c.Prop("television_02", 2.4, 0.42, c.BackZ + 20, 0.35); c.Prop("potted_plant_02", 0.42, 2.6); c.Pitch(1.7, 0.36, 0.09, 0.9, 0.66, 0.04, "wood", 0x8a7050, -0.18); c.Pitch(1.7, 0.36, 0.115, 0.78, 0.54, 0.02, "canvas", 0x5f7a80, -0.18); break;
                case "desk":
                    c.Prop("metal_office_desk", 1.2, 0.6, c.BackZ); c.Prop("classic_laptop", 1.0, 0.6, c.BackZ + 10, 0.79); c.Prop("cafe_chair", 1.2, 1.6, c.BackZ + 170); c.Prop("drawer_cabinet", 0.32, 2.0, c.BackX);
                    c.Box(2.35, 0.7, 0.8, 0.06, 1.4, 1.5, "canvas", 0x7a8488, 0.14); foreach (int k in Sides) c.Box(2.35, 0.02, 0.8 + k * 0.6, 0.5, 0.03, 0.06, "metalFlat", STEEL); for (int i = 0; i < 6; i++) c.Box(1.2 + Hash(i, s) * 1.6, 0.024 + i * 0.0006, 1.2 + Hash(s, i) * 1.4, 0.21, 0.003, 0.3, "flat", 0xc0bcae, 0, i * 1.3, false); c.Box(0.5, 0.82, 0.6, 0.26, 0.07, 0.34, "flat", 0x4a5a6a, 0, 0.2); break;
                case "files":
                    c.Prop("drawer_cabinet", 0.7, 0.32, c.BackZ); c.Prop("cardboard_box_01", 0.35, 1.0); c.Prop("cardboard_box_01", 0.4, 1.6, 20); c.Prop("cardboard_box_01", 0.36, 1.05, 70, 0.35);
                    // Estante tombada com pastas espalhadas.
                    c.Hard(1.6, 0.05, 2.7, 0.8, 0.42); c.Box(2.15, 0.21, 0.42, 1.1, 0.04, 1.7, "wood", WOOD, 0.1); c.Box(2.15, 0.33, -0.0 + 0.42, 1.1, 0.3, 0.05, "wood", 0x8a7050); foreach (double v in new[] { -0.36, 0.36, 0.78 }) c.Box(2.15, 0.3, 0.42 + v, 1.08, 0.28, 0.04, "wood", 0x8a7050, 0.08); for (int i = 0; i < 9; i++) c.Box(1.5 + Hash(i, s) * 1.5, 0.05 + Hash(i, 3) * 0.05, 1.3 + Hash(s, i) * 1.0, 0.24, 0.06, 0.31, "flat", new[] { 0x3a5a78, 0x7a3a30, 0x4a6a4a, 0xb0a890 }[i % 4], (Hash(i, 7) - 0.5) * 0.6, i * 0.9, false); break;
                case "meeting":
                    c.Prop("cafe_table", 1.4, 1.5); c.Prop("cafe_chair", 0.7, 1.5, 90); c.Prop("cafe_chair", 1.4, 2.4, 170); c.Pitch(1.4, 1.1, 0.08, 1.8, 1.1, 0.05, "plasterClean", 0xd0cec4, -0.05); foreach (int k in Sides) c.Box(1.4, 1.1 + k * 0.56, 0.1, 1.86, 0.05, 0.07, "metalFlat", STEEL); c.Box(1.1, 1.3, 0.12, 0.7, 0.03, 0.01, "flat", 0x2a4a7a, 0.2); c.Box(1.6, 1.0, 0.12, 0.5, 0.03, 0.01, "flat", 0x8a2a2a, -0.3); c.Prop("potted_plant_02", 0.4, 0.45); c.Prop("cardboard_box_01", 2.6, 0.4, 15); break;
                case "shelves":
                    c.Prop("steel_frame_shelves_01", 0.75, 0.3, c.BackZ); c.Prop("steel_frame_shelves_01", 1.95, 0.3, c.BackZ);
                    c.Hard(0.05, 1.5, 0.6, 3.2, 0.5); c.Box(0.32, 0.45, 2.35, 0.05, 0.9, 1.7, "metalFlat", 0x8a8c84, -0.5); for (int i = 0; i < 4; i++) c.Box(0.26 + i * 0.1, 0.2 + i * 0.16, 2.35, 0.4, 0.03, 1.66, "metalFlat", 0x9a9c94, -0.5);
                    for (int i = 0; i < 12; i++) { double u = 0.9 + Hash(i, s) * 1.6, v = 0.9 + Hash(s, i) * 1.7; if (i % 3 == 0) c.Cyl(u, 0.07, v, 0.1, 0.14, "paintedSteel", new[] { 0x9a3a2a, 0x3a6a7a, 0xb0903a, 0x4a6a4a }[i % 4], i % 2 == 0); else c.Box(u, 0.08, v, 0.17, 0.12, 0.09, "flat", new[] { 0xa86a3a, 0x8a3a3a, 0x4a5a7a, 0xb0a47a }[i % 4], 0, i, false); }
                    c.Prop("plastic_crate_02", 2.6, 1.2, 25); break;
                case "till":
                    c.Hard(0.1, 1.5, 2.3, 2.1, 1.0); c.Box(1.2, 0.48, 1.8, 2.2, 0.96, 0.58, "wood", 0x7a5a42); c.Box(1.2, 0.98, 1.8, 2.3, 0.05, 0.68, "stone", 0xa8a498); c.Box(1.7, 1.12, 1.8, 0.38, 0.22, 0.36, "paintedSteel", 0x4a5054); c.Pitch(1.7, 1.3, 1.7, 0.3, 0.2, 0.04, "windowDark", 0xffffff, 0.4); c.Box(0.6, 1.1, 1.8, 0.7, 0.2, 0.5, "windowDark", 0xffffff); foreach (int k in new[] { 0, 1, 2 }) c.Box(1.2, 1.0 + k * 0.42, 0.14, 2.0, 0.04, 0.26, "wood", WOOD, k == 2 ? 0.14 : 0);
                    for (int i = 0; i < 8; i++) c.Cyl(0.4 + i * 0.22, 1.12 + (i % 2) * 0.42, 0.14, 0.08, 0.2, "paintedSteel", new[] { 0x5a7a4a, 0x8a4a2a, 0x3a5a6a }[i % 3]); c.Prop("cardboard_box_01", 0.5, 0.7, 10); c.Prop("trash_can", 2.7, 0.5, c.BackZ); break;
                case "store":
                    c.Prop("wooden_crate_01", 0.55, 0.4); c.Prop("wooden_crate_01", 0.55, 0.4, 20, 0.35); c.Prop("barrel_01", 1.45, 0.45); c.Prop("barrel_03", 0.42, 1.35, 30); c.Prop("worn_metal_rack", 2.4, 0.38, c.BackZ); c.Prop("plastic_crate_02", 1.3, 1.25, 35); c.Prop("cardboard_box_01", 0.4, 2.2, 80);
                    // Estrado encostado e saco furado.
                    for (int i = 0; i < 5; i++) c.Box(0.16, 0.22 + i * 0.2, 2.95, 0.03, 0.13, 1.0, "wood", 0x9a8058, 0.12); foreach (int k in Sides) c.Box(0.1, 0.6, 2.95 + k * 0.42, 0.08, 1.1, 0.08, "wood", 0x8a7050, 0.12); c.Prop("cement_bag", 1.2, 2.0, 40); c.Box(1.6, 0.03, 2.2, 0.7, 0.03, 0.5, "plasterClean", 0xb8b4aa, 0, 0.6, false); break;
                case "ward":
                    // Leito hospitalar, suporte de soro e cortina no trilho.
                    c.Hard(0.1, 0.2, 1.1, 2.3, 0.7); c.Box(0.6, 0.42, 1.25, 0.9, 0.08, 2.0, "paintedSteel", 0xb8bab2); c.Pitch(0.6, 0.55, 1.45, 0.86, 0.16, 1.5, "canvas", 0xa8b0a4, 0); c.Pitch(0.6, 0.76, 0.5, 0.86, 0.14, 0.75, "canvas", 0xb8beb2, 0.6); foreach (int k in Sides) { foreach (double v in new[] { 0.35, 2.15 }) c.Box(0.6 + k * 0.4, 0.2, v, 0.05, 0.4, 0.05, "metalFlat", STEEL); c.Box(0.6 + k * 0.46, 0.72, 1.3, 0.03, 0.04, 1.2, "metalFlat", 0xa8acaa); }
                    c.Box(1.4, 0.95, 0.4, 0.03, 1.9, 0.03, "metalFlat", 0xa8acaa, 0.1); c.Box(1.5, 1.7, 0.4, 0.14, 0.24, 0.05, "canvas", 0xc8d0c4, 0.1); c.Box(1.3, 2.2, 1.3, 0.04, 0.04, 2.4, "metalFlat", 0xa8acaa); c.Box(1.3, 1.4, 2.1, 0.05, 1.55, 0.7, "canvas", 0x7fa098, 0.03); c.Prop("medical_box", 1.9, 0.5, 30); c.Prop("medical_box", 1.9, 1.1, 100); c.Box(2.3, 0.4, 0.35, 0.6, 0.8, 0.44, "paintedSteel", 0xb0b4ac); c.Hard(2.0, 0.12, 2.6, 0.58, 0.8); c.Box(2.3, 0.9, 0.35, 0.3, 0.2, 0.26, "flat", 0x3a4246, 0.1); break;
                case "wait":
                    c.Prop("bench", 1.1, 0.45, c.BackZ); c.Prop("bench", 0.45, 2.0, c.BackX); c.Prop("potted_plant_02", 2.5, 0.42); c.Box(1.2, 1.7, 0.04, 1.0, 0.7, 0.03, "plasterClean", 0xc8c8bc, 0.08); foreach (bool up in new[] { true, false }) c.Box(1.2, 1.7, 0.062, up ? 0.14 : 0.42, up ? 0.42 : 0.14, 0.012, "flat", 0xa02a24, 0.08); c.Prop("trash_can", 2.55, 1.25, c.BackX); c.Prop("cardboard_box_01", 1.7, 1.5, 40); break;
                case "tables":
                    c.Prop("cafe_table", 0.8, 0.9); c.Prop("cafe_chair", 0.8, 1.7, 175); c.Prop("cafe_chair", 1.6, 0.9, -80); c.Prop("cafe_table", 0.75, 2.75, 20);
                    // Mesa virada, com os pés para o lado.
                    c.Hard(2.0, 1.5, 2.2, 2.3, 0.7); c.Box(2.1, 0.36, 1.9, 0.05, 0.72, 0.8, "wood", 0x7a5a42, 0.08); c.Box(2.42, 0.36, 1.9, 0.6, 0.07, 0.07, "metalFlat", 0x3a3c3a, 0.08); c.Box(2.72, 0.36, 1.9, 0.05, 0.5, 0.5, "metalFlat", 0x3a3c3a, 0.08); for (int i = 0; i < 6; i++) c.Cyl(1.2 + Hash(i, s) * 1.2, 0.035, 1.4 + Hash(s, i), 0.12, 0.03, "plasterClean", 0xc0bcb0); break;
                case "bar":
                    c.Hard(0.9, 0.1, 1.5, 2.7, 1.08); c.Box(1.2, 0.52, 1.4, 0.56, 1.04, 2.6, "woodDark", 0xa08468); c.Box(1.22, 1.06, 1.4, 0.7, 0.06, 2.7, "wood", 0x8a6a4a); for (int i = 0; i < 4; i++) c.Box(1.49, 0.55, 0.4 + i * 0.66, 0.02, 0.8, 0.5, "wood", 0x6a4e38); for (int k = 0; k < 3; k++) { c.Box(0.14, 1.0 + k * 0.45, 1.4, 0.26, 0.04, 2.3, "wood", WOOD, 0); for (int i = 0; i < 6; i++) if (Hash(i, k, s) > 0.35) c.Cyl(0.14, 1.14 + k * 0.45, 0.5 + i * 0.36, 0.075, 0.24, "paintedSteel", new[] { 0x3a5a3a, 0x6a4a2a, 0x8a8a7a }[(i + k) % 3]); }
                    foreach (double v in new[] { 0.7, 1.5, 2.3 }) { c.Cyl(1.95, 0.36, v, 0.06, 0.7, "metalFlat", STEEL); c.Cyl(1.95, 0.73, v, 0.34, 0.07, "canvas", 0x6a2f28); c.Cyl(1.95, 0.03, v, 0.36, 0.03, "metalFlat", STEEL); } break;
                case "bench":
                    c.Hard(0.05, 0.05, 2.35, 0.7, 0.92); c.Box(1.2, 0.88, 0.37, 2.3, 0.08, 0.66, "wood", 0x8a7050); foreach (double u in new[] { 0.2, 2.2 }) c.Box(u, 0.42, 0.37, 0.1, 0.84, 0.56, "paintedSteel", 0x4a5a5a); c.Box(1.2, 0.28, 0.37, 2.0, 0.04, 0.5, "wood", WOOD); c.Box(1.2, 1.55, 0.04, 2.0, 0.8, 0.03, "wood", 0x9a8a6a); for (int i = 0; i < 7; i++) c.Box(0.4 + i * 0.26, 1.55 + (i % 3) * 0.12, 0.07, 0.05, 0.3, 0.03, "metalFlat", i % 2 == 0 ? 0x8a3a2a : 0x6a7070, (Hash(i, s) - 0.5) * 0.7); c.Box(0.5, 1.02, 0.36, 0.16, 0.2, 0.34, "metalFlat", 0x3a5a6a); c.Box(1.6, 0.97, 0.4, 0.4, 0.1, 0.2, "paintedSteel", 0x8a3a2a, 0.1);
                    c.Prop("metal_tool_chest", 2.8, 0.36, c.BackZ); c.Prop("barrel_01", 0.45, 1.3); c.Prop("plastic_crate_02", 0.5, 2.1, 80); break;
                case "tyres":
                    foreach (var (u, v, n) in new[] { (0.45, 0.45, 4), (1.15, 0.42, 3), (0.42, 1.2, 2) }) { c.Hard(u - 0.3, v - 0.3, u + 0.3, v + 0.3, n * 0.2); for (int i = 0; i < n; i++) { c.Cyl(u + (i % 2) * 0.04, 0.1 + i * 0.2, v, 0.64, 0.19, "rubber", 0x2e2c2a); c.Cyl(u + (i % 2) * 0.04, 0.1 + i * 0.2, v, 0.34, 0.196, "flat", DARK); } }
                    // Motor no guincho.
                    c.Hard(1.9, 0.3, 2.6, 0.9, 1.0); foreach (int k in Sides) { c.Box(2.25 + k * 0.5, 1.0, 0.6, 0.07, 2.0, 0.07, "paintedSteel", 0xa07a2a); c.Box(2.25 + k * 0.5, 0.05, 0.6, 0.08, 0.08, 1.0, "paintedSteel", 0xa07a2a); } c.Box(2.25, 2.0, 0.6, 1.1, 0.09, 0.09, "paintedSteel", 0xa07a2a); c.Box(2.25, 1.5, 0.6, 0.02, 0.95, 0.02, "metalFlat", 0x3a3a38); c.Box(2.25, 0.8, 0.6, 0.6, 0.42, 0.45, "rustSteel", 0x7a6a5a, 0.08); c.Box(2.25, 1.03, 0.6, 0.5, 0.1, 0.3, "metalFlat", 0x5a5a56, 0.08); c.Box(2.2, 0.0235, 0.8, 1.3, 0.005, 1.1, "flat", 0x2a2622, 0, 0.4, false); break;
                default:
                    // Carteiras em fila, uma virada, e quadro-negro.
                    foreach (var (u, v, tip) in new[] { (0.75, 1.1, 0.0), (1.95, 1.1, 0.0), (0.75, 2.4, 0.0), (1.95, 2.5, 1.45) })
                    {
                        if (tip == 0) c.Hard(u - 0.32, v - 0.24, u + 0.32, v + 0.24, 0.72); double y = tip == 0 ? 0.72 : 0.36; c.Box(u, y, v, 0.66, 0.04, 0.48, "wood", 0xa08660, tip); if (tip == 0) foreach (int k in Sides) c.Box(u + k * 0.29, 0.35, v, 0.04, 0.7, 0.42, "metalFlat", 0x4a5a5a); else c.Box(u + 0.36, 0.3, v, 0.7, 0.04, 0.42, "metalFlat", 0x4a5a5a);
                        c.Box(u, 0.42, v + 0.55, 0.4, 0.04, 0.38, "wood", 0x9a7a52, tip == 0 ? 0 : 0.8); c.Box(u, 0.66, v + 0.74, 0.4, 0.3, 0.03, "wood", 0x9a7a52); c.Box(u, 0.21, v + 0.55, 0.36, 0.42, 0.34, "metalFlat", 0x3f4a48);
                    }
                    c.Box(1.35, 1.6, 0.05, 2.2, 1.1, 0.04, "flat", 0x2f4238); foreach (int k in Sides) c.Box(1.35, 1.6 + k * 0.57, 0.06, 2.3, 0.06, 0.06, "wood", WOOD); c.Box(1.1, 1.75, 0.075, 0.8, 0.02, 0.006, "flat", 0xb8bcb0, 0.05); c.Box(1.5, 1.55, 0.075, 0.6, 0.02, 0.006, "flat", 0xb8bcb0, -0.04); break;
            }
        }
    }
}
