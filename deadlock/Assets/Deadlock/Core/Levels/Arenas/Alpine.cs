using System;
using System.Collections.Generic;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;

namespace Deadlock.Core
{
    /// <summary>Peças de vila de montanha: casas em que se entra, telhado de duas águas, pinheiro, muro, lenha, fardo e nascimentos. Nada aqui sorteia.</summary>
    public static class Alpine
    {
        public const int TIMBER = 0x8a6a4c, DARK = 0x5b4636, PINE = 0x2c4434, BARK = 0x5a4636, HAY = 0xc9a85a;
        /// <summary>Pé-direito de um andar, com a laje.</summary>
        public const double Story = 3;
        private const double Pitch = 0.55;

        /// <summary>Casa: paredes, portas nos lados pedidos ("nswe"), janelas, andar de cima com escada, telhado e luz quente.</summary>
        public static void House(LevelBuilder b, double x0, double z0, double x1, double z1, double y, int floors, string mat, string doors, int tint = 0xffffff, bool light = true)
        {
            bool longX = x1 - x0 >= z1 - z0;
            // Escada encostada numa parede comprida sem porta.
            char stair = floors < 2 ? ' ' : longX ? (doors.IndexOf('n') < 0 ? 'n' : 's') : (doors.IndexOf('w') < 0 ? 'w' : 'e');
            b.Deco(V((x0 + x1) / 2, y + 0.015, (z0 + z1) / 2), V(x1 - x0 - 0.3, 0.03, z1 - z0 - 0.3), "woodFloor");
            for (int f = 0; f < floors; f++)
            {
                double at = y + f * Story, h = f == floors - 1 ? Story + 0.2 : Story;
                Face(b, x0 - 0.15, z0, x1 + 0.15, z0, at, h, mat, tint, f, doors.IndexOf('n') >= 0, stair == 'n');
                Face(b, x0 - 0.15, z1, x1 + 0.15, z1, at, h, mat, tint, f, doors.IndexOf('s') >= 0, stair == 's');
                Face(b, x0, z0 + 0.15, x0, z1 - 0.15, at, h, mat, tint, f, doors.IndexOf('w') >= 0, stair == 'w');
                Face(b, x1, z0 + 0.15, x1, z1 - 0.15, at, h, mat, tint, f, doors.IndexOf('e') >= 0, stair == 'e');
            }
            if (floors == 2) Upstairs(b, x0, z0, x1, z1, y, stair);
            // Cantos de madeira e faixa entre os andares.
            foreach (double x in new[] { x0, x1 }) foreach (double z in new[] { z0, z1 }) b.Deco(V(x, y + floors * Story / 2, z), V(0.38, floors * Story, 0.38), "woodDark");
            if (floors == 2) { foreach (double z in new[] { z0, z1 }) b.Deco(V((x0 + x1) / 2, y + Story - 0.1, z), V(x1 - x0 + 0.4, 0.2, 0.36), "woodDark"); foreach (double x in new[] { x0, x1 }) b.Deco(V(x, y + Story - 0.1, (z0 + z1) / 2), V(0.36, 0.2, z1 - z0 + 0.4), "woodDark"); }
            Roof(b, x0, z0, x1, z1, y + floors * Story + 0.2, mat, tint);
            if (!light) return;
            double top = y + Story - 0.35;
            b.Deco(V((x0 + x1) / 2, top + 0.02, (z0 + z1) / 2), V(0.5, 0.06, 0.5), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false });
            b.Light(V((x0 + x1) / 2, top - 0.2, (z0 + z1) / 2), 0xffb060, 30, new LightOpts { Range = 9 });
        }

        private static void Face(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double h, string mat, int tint, int floor, bool door, bool blind)
        {
            double len = Math.Max(Math.Abs(x1 - x0), Math.Abs(z1 - z0));
            var gaps = new List<Gap>();
            double mid = len / 2;
            if (door && floor == 0) gaps.Add(new Gap { A = mid - 0.7, B = mid + 0.7, Y1 = 2.4, Ajar = true, Door = "wood" });
            // Parede da escada não tem janela.
            if (!blind)
            {
                int n = (int)Math.Floor((len - 1.2) / 3);
                for (int i = 0; i < n; i++)
                {
                    double c = len / 2 + (i - (n - 1) / 2.0) * 3;
                    if (floor == 0 && door && Math.Abs(c - mid) < 1.8) continue;
                    // Térreo alterna vidro e vão aberto; em cima tudo aberto, para atirar.
                    gaps.Add(floor == 0 && i % 2 == 0 ? Window(c - 0.6, c + 0.6, 1.05, 2.2) : Sill(c - 0.6, c + 0.6, 1.05, 2.2));
                }
            }
            b.Wall(x0, z0, x1, z1, y, h, mat, new SolidOpts { T = 0.3, Tint = tint, Gaps = gaps.ToArray() });
            // Venezianas abertas, só desenho.
            bool ax = z0 == z1;
            foreach (var g in gaps)
            {
                if (g.Y0 == null) continue;
                foreach (int k in new[] { -1, 1 })
                {
                    double o = k < 0 ? g.A - 0.24 : g.B + 0.24, m = (ax ? x0 : z0) + o;
                    b.Deco(ax ? V(m, y + 1.62, z0) : V(x0, y + 1.62, m), ax ? V(0.42, 1.2, 0.38) : V(0.38, 1.2, 0.42), "woodDark");
                }
                double s = (ax ? x0 : z0) + (g.A + g.B) / 2;
                b.Deco(ax ? V(s, y + 1.02, z0) : V(x0, y + 1.02, s), ax ? V(1.35, 0.08, 0.44) : V(0.44, 0.08, 1.35), "snow");
            }
        }

        private static void Upstairs(LevelBuilder b, double x0, double z0, double x1, double z1, double y, char side)
        {
            const double W = 1.3, Run = 4.4;
            double top = y + Story, a = x0 + 0.15, c = z0 + 0.15, d = x1 - 0.15, e = z1 - 0.15;
            if (side == 'n' || side == 's')
            {
                double z = side == 'n' ? c + W / 2 : e - W / 2, from = (x0 + x1) / 2 - Run / 2;
                b.Stairs(from, z, "+x", W, y, top, Run, "woodDark");
                Slab(b, a, c, d, e, top, "woodFloor", from, side == 'n' ? c : e - W, from + Run, side == 'n' ? c + W : e);
                double edge = side == 'n' ? c + W : e - W;
                b.Rail(from, edge, from + Run, edge, top);
            }
            else
            {
                double x = side == 'w' ? a + W / 2 : d - W / 2, from = (z0 + z1) / 2 - Run / 2;
                b.Stairs(x, from, "+z", W, y, top, Run, "woodDark");
                Slab(b, a, c, d, e, top, "woodFloor", side == 'w' ? a : d - W, from, side == 'w' ? a + W : d, from + Run);
                double edge = side == 'w' ? a + W : d - W;
                b.Rail(edge, from, edge, from + Run, top);
            }
        }

        /// <summary>Telhado de duas águas com neve, cumeeira no lado comprido, empenas, chaminé e janela acesa no sótão.</summary>
        public static void Roof(LevelBuilder b, double x0, double z0, double x1, double z1, double y, string mat, int tint = 0xffffff, bool chimney = true)
        {
            bool longX = x1 - x0 >= z1 - z0;
            double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, half = (longX ? z1 - z0 : x1 - x0) / 2, span = half + 0.55, len = (longX ? x1 - x0 : z1 - z0) + 0.9;
            double t = Math.Tan(Pitch), slope = span / Math.Cos(Pitch), rise = span * t, low = y - 0.55 * t + 0.1;
            foreach (int k in new[] { -1, 1 })
            {
                double o = k * span / 2, ry = longX ? (k > 0 ? 0 : Math.PI) : (k > 0 ? Math.PI / 2 : -Math.PI / 2);
                Vec3 p = longX ? V(cx, low + rise / 2, cz + o) : V(cx + o, low + rise / 2, cz);
                b.Box(p, V(len, 0.14, slope), "woodDark", new SolidOpts { Rx = Pitch, Ry = ry });
                b.Box(V(p.X, p.Y + 0.11, p.Z), V(len - 0.1, 0.1, slope), "snow", new SolidOpts { Rx = Pitch, Ry = ry, Collider = SolidCollider.None });
            }
            b.Deco(V(cx, low + rise + 0.1, cz), longX ? V(len, 0.14, 0.3) : V(0.3, 0.14, len), "snow");
            const int Steps = 6;
            double peak = low + rise - y - 0.12, sh = peak / Steps;
            for (int i = 0; i < Steps; i++)
            {
                double w = 2 * Math.Min(half, span - (y - low + (i + 0.5) * sh + 0.06) / t);
                if (w < 0.2) continue;
                foreach (int k in new[] { -1, 1 })
                    b.Box(longX ? V(cx + k * (x1 - x0) / 2, y + (i + 0.5) * sh, cz) : V(cx, y + (i + 0.5) * sh, cz + k * (z1 - z0) / 2),
                        longX ? V(0.28, sh, w) : V(w, sh, 0.28), mat, new SolidOpts { Tint = tint });
            }
            foreach (int k in new[] { -1, 1 })
            {
                Vec3 g = longX ? V(cx + k * ((x1 - x0) / 2 + 0.16), y + peak * 0.32, cz) : V(cx, y + peak * 0.32, cz + k * ((z1 - z0) / 2 + 0.16));
                b.Deco(g, longX ? V(0.05, 0.6, 0.7) : V(0.7, 0.6, 0.05), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false, Tint = 0xc89060 });
                b.Deco(g, longX ? V(0.09, 0.66, 0.07) : V(0.07, 0.66, 0.09), "woodDark"); b.Deco(g, longX ? V(0.09, 0.07, 0.76) : V(0.76, 0.07, 0.09), "woodDark");
            }
            if (!chimney) return;
            double chx = longX ? x0 + (x1 - x0) * 0.22 : cx + half * 0.45, chz = longX ? cz + half * 0.45 : z0 + (z1 - z0) * 0.22, ch = low + rise + 0.5;
            b.Block(chx - 0.32, y, chz - 0.32, chx + 0.32, ch, chz + 0.32, "stoneBlocks");
            b.Block(chx - 0.4, ch, chz - 0.4, chx + 0.4, ch + 0.14, chz + 0.4, "snow");
        }

        /// <summary>Muro de pedra com neve em cima.</summary>
        public static void StoneWall(LevelBuilder b, double x0, double z0, double x1, double z1, double y = 0, double h = 1.1)
        {
            b.Wall(x0, z0, x1, z1, y, h, "stoneStacked", new SolidOpts { T = 0.45 });
            bool ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0);
            b.Deco(V((x0 + x1) / 2, y + h + 0.05, (z0 + z1) / 2), ax ? V(Math.Abs(x1 - x0) + 0.06, 0.1, 0.52) : V(0.52, 0.1, Math.Abs(z1 - z0) + 0.06), "snow");
        }

        /// <summary>Cerca de madeira: barra o corpo, deixa a bala passar.</summary>
        public static void Fence(LevelBuilder b, double x0, double z0, double x1, double z1, double y = 0)
        {
            bool ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0);
            double len = ax ? Math.Abs(x1 - x0) : Math.Abs(z1 - z0); int n = (int)Math.Max(1, JsMath.Round(len / 2));
            for (int i = 0; i <= n; i++) { double px = x0 + (x1 - x0) * i / n, pz = z0 + (z1 - z0) * i / n; b.Deco(V(px, y + 0.6, pz), V(0.14, 1.2, 0.14), "woodDark"); b.Deco(V(px, y + 1.24, pz), V(0.18, 0.08, 0.18), "snow"); }
            foreach (double h in new[] { 0.5, 0.95 }) b.Deco(V((x0 + x1) / 2, y + h, (z0 + z1) / 2), ax ? V(len, 0.12, 0.06) : V(0.06, 0.12, len), "wood");
            b.Clip(Math.Min(x0, x1) - (ax ? 0 : 0.08), y, Math.Min(z0, z1) - (ax ? 0.08 : 0), Math.Max(x0, x1) + (ax ? 0 : 0.08), y + 1.2, Math.Max(z0, z1) + (ax ? 0.08 : 0));
        }

        /// <summary>Pinheiro nevado: tronco que para bala e copa só de desenho, acima da cabeça.</summary>
        public static void Pine(LevelBuilder b, double x, double z, double y = 0, double h = 7)
        {
            b.Cyl(V(x, y + h * 0.3, z), 0.42, h * 0.6, "woodDark", new SolidOpts { Tint = BARK });
            double w = h * 0.5, turn = (x * 37 + z * 17) % 6;
            for (int i = 0; i < 5; i++)
            {
                double at = y + 1.7 + i * (h - 2) / 5, s = w * (1 - i * 0.17);
                foreach (double r in new[] { 0.0, 0.78 }) b.Deco(V(x, at + r * 0.2, z), V(s, (h - 2) / 9, s), "canvas", new SolidOpts { Ry = turn + i * 0.5 + r, Tint = PINE });
                b.Deco(V(x, at + (h - 2) / 18 + 0.19, z), V(s * 0.72, 0.07, s * 0.72), "snow", new SolidOpts { Ry = turn + i * 0.5 });
            }
            b.Deco(V(x, y + h - 0.1, z), V(0.3, 0.7, 0.3), "canvas", new SolidOpts { Tint = PINE, Ry = turn });
        }

        /// <summary>Pilha de lenha: abrigo de agachado, com neve.</summary>
        public static void Logs(LevelBuilder b, double x, double z, double len, bool alongX, double y = 0, int rows = 3)
        {
            const double d = 0.42;
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < 3 - (r == rows - 1 ? 1 : 0); i++)
                {
                    double o = (i - 1) * d + (r == rows - 1 ? d / 2 : 0), h = y + d / 2 + r * (d - 0.03);
                    b.Cyl(alongX ? V(x, h, z + o) : V(x + o, h, z), d, len, "woodDark", new SolidOpts { Collider = SolidCollider.None, Rz = alongX ? Math.PI / 2 : 0, Rx = alongX ? 0 : Math.PI / 2, Tint = BARK });
                }
            double top = rows * (d - 0.03) + 0.04;
            b.Clip(x - (alongX ? len / 2 : 0.64), y, z - (alongX ? 0.64 : len / 2), x + (alongX ? len / 2 : 0.64), y + top, z + (alongX ? 0.64 : len / 2), SolidCollider.World);
            b.Deco(V(x, y + top + 0.03, z), alongX ? V(len - 0.2, 0.08, 0.7) : V(0.7, 0.08, len - 0.2), "snow");
        }

        /// <summary>Fardos de feno empilhados.</summary>
        public static void Hay(LevelBuilder b, double x, double z, double y = 0, bool alongX = true, bool tall = true)
        {
            void Bale(double dx, double dy) { double px = x + (alongX ? dx : 0), pz = z + (alongX ? 0 : dx); b.Box(V(px, y + dy + 0.35, pz), alongX ? V(1.15, 0.7, 0.75) : V(0.75, 0.7, 1.15), "canvas", Tint(HAY)); b.Deco(V(px, y + dy + 0.35, pz), alongX ? V(0.07, 0.72, 0.77) : V(0.77, 0.72, 0.07), "woodDark"); }
            Bale(-0.6, 0); Bale(0.6, 0); if (tall) Bale(0, 0.7);
        }

        /// <summary>Carroça de madeira: abrigo de peito.</summary>
        public static void Cart(LevelBuilder b, double x, double z, bool alongX, double y = 0)
        {
            void P(double l, double h, double w, double sl, double sh, double sw, string mat, bool solid = false, int tint = 0xffffff) =>
                b.Box(alongX ? V(x + l, y + h, z + w) : V(x + w, y + h, z + l), alongX ? V(sl, sh, sw) : V(sw, sh, sl), mat, new SolidOpts { Tint = tint, Collider = solid ? SolidCollider.World : SolidCollider.None });
            P(0, 0.6, 0, 2.6, 0.12, 1.4, "wood"); P(0, 0.32, 0, 2.2, 0.64, 1.1, "woodDark", true);
            foreach (int k in new[] { -1, 1 }) { P(0, 0.95, k * 0.66, 2.6, 0.58, 0.1, "woodDark", true); P(-0.7, 0.42, k * 0.8, 0.84, 0.84, 0.1, "woodDark", false, DARK); P(1.75, 0.62, k * 0.4, 1.0, 0.08, 0.08, "wood"); }
            P(-1.25, 0.95, 0, 0.1, 0.58, 1.3, "woodDark", true); P(0.2, 0.9, 0, 1.6, 0.48, 1.1, "canvas", true, 0xb8ab90); P(0.2, 1.17, 0, 1.5, 0.08, 1.0, "snow");
        }

        /// <summary>Escombro de rocha que serve de abrigo.</summary>
        public static void Rocks(LevelBuilder b, double x, double z, double y = 0, double turn = 0)
        {
            b.Prop("boulder_b", x, y, z, turn, 0.85);
        }

        /// <summary>Moita de três pinheiros baixos e cerrados, de 7 m: fecha a vista e o caminho.</summary>
        public static void Thicket(LevelBuilder b, double x, double z, double y, bool alongX)
        {
            // Miolo fechado, para não sobrar fresta entre os troncos.
            b.Box(V(x, y + 1.1, z), alongX ? V(5.2, 2.2, 0.5) : V(0.5, 2.2, 5.2), "canvas", Tint(PINE));
            for (int k = -1; k <= 1; k++)
            {
                double px = x + (alongX ? k * 2.3 : 0), pz = z + (alongX ? 0 : k * 2.3), turn = (px * 37 + pz * 17) % 6;
                for (int i = 0; i < 5; i++)
                {
                    double s = 2.5 - i * 0.42, at = y + i * 0.78;
                    b.Box(V(px, at + 0.4, pz), V(s * 0.72, 0.8, s * 0.72), "canvas", new SolidOpts { Tint = PINE, Ry = turn + i * 0.6 });
                    b.Deco(V(px, at + 0.4, pz), V(s, 0.34, s), "canvas", new SolidOpts { Tint = PINE, Ry = turn + i * 0.6 + 0.78 });
                    b.Deco(V(px, at + 0.6, pz), V(s * 0.86, 0.07, s * 0.86), "snow", new SolidOpts { Ry = turn + i * 0.6 + 0.78 });
                }
            }
        }

        /// <summary>Resto de parede de pedra, com o alto quebrado.</summary>
        public static void Ruin(LevelBuilder b, double x, double z, double y, bool alongX)
        {
            double[] heights = { 2.5, 3.1, 2.7, 2.2 };
            for (int i = 0; i < 4; i++)
            {
                double o = -2.625 + i * 1.75, px = x + (alongX ? o : 0), pz = z + (alongX ? 0 : o), h = heights[(i + (int)Math.Abs(x + z)) % 4];
                b.Box(V(px, y + h / 2, pz), alongX ? V(1.75, h, 0.55) : V(0.55, h, 1.75), "stoneRustic");
                b.Deco(V(px, y + h + 0.05, pz), alongX ? V(1.78, 0.1, 0.62) : V(0.62, 0.1, 1.78), "snow");
            }
        }

        /// <summary>Parede de rancho com beiral: tábuas, esteios e neve em cima.</summary>
        public static void Woodshed(LevelBuilder b, double x, double z, double y, bool alongX)
        {
            Vec3 At(double o, double h, double d = 0) => alongX ? V(x + o, y + h, z + d) : V(x + d, y + h, z + o);
            Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l);
            b.Box(At(0, 1.3), Size(7, 2.6, 0.25), "woodSiding", Tint(0xa88a68));
            foreach (double o in new[] { -3.4, 0, 3.4 }) b.Box(At(o, 1.4), Size(0.2, 2.8, 0.34), "woodDark");
            b.Deco(At(0, 2.85), Size(7.3, 0.12, 1.1), "woodDark"); b.Deco(At(0, 2.96), Size(7.2, 0.1, 1.0), "snow");
            foreach (double o in new[] { -1.8, 1.8 }) b.Deco(At(o, 0.45, 0.45), Size(1.6, 0.9, 0.5), "woodDark", Tint(BARK));
        }

        /// <summary>Lenha empilhada até acima da cabeça.</summary>
        public static void TallLogs(LevelBuilder b, double x, double z, double y, bool alongX) => Logs(b, x, z, 7, alongX, y, 6);

        /// <summary>Nascimentos em grade dentro do retângulo, só onde cabe uma pessoa.</summary>
        public static List<Vec3> Spots(LevelBuilder b, double x0, double z0, double x1, double z1, double y, int count)
        {
            bool Taken(double x, double z)
            {
                foreach (var s in b.Solids)
                {
                    if (s.Collider == SolidCollider.None || s.P.Y - s.S.Y / 2 > y + 1.8 || s.P.Y + s.S.Y / 2 < y + 0.25) continue;
                    double c = Math.Cos(s.Ry), n = Math.Sin(s.Ry), dx = x - s.P.X, dz = z - s.P.Z, lx = c * dx - n * dz, lz = n * dx + c * dz;
                    if (Math.Abs(lx) < s.S.X / 2 + 0.6 && Math.Abs(lz) < s.S.Z / 2 + 0.6) return true;
                }
                foreach (var p in b.Props)
                {
                    var info = Props.Get(p.Id);
                    if (info.Collider == SolidCollider.None && info.Mass <= 0 || Math.Abs(p.P.Y - y) > 1.5) continue;
                    double r = Math.Max(info.Size.X, info.Size.Z) * p.Scale / 2 + 0.6;
                    if (Math.Abs(x - p.P.X) < r && Math.Abs(z - p.P.Z) < r) return true;
                }
                return false;
            }
            var free = new List<Vec3>();
            for (double z = z0; z <= z1; z += 1.7) for (double x = x0; x <= x1; x += 1.7) if (!Taken(x, z)) free.Add(V(x, y, z));
            // Espalhados por toda a lista, não amontoados num canto.
            var list = new List<Vec3>();
            for (int i = 0; i < Math.Min(count, free.Count); i++) list.Add(free[i * free.Count / Math.Min(count, free.Count)]);
            return list;
        }
    }
}
