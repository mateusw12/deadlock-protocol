using System;
using System.Collections.Generic;
using System.Linq;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Noise;
using static Deadlock.Core.Kit;

namespace Deadlock.Core
{
    /// <summary>Acabamento de parede: rodapé, faixa, barrado e juntas de painel.</summary>
    public sealed class Trim { public int? Base, SeamTint; public (double Y, double H, int Tint)? Stripe; public (double H, int Tint)? Dado; public double? Seams; }

    public static class Details
    {
        private const int STEEL = 0x5a6360;
        private const int DARK = 0x33393a;
        private const int YELLOW = 0xd0a020;
        private const int RED = 0xa8321f;
        private const int WHITE = 0xdcdad0;
        private const int RUST = 0x5a3220;
        private const double H = Math.PI / 2d;
        /// <summary>Pilar de aço em perfil H, com chapa de base e proteção pintada.</summary>
        public static void HColumn(LevelBuilder b, double x, double z, double h, int tint = STEEL, double w = 0.36)
        {
            b.Box(V(x, h / 2d, z), V(w, h, w), "flat", new SolidOpts { Visible = false, Unlit = true });
            foreach (var k in new[] { -1d, 1d }) b.Deco(V(x + k * (w / 2d - 0.02), h / 2d, z), V(0.04, h, w), "paintedSteel", new SolidOpts { Tint = tint });
            b.Deco(V(x, h / 2d, z), V(w - 0.08, h, 0.035), "paintedSteel", new SolidOpts { Tint = tint });
            b.Deco(V(x, 0.02, z), V(w + 0.24, 0.04, w + 0.24), "metalFlat", new SolidOpts { Tint = DARK });
            foreach (var kx in new[] { -1d, 1d }) foreach (var kz in new[] { -1d, 1d }) b.Deco(V(x + kx * (w / 2d + 0.06), 0.06, z + kz * (w / 2d + 0.06)), V(0.05, 0.05, 0.05), "metalFlat", new SolidOpts { Tint = 0x8a8d8c });
            foreach (var k in new[] { -1d, 1d })
            {
                b.Deco(V(x + k * (w / 2d + 0.015), 0.62, z), V(0.03, 1.16, w + 0.06), "paintedSteel", new SolidOpts { Tint = YELLOW });
                foreach (var y in new[] { 0.3, 0.62, 0.94 }) b.Deco(V(x + k * (w / 2d + 0.032), y, z), V(0.01, 0.13, w + 0.062), "flat", new SolidOpts { Tint = 0x1c1d1c });
            }
            b.Deco(V(x, h - 0.25, z), V(w + 0.5, 0.05, w), "paintedSteel", new SolidOpts { Tint = tint });
        }

        /// <summary>Faixa zebrada no piso, ao longo de X ou de Z.</summary>
        public static void Hazard(LevelBuilder b, double x0, double z0, double x1, double z1, double y = 0d)
        {
            var ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0);
            double len = ax ? x1 - x0 : z1 - z0;
            double n = JsMath.Round(Math.Abs(len) / 0.5);
            b.Deco(V((x0 + x1) / 2d, y + 0.005, (z0 + z1) / 2d), V(Math.Abs(x1 - x0), 0.01, Math.Abs(z1 - z0)), "flat", new SolidOpts { Tint = 0x23231f });
            for (double i = 0d; i < n; i += 2d)
            {
                double c = ((i + 0.5) / n) * len;
                b.Deco(V(ax ? x0 + c : (x0 + x1) / 2d, y + 0.009, ax ? (z0 + z1) / 2d : z0 + c), ax ? V(Math.Abs(len) / n, 0.01, Math.Abs(z1 - z0)) : V(Math.Abs(x1 - x0), 0.01, Math.Abs(len) / n), "flat", new SolidOpts { Tint = YELLOW });
            }
        }

        private static void line(LevelBuilder b, double x0, double z0, double x1, double z1, int tint = YELLOW, double w = 0.1, double y = 0d)
        {
            var ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0);
            b.Deco(V((x0 + x1) / 2d, y + 0.004, (z0 + z1) / 2d), ax ? V(Math.Abs(x1 - x0), 0.008, w) : V(w, 0.008, Math.Abs(z1 - z0)), "flat", new SolidOpts { Tint = tint });
        }

        /// <summary>Esteira de carga ao longo de Z: longarinas, roletes, tambores, pés e motor.</summary>
        public static void Conveyor(LevelBuilder b, double x, double z0, double z1)
        {
            double len = z1 - z0;
            double mid = (z0 + z1) / 2d;
            b.Fixtures.Belts.Add(new BeltDef { X = (float)x, Z0 = (float)z0, Z1 = (float)z1, Y = 0.885f, Dir = -1, Panel = V(x - 0.72, 1.0, z1 - 0.8) });
            // Túneis de leitura nas pontas: a carga entra por um e sai pelo outro.
            foreach (var z in new[] { z0 + 0.55, z1 - 0.55 })
            {
                SolidOpts o = new SolidOpts { Unlit = true };
                foreach (var k in new[] { -1d, 1d }) b.Deco(V(x + k * 0.6, 1.36, z), V(0.08, 0.92, 1.1), "paintedSteel", new SolidOpts { Tint = 0x2f5676 }.With(o));
                b.Deco(V(x, 1.86, z), V(1.28, 0.1, 1.1), "paintedSteel", new SolidOpts { Tint = 0x2f5676 }.With(o));
                foreach (var e in new[] { -1d, 1d })
                {
                    for (double i = 0d; i < 7d; i++) b.Deco(V(x - 0.48 + i * 0.16, 1.4, z + e * 0.52), V(0.14, 0.82 - (i % 3d) * 0.02, 0.012), "rubber", new SolidOpts { Tint = (i % 2d) != 0 ? 0x2c2d2c : 0x343534 }.With(o));
                    b.Deco(V(x, 1.86, z + e * 0.56), V(0.5, 0.05, 0.02), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false });
                }
            }
            b.Box(V(x, 0.86, mid), V(1.04, 0.05, len - 0.2), "rubber", new SolidOpts { Tint = 0x9a9a98 });
            b.Deco(V(x, 0.7, mid), V(1.0, 0.03, len - 0.3), "rubber", new SolidOpts { Tint = 0x707070 });
            b.Clip(x - 0.6, 0d, z0, x + 0.6, 0.84, z1);
            foreach (var k in new[] { -1d, 1d })
            {
                b.Deco(V(x + k * 0.58, 0.8, mid), V(0.03, 0.22, len), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
                foreach (var y in new[] { 0.69, 0.91 }) b.Deco(V(x + k * 0.61, y, mid), V(0.08, 0.02, len), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
                b.Cyl(V(x, 0.78, k < 0d ? z0 + 0.09 : z1 - 0.09), 0.2, 1.12, "metalFlat", new SolidOpts { Rz = H, Collider = SolidCollider.None, Tint = 0x8d9192 });
            }
            for (double z = z0 + 0.5; z < z1 - 0.3; z += 0.6) b.Cyl(V(x, 0.78, z), 0.07, 1.1, "metalFlat", new SolidOpts { Rz = H, Collider = SolidCollider.None, Tint = 0x9a9ea0 });
            for (double z = z0 + 0.6; z < z1; z += 2.4)
            {
                foreach (var k in new[] { -1d, 1d })
                {
                    b.Deco(V(x + k * 0.52, 0.34, z), V(0.07, 0.68, 0.07), "paintedSteel", new SolidOpts { Tint = DARK });
                    b.Deco(V(x + k * 0.52, 0.012, z), V(0.2, 0.024, 0.2), "metalFlat", new SolidOpts { Tint = DARK });
                }
                b.Deco(V(x, 0.24, z), V(1.0, 0.05, 0.05), "paintedSteel", new SolidOpts { Tint = DARK });
                b.Deco(V(x + 0.64, 1.02, z), V(0.03, 0.24, 0.05), "metalFlat", new SolidOpts { Tint = 0x7f8485 });
            }
            b.Deco(V(x + 0.65, 1.12, mid), V(0.03, 0.05, len - 0.6), "metalFlat", new SolidOpts { Tint = 0x9a9ea0 });
            // Motor, quadro de comando e botão de parada.
            b.Deco(V(x, 0.46, z0 + 1.6), V(0.5, 0.3, 0.42), "paintedSteel", new SolidOpts { Tint = 0x2f5676 });
            b.Cyl(V(x + 0.36, 0.46, z0 + 1.6), 0.24, 0.3, "metalFlat", new SolidOpts { Rz = H, Collider = SolidCollider.None, Tint = 0x4a5052 });
            b.Deco(V(x - 0.72, 1.0, z1 - 0.8), V(0.14, 0.44, 0.32), "paintedSteel", new SolidOpts { Tint = 0xc4c6bd });
            b.Deco(V(x - 0.72, 0.4, z1 - 0.8), V(0.06, 0.8, 0.06), "metalFlat", new SolidOpts { Tint = DARK });
            b.Deco(V(x - 0.8, 1.1, z1 - 0.87), V(0.02, 0.06, 0.06), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false });
            b.Deco(V(x - 0.81, 0.96, z1 - 0.76), V(0.04, 0.1, 0.1), "flat", new SolidOpts { Tint = 0xc02818 });
        }

        /// <summary>Bancada de embalagem ao longo de Z, encostada numa parede a leste (`face` -1) ou oeste (1).</summary>
        public static void PackingTable(LevelBuilder b, double x, double z, double face)
        {
            b.Box(V(x, 0.88, z), V(0.85, 0.06, 2.2), "crateWood", new SolidOpts { Tint = 0xe2d2b4 });
            b.Clip(x - 0.42, 0d, z - 1.1, x + 0.42, 0.85, z + 1.1);
            b.Deco(V(x, 0.83, z), V(0.8, 0.06, 2.14), "paintedSteel", new SolidOpts { Tint = 0x2f5676 });
            b.Deco(V(x, 0.24, z), V(0.74, 0.04, 2.04), "metalFlat", new SolidOpts { Tint = 0x7f8485 });
            foreach (var kx in new[] { -1d, 1d }) foreach (var kz in new[] { -1d, 1d }) b.Deco(V(x + kx * 0.37, 0.42, z + kz * 1.03), V(0.06, 0.84, 0.06), "paintedSteel", new SolidOpts { Tint = 0x2f5676 });
            double bx = x - face * 0.38;
            foreach (var k in new[] { -1d, 1d }) b.Deco(V(bx, 1.5, z + k * 1.03), V(0.05, 1.2, 0.05), "paintedSteel", new SolidOpts { Tint = 0x2f5676 });
            b.Deco(V(bx, 1.55, z), V(0.02, 0.8, 2.0), "sheet", new SolidOpts { Tint = 0x9aa3a5 });
            b.Deco(V(bx + face * 0.15, 2.05, z), V(0.34, 0.03, 2.1), "metalFlat", new SolidOpts { Tint = 0x7f8485 });
            b.Prop("cardboard_box_01", x, 0.91, z - 0.6, 12d, 1.1).Prop("cardboard_box_01", bx + face * 0.16, 2.07, z + 0.5, 4d, 0.8).Prop("plastic_crate_02", x, 0.26, z + 0.4, 90d).Prop("cardboard_box_01", x, 0.26, z - 0.6, 80d, 1d);
            b.Cyl(V(x + face * 0.12, 0.98, z + 0.55), 0.16, 0.1, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xa8794a });
            b.Cyl(V(bx + face * 0.05, 1.32, z + 0.2), 0.22, 0.6, "flat", new SolidOpts { Rx = H, Collider = SolidCollider.None, Tint = 0xb99a6a });
        }

        /// <summary>Extintor com placa. `nx`/`nz` apontam para fora da parede.</summary>
        private static void Extinguisher(LevelBuilder b, double x, double z, double nx, double nz)
        {
            (double, double) wide(double d, double w) => ((nx) != 0 ? (d, w) : (w, d));
            var (bx, bz) = wide(0.02, 0.44);
            b.Deco(V(x + nx * 0.02, 1.7, z + nz * 0.02), V(bx, 0.5, bz), "flat", new SolidOpts { Tint = RED });
            var (wx, wz) = wide(0.02, 0.3);
            b.Deco(V(x + nx * 0.032, 1.78, z + nz * 0.032), V(wx, 0.12, wz), "flat", new SolidOpts { Tint = WHITE });
            b.Cyl(V(x + nx * 0.12, 0.98, z + nz * 0.12), 0.17, 0.52, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = 0xc0281a });
            b.Cyl(V(x + nx * 0.12, 1.28, z + nz * 0.12), 0.07, 0.1, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x202222 });
        }

        /// <summary>Exaustor de parede.</summary>
        private static void Fan(LevelBuilder b, double x, double y, double z, double nx, double nz, double d = 1.3)
        {
            SolidOpts o = new SolidOpts { Collider = SolidCollider.None, Rz = (nx) != 0 ? H : 0d, Rx = (nz) != 0 ? H : 0d };
            b.Cyl(V(x, y, z), d + 0.16, 0.24, "metalFlat", new SolidOpts { Tint = 0x6a6f70 }.With(o));
            b.Cyl(V(x + nx * 0.125, y, z + nz * 0.125), d, 0.02, "flat", new SolidOpts { Tint = 0x0d0f10 }.With(o));
            b.Cyl(V(x + nx * 0.16, y, z + nz * 0.16), 0.24, 0.08, "metalFlat", new SolidOpts { Tint = 0x8a8d8c }.With(o));
            for (double i = 0d; i < 3d; i++)
            {
                double a = (i * Math.PI) / 3d;
                b.Deco(V(x + nx * 0.15, y, z + nz * 0.15), (nx) != 0 ? V(0.02, d * 0.94, 0.2) : V(0.2, d * 0.94, 0.02), "metalFlat", new SolidOpts { Tint = 0x7c8182, Rx = (nx) != 0 ? a : 0d, Rz = (nz) != 0 ? a : 0d });
            }
            foreach (var k in new[] { -0.3, 0d, 0.3 }) b.Deco(V(x + nx * 0.2, y + k * d, z + nz * 0.2), (nx) != 0 ? V(0.015, 0.015, d) : V(d, 0.015, 0.015), "metalFlat", new SolidOpts { Tint = 0x4a4d4c });
        }

        /// <summary>Duto de ventilação ao longo de Z com flanges, bocas e tirantes.</summary>
        private static void Duct(LevelBuilder b, double x, double y, double z0, double z1, double d, double top)
        {
            b.Pipe(V(x, y, z0), V(x, y, z1), d, 0xb4b9b8, "metalFlat");
            for (double z = z0; z <= z1 + 0.01; z += 3d)
            {
                b.Cyl(V(x, y, z), d + 0.1, 0.06, "metalFlat", new SolidOpts { Rx = H, Collider = SolidCollider.None, Tint = 0x8d9291 });
                foreach (var k in new[] { -1d, 1d }) b.Deco(V(x + k * (d / 2d + 0.03), (y + top) / 2d, z), V(0.02, top - y, 0.02), "metalFlat", new SolidOpts { Tint = 0x4a4d4c });
                if (z + 1.5 < z1) { b.Deco(V(x - d * 0.36, y - d * 0.36, z + 1.5), V(0.36, 0.05, 0.8), "metalFlat", new SolidOpts { Tint = 0x3a3e40, Rz = Math.PI / 4d }); }
            }
        }

        /// <summary>Eletrocalha ao longo de X ou Z, com cabos.</summary>
        private static void Tray(LevelBuilder b, Vec3 p0, Vec3 p1)
        {
            var ax = Math.Abs(p1.X - p0.X) > Math.Abs(p1.Z - p0.Z);
            double len = ax ? Math.Abs(p1.X - p0.X) : Math.Abs(p1.Z - p0.Z);
            Vec3 c = V((p0.X + p1.X) / 2d, p0.Y, (p0.Z + p1.Z) / 2d);
            void put(double o, double dy, double w, double h, string mat, int tint)
            {
                b.Deco(ax ? V(c.X, c.Y + dy, c.Z + o) : V(c.X + o, c.Y + dy, c.Z), ax ? V(len, h, w) : V(w, h, len), mat, new SolidOpts { Tint = tint });
            }
            put(0d, 0d, 0.36, 0.02, "metalFlat", 0x9a9ea0);
            foreach (var k in new[] { -1d, 1d }) put(k * 0.18, 0.05, 0.02, 0.1, "metalFlat", 0x9a9ea0);
            put(-0.09, 0.04, 0.06, 0.05, "flat", 0x1a1b1c);
            put(0.0, 0.035, 0.05, 0.04, "flat", 0x7a2a1c);
            put(0.09, 0.04, 0.06, 0.05, "flat", 0x24282a);
        }

        /// <summary>Galpão 12: estrutura, instalações e marcações.</summary>
        public static void WarehouseDetails(LevelBuilder b)
        {
            // Telhado do salão: terças, dutos, sprinklers.
            foreach (var x in new[] { -20.4, -17.2, -14d, -7d, -3.6, -0.2, 3.2, 6d, 12d, 15.2, 18.4, 21d }) b.Deco(V(x, 8.97, 0d), V(0.08, 0.16, 60d), "paintedSteel", new SolidOpts { Tint = 0x4b5453 });
            Duct(b, 19.4, 7.1, -15d, 21d, 0.8, 8.9);
            Tray(b, V(-12.4, 7.55, -29d), V(-12.4, 7.55, 29d));
            foreach (var x in new[] { -5d, 6.6 })
            {
                b.Pipe(V(x, 7.6, -29d), V(x, 7.6, 29d), 0.09, RED);
                for (double z = -24d; z <= 24d; z += 6d) b.Cyl(V(x, 7.48, z), 0.07, 0.16, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xb9a060 });
            }
            // Montantes das paredes, alinhados às treliças.
            for (double z = -27d; z <= 27d; z += 6d)
            {
                foreach (var s in new[] { -1d, 1d })
                {
                    double y0 = s > 0d && (z == -3d || z == 9d) ? 3.75 : 0d;
                    b.Deco(V(s * 21.72, (y0 + 8d) / 2d, z), V(0.2, 8d - y0, 0.26), "paintedSteel", new SolidOpts { Tint = STEEL });
                    b.Deco(V(s * 21.6, (y0 + 8d) / 2d, z), V(0.04, 8d - y0, 0.34), "paintedSteel", new SolidOpts { Tint = STEEL });
                    b.Deco(V(s * 20.9, 7.5, z), V(1.9, 0.09, 0.09), "paintedSteel", new SolidOpts { Tint = STEEL, Rz = s * -0.6 });
                }
            }
            b.Deco(V(-21.77, 3.25, 0d), V(0.14, 0.16, 60d), "concrete", new SolidOpts { Tint = 0xb9b5aa });
            b.Deco(V(-21.76, 0.14, 0d), V(0.12, 0.28, 60d), "concrete", new SolidOpts { Tint = 0x8d8a82 });
            foreach (var (z0, z1) in new[] { (-30d, -4.1), (0.1, 7.9), (12.1, 30d) }) { b.Deco(V(21.76, 0.14, (z0 + z1) / 2d), V(0.12, 0.28, z1 - z0), "concrete", new SolidOpts { Tint = 0x8d8a82 }); }
            b.Deco(V(21.77, 3.25, -17d), V(0.14, 0.16, 25.6), "concrete", new SolidOpts { Tint = 0xb9b5aa });
            b.Deco(V(21.77, 3.25, 21d), V(0.14, 0.16, 17.6), "concrete", new SolidOpts { Tint = 0xb9b5aa });
            // Parede da doca: barrado escuro, friso, conduítes e proteção das quinas.
            var gaps = new[] { new Gap { A = 7d, B = 9.4, Y1 = 2.5 }, new Gap { A = 25d, B = 31d, Y1 = 3.8 } };
            b.Wall(-21.8, 21d, 21.8, 21d, 0d, 1.25, "brickPainted", new SolidOpts { T = 0.39, Tint = 0x5f7a72, Collider = SolidCollider.None, Gaps = gaps.Select((g) => (new Gap { A = g.A - 0.2, B = g.B - 0.2 })).ToArray() });
            b.Wall(-21.8, 21d, 21.8, 21d, 1.25, 0.07, "flat", new SolidOpts { T = 0.4, Tint = YELLOW, Collider = SolidCollider.None, Gaps = gaps.Select((g) => (new Gap { A = g.A - 0.2, B = g.B - 0.2 })).ToArray() });
            foreach (var x in new[] { 3d, 9d })
                foreach (var s in new[] { -1d, 1d })
                {
                    b.Deco(V(x, 0.75, 21d + s * 0.2), V(0.24, 1.5, 0.08), "paintedSteel", new SolidOpts { Tint = YELLOW });
                    foreach (var y in new[] { 0.35, 0.75, 1.15 }) b.Deco(V(x, y, 21d + s * 0.243), V(0.24, 0.16, 0.01), "flat", new SolidOpts { Tint = 0x1c1d1c });
                }
            foreach (var s in new[] { -1d, 1d })
            {
                double z = 21d + s * 0.22;
                b.Deco(V(-3d, 3.4, z), V(23d, 0.05, 0.05), "metalFlat", new SolidOpts { Tint = 0x8a8d8c });
                foreach (var x in new[] { -8d, -2.2, 13d })
                {
                    b.Deco(V(x, 2.6, z), V(0.04, 1.6, 0.04), "metalFlat", new SolidOpts { Tint = 0x8a8d8c });
                    b.Deco(V(x, 1.7, z + s * 0.04), V(0.34, 0.46, 0.14), "paintedSteel", new SolidOpts { Tint = 0x9aa3a5 });
                }
                b.Deco(V(-5d, 3d, z), V(1.7, 0.6, 0.03), "flat", new SolidOpts { Tint = 0x1f4a63 });
                b.Deco(V(-5d, 3d, z + s * 0.02), V(1.4, 0.07, 0.01), "flat", new SolidOpts { Tint = WHITE });
                b.Deco(V(-5.2, 2.86, z + s * 0.02), V(1.0, 0.05, 0.01), "flat", new SolidOpts { Tint = WHITE });
                b.Deco(V(-5.2, 3.14, z + s * 0.02), V(1.0, 0.05, 0.01), "flat", new SolidOpts { Tint = WHITE });
                Extinguisher(b, 0.6, 21d + s * 0.2, 0d, s);
            }
            Extinguisher(b, -21.7, -6d, 1d, 0d);
            Extinguisher(b, 21.7, 5d, -1d, 0d);
            Fan(b, 21.78, 6.4, -12d, -1d, 0d);
            Fan(b, 21.78, 6.4, 0d, -1d, 0d);
            Fan(b, 8d, 7d, -29.7, 0d, 1d, 1.5);
            Fan(b, -4d, 7d, -29.7, 0d, 1d, 1.5);
            // Piso: juntas, corredores e zebrado diante dos portões.
            for (double z = -25d; z <= 25d; z += 5d) line(b, -21.7, z, 21.7, z, 0x3b352e, 0.025, -0.002);
            foreach (var x in new[] { -16d, -8.6, 0.6, 8d, 16d }) line(b, x, -29.6, x, 29.6, 0x3b352e, 0.025, -0.002);
            foreach (var x in new[] { -7.5, -5.5, -2.8, -0.8, 2d, 4d }) foreach (var (z0, z1) in new[] { (-14d, -3d), (3d, 14d) }) line(b, x, z0, x, z1);
            foreach (var z in new[] { -15.2, 15.2 }) line(b, -9.4, z, 9.4, z);
            foreach (var x in new[] { -9.4, 9.4 }) line(b, x, -15.2, x, 15.2);
            Hazard(b, 20.7, -4d, 21.7, 0d);
            Hazard(b, 20.7, 8d, 21.7, 12d);
            Hazard(b, 3d, 19.6, 9d, 20.4);
            Hazard(b, -18d, -29.6, -14d, -28.9);
            Hazard(b, 3d, 29d, 7d, 29.7);
            // Triagem: terças, dutos e vigas com abas.
            for (double x = 24d; x <= 57d; x += 2.75) b.Deco(V(x, 7.33, -8d), V(0.08, 0.14, 43.6), "paintedSteel", new SolidOpts { Tint = 0x4b5453 });
            for (double z = -26d; z <= 12d; z += 7.6) foreach (var y in new[] { 6.9, 7.28 }) b.Deco(V(40d, y, z), V(35.6, 0.04, 0.36), "paintedSteel", new SolidOpts { Tint = 0x4b5453 });
            Duct(b, 46.8, 6.35, -14d, 13d, 0.75, 7.3);
            Tray(b, V(33.4, 6.6, -29d), V(33.4, 6.6, 13d));
            b.Pipe(V(29d, 6.72, -29d), V(29d, 6.72, 13.4), 0.09, RED);
            b.Pipe(V(42.4, 6.72, -29d), V(42.4, 6.72, 13.4), 0.09, RED);
            foreach (var z in new[] { -20d, -7d, 6d }) foreach (var x in new[] { 31d, 40d, 49d }) foreach (var s in new[] { -1d, 1d }) b.Deco(V(x + s * 0.62, 6.5, z), V(1.2, 0.08, 0.08), "paintedSteel", new SolidOpts { Tint = STEEL, Rz = s * 0.7 });
            for (double z = -26d; z <= 12d; z += 7.6)
            {
                double y0 = 0d;
                b.Deco(V(57.7, (y0 + 7.3) / 2d, z), V(0.2, 7.3, 0.28), "paintedSteel", new SolidOpts { Tint = STEEL });
                if (Math.Abs(z + 3.2) > 1.5 && Math.Abs(z - 12d) > 0.2) b.Deco(V(22.3, 3.65, z), V(0.2, 7.3, 0.28), "paintedSteel", new SolidOpts { Tint = STEEL });
            }
            foreach (var x in new[] { 28d, 34d, 40d, 46d, 52d }) foreach (var z in new[] { -29.7, 13.7 }) b.Deco(V(x, 3.65, z), V(0.28, 7.3, 0.2), "paintedSteel", new SolidOpts { Tint = STEEL });
            b.Deco(V(57.76, 0.14, -8d), V(0.12, 0.28, 43.6), "concrete", new SolidOpts { Tint = 0x8d8a82 });
            b.Deco(V(40d, 0.14, -29.76), V(35.6, 0.28, 0.12), "concrete", new SolidOpts { Tint = 0x8d8a82 });
            b.Deco(V(40d, 0.14, 13.76), V(35.6, 0.28, 0.12), "concrete", new SolidOpts { Tint = 0x8d8a82 });
            Fan(b, 57.76, 5.6, 6d, -1d, 0d);
            Fan(b, 57.76, 5.6, -5d, -1d, 0d);
            Fan(b, 29d, 5.8, -29.7, 0d, 1d);
            Extinguisher(b, 57.7, -12.6, -1d, 0d);
            Extinguisher(b, 37d, 13.8, 0d, -1d);
            for (double z = -25d; z <= 10d; z += 5d) line(b, 22.3, z, 57.7, z, 0x3b352e, 0.025, -0.002);
            foreach (var x in new[] { 28d, 34d, 40d, 46d, 52d }) line(b, x, -29.6, x, 13.6, 0x3b352e, 0.025, -0.002);
            foreach (var x in new[] { 34d, 37d, 43.1, 46.1 }) line(b, x, -24.6, x, 11.6);
            for (double i = 0d; i < 6d; i++) b.Deco(V(38.2 + i * 0.75, 0.005, -6.5), V(0.4, 0.01, 1.8), "flat", new SolidOpts { Tint = WHITE });
            Hazard(b, 22.3, -4d, 23.2, 0d);
            Hazard(b, 22.3, 8d, 23.2, 12d);
            Hazard(b, 48d, -15.6, 57.6, -15.1);
            PackingTable(b, 57d, 0.4, -1d);
            PackingTable(b, 57d, 4.4, -1d);
            PackingTable(b, 57d, 8.4, -1d);
            // Bordas dos mezaninos em amarelo, com viga por baixo.
            foreach (var (x, z, sx, sz) in new[] { (-6.4, -27.16, 30.9, 0.06), (15.4, -16.96, 12.9, 0.06), (52.9, -15.96, 9.8, 0.06) }) b.Deco(V(x, 3.4, z), V(sx, 0.22, sz), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
            for (double z = -29d; z <= -18d; z += 2.2)
            {
                b.Deco(V(15.4, 3.2, z), V(12.8, 0.2, 0.1), "paintedSteel", new SolidOpts { Tint = STEEL });
                b.Deco(V(53d, 3.2, z), V(9.8, 0.2, 0.1), "paintedSteel", new SolidOpts { Tint = STEEL });
            }
        }

        /// <summary>Bobina de cabo em pé.</summary>
        public static void Spool(LevelBuilder b, double x, double z, double d, bool alongX, int tint, double y = 0d)
        {
            SolidOpts o = alongX ? new SolidOpts { Rz = H } : new SolidOpts { Rx = H };
            Vec3 at(double k) => (alongX ? V(x + k, y + d / 2d, z) : V(x, y + d / 2d, z + k));
            b.Cyl(at(0d), d * 0.72, 0.8, "rubber", new SolidOpts { Tint = tint, Collider = SolidCollider.None }.With(o));
            foreach (var k in new[] { -0.44, 0.44 })
            {
                b.Cyl(at(k), d, 0.08, "crateWood", new SolidOpts { Tint = 0xb59a78, Collider = SolidCollider.None }.With(o));
                b.Cyl(at(k * 1.1), d * 0.22, 0.02, "metalFlat", new SolidOpts { Tint = DARK, Collider = SolidCollider.None }.With(o));
            }
            var h = alongX ? new[] { 0.5, d / 2d } : new[] { d / 2d, 0.5 };
            b.Clip(x - h[(int)(0d)], y, z - h[(int)(1d)], x + h[(int)(0d)], y + d, z + h[(int)(1d)], SolidCollider.World);
        }

        public static void Cone(LevelBuilder b, double x, double z, double y0 = 0d)
        {
            b.Deco(V(x, y0 + 0.02, z), V(0.36, 0.04, 0.36), "rubber", new SolidOpts { Tint = 0x303030 });
            (new[] { (0.26, 0.13, 0xd8501c), (0.2, 0.31, WHITE), (0.14, 0.45, 0xd8501c), (0.08, 0.59, 0xd8501c) }).Each((q) => { var (d, y, t) = q; b.Cyl(V(x, y0 + y, z), d, 0.18, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = t }); });
        }

        /// <summary>Pilha de paletes, boa como cobertura baixa.</summary>
        public static void Pallets(LevelBuilder b, double x, double z, double n, double y0 = 0d)
        {
            for (double i = 0d; i < n; i++)
            {
                double y = y0 + i * 0.15;
                b.Deco(V(x, y + 0.13, z), V(1.2, 0.03, 1.0), "crateWood", new SolidOpts { Tint = 0xb59a78, Ry = ((i * 37d) % 9d - 4d) * 0.012 });
                foreach (var k in new[] { -0.5, 0d, 0.5 }) b.Deco(V(x + k, y + 0.06, z), V(0.12, 0.11, 0.98), "crateFrame", new SolidOpts { Tint = 0xc0a888 });
            }
            b.Clip(x - 0.6, y0, z - 0.5, x + 0.6, y0 + n * 0.15, z + 0.5, SolidCollider.World);
        }

        private static readonly SolidOpts FAR = new SolidOpts { Unlit = true, CastShadow = false };
        /// <summary>Cais Morto: piso, cais, navio, guindaste, tanques, armazém e horizonte.</summary>
        public static void PortDetails(LevelBuilder b)
        {
            // Trilhos do guindaste e canaletas.
            foreach (var x in new[] { -26d, -15.4 })
            {
                b.Deco(V(x, 0.003, 21d), V(0.7, 0.006, 126d), "concreteWorn", new SolidOpts { Tint = 0xa09c92 });
                foreach (var k in new[] { -0.16, 0.16 }) b.Deco(V(x + k, 0.012, 21d), V(0.07, 0.024, 126d), "metalFlat", new SolidOpts { Tint = 0x5a4a40 });
            }
            foreach (var (x, z0, z1) in new[] { (-22.8, -40d, 96d), (19.4, -40d, 40d) })
                for (double z = z0; z < z1; z += 8d)
                {
                    b.Deco(V(x, 0.004, z), V(0.44, 0.008, 1.6), "metalFlat", new SolidOpts { Tint = 0x2a2d2e });
                    for (double i = 0d; i < 6d; i++) b.Deco(V(x, 0.01, z - 0.65 + i * 0.26), V(0.4, 0.008, 0.07), "metalFlat", new SolidOpts { Tint = 0x7a7f80 });
                }
            // Pintura: vagas de contêiner, faixas e zebrado.
            foreach (var (x, z, w, d) in new[] { (-10.5, 24.2, 8d, 10.4), (6d, 20.6, 8d, 4d), (-3.4, 8.4, 8d, 4d), (-12d, -11.3, 8d, 10d), (3d, -10.3, 8d, 10d), (-2d, -21.6, 8d, 4d), (-19d, -22d, 8d, 4d), (5d, 6.2, 4d, 13.4), (12.4, 12d, 4d, 8d) })
            {
                foreach (var k in new[] { -1d, 1d }) { line(b, x - w / 2d, z + (k * d) / 2d, x + w / 2d, z + (k * d) / 2d, WHITE, 0.12); line(b, x + (k * w) / 2d, z - d / 2d, x + (k * w) / 2d, z + d / 2d, WHITE, 0.12); }
            }
            for (double z = -39d; z < 96d; z += 3.4) if (z < 38d || z > 46d) b.Deco(V(18.6, 0.005, z), V(0.14, 0.01, 1.7), "flat", new SolidOpts { Tint = WHITE });
            Hazard(b, -18d, 42.6, -14d, 43.3);
            Hazard(b, 20d, 42.6, 27d, 43.3);
            Hazard(b, 20.1, -11d, 20.8, -6d);
            Hazard(b, 29d, 14.4, 34d, 15.1);
            Hazard(b, 14.6, 77d, 39.4, 77.6);
            Hazard(b, 14.6, 88.6, 39.4, 89.2);
            foreach (var (x, z, w, d) in new[] { (-8d, 34d, 7d, 3d), (14d, 24d, 3.4, 6d), (28d, -30d, 6d, 5d), (-22d, -14d, 4d, 5d), (9d, -26d, 3d, 4d), (30d, 28d, 5d, 3d), (6d, 56d, 6d, 4d), (28d, 70d, 4d, 7d), (-10d, 94d, 9d, 3d), (0d, 37d, 4d, 4d) }) b.Deco(V(x, 0.002, z), V(w, 0.004, d), "asphalt", new SolidOpts { Tint = 0x77787a });
            foreach (var (x, z, d) in new[] { (-7.4, 14.6, 2.4), (-6.2, 15.4, 1.5), (9.2, 5d, 1.9), (9.6, 6.2, 1.2), (-22.6, 5.4, 2.6), (-23.8, 6.4, 1.7), (16d, 21.4, 2.2), (-14.6, -5.6, 1.8), (15.6, -14.6, 2.8), (16.9, -13.6, 1.6), (12d, 67d, 2.6), (13.2, 66d, 1.6), (-4d, 47.4, 2.2), (22d, 91.4, 2.8), (23.6, 92.2, 1.8), (-8d, -34.4, 2.6), (-6.6, -35.2, 1.5), (26.4, 20d, 2.2), (32d, 42.8, 0.01) }) if (d > 0.1) b.Cyl(V(x, 0.004, z), d, 0.008, "puddle", new SolidOpts { Collider = SolidCollider.None });
            // Borda do cais: zebrado, defensas e amarras.
            for (double z = -41d; z < 97d; z += 1.6) if (z < 16.4 || z > 20d) b.Deco(V(-28.78, 0.03, z), V(0.42, 0.02, 0.8), "flat", new SolidOpts { Tint = YELLOW });
            for (double z = -32d; z < 96d; z += 5.3)
                if (z < 16d || z > 21d)
                {
                    b.Cyl(V(-29.16, -0.75, z), 1.15, 0.3, "rubber", new SolidOpts { Rz = H, Collider = SolidCollider.None, Tint = 0x4a4a4a });
                    b.Cyl(V(-29.33, -0.75, z), 0.5, 0.02, "flat", new SolidOpts { Rz = H, Collider = SolidCollider.None, Tint = 0x101112 });
                }
            foreach (var z in new[] { -24d, -8d, 0d, 32d })
            {
                double dx = 2.7;
                double dy = 2.5;
                b.Deco(V(-28.4 - dx / 2d, 0.62 + dy / 2d, z), V(JsMath.Hypot(dx, dy), 0.09, 0.09), "flat", new SolidOpts { Tint = 0xb8a884, Rz = -Math.Atan2(dy, dx) }.With(FAR));
                b.Cyl(V(-27.2, 0.07, z + 0.9), 0.8, 0.14, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xa8976f });
                b.Cyl(V(-27.2, 0.18, z + 0.9), 0.56, 0.1, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xb8a884 });
            }
            // Casco: faixas, chapas, escovéns e ferrugem escorrida.
            double hx = -30.98;
            b.Deco(V(hx, 2.3, 1d), V(0.05, 0.1, 69.8), "flat", new SolidOpts { Tint = WHITE });
            b.Deco(V(hx, -1.9, 1d), V(0.05, 1.2, 69.9), "paintedSteel", new SolidOpts { Tint = 0x8f3324 });
            b.Deco(V(hx, -1.26, 1d), V(0.05, 0.06, 69.9), "flat", new SolidOpts { Tint = WHITE });
            foreach (var y in new[] { 0.2, 1.4 }) b.Deco(V(hx, y, 1d), V(0.03, 0.03, 69.8), "paintedSteel", new SolidOpts { Tint = 0x2a1e1e });
            for (double i = 0d; i < 17d; i++)
            {
                double z = -32d + i * 4.1;
                b.Deco(V(hx, 0.6, z), V(0.03, 3.8, 0.03), "paintedSteel", new SolidOpts { Tint = 0x2a1e1e });
                if ((i % 2d) != 0)
                {
                    b.Deco(V(hx, 1.9, z + 1.6), V(0.06, 0.16, 0.44), "flat", new SolidOpts { Tint = 0x0c0d0d });
                    b.Deco(V(hx + 0.012, 1.05, z + 1.6), V(0.02, 1.6, 0.16), "rust", new SolidOpts { Tint = 0xb06a44 });
                    b.Deco(V(hx + 0.012, 1.3, z + 1.76), V(0.02, 1.0, 0.07), "flat", new SolidOpts { Tint = RUST });
                }
            }
            for (double i = 0d; i < 6d; i++) b.Cyl(V(hx, 1.72, 22d + i * 1.8), 0.42, 0.06, "windowDark", new SolidOpts { Rz = H, Collider = SolidCollider.None, Unlit = true });
            for (double i = 0d; i < 9d; i++) b.Deco(V(hx, -1d + i * 0.36, -31.4), V(0.04, 0.05, (i % 2d) != 0 ? 0.2 : 0.36), "flat", new SolidOpts { Tint = WHITE });
            b.Deco(V(hx, 1.72, -22d), V(0.05, 0.62, 7.4), "flat", new SolidOpts { Tint = 0x1c1616 });
            for (double i = 0d; i < 9d; i++) b.Deco(V(hx + 0.02, 1.72, -25.2 + i * 0.8), V(0.04, 0.42, i % 3d == 1d ? 0.3 : 0.46), "flat", new SolidOpts { Tint = WHITE });
            // Superestrutura: passadiços, portas, mastro e chaminé.
            foreach (var y in new[] { 5.3, 7.9, 10.6 })
            {
                b.Deco(V(-41.5, y, 19.4), V(17.4, 0.12, 1.2), "paintedSteel", new SolidOpts { Tint = 0x8d938f });
                b.Rail(-50d, 18.86, -33d, 18.86, y + 0.05, 0xb9b6a8);
                for (double i = 0d; i < 5d; i++) b.Deco(V(-48d + i * 3.4, y + 1.35, 19.97), V(1.5, 0.8, 0.06), "windowDark", new SolidOpts { Unlit = true });
            }
            foreach (var x in new[] { -47d, -36.4 })
            {
                b.Deco(V(x, 4.35, 19.96), V(0.95, 2d, 0.08), "paintedSteel", new SolidOpts { Tint = 0x5f6d70 });
                b.Cyl(V(x, 4.75, 19.9), 0.34, 0.06, "windowDark", new SolidOpts { Rx = H, Collider = SolidCollider.None, Unlit = true });
            }
            b.Cyl(V(-40d, 17.4, 24d), 0.28, 5.4, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xb9b6a8 });
            b.Deco(V(-40d, 19d, 24d), V(3.6, 0.12, 0.12), "metalFlat", new SolidOpts { Tint = 0xb9b6a8 });
            b.Deco(V(-40d, 20.2, 24d), V(2.4, 0.24, 0.3), "flat", new SolidOpts { Tint = WHITE, Ry = 0.5 });
            b.Cyl(V(-43d, 17.6, 27d), 3.06, 0.7, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = WHITE });
            b.Cyl(V(-43d, 19.24, 27d), 2.7, 0.1, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x101112 });
            // Guindaste: cabine, escada, zebrado dos pés e sinaleiros.
            b.Deco(V(-24.2, 12.1, 3.2), V(2d, 1.9, 1.8), "paintedSteel", new SolidOpts { Tint = WHITE });
            b.Deco(V(-25.22, 12d, 3.2), V(0.06, 1.2, 1.6), "windowDark", new SolidOpts { Unlit = true });
            b.Deco(V(-24.2, 12d, 2.28), V(1.6, 1.1, 0.06), "windowDark", new SolidOpts { Unlit = true });
            foreach (var k in new[] { -0.22, 0.22 }) b.Deco(V(-14.88, 6.8, 7d + k), V(0.05, 12.6, 0.05), "metalFlat", new SolidOpts { Tint = 0x9a9ea0 });
            for (double y = 0.8; y < 13d; y += 0.4) b.Deco(V(-14.88, y, 7d), V(0.04, 0.04, 0.42), "metalFlat", new SolidOpts { Tint = 0x9a9ea0 });
            foreach (var z in new[] { -7d, 7d })
                foreach (var x in new[] { -26d, -15.4 })
                {
                    foreach (var y in new[] { 1.3, 1.9, 2.5 }) b.Deco(V(x, y, z), V(0.93, 0.3, 0.93), "flat", new SolidOpts { Tint = 0x1c1d1c });
                    foreach (var k in new[] { -0.9, 0.9 }) b.Cyl(V(x, 0.3, z + k), 0.56, 0.5, "metalFlat", new SolidOpts { Rz = H, Collider = SolidCollider.None, Tint = 0x4a4f50 });
                    b.Deco(V(x, 14.2, z), V(0.2, 0.2, 0.2), "glowRed", new SolidOpts { Unlit = true, CastShadow = false });
                }
            // Armazém: montantes, calhas, molduras dos portões e respiros.
            int W = 0x4d6062;
            for (double z = -16d; z <= 14d; z += 5d)
                foreach (var (x, k) in new[] { (21d, -1d), (43d, 1d) })
                    if (!(x == 21d && (z == -6d || z == 4d)))
                    {
                        b.Deco(V(x + k * 0.22, 3.25, z), V(0.14, 6.5, 0.24), "paintedSteel", new SolidOpts { Tint = W });
                        b.Deco(V(x - k * 0.24, 3.25, z), V(0.18, 6.5, 0.26), "paintedSteel", new SolidOpts { Tint = STEEL });
                    }
            foreach (var (z, k) in new[] { (14d, 1d), (-16d, -1d) }) foreach (var x in new[] { 21d, 26d, 37.6, 43d }) b.Deco(V(x, 3.25, z + k * 0.22), V(0.24, 6.5, 0.14), "paintedSteel", new SolidOpts { Tint = W });
            foreach (var (x0, x1, z) in new[] { (29d, 34d, 14d), (30d, 35d, -16d) })
            {
                foreach (var x in new[] { x0, x1 }) b.Deco(V(x, 2.05, z), V(0.2, 4.1, 0.5), "paintedSteel", new SolidOpts { Tint = YELLOW });
                b.Deco(V((x0 + x1) / 2d, 4.1, z), V(x1 - x0 + 0.2, 0.24, 0.5), "paintedSteel", new SolidOpts { Tint = YELLOW });
            }
            foreach (var z in new[] { -11d, -6d }) b.Deco(V(21d, 2.05, z), V(0.5, 4.1, 0.2), "paintedSteel", new SolidOpts { Tint = YELLOW });
            b.Deco(V(21d, 4.1, -8.5), V(0.5, 0.24, 5.2), "paintedSteel", new SolidOpts { Tint = YELLOW });
            foreach (var k in new[] { -0.42, 0.42 }) b.Deco(V(32d + k * 53.4, 6.42, -1d), V(0.22, 0.2, 31d), "metalFlat", new SolidOpts { Tint = 0x7a7f80 });
            foreach (var z in new[] { -15.6, 13.4 }) b.Deco(V(20.6, 3.2, z), V(0.12, 6.4, 0.12), "metalFlat", new SolidOpts { Tint = 0x7a7f80 });
            foreach (var z in new[] { -11d, -1d, 9d })
            {
                b.Cyl(V(32d, 7.1, z), 1.1, 0.8, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x9a9ea0 });
                b.Cyl(V(32d, 7.6, z), 1.4, 0.12, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x9a9ea0 });
            }
            b.Deco(V(20.8, 5.3, 1d), V(0.06, 1.2, 1.2), "flat", new SolidOpts { Tint = 0xc8641e });
            b.Deco(V(20.76, 5.3, 1d), V(0.04, 0.8, 0.22), "flat", new SolidOpts { Tint = WHITE });
            for (double x = 23d; x < 43d; x += 3.2) b.Deco(V(x, 6.44, -1d), V(0.08, 0.12, 29.6), "paintedSteel", new SolidOpts { Tint = 0x4b5453 });
            Duct(b, 24d, 5.7, -13d, 11d, 0.6, 6.4);
            b.Pipe(V(41d, 6d, -10d), V(41d, 6d, 13.6), 0.09, RED);
            foreach (var x in new[] { 25.4, 28.6, 34d, 36.4 }) line(b, x, -12d, x, 12d, YELLOW, 0.1, 0.02);
            Extinguisher(b, 42.8, 5d, -1d, 0d);
            Fan(b, 25d, 5.4, 13.8, 0d, -1d);
            // Portaria: luminárias embutidas, balizas e bases.
            foreach (var x in new[] { 19d, 23.4, 27.6, 31.4, 35d }) foreach (var z in new[] { 80.6, 85.4 }) b.Deco(V(x, 5.18, z), V(1.5, 0.05, 0.5), "glowWhite", new SolidOpts { Unlit = true, CastShadow = false, Tint = 0xffe9c8 });
            foreach (var x in new[] { 15d, 23d, 31d, 39d }) foreach (var z in new[] { 79.4, 86.6 }) { b.Deco(V(x, 0.3, z), V(0.7, 0.6, 0.7), "concrete"); b.Deco(V(x, 1.1, z), V(0.43, 0.9, 0.43), "paintedSteel", new SolidOpts { Tint = YELLOW }); }
            foreach (var x in new[] { 19d, 27d, 35d })
                foreach (var z in new[] { 78.6, 87.4 })
                    foreach (var k in new[] { -0.7, 0.7 })
                    {
                        b.Cyl(V(x + k, 0.55, z), 0.2, 1.1, "paintedSteel", new SolidOpts { Tint = YELLOW });
                        b.Cyl(V(x + k, 0.8, z), 0.206, 0.14, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x1c1d1c });
                    }
            foreach (var x in new[] { 16.6, 20.6, 24.8, 28.8, 32.8 }) for (double i = 0d; i < 4d; i++) b.Deco(V(x - 0.9 + i * 0.6, 0.04, 75.4), V(0.6, 0.08, 0.36), "rubber", new SolidOpts { Tint = (i % 2d) != 0 ? 0x303030 : 0xe0b020 });
            b.Deco(V(27d, 6.3, 77.9), V(9d, 1.1, 0.16), "flat", new SolidOpts { Tint = 0x14303c });
            for (double i = 0d; i < 11d; i++) b.Deco(V(23.2 + i * 0.76, 6.3, 77.8), V(i % 4d == 2d ? 0.26 : 0.5, 0.6, 0.06), "flat", new SolidOpts { Tint = WHITE });
            // Tanques: anéis de solda, escada marinheiro, guarda-corpo e registro.
            foreach (var (x, z) in new[] { (-20d, 56d), (-9d, 56d), (-20d, 67d), (-9d, 67d) })
            {
                foreach (var y in new[] { 2.6, 3.9, 5.2, 6.5 }) b.Cyl(V(x, y, z), 7.44, 0.05, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = 0x9da099 });
                double s = x < -14d ? 1d : -1d;
                double lx = x + s * 3.82;
                foreach (var k in new[] { -0.24, 0.24 }) b.Deco(V(lx, 3.7, z + k), V(0.05, 7.4, 0.05), "metalFlat", new SolidOpts { Tint = 0x7a7f80 });
                for (double y = 0.4; y < 7.3; y += 0.38) b.Deco(V(lx, y, z), V(0.04, 0.04, 0.48), "metalFlat", new SolidOpts { Tint = 0x7a7f80 });
                for (double i = 0d; i < 12d; i++)
                {
                    double a = (i / 12d) * Math.PI * 2d;
                    b.Deco(V(x + Math.Sin(a) * 3.6, 7.6, z + Math.Cos(a) * 3.6), V(0.05, 1d, 0.05), "metalFlat", new SolidOpts { Tint = 0x8a8f8c }.With(FAR));
                    b.Deco(V(x + Math.Sin(a + 0.262) * 3.48, 8.08, z + Math.Cos(a + 0.262) * 3.48), V(1.86, 0.05, 0.05), "metalFlat", new SolidOpts { Tint = 0x8a8f8c, Ry = a + 0.262 }.With(FAR));
                }
                b.Deco(V(x, 4.6, z - 3.7), V(2.2, 1.1, 0.14), "flat", new SolidOpts { Tint = 0xc8641e });
                b.Deco(V(x, 4.6, z - 3.78), V(1.5, 0.2, 0.04), "flat", new SolidOpts { Tint = WHITE });
                b.Cyl(V(x + s * 2.2, 0.5, z + (z < 60d ? 3.3 : -3.3)), 0.5, 0.12, "paintedSteel", new SolidOpts { Rx = H, Collider = SolidCollider.None, Tint = RED });
            }
            // Carga solta.
            Spool(b, -25d, 37d, 1.7, false, 0x33393c);
            Spool(b, -23.4, 37.3, 1.4, false, 0x7a3a20);
            Spool(b, 41.4, 24d, 1.9, true, 0x33393c);
            Spool(b, 41.2, 27d, 1.5, true, 0x2f5676);
            Spool(b, 40d, -24d, 1.7, false, 0x7a3a20);
            Spool(b, -5d, 94.6, 1.7, true, 0x33393c);
            Pallets(b, 22.4, 20.6, 6d);
            Pallets(b, 41.8, 18d, 9d);
            Pallets(b, 28d, -39.6, 7d);
            Pallets(b, 34.4, -39.4, 4d);
            Pallets(b, 21.6, 46.4, 6d);
            Pallets(b, 41.6, 92d, 8d);
            foreach (var (x, z) in new[] { (13.2, 34d), (14.6, 34.4), (16d, 34.2), (20.6, 39d), (27d, 39d), (-21.4, -38.6), (13.4, 74.6), (12.6, 73.4), (-13.6, 47d), (-16d, 47.2), (22d, 72.8) }) Cone(b, x, z);
        }

        /// <summary>Percorre as paredes já montadas e acrescenta rodapé, faixa, barrado e juntas de painel.</summary>
        private static void TrimWalls(LevelBuilder b, Func<string, Vec3, bool> pick, Trim t)
        {
            foreach (var s in b.Solids.ToArray())
            {
                if (s.Shape != SolidShape.Box || !(s.Visible) || s.Unlit || s.Collider != SolidCollider.World || (s.Ry) != 0 || (s.Rx) != 0 || (s.Rz) != 0 || !(pick(s.Mat, s.P))) continue;
                var (sx, sy, sz) = s.S;
                var ax = sx >= sz;
                double len = ax ? sx : sz;
                double th = ax ? sz : sx;
                double y0 = s.P.Y - sy / 2d;
                if (th > 0.45 || len < 0.4 || sy < 0.7) continue;
                void put(double y, double h, double extra, double l, double o, string mat, int tint)
                {
                    b.Deco(ax ? V(s.P.X + o, y, s.P.Z) : V(s.P.X, y, s.P.Z + o), ax ? V(l, h, th + extra) : V(th + extra, h, l), mat, new SolidOpts { Tint = tint });
                }
                if (t.Dado != null && sy > t.Dado.Value.H) { put(y0 + t.Dado.Value.H / 2d, t.Dado.Value.H, 0.02, len, 0d, "labWall", t.Dado.Value.Tint); put(y0 + t.Dado.Value.H, 0.05, 0.035, len, 0d, "flat", 0xd8c890); }
                if (t.Base != null) put(y0 + 0.07, 0.14, 0.05, len, 0d, "flat", t.Base.Value);
                if (t.Stripe != null && sy > t.Stripe.Value.Y + 0.3) put(y0 + t.Stripe.Value.Y, t.Stripe.Value.H, 0.014, len, 0d, "flat", t.Stripe.Value.Tint);
                if (t.Seams != null && sy > 1.8) { double n = Math.Floor(len / t.Seams.Value); for (double i = 1d; i < n; i++) put(s.P.Y, sy, 0.012, 0.022, (i / n - 0.5) * len, "flat", (t.SeamTint ?? 0x59666c)); }
            }
        }

        /// <summary>Forro modular: perfis em T, placas perfuradas e grelhas.</summary>
        private static void CeilingGrid(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double step = 2.4)
        {
            double nx = JsMath.Round((x1 - x0) / step);
            double nz = JsMath.Round((z1 - z0) / step);
            double w = x1 - x0;
            double d = z1 - z0;
            for (double i = 0d; i <= nx; i++) b.Deco(V(x0 + (i / nx) * w, y - 0.012, (z0 + z1) / 2d), V(0.05, 0.024, d), "flat", new SolidOpts { Tint = 0x8f9a9e });
            for (double i = 0d; i <= nz; i++) b.Deco(V((x0 + x1) / 2d, y - 0.012, z0 + (i / nz) * d), V(w, 0.024, 0.05), "flat", new SolidOpts { Tint = 0x8f9a9e });
            for (double i = 0d; i < nx; i++)
                for (double j = 0d; j < nz; j++)
                    if ((i * 3d + j * 5d) % 11d == 2d)
                    {
                        double cx = x0 + ((i + 0.5) / nx) * w;
                        double cz = z0 + ((j + 0.5) / nz) * d;
                        b.Deco(V(cx, y - 0.02, cz), V(0.9, 0.04, 0.9), "metalFlat", new SolidOpts { Tint = 0x9aa4a8 });
                        for (double k = 0d; k < 4d; k++) b.Deco(V(cx, y - 0.045, cz - 0.3 + k * 0.2), V(0.8, 0.012, 0.08), "flat", new SolidOpts { Tint = 0x20262a });
                    }
        }

        /// <summary>Complexo Ícaro: painéis, rodapés, forro, luzes de rota e garagem.</summary>
        public static void LabDetails(LevelBuilder b)
        {
            TrimWalls(b, (m, p) => ((m == "labWall" || m == "labSteel") && p.Y < 6d), new Trim { Base = 0x2c3438, Stripe = (1.16, 0.09, 0x3f8fa8), Seams = 1.6 });
            TrimWalls(b, (m, p) => (m == "concrete" && p.Z > 28.05), new Trim { Base = 0x24282a, Dado = (1.2, 0x8aa0a4) });
            TrimWalls(b, (m, p) => (m == "concrete" && p.Z <= 28.05), new Trim { Base = 0x24282a, Stripe = (1.16, 0.09, 0xc8641e) });
            CeilingGrid(b, -31.8, 11.2, 31.8, 27.8, 3.6);
            CeilingGrid(b, -31.8, -13.8, 31.8, -9.2, 3.6);
            CeilingGrid(b, -31.8, -8.8, -9.3, 10.8, 3.6);
            CeilingGrid(b, 9.3, -8.8, 31.8, 10.8, 3.6);
            CeilingGrid(b, 32.4, -6.8, 67.8, 6.8, 4.4);
            CeilingGrid(b, 32.4, -29.8, 67.8, -7.2, 4.4);
            // Átrio: nervuras, passarela técnica e luz de borda.
            for (double x = -8d; x <= 8d; x += 2d) foreach (var z in new[] { -8.78, 10.78 }) b.Deco(V(x, 5.85, z), V(0.14, 4d, 0.14), "metalFlat", new SolidOpts { Tint = 0x6a7a80 });
            for (double z = -7d; z <= 9d; z += 2d) foreach (var x in new[] { -8.78, 8.78 }) b.Deco(V(x, 5.85, z), V(0.14, 4d, 0.14), "metalFlat", new SolidOpts { Tint = 0x6a7a80 });
            foreach (var s in new[] { -1d, 1d })
            {
                b.Deco(V(s * 8.8, 3.95, 1d), V(0.08, 0.05, 19.4), "glowCyan", new SolidOpts { Unlit = true, CastShadow = false });
                b.Deco(V(0d, 3.95, 1d + s * 9.8), V(17.4, 0.05, 0.08), "glowCyan", new SolidOpts { Unlit = true, CastShadow = false });
            }
            for (double i = 0d; i < 12d; i++)
            {
                double a = (i / 12d) * Math.PI * 2d;
                b.Deco(V(Math.Sin(a) * 3.6, 0.008, 1d + Math.Cos(a) * 3.6), V(0.3, 0.016, 1.1), "flat", new SolidOpts { Tint = (i % 2d) != 0 ? 0x2c3438 : 0xd0a020, Ry = a });
            }
            // Hangar de carga: vigas, tubulação e faixas.
            foreach (var z in new[] { -16.5, -20.5, -24.5, -28.5 }) foreach (var (x, w) in new[] { (-23d, 17.6), (0d, 27.6), (23d, 17.6) }) b.Deco(V(x, 3.45, z), V(w, 0.28, 0.2), "paintedSteel", new SolidOpts { Tint = 0x55606a });
            foreach (var (y, t) in new[] { (3.1, 0x8b989d), (2.85, 0xc8641e) }) b.Pipe(V(-13.7, y, -29.5), V(-3.4, y, -29.5), 0.16, t);
            Hazard(b, -3.4, -29.3, 3.4, -28.5);
            foreach (var x in new[] { -4d, 4d }) line(b, x, -28d, x, -14.4, 0xd0a020);
            foreach (var x in new[] { -13.6, 13.6 }) foreach (var z in new[] { -27d, -18d }) Extinguisher(b, x + (x > 0d ? 0.2 : -0.2), z, x > 0d ? -1d : 1d, 0d);
            // Estufa e contenção: canaletas, avisos e faixas.
            foreach (var x in new[] { 35.3, 42.7, 50.1, 57.5, 64d }) b.Deco(V(x, 0.005, 18d), V(0.3, 0.01, 17d), "metalFlat", new SolidOpts { Tint = 0x4a5459 });
            foreach (var x in new[] { 46.8, 53.4 }) line(b, x, -28d, x, -8d, 0xc8641e, 0.12);
            Hazard(b, 48d, -8.2, 52.6, -7.4);
            Hazard(b, 32.6, 7.6, 35.4, 8.2);
            foreach (var z in new[] { -3.6, 3.6 }) b.Pipe(V(32.4, 4.05, z), V(67.6, 4.05, z), 0.26, 0xaab4b8);
            // Garagem: vigas, vagas, números e batentes.
            foreach (var z in new[] { 36d, 46d, 56d }) b.Deco(V(0d, 4.02, z), V(63.6, 0.36, 0.5), "concrete");
            foreach (var x in new[] { -24d, -12d, 0d, 12d, 24d }) b.Deco(V(x, 4.08, 47d), V(0.4, 0.24, 37.6), "concrete");
            for (double x = -28.5; x <= 28.5; x += 3d) foreach (var z in new[] { 31.6, 64.2 }) if (Math.Abs(x) > 6d) b.Deco(V(x, 0.07, z), V(1.7, 0.14, 0.18), "concrete", new SolidOpts { Tint = 0xd8c890 });
            foreach (var x in new[] { -9d, 9d })
                foreach (var z in new[] { 40d, 52d })
                {
                    b.Deco(V(x, 0.006, z), V(0.2, 0.012, 2d), "flat", new SolidOpts { Tint = WHITE });
                    foreach (var k in new[] { -1d, 1d }) b.Deco(V(x + k * 0.22, 0.006, z - 0.8), V(0.62, 0.012, 0.18), "flat", new SolidOpts { Tint = WHITE, Ry = k * -0.8 });
                }
            foreach (var (x, z, d) in new[] { (-8d, 44d, 1.6), (16d, 52d, 2.1), (17d, 53d, 1.2), (-19d, 41d, 1.4), (6d, 60d, 1.8) }) b.Cyl(V(x, 0.004, z), d, 0.008, "puddle", new SolidOpts { Collider = SolidCollider.None });
            Tray(b, V(-31d, 3.7, 41d), V(31d, 3.7, 41d));
            Duct(b, -6d, 3.45, 31d, 64d, 0.5, 4.1);
            Hazard(b, -2.2, 28.4, 2.2, 29d);
            Extinguisher(b, -31.8, 48d, 1d, 0d);
            Extinguisher(b, 31.8, 36d, -1d, 0d);
        }

        /// <summary>Estação Lameiro: cartazes, placas, piso tátil, instalações e oficina.</summary>
        public static void StationDetails(LevelBuilder b)
        {
            var PAPER = new[] { 0xb8482c, 0x2f6b6b, 0xc79a22, 0x3a4f6a, 0x7a3a50, 0x5c7a4a };
            void poster(double x, double y, double z, double s, double i)
            {
                b.Deco(V(x, y, z), V(1.36, 1.96, 0.05), "metalFlat", new SolidOpts { Tint = 0x6a6f70 });
                b.Deco(V(x, y, z - s * 0.03), V(1.24, 1.84, 0.02), "labWall", new SolidOpts { Tint = PAPER[(int)(i % 6d)] });
                if (i % 3d == 0d)
                {
                    b.Cyl(V(x, y + 0.2, z - s * 0.045), 0.8, 0.01, "flat", new SolidOpts { Rx = H, Collider = SolidCollider.None, Tint = 0xe8dcc0 });
                    b.Deco(V(x, y - 0.62, z - s * 0.045), V(0.9, 0.16, 0.01), "flat", new SolidOpts { Tint = 0xe8dcc0 });
                }
                else
                    if (i % 3d == 1d) for (double k = 0d; k < 4d; k++) b.Deco(V(x, y + 0.55 - k * 0.3, z - s * 0.045), V(1.0 - k * 0.2, 0.14, 0.01), "flat", new SolidOpts { Tint = 0xe8dcc0 });
                    else
                    {
                        b.Deco(V(x - 0.2, y + 0.1, z - s * 0.045), V(0.4, 1.1, 0.01), "flat", new SolidOpts { Tint = 0x20262a });
                        b.Deco(V(x + 0.28, y - 0.2, z - s * 0.045), V(0.4, 0.7, 0.01), "flat", new SolidOpts { Tint = 0xe8dcc0 });
                    }
            }
            new[] { -33d, -21d, -12.6, -5d, 10d, 16d, 30.6 }.Each((x, i) =>
            {
                if (x != 16d) poster(x, 2.4, 13.82, 1d, i);
            });
            new[] { -34d, -20.6, -14d, -2d, 8d, 20d, 32d }.Each((x, i) => poster(x, 2.4, -13.82, -1d, i + 2d));
            // Plataformas: piso tátil, juntas e placas penduradas com o mapa da linha.
            foreach (var s in new[] { -1d, 1d })
            {
                b.Deco(V(0d, 0.008, s * 5.45), V(84d, 0.016, 0.42), "rubber", new SolidOpts { Tint = 0xe0b840 });
                b.Deco(V(0d, -0.12, s * 4.98), V(84d, 0.24, 0.06), "concrete", new SolidOpts { Tint = 0xc4beb0 });
                foreach (var x in new[] { -30d, -6d, 18d })
                {
                    foreach (var k in new[] { -1.2, 1.2 }) b.Deco(V(x + k, 5.1, s * 9d), V(0.04, 2.5, 0.04), "metalFlat", new SolidOpts { Tint = 0x4a4d4c });
                    b.Deco(V(x, 3.55, s * 9d), V(3.2, 0.62, 0.14), "paintedSteel", new SolidOpts { Tint = 0x1f3d40 });
                    foreach (var f in new[] { -1d, 1d })
                    {
                        b.Deco(V(x, 3.42, s * 9d + f * 0.076), V(2.8, 0.05, 0.01), "flat", new SolidOpts { Tint = 0xb5432a });
                        for (double i = 0d; i < 6d; i++) b.Deco(V(x - 1.3 + i * 0.52, 3.42, s * 9d + f * 0.082), V(0.12, 0.12, 0.01), "flat", new SolidOpts { Tint = i == 3d ? 0xe6b93c : 0xe8e2cc });
                        b.Deco(V(x - 0.5, 3.68, s * 9d + f * 0.076), V(1.7, 0.12, 0.01), "flat", new SolidOpts { Tint = 0xe8e2cc });
                    }
                }
                Tray(b, V(-41.6, 5.8, s * 12.4), V(41.6, 5.8, s * 12.4));
                for (double x = -39d; x <= 39d; x += 6d) b.Deco(V(x, 5.3, s * 13.72), V(0.08, 0.8, 0.5), "metalFlat", new SolidOpts { Tint = 0x4a4d4c });
                b.Deco(V(0d, 1.22, s * 13.83), V(84d, 0.07, 0.05), "tilesGreen", new SolidOpts { Tint = 0xd8e8dc });
                b.Deco(V(0d, 0.08, s * 13.83), V(84d, 0.16, 0.06), "concrete", new SolidOpts { Tint = 0x7a7a74 });
            }
            // Caixões do teto: vigas longitudinais.
            foreach (var z in new[] { -10.6, -4d, 4d, 10.6 }) b.Deco(V(0d, 6.26, z), V(84d, 0.28, 0.36), "concreteDark");
            for (double x = -30d; x <= 36d; x += 12d) b.Deco(V(x, 6.28, 0d), V(0.36, 0.24, 28d), "concreteDark");
            // Trilho de energia e caixas na vala.
            foreach (var s in new[] { -1d, 1d })
            {
                b.Deco(V(10d, -0.86, s * 4.4), V(104d, 0.1, 0.14), "metalFlat", new SolidOpts { Tint = 0x8a5a30 });
                for (double x = -40d; x < 60d; x += 5d) b.Deco(V(x, -0.98, s * 4.4), V(0.16, 0.24, 0.26), "flat", new SolidOpts { Tint = 0xc9c2b0 });
            }
            for (double x = 43.5; x < 62d; x += 3d)
                foreach (var s in new[] { -1d, 1d })
                {
                    b.Deco(V(x, 1.6, s * 4.8), V(0.3, 5.4, 0.12), "concrete", new SolidOpts { Tint = 0x9a9a92 });
                    b.Deco(V(x, 2.4, s * 4.72), V(0.08, 0.5, 0.14), "metalFlat", new SolidOpts { Tint = 0x4a4d4c });
                }
            foreach (var y2 in new[] { 2.2, 2.35, 2.5 }) foreach (var s in new[] { -1d, 1d }) b.Deco(V(52d, y2, s * 4.66), V(19.6, 0.06, 0.06), "flat", new SolidOpts { Tint = y2 > 2.4 ? 0x7a2a1c : 0x1a1c1d });
            // Saguão e galeria: vigas, dutos, cartazes, letreiros e faixa no piso.
            for (double x = -104d; x <= -46d; x += 5.8) b.Deco(V(x, 8.02, 0d), V(0.4, 0.36, 28d), "concreteDark");
            foreach (var z in new[] { -3.4, 3.4 }) b.Deco(V(-86d, 8.05, z), V(39.6, 0.3, 0.3), "concreteDark");
            foreach (var z in new[] { -6.6, 6.6 }) { b.Pipe(V(-105.6, 7.6, z), V(-66.4, 7.6, z), 0.24, 0x6f7a78); b.Pipe(V(-105.6, 7.3, z), V(-66.4, 7.3, z), 0.12, 0x9a3b22); }
            b.Deco(V(-86d, 3.606, 0d), V(39.4, 0.012, 0.16), "flat", new SolidOpts { Tint = 0xb5432a });
            foreach (var z in new[] { -0.3, 0.3 }) b.Deco(V(-86d, 3.606, z), V(39.4, 0.012, 0.05), "flat", new SolidOpts { Tint = 0xe0d8c0 });
            foreach (var s in new[] { -1d, 1d })
                for (double i = 0d; i < 4d; i++)
                {
                    double x = -102.7 + i * 10d;
                    for (double k = 0d; k < 6d; k++) if (((i * 5d + k * 3d + (s > 0d ? 1d : 0d)) % 7d) != 0) b.Deco(V(x - 1.4 + k * 0.52, 6.8, s * 7.12), V(0.34, 0.4, 0.04), "flat", new SolidOpts { Tint = 0xe8dcc0 });
                    b.Deco(V(x, 6.28, s * 7.05), V(4.6, 0.05, 0.5), "metalFlat", new SolidOpts { Tint = 0x8a8d8c });
                    for (double k = 0d; k < 4d; k++) b.Deco(V(x - 2.05 + k * 1.37, 5.4, s * 7.4), V(0.05, 1.8, 0.1), "metalFlat", new SolidOpts { Tint = 0x8a8d8c });
                }
            foreach (var x in new[] { -98d, -90d, -82d, -74d }) foreach (var z in new[] { -4.6, 4.6 }) foreach (var k in new[] { -1d, 1d }) b.Deco(V(x + k * 0.37, 5.7, z), V(0.03, 0.9, 0.5), "labWall", new SolidOpts { Tint = PAPER[(int)(Math.Abs(x + z + k) % 6d)] });
            poster(-62.5, 5.7, -13.83, -1d, 0d);
            poster(-58.5, 5.7, -13.83, -1d, 4d);
            poster(-56d, 5.7, 13.83, 1d, 5d);
            // Oficina: barrado pintado, valas, dutos, talha e faixas de segurança.
            TrimWalls(b, (m, p) => (m == "concrete" && p.X > 61d), new Trim { Base = 0x24282a, Dado = (1.7, 0x6f8f84) });
            double y = -1.1;
            foreach (var z in new[] { -15.6, 15.6 }) b.Pipe(V(62.4, 6.9, z), V(119.6, 6.9, z), 0.8, 0xb4b9b8, "metalFlat");
            for (double x = 65d; x < 120d; x += 4d) foreach (var z in new[] { -15.6, 15.6 }) b.Cyl(V(x, 6.9, z), 0.92, 0.08, "metalFlat", new SolidOpts { Rz = H, Collider = SolidCollider.None, Tint = 0x8d9291 });
            foreach (var z in new[] { -20.8, 20.8 }) { b.Pipe(V(62.4, 6d, z), V(119.6, 6d, z), 0.18, RED); b.Pipe(V(62.4, 5.7, z), V(119.6, 5.7, z), 0.14, 0x6f7a78); }
            foreach (var x in new[] { 64d, 74d, 90d, 106d, 118d }) b.Deco(V(x, 7.3, 0d), V(0.24, 0.5, 44d), "paintedSteel", new SolidOpts { Tint = 0x4b5453 });
            foreach (var z in new[] { -5.4, 5.4 }) b.Deco(V(91d, 6.6, z), V(57.4, 0.3, 0.2), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
            b.Deco(V(90.2, 6.75, 0d), V(0.7, 0.5, 11.4), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
            b.Deco(V(90.2, 6.2, 1.4), V(0.8, 0.7, 0.8), "paintedSteel", new SolidOpts { Tint = 0x9a3b22 });
            b.Deco(V(90.2, 5.2, 1.4), V(0.04, 1.6, 0.04), "flat", new SolidOpts { Tint = 0x111111, Unlit = true });
            b.Cyl(V(90.2, 4.3, 1.4), 0.24, 0.3, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xc8641e });
            foreach (var z in new[] { -15.2, -8.8, -5d, 5d, 8.8, 15.2 }) line(b, 62.6, z, 119.4, z, YELLOW, 0.1, y);
            Hazard(b, 62.4, -4.8, 63.2, 4.8, y);
            Hazard(b, 118.6, -3d, 119.6, 3d, y);
            Hazard(b, 66d, 16.9, 113.6, 17.4, y);
            foreach (var (x, z, d) in new[] { (75d, 0d, 2d), (88d, 0.4, 1.4), (104d, -7d, 2.2), (66d, 10d, 1.6) }) b.Cyl(V(x, y + 0.004, z), d, 0.008, "puddle", new SolidOpts { Collider = SolidCollider.None });
            foreach (var x in new[] { 68d, 84d, 102d, 116d })
            {
                Extinguisher(b, x, 21.78, 0d, -1d);
                b.Deco(V(x + 2d, 1.2, -21.74), V(1.6, 0.9, 0.06), "flat", new SolidOpts { Tint = 0x1f3d40 });
                b.Deco(V(x + 2d, 1.3, -21.7), V(1.2, 0.12, 0.02), "flat", new SolidOpts { Tint = 0xe8e2cc });
                b.Deco(V(x + 2d, 1.05, -21.7), V(0.8, 0.08, 0.02), "flat", new SolidOpts { Tint = 0xe6b93c });
            }
        }
    }
}
