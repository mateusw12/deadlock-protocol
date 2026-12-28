using System;
using System.Collections.Generic;
using System.Linq;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Noise;
using static Deadlock.Core.Kit;
using static Deadlock.Core.Details;

namespace Deadlock.Core
{
    public static class Clutter
    {
        private const double H = Math.PI / 2d;
        private const int DARK = 0x2b3134;
        private const int STEEL = 0x8a9194;
        private const int WHITE = 0xdcdad0;
        private static readonly SolidOpts GLOW = new SolidOpts { Unlit = true, CastShadow = false };
        private static readonly SolidOpts SMALL = new SolidOpts { Unlit = true, CastShadow = false };
        /// <summary>Rodeiro de trem: eixo, duas rodas com friso e caixas de graxa.</summary>
        public static void Wheelset(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Cyl(0d, 0.46, 0d, 0.2, 2.1, "w", "metalFlat", 0x6a5a4e);
            foreach (var k in new[] { -1d, 1d })
            {
                l.Cyl(k * 0.72, 0.46, 0d, 0.92, 0.12, "w", "metalFlat", 0x7c746a);
                l.Cyl(k * 0.64, 0.46, 0d, 1.0, 0.03, "w", "metalFlat", 0x8f877c);
                l.Cyl(k * 0.79, 0.46, 0d, 0.62, 0.03, "w", "rust", 0xc09a80);
                l.Cyl(k * 0.98, 0.46, 0d, 0.34, 0.2, "w", "paintedSteel", 0x3a4044);
            }
            l.Solid(0d, 0d, 2.1, 0.95, 0.9);
        }

        /// <summary>Bancada de oficina com morsa, gavetas e painel de ferramentas.</summary>
        public static void Workbench(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Box(0d, 0.87, 0d, 2.4, 0.08, 0.8, "wood", 0xd8c4a0);
            foreach (var k in new[] { -1d, 1d }) foreach (var d in new[] { -0.32, 0.32 }) l.Box(k * 1.1, 0.42, d, 0.08, 0.84, 0.08, "paintedSteel", 0x2f5a52);
            l.Box(-0.7, 0.55, 0d, 0.8, 0.54, 0.7, "paintedSteel", 0x9a3b22);
            foreach (var h in new[] { 0.4, 0.58, 0.74 }) l.Box(-0.7, h, 0.36, 0.72, 0.13, 0.02, "paintedSteel", 0xb04a2c);
            foreach (var h in new[] { 0.4, 0.58, 0.74 }) l.Box(-0.7, h, 0.38, 0.3, 0.02, 0.02, "metalFlat", STEEL);
            l.Box(0.5, 0.2, 0d, 1.2, 0.04, 0.7, "metalFlat", STEEL);
            l.Solid(0d, 0d, 2.4, 0.9, 0.8);
            l.Box(0.85, 0.98, 0.26, 0.16, 0.16, 0.3, "paintedSteel", 0x2f5676);
            l.Box(0.85, 1.07, 0.16, 0.2, 0.1, 0.07, "metalFlat", 0x5a6062);
            l.Box(0.85, 1.07, 0.38, 0.2, 0.1, 0.07, "metalFlat", 0x5a6062);
            l.Box(0d, 1.65, -0.38, 2.4, 1.1, 0.04, "labWall", 0x6f8f84);
            new[] { (-1d, 0.5), (-0.82, 0.42), (-0.64, 0.36), (-0.46, 0.3), (0.35, 0.56), (0.55, 0.44), (0.75, 0.5), (1.0, 0.36) }.Each((q, i) =>
            {
                var (w, h) = q;
                l.Box(w, 1.95 - h / 2d, -0.345, 0.05, h, 0.025, "metalFlat", (i % 2d) != 0 ? 0x9aa0a2 : 0x6a7072);
                l.Box(w, 1.97, -0.34, 0.12, 0.07, 0.03, (i % 3d) != 0 ? "metalFlat" : "flat", (i % 3d) != 0 ? 0x9aa0a2 : 0xb8432a);
            });
            l.Cyl(-0.05, 1.7, -0.34, 0.34, 0.03, "d", "metalFlat", 0x9aa0a2);
            l.Prop("cement_bag", 0.5, 0.22, 0d, 90d, 0.8);
            l.Prop("medical_box", 0.1, 0.91, 0.05, 15d, 0.8);
        }

        /// <summary>Conjunto de solda: dois cilindros num carrinho.</summary>
        public static void WeldCart(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Box(0d, 0.12, 0d, 0.62, 0.04, 0.36, "metalFlat", DARK);
            foreach (var (w, t, h) in new[] { (-0.15, 0x2f6b3f, 1.35), (0.15, 0x8f2c1e, 1.05) })
            {
                l.Cyl(w, 0.14 + h / 2d, 0d, 0.25, h, "h", "paintedSteel", t);
                l.Cyl(w, 0.2 + h, 0d, 0.12, 0.12, "h", "metalFlat", 0xb0a060);
                l.Cyl(w, 0.32 + h, 0d, 0.07, 0.12, "h", "metalFlat", STEEL);
            }
            foreach (var k in new[] { -1d, 1d }) { l.Box(k * 0.3, 0.75, -0.17, 0.03, 1.3, 0.03, "metalFlat", 0xc79a22); l.Cyl(k * 0.34, 0.14, -0.17, 0.28, 0.06, "w", "rubber", 0x3a3a3a); }
            l.Box(0d, 0.9, 0.0, 0.62, 0.03, 0.3, "metalFlat", 0xc79a22);
            l.Solid(0d, 0d, 0.6, 1.4, 0.4);
        }

        /// <summary>Torre de andaime com plataforma e escada.</summary>
        public static void Scaffold(LevelBuilder b, double x, double y, double z, double h, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            int t = 0xc79a22;
            foreach (var w in new[] { -1.1, 1.1 }) foreach (var d in new[] { -0.6, 0.6 }) { l.Cyl(w, h / 2d + 0.5, d, 0.06, h + 1d, "h", "metalFlat", t); l.Cyl(w, 0.07, d, 0.14, 0.08, "d", "rubber", DARK); }
            for (double k = 0.5; k <= h + 1d; k += 1d)
            {
                foreach (var d in new[] { -0.6, 0.6 }) l.Cyl(0d, k, d, 0.04, 2.2, "w", "metalFlat", t);
                foreach (var w in new[] { -1.1, 1.1 }) l.Cyl(w, k, 0d, 0.04, 1.2, "d", "metalFlat", t);
            }
            for (double i = 0d; i < 4d; i++) l.Box(0d, h, -0.45 + i * 0.3, 2.3, 0.05, 0.27, "wood", 0xc8b490);
            for (double k = 0.3; k < h; k += 0.32) l.Cyl(-1.1, k, 0d, 0.03, 0.5, "d", "metalFlat", STEEL);
            l.Solid(0d, 0d, 2.3, h, 1.3, SolidCollider.Clip);
        }

        /// <summary>Fileira de armários de vestiário.</summary>
        public static void Lockers(LevelBuilder b, double x, double y, double z, string face, double n, int tint = 0x4a6a78)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            double W = 0.42;
            l.Box(0d, 0.98, 0d, n * W, 1.84, 0.48, "paintedSteel", DARK);
            l.Solid(0d, 0d, n * W, 1.9, 0.5);
            for (double i = 0d; i < n; i++)
            {
                double w = (i - (n - 1d) / 2d) * W;
                l.Box(w, 0.98, 0.245, W - 0.03, 1.78, 0.02, "paintedSteel", tint);
                foreach (var h in new[] { 1.6, 1.66, 1.72 }) l.Box(w, h, 0.258, W * 0.55, 0.015, 0.01, "flat", 0x101416);
                l.Box(w + 0.13, 1.0, 0.265, 0.03, 0.12, 0.03, "metalFlat", STEEL);
            }
        }

        /// <summary>Dormentes empilhados.</summary>
        public static void Sleepers(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            for (double r = 0d; r < 3d; r++) for (double i = 0d; i < 4d - r; i++) l.Box((i % 2d) * 0.05 - r * 0.04, 0.1 + r * 0.2, (i - (3d - r) / 2d) * 0.3, 2.4, 0.18, 0.25, "wood", (i % 2d) != 0 ? 0x8a7258 : 0x776048);
            l.Solid(0d, 0d, 2.5, 0.6, 1.2);
        }

        /// <summary>Extintor no gancho, com a placa em cima; `z` é a parede. Um tiro o derruba, e a tecla de usar o tira dali.</summary>
        public static void Extinguisher(LevelBuilder b, double x, double y, double z, string face, string kind = "fire_extinguisher")
        {
            var l = new LocalBuilder(b, x, y, z, face); var s = Props.Get(kind).Size; double foot = 1.42 - s.Y, d = s.Z / 2 + 0.045;
            l.Box(0, 1.8, 0.012, 0.28, 0.28, 0.015, "flat", 0xb02a1c); l.Box(0, 1.84, 0.021, 0.18, 0.06, 0.004, "flat", 0xeae6dc); l.Box(0, 1.76, 0.021, 0.12, 0.03, 0.004, "flat", 0xeae6dc);
            l.Box(0, foot + s.Y * 0.62, 0.014, 0.09, 0.12, 0.02, "metalFlat", 0x4a4e50); l.Prop(kind, 0, foot, d);
        }

        /// <summary>Máquina de venda automática, com vitrine acesa.</summary>
        public static void Vending(LevelBuilder b, double x, double y, double z, string face, int tint)
        {
            var l = new LocalBuilder(b, x, y, z, face); l.Solid(0d, 0d, 1.0, 1.92, 0.78);
            // Gabinete vazado: a vitrine tem fundo, e as latas ficam de pé nas prateleiras.
            l.Box(0d, 0.05, -0.01, 0.94, 0.1, 0.7, "metalFlat", DARK); l.Box(0d, 1.0, -0.14, 1.0, 1.82, 0.48, "paintedSteel", tint);
            l.Box(-0.475, 1.0, 0.24, 0.05, 1.82, 0.28, "paintedSteel", tint); l.Box(0.36, 1.0, 0.24, 0.28, 1.82, 0.28, "paintedSteel", tint); l.Box(-0.115, 0.355, 0.24, 0.67, 0.53, 0.28, "paintedSteel", tint); l.Box(-0.115, 1.81, 0.24, 0.67, 0.2, 0.28, "paintedSteel", tint);
            l.Box(-0.115, 1.165, 0.106, 0.67, 1.09, 0.012, "flat", 0xbfd8d8, GLOW); l.Box(-0.115, 1.69, 0.33, 0.6, 0.02, 0.03, "glowWhite", 0xffffff, GLOW);
            var C = new[] { 0xb8482c, 0x2f6b6b, 0xc79a22, 0x5c7a4a, 0x3a4f6a };
            for (int r = 0; r < 4; r++)
            {
                double at = 0.64 + r * 0.262; bool tall = r < 2; l.Box(-0.115, at, 0.23, 0.66, 0.014, 0.22, "metalFlat", STEEL); l.Box(-0.115, at + 0.006, 0.344, 0.66, 0.035, 0.008, "flat", WHITE, SMALL);
                for (int i = 0; i < 6; i++)
                {
                    // Uma ou outra fileira já vendida.
                    if ((i * 2 + r * 3) % 11 == 7) continue; double w = -0.385 + i * 0.108, h = tall ? 0.15 : 0.12; int c = C[(i / 2 + r * 2) % 5];
                    l.Cyl(w, at + 0.007 + h / 2, 0.29, 0.066, h, "h", tall ? "flat" : "metalFlat", c, GLOW); if (tall) l.Cyl(w, at + 0.007 + h + 0.025, 0.29, 0.028, 0.05, "h", "flat", WHITE, GLOW); else l.Cyl(w, at + 0.007 + h, 0.29, 0.058, 0.006, "h", "metalFlat", 0xc4caca, GLOW);
                    l.Box(w, at + 0.006, 0.349, 0.04, 0.02, 0.004, "flat", i % 2 == 0 ? 0xb8321f : DARK, SMALL);
                }
            }
            foreach (double w in new[] { -0.44, 0.21 }) l.Box(w, 1.165, 0.385, 0.03, 1.12, 0.016, "metalFlat", DARK); foreach (double h in new[] { 0.61, 1.72 }) l.Box(-0.115, h, 0.385, 0.68, 0.03, 0.016, "metalFlat", DARK);
            l.Box(-0.115, 1.165, 0.375, 0.64, 1.09, 0.006, "glass", 0xffffff, GLOW);
            // Painel: visor, teclado, nota, moeda e troco.
            l.Box(0.36, 1.26, 0.385, 0.2, 0.62, 0.014, "metalFlat", DARK); l.Box(0.36, 1.5, 0.394, 0.14, 0.055, 0.006, "glowCyan", 0xffffff, GLOW);
            for (int k = 0; k < 12; k++) l.Box(0.36 + (k % 3 - 1) * 0.042, 1.41 - k / 3 * 0.036, 0.395, 0.03, 0.025, 0.01, "flat", k == 9 ? 0xb8321f : k == 11 ? 0x4a7a4a : STEEL, SMALL);
            l.Box(0.36, 1.2, 0.395, 0.1, 0.05, 0.012, "metalFlat", STEEL, SMALL); l.Box(0.36, 1.2, 0.402, 0.07, 0.008, 0.004, "flat", 0x080a0b, SMALL); l.Box(0.36, 1.11, 0.395, 0.05, 0.05, 0.012, "metalFlat", 0xb0a070, SMALL); l.Box(0.36, 1.11, 0.402, 0.006, 0.03, 0.004, "flat", 0x080a0b, SMALL);
            l.Box(0.36, 0.78, 0.383, 0.12, 0.1, 0.008, "metalFlat", STEEL, SMALL); l.Box(0.36, 0.78, 0.389, 0.09, 0.07, 0.004, "flat", 0x080a0b, SMALL); l.Cyl(0.46, 1.02, 0.388, 0.03, 0.012, "d", "metalFlat", 0xb0a070, SMALL);
            // Boca de retirada com tampa, faixa da marca, grade de ar e dobradiças.
            l.Box(-0.115, 0.36, 0.383, 0.6, 0.24, 0.008, "metalFlat", DARK); l.Box(-0.115, 0.38, 0.39, 0.52, 0.16, 0.01, "rubber", 0x181c1e, new SolidOpts { CastShadow = false }); l.Box(-0.115, 0.465, 0.395, 0.52, 0.02, 0.014, "metalFlat", STEEL, SMALL);
            l.Box(-0.115, 1.815, 0.385, 0.64, 0.13, 0.012, "flat", WHITE); l.Box(-0.115, 1.79, 0.392, 0.64, 0.03, 0.004, "flat", tint, SMALL); l.Box(-0.3, 1.835, 0.392, 0.18, 0.04, 0.004, "flat", DARK, SMALL);
            for (int k = 0; k < 4; k++) l.Box(-0.115, 0.13 + k * 0.025, 0.383, 0.5, 0.01, 0.006, "flat", 0x080a0b, SMALL); foreach (double h in new[] { 0.3, 1.0, 1.7 }) l.Cyl(-0.505, h, 0.36, 0.022, 0.09, "h", "metalFlat", DARK, SMALL);
        }

        /// <summary>Copiadora: gavetas de papel, painel, tampa com alimentador e bandeja de saída.</summary>
        public static void Copier(LevelBuilder b, double x, double y, double z, string face)
        {
            const int cream = 0xc4c6c2, dim = 0xa4a8a4; var l = new LocalBuilder(b, x, y, z, face); l.Solid(0, 0, 0.78, 1.1, 0.66);
            foreach (int k in new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) l.Cyl(k * 0.3, 0.03, d * 0.24, 0.06, 0.04, "w", "rubber", 0x181c1e, SMALL);
            l.Box(0, 0.34, 0, 0.74, 0.56, 0.6, "flat", cream); l.Box(0.27, 0.71, 0, 0.2, 0.18, 0.6, "flat", cream); l.Box(-0.1, 0.71, -0.2, 0.54, 0.18, 0.2, "flat", dim); l.Box(0, 0.86, 0, 0.78, 0.12, 0.64, "flat", 0x4a5256);
            for (int i = 0; i < 3; i++) { double h = 0.15 + i * 0.18; l.Box(0, h, 0.305, 0.7, 0.165, 0.02, "flat", i == 2 ? dim : cream); l.Box(0, h + 0.045, 0.318, 0.2, 0.025, 0.012, "flat", DARK, SMALL); l.Box(0.29, h + 0.04, 0.317, 0.05, 0.03, 0.004, "flat", WHITE, SMALL); }
            // Folhas saindo na bandeja e no alimentador.
            l.Box(-0.1, 0.632, 0.08, 0.46, 0.014, 0.36, "flat", DARK, SMALL); l.Box(-0.1, 0.65, 0.08, 0.297, 0.02, 0.21, "flat", 0xe6e2d4, SMALL);
            l.Box(-0.06, 0.95, -0.03, 0.62, 0.05, 0.54, "flat", cream); l.Box(-0.22, 1.02, -0.05, 0.24, 0.1, 0.42, "flat", dim); l.Box(0.09, 1.0, -0.05, 0.36, 0.016, 0.34, "flat", DARK, new SolidOpts { CastShadow = false }); l.Box(0.06, 1.02, -0.05, 0.297, 0.02, 0.21, "flat", 0xe6e2d4, SMALL);
            l.Box(0.05, 0.925, 0.3, 0.6, 0.02, 0.12, "flat", 0x31383c); l.Box(-0.06, 0.938, 0.3, 0.16, 0.006, 0.08, "glowCyan", 0xffffff, GLOW); for (int k = 0; k < 9; k++) l.Box(0.1 + k % 3 * 0.03, 0.94, 0.27 + k / 3 * 0.03, 0.02, 0.008, 0.02, "flat", WHITE, SMALL); l.Cyl(0.27, 0.94, 0.3, 0.035, 0.01, "h", "flat", 0x4a8a4a, SMALL);
        }

        /// <summary>Bebedouro de garrafão, com copos e torneiras.</summary>
        public static void Cooler(LevelBuilder b, double x, double y, double z, string face)
        {
            const int white = 0xd4d6d2; var l = new LocalBuilder(b, x, y, z, face); l.Solid(0, 0, 0.34, 1.4, 0.34);
            l.Box(0, 0.02, 0, 0.3, 0.04, 0.3, "flat", DARK); l.Box(0, 0.34, 0, 0.32, 0.6, 0.32, "flat", white); l.Box(0, 0.77, -0.06, 0.32, 0.26, 0.2, "flat", white); foreach (int k in new[] { -1, 1 }) l.Box(k * 0.15, 0.77, 0.1, 0.02, 0.26, 0.12, "flat", white); l.Box(0, 0.94, 0, 0.32, 0.08, 0.32, "flat", white);
            l.Box(0, 0.655, 0.1, 0.26, 0.02, 0.12, "metalFlat", DARK, SMALL); foreach (int k in new[] { -1, 1 }) { l.Cyl(k * 0.06, 0.84, 0.07, 0.03, 0.06, "h", "flat", white, SMALL); l.Box(k * 0.06, 0.875, 0.09, 0.03, 0.02, 0.05, "flat", k < 0 ? 0x2f5f9a : 0xb8321f, SMALL); }
            l.Box(0, 0.36, 0.163, 0.26, 0.5, 0.008, "flat", 0xc0c4c0, SMALL); l.Box(0.1, 0.4, 0.17, 0.015, 0.1, 0.012, "flat", DARK, SMALL);
            l.Cyl(0, 1.0, 0, 0.12, 0.06, "h", "flat", 0x3a6a8a); l.Cyl(0, 1.05, 0, 0.22, 0.05, "h", "windowDark", 0x7fb0c8); l.Cyl(0, 1.23, 0, 0.27, 0.32, "h", "windowDark", 0x7fb0c8); foreach (double h in new[] { 1.13, 1.23, 1.33 }) l.Cyl(0, h, 0, 0.278, 0.014, "h", "windowDark", 0x9cc8dc); l.Cyl(0, 1.4, 0, 0.25, 0.02, "h", "flat", 0x6a9ab4);
            l.Cyl(0.19, 0.72, 0, 0.075, 0.34, "h", "flat", 0xe6e2d4); l.Cyl(0.19, 0.53, 0, 0.082, 0.04, "h", "metalFlat", STEEL);
        }

        /// <summary>Capacho ou tapete de escritório: debrum, campo e faixa.</summary>
        public static void Mat(LevelBuilder b, double x0, double z0, double x1, double z1, double y, string mat, int tint)
        {
            int Mix(double k) => ((int)((tint >> 16) * k) << 16) | ((int)((tint >> 8 & 255) * k) << 8) | (int)((tint & 255) * k);
            void F(double e, double at, int c) => b.Deco(V((x0 + x1) / 2, at, (z0 + z1) / 2), V(x1 - x0 - e * 2, 0.012, z1 - z0 - e * 2), mat, new SolidOpts { Tint = c, CastShadow = false });
            F(0, y + 0.006, Mix(0.55)); F(0.05, y + 0.009, tint); F(0.16, y + 0.012, Mix(0.72)); F(0.2, y + 0.015, Mix(0.92));
        }

        /// <summary>Bilheteria automática.</summary>
        public static void TicketMachine(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Box(0d, 0.86, 0d, 0.8, 1.7, 0.5, "paintedSteel", 0xc4c6bd);
            l.Solid(0d, 0d, 0.8, 1.72, 0.5);
            l.Box(0d, 1.56, 0.255, 0.8, 0.2, 0.02, "flat", 0xb5432a);
            l.Box(-0.12, 1.22, 0.255, 0.4, 0.3, 0.02, "glowCyan", 0x9fd2e0, GLOW);
            l.Box(0.25, 1.2, 0.26, 0.14, 0.24, 0.02, "flat", DARK);
            l.Box(-0.1, 0.82, 0.26, 0.34, 0.09, 0.03, "flat", 0x101416);
            l.Box(0.25, 0.86, 0.26, 0.12, 0.03, 0.03, "glowAmber", 0xffffff, GLOW);
            l.Box(0d, 0.05, 0d, 0.86, 0.1, 0.56, "metalFlat", DARK);
        }

        /// <summary>Banco de espera com quatro assentos.</summary>
        public static void Seats(LevelBuilder b, double x, double y, double z, string face, int tint = 0xc8641e)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Box(0d, 0.36, 0d, 2.2, 0.06, 0.08, "metalFlat", STEEL);
            foreach (var k in new[] { -0.8, 0.8 }) { l.Box(k, 0.18, 0d, 0.06, 0.36, 0.06, "metalFlat", STEEL); l.Box(k, 0.015, 0d, 0.08, 0.03, 0.5, "metalFlat", STEEL); }
            for (double i = 0d; i < 4d; i++) { double w = -0.84 + i * 0.56; l.Box(w, 0.42, 0.04, 0.48, 0.04, 0.44, "flat", tint); l.Box(w, 0.68, -0.2, 0.48, 0.42, 0.04, "flat", tint); }
            l.Solid(0d, 0d, 2.2, 0.5, 0.5);
        }

        /// <summary>Dewar criogênico com manômetro.</summary>
        public static void CryoTank(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            b.Cyl(V(x, y + 0.82, z), 0.72, 1.4, "metalFlat", new SolidOpts { Tint = 0xc4ccd0 });
            foreach (var h in new[] { 0.35, 1.28 }) l.Cyl(0d, h, 0d, 0.75, 0.05, "h", "metalFlat", 0x8a9498);
            l.Cyl(0d, 1.6, 0d, 0.44, 0.18, "h", "metalFlat", 0xa4acb0);
            l.Cyl(0d, 1.76, 0d, 0.12, 0.16, "h", "metalFlat", 0xb0a060);
            l.Cyl(0.16, 1.7, 0.12, 0.14, 0.05, "d", "flat", WHITE);
            for (double i = 0d; i < 4d; i++)
            {
                double a = i * H + 0.78;
                b.Cyl(V(x + Math.Sin(a) * 0.28, y + 0.06, z + Math.Cos(a) * 0.28), 0.1, 0.12, "rubber", new SolidOpts { Collider = SolidCollider.None, Tint = DARK });
            }
            l.Box(0d, 0.95, 0.365, 0.3, 0.3, 0.02, "flat", 0xc79a22);
            l.Box(0d, 0.95, 0.38, 0.14, 0.14, 0.01, "flat", DARK);
        }

        /// <summary>Quadro com anotações e painel de avisos.</summary>
        public static void Whiteboard(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Box(0d, 1.6, 0d, 2.2, 1.2, 0.04, "metalFlat", STEEL);
            l.Box(0d, 1.6, 0.025, 2.1, 1.1, 0.01, "flat", 0xa9adad);
            l.Box(0d, 1.0, 0.06, 1.6, 0.03, 0.1, "metalFlat", STEEL);
            new[] { (-0.7, 1.95, 0.5, 0x2a4a6a), (-0.62, 1.82, 0.66, 0x2a4a6a), (-0.74, 1.69, 0.42, 0x2a4a6a), (-0.6, 1.4, 0.7, 0xa8321f), (0.35, 1.9, 0.9, 0x20262a), (0.2, 1.25, 0.5, 0x20262a) }.Each((q) => { var (w, h, s, t) = q; l.Box(w, h, 0.033, s, 0.025, 0.004, "flat", t); });
            l.Box(0.35, 1.58, 0.033, 0.02, 0.5, 0.004, "flat", 0x20262a);
            for (double i = 0d; i < 4d; i++) l.Box(0.1 + i * 0.18, 1.45 + i * 0.09, 0.034, 0.1, 0.02 + i * 0.05, 0.004, "flat", 0x3f8fa8);
        }

        /// <summary>Lixeiras de resíduos com tampa.</summary>
        public static void Bins(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            new[] { 0xc79a22, 0xa8321f, 0x3f6f8a }.Each((t, i) =>
            {
                double w = (i - 1d) * 0.5;
                l.Box(w, 0.36, 0d, 0.42, 0.7, 0.42, "flat", t);
                l.Box(w, 0.74, 0d, 0.45, 0.07, 0.45, "flat", DARK);
                l.Box(w, 0.45, 0.215, 0.2, 0.2, 0.01, "flat", WHITE);
            });
            l.Solid(0d, 0d, 1.44, 0.78, 0.45);
        }

        /// <summary>Carregador de carro elétrico.</summary>
        private static void Charger(LevelBuilder b, double x, double z, string face)
        {
            var l = new LocalBuilder(b, x, 0d, z, face);
            l.Box(0d, 0.72, 0d, 0.4, 1.44, 0.3, "flat", 0xd4dadb);
            l.Solid(0d, 0d, 0.4, 1.45, 0.3);
            l.Box(0d, 1.2, 0.155, 0.28, 0.2, 0.01, "glowCyan", 0x7fd8a0, GLOW);
            l.Box(0d, 0.85, 0.155, 0.12, 0.2, 0.05, "flat", DARK);
            l.Cyl(0.14, 0.62, 0.18, 0.3, 0.04, "d", "rubber", 0x303030);
            l.Box(0d, 0.05, 0d, 0.6, 0.1, 0.5, "concrete", 0xffffff);
        }

        /// <summary>Carrinho de motor/peças sobre cavaletes.</summary>
        private static void Engine(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            foreach (var k in new[] { -0.6, 0.6 }) { l.Box(k, 0.24, 0d, 0.12, 0.48, 0.7, "paintedSteel", 0xc79a22); l.Box(k, 0.03, 0d, 0.3, 0.06, 0.9, "paintedSteel", 0xc79a22); }
            l.Box(0d, 0.8, 0d, 1.5, 0.6, 0.72, "paintedSteel", 0x5a6e66);
            l.Cyl(0.98, 0.8, 0d, 0.56, 0.44, "w", "metalFlat", 0x70787a);
            l.Cyl(1.24, 0.8, 0d, 0.14, 0.14, "w", "metalFlat", STEEL);
            for (double i = 0d; i < 7d; i++) l.Box(-0.6 + i * 0.2, 1.12, 0d, 0.05, 0.08, 0.66, "paintedSteel", 0x4a5c55);
            l.Box(-0.4, 0.8, 0.38, 0.4, 0.3, 0.06, "metalFlat", DARK);
            l.Solid(0.1, 0d, 1.9, 1.1, 0.75);
        }

        /// <summary>Talha de corrente presa à treliça.</summary>
        private static void ChainHoist(LevelBuilder b, double x, double z)
        {
            b.Deco(V(x, 7.75, z), V(2.6, 0.16, 0.14), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
            b.Deco(V(x, 7.45, z), V(0.4, 0.4, 0.3), "paintedSteel", new SolidOpts { Tint = 0xc8641e });
            foreach (var k in new[] { -0.08, 0.08 }) b.Cyl(V(x + k, 4.6, z), 0.025, 5.3, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x6a7072 });
            b.Deco(V(x, 1.9, z), V(0.18, 0.22, 0.12), "paintedSteel", new SolidOpts { Tint = 0xc8641e });
            b.Cyl(V(x, 1.72, z), 0.1, 0.16, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = STEEL });
        }

        /// <summary>Estação Lameiro: oficina, galeria, saguão e plataformas.</summary>
        public static void StationClutter(LevelBuilder b)
        {
            double y = -1.1;
            double c = 3.6;
            // Oficina de trens.
            foreach (var (x, z, f) in new[] { (65d, -6.4, "e"), (66.6, -6.4, "e"), (68.2, -6.4, "e"), (116.6, 7.6, "n"), (116.6, 9d, "n") }) Wheelset(b, x, y, z, f);
            foreach (var x in new[] { 73d, 77.6, 95d, 111d }) Workbench(b, x, y, -21.4, "s");
            Engine(b, 81.4, y, -7.8, "s");
            Engine(b, 101.4, y, 7.8, "n");
            Engine(b, 64.6, y, 13.6, "e");
            WeldCart(b, 90.4, y, 8.8, "s");
            WeldCart(b, 98.4, y, -21.2, "s");
            WeldCart(b, 113.6, y, 8.4, "w");
            Scaffold(b, 92.6, y, 15.2, 2.2, "s");
            Scaffold(b, 71.6, y, -9.4, 2.2, "s");
            Sleepers(b, 64.4, y, -12.6, "e");
            Sleepers(b, 117.6, y, -5.8, "e");
            Lockers(b, 100.6, y, 21.4, "n", 8d);
            Lockers(b, 78d, y, 21.4, "n", 6d, 0x7a5a3a);
            Spool(b, 109.6, 9.4, 1.4, true, 0x33393c, y);
            Spool(b, 87.6, -5.4, 1.2, true, 0x7a3a20, y);
            Pallets(b, 116.8, 15.6, 6d, y);
            Pallets(b, 69.4, 14.4, 5d, y);
            foreach (var (x, z) in new[] { (74d, 1.4), (74.4, -0.6), (92.6, 1.6), (109.6, 1.6), (109.4, -1.4), (67.4, 5d) }) Cone(b, x, z, y);
            b.Prop("barrel_01", 79.6, y, 20.6, 10d).Prop("barrel_01", 82.6, y, 21d, 40d).Prop("barrel_03", 83.4, y, 20.8, 0d).Prop("barrel_01", 92.8, y, -21.2, 0d).Prop("barrel_03", 93.6, y, -21d, 30d).Prop("metal_tool_chest", 84.4, y, -8.2, 20d, 1.3).Prop("metal_tool_chest", 103.8, y, 8.4, 200d, 1.3).Prop("hand_truck", 86d, y, 21d, 180d).Prop("steel_frame_shelves_03", 88.4, y, 21.4, 180d).Prop("steel_frame_shelves_03", 106.6, y, 21.4, 180d).Prop("worn_metal_rack", 109.4, y, 21.4, 180d).Prop("old_tyre", 95.4, y, 20.8, 0d).Prop("old_tyre", 95.4, y + 0.17, 20.85, 40d).Prop("wetfloorsign_01", 88.6, y, 1.6, 30d).Prop("industrial_storage_cart", 91.6, y, -8.4, 10d).Prop("cardboard_box_01", 91.4, y + 1.0, -8.4, 20d, 1.1).Prop("cement_bag", 65.4, y, 16.8, 20d).Prop("cement_bag", 65.4, y + 0.17, 16.8, 10d).Prop("cement_bag", 65.5, y + 0.34, 16.8, 25d);
            b.Prop("wooden_crate_01", 107.8, y, -20.8, 10d).Prop("wooden_crate_02", 109d, y, -20.6, 80d).Prop("plastic_crate_02", 107.8, y + 0.35, -20.8, 25d).Prop("industrial_pastic_container", 100.4, y, -21d, 0d).Prop("industrial_pastic_container", 101d, y, -21.1, 20d).Prop("industrial_pastic_container", 100.7, y + 0.42, -21d, 8d).Prop("trash_can", 69.6, y, -21.2, 0d).Prop("television_02", 95.6, y + 0.91, -21.4, 0d);
            // Galeria e saguão.
            Vending(b, -83d, c, -6.86, "s", 0x7a2a22);
            Vending(b, -97.4, c, 6.86, "n", 0x1f3d50);
            Vending(b, -53.4, c, 13.4, "n", 0x7a2a22);
            Vending(b, -55d, c, 13.4, "n", 0x1f3d50);
            foreach (var z in new[] { -12.4, -11.2, -10d }) TicketMachine(b, -65.5, c, z, "e");
            Seats(b, -94d, c, 6.5, "n");
            Seats(b, -74.2, c, 6.5, "n");
            Seats(b, -90.6, c, -6.5, "s");
            Seats(b, -60.4, c, -13.3, "s", 0x2f6b6b);
            Seats(b, -57.8, c, -13.3, "s", 0x2f6b6b);
            Bins(b, -87.2, c, 6.8, "n");
            Bins(b, -70d, c, -6.8, "s");
            b.Prop("trashbag", -100d, c, 5.8, 20d).Prop("trashbag", -100.5, c, 6.3, 80d).Prop("cardboard_box_01", -85.4, c, -5.8, 30d, 1.2).Prop("cardboard_box_01", -85.9, c, -6.3, 70d, 1.1).Prop("plastic_crate_02", -78d, c, 6.6, 20d).Prop("plastic_crate_02", -78d, c + 0.25, 6.6, 28d).Prop("wetfloorsign_01", -60d, c, -4d, 40d).Prop("industrial_storage_cart", -104.6, c, 6d, 0d).Prop("trashbag", -62.8, c, 12.9, 0d);
            foreach (var (x, z) in new[] { (-99d, 2.8), (-99d, -2.8), (-58.8, 2.8) }) Cone(b, x, z, c);
            // Plataformas.
            Vending(b, 15.8, 0d, -13.4, "s", 0x1f3d50);
            Vending(b, -23.6, 0d, 13.4, "n", 0x7a2a22);
            Seats(b, 21.4, 0d, -13.2, "s");
            Seats(b, 6.4, 0d, 13.2, "n");
            Seats(b, -36d, 0d, 13.2, "n", 0x2f6b6b);
            Seats(b, -24.4, 0d, -13.2, "s", 0x2f6b6b);
            Bins(b, -31.6, 0d, -13.5, "s");
            Bins(b, 11.4, 0d, 13.5, "n");
            TicketMachine(b, -40.8, 0d, 13.4, "n");
            b.Prop("cardboard_box_01", 26.6, 0d, -13d, 20d, 1.2).Prop("cardboard_box_01", 27.2, 0d, -13.2, 70d, 1d).Prop("cardboard_box_01", 26.8, 0.36, -13.1, 5d, 1d).Prop("trashbag", 13.6, 0d, 13.2, 0d).Prop("trashbag", -37.6, 0d, -13d, 50d).Prop("hand_truck", -39.6, 0d, -12.8, 30d).Prop("industrial_storage_cart", -11.6, 0d, -12.8, 90d).Prop("wetfloorsign_01", -14d, 0d, 8.6, 10d);
        }

        /// <summary>Complexo Ícaro: garagem, corredores, laboratórios e contenção.</summary>
        public static void LabClutter(LevelBuilder b)
        {
            // Garagem.
            foreach (var x in new[] { -26.8, -20.8, 11.8, 20.8 }) Charger(b, x, 29d, "s");
            Charger(b, -15d, 65d, "n");
            Charger(b, 12.4, 65d, "n");
            foreach (var (x, z) in new[] { (-3.6, 34.6), (3.6, 34.6), (-2.4, 42.8), (22.4, 62d), (27.6, 62d), (25d, 61.2), (-12.8, 41.4) }) Cone(b, x, z);
            Pallets(b, 30.4, 60.6, 7d);
            Pallets(b, 28.8, 61d, 4d);
            Spool(b, -30.4, 63.6, 1.4, true, 0x33393c);
            Spool(b, 9.6, 30.4, 1.2, false, 0x7a3a20);
            WeldCart(b, -31.2, 0d, 46.4, "e");
            Lockers(b, 31.4, 0d, 45.6, "w", 6d);
            Vending(b, 5.4, 0d, 28.9, "s", 0x1f3d50);
            Seats(b, -6.4, 0d, 28.9, "s", 0x3f6f8a);
            Bins(b, -9.4, 0d, 28.8, "s");
            Workbench(b, 31.3, 0d, 41.6, "w");
            b.Prop("old_tyre", 30.6, 0d, 50d, 0d).Prop("old_tyre", 30.6, 0.17, 50d, 30d).Prop("old_tyre", 30.62, 0.34, 50d, 70d).Prop("old_tyre", 30d, 0d, 50.6, 10d).Prop("cardboard_box_01", -31d, 0d, 57.6, 10d, 1.3).Prop("cardboard_box_01", -31d, 0.42, 57.6, 40d, 1.1).Prop("cardboard_box_01", -30.6, 0d, 58.3, 70d, 1.2).Prop("trashbag", 30.8, 0d, 63.8, 0d).Prop("trashbag", 30.2, 0d, 64.2, 60d).Prop("industrial_storage_cart", -9.6, 0d, 30.6, 10d).Prop("hand_truck", 14.6, 0d, 40d, 60d).Prop("metal_tool_chest", 31.2, 0d, 39.8, -90d, 1.3).Prop("barrel_01", -31.2, 0d, 36.2, 0d).Prop("barrel_03", -30.6, 0d, 36.8, 0d).Prop("security_camera_01", -8d, 3.7, 29d, 180d).Prop("security_camera_01", 8d, 3.7, 29d, 180d).Prop("cement_bag", 12.4, 0d, 57.4, 0d).Prop("cement_bag", 12.5, 0.18, 57.4, 12d).Prop("cement_bag", 13.1, 0d, 57.3, 80d);
            // Recepção, segurança e corredor.
            Seats(b, -5.6, 0d, 26.9, "n", 0x3f6f8a);
            Seats(b, 5.4, 0d, 26.9, "n", 0x3f6f8a);
            Vending(b, 6.4, 0d, 25d, "w", 0x2a4a5c);
            Whiteboard(b, -31.7, 0d, 24.6, "e");
            Whiteboard(b, -10d, 0d, 17.16, "s");
            Lockers(b, 12.4, 0d, 17.4, "s", 7d, 0x6a8088);
            Lockers(b, 24.4, 0d, 17.4, "s", 5d, 0x6a8088);
            Seats(b, -22.6, 0d, 16.6, "n", 0x3f6f8a);
            Seats(b, 20.4, 0d, 16.6, "n", 0x3f6f8a);
            Bins(b, -9.8, 0d, 16.65, "n");
            Bins(b, 15.2, 0d, 16.65, "n");
            CryoTank(b, 30.8, 0d, 11.8, "s");
            CryoTank(b, 30d, 0d, 11.8, "s");
            CryoTank(b, -30.8, 0d, 16.3, "n");
            CryoTank(b, -30d, 0d, 16.3, "n");
            CryoTank(b, 7.8, 0d, 16.4, "n");
            b.Prop("industrial_storage_cart", -16.2, 0d, 11.8, 0d).Prop("medical_box", -16.2, 1.05, 11.8, 20d).Prop("industrial_storage_cart", 25.4, 0d, 11.8, 0d).Prop("cardboard_box_01", 25.2, 1.0, 11.8, 10d).Prop("trash_can", -7.8, 0d, 16.6, 180d).Prop("security_camera_01", -6.6, 3.2, 17.3, 0d).Prop("cardboard_box_01", 14d, 0d, 27.2, 20d, 1.2).Prop("cardboard_box_01", 14d, 0.4, 27.2, 60d, 1d);
            // Alas, corredor norte e hangar.
            Whiteboard(b, -31.7, 0d, 4d, "e");
            Whiteboard(b, 24d, 0d, 10.84, "n");
            Bins(b, -14.4, 0d, 10.6, "n");
            Bins(b, 31.4, 0d, 8d, "w");
            CryoTank(b, -13.8, 0d, -8.2, "s");
            CryoTank(b, -14.6, 0d, -8.2, "s");
            CryoTank(b, -15.4, 0d, -8.2, "s");
            Seats(b, 26d, 0d, -13.5, "s", 0x3f6f8a);
            Seats(b, -14d, 0d, -13.5, "s", 0x3f6f8a);
            Bins(b, 5.4, 0d, -13.6, "s");
            Vending(b, -6.4, 0d, -13.5, "s", 0x2a4a5c);
            Lockers(b, -30.4, 0d, -13.5, "s", 5d, 0x6a8088);
            Pallets(b, -12.8, -16d, 6d);
            Pallets(b, 12.8, -20.6, 5d);
            Spool(b, -4.6, -28.6, 1.2, true, 0x33393c);
            WeldCart(b, 29.6, 0d, -29.2, "s");
            Workbench(b, -24d, 0d, -29.3, "s");
            Lockers(b, 17d, 0d, -14.6, "n", 6d, 0x6a8088);
            Cone(b, -3.8, -25.4);
            Cone(b, 3.8, -25.4);
            b.Prop("industrial_pastic_container", -16d, 0d, -29.2, 0d).Prop("industrial_pastic_container", -16.6, 0d, -29.1, 10d).Prop("industrial_pastic_container", -16.3, 0.42, -29.2, 4d).Prop("hand_truck", 10.2, 0d, -28.8, 20d).Prop("barrel_03", 28.6, 0d, -16d, 0d).Prop("barrel_03", 29.4, 0d, -15.6, 40d).Prop("propane_tank", 30.6, 0d, -15.2, 0d).Prop("propane_tank", 31d, 0d, -15.8, 0d).Prop("wooden_crate_02", -27d, 0d, -16d, 80d).Prop("cardboard_box_01", 8.4, 1.3, -19.4, 30d, 1.2);
            // Ala leste.
            foreach (var (x, z) in new[] { (34d, -8d), (34.8, -8d), (66.8, -20.4), (66.8, -21.3), (66.8, -22.2) }) CryoTank(b, x, 0d, z, "s");
            Whiteboard(b, 40d, 0d, 6.88, "n");
            Whiteboard(b, 62d, 0d, -6.88, "s");
            Seats(b, 36.4, 0d, 6.5, "n", 0x3f6f8a);
            Bins(b, 46d, 0d, 6.6, "n");
            Bins(b, 55.6, 0d, -6.6, "s");
            Lockers(b, 67.6, 0d, -4.4, "w", 5d, 0x6a8088);
            b.Prop("industrial_storage_cart", 47.4, 0d, -25.6, 90d).Prop("medical_box", 47.4, 1.05, -25.6, 0d).Prop("plastic_crate_02", 36d, 0d, 26.8, 10d).Prop("plastic_crate_02", 36d, 0.25, 26.8, 22d).Prop("cement_bag", 38d, 0d, 27d, 80d).Prop("cement_bag", 38d, 0.18, 27d, 95d).Prop("industrial_pastic_container", 44d, 0d, 27.4, 0d).Prop("industrial_pastic_container", 60d, 0d, 27.4, 0d).Prop("trash_can", 52d, 0d, 27.4, 180d);
        }

        /// <summary>Carga paletizada e cintada, com filme e etiqueta.</summary>
        public static void Load(LevelBuilder b, double x, double y, double z, string face, double layers, int tint = 0xffe6c4)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            double top = 0.15 + layers * 0.36;
            l.Box(0d, 0.13, 0d, 1.2, 0.03, 1d, "crateWood", 0xb59a78);
            foreach (var k in new[] { -0.5, 0d, 0.5 }) l.Box(k, 0.06, 0d, 0.12, 0.11, 0.98, "crateFrame", 0xc0a888);
            for (double r = 0d; r < layers; r++)
                for (double i = 0d; i < 2d; i++)
                    for (double j = 0d; j < 2d; j++)
                    {
                        if (r == layers - 1d && i + j == 2d && layers > 2d) continue;
                        l.Box((i - 0.5) * 0.56 + (r % 2d) * 0.012, 0.33 + r * 0.36, (j - 0.5) * 0.47, 0.545, 0.35, 0.455, "crateFrame", ((i + j + r) % 3d) != 0 ? tint : 0xe9cba0);
                        l.Box((i - 0.5) * 0.56, 0.33 + r * 0.36, (j - 0.5) * 0.94 + ((j) != 0 ? -0.004 : 0.004), 0.06, 0.352, 0.02, "flat", 0xa08a62, SMALL);
                    }
            foreach (var k in new[] { -0.28, 0.28 }) foreach (var s in new[] { -1d, 1d }) l.Box(k, (top + 0.15) / 2d, s * 0.475, 0.016, top - 0.5 * (layers > 2d ? 0.72 : 0d), 0.008, "flat", DARK, SMALL);
            l.Box(0.3, 0.7, 0.474, 0.16, 0.11, 0.006, "flat", WHITE, SMALL);
            l.Box(0.3, 0.7, 0.479, 0.11, 0.03, 0.004, "flat", DARK, SMALL);
            l.Solid(0d, 0d, 1.2, top, 1d);
        }

        /// <summary>Paleteira manual.</summary>
        private static void PalletJack(LevelBuilder b, double x, double z, string face, int tint = 0xb8432a)
        {
            var l = new LocalBuilder(b, x, 0d, z, face);
            foreach (var k in new[] { -0.2, 0.2 }) { l.Box(k, 0.11, 0.35, 0.16, 0.05, 1.15, "paintedSteel", tint); l.Cyl(k, 0.05, 0.85, 0.09, 0.12, "w", "rubber", DARK); }
            l.Box(0d, 0.2, -0.32, 0.56, 0.3, 0.2, "paintedSteel", tint);
            l.Cyl(0d, 0.36, -0.42, 0.12, 0.44, "h", "metalFlat", STEEL);
            foreach (var k in new[] { -0.09, 0.09 }) l.Cyl(k, 0.1, -0.44, 0.2, 0.05, "w", "rubber", DARK);
            l.Box(0d, 0.76, -0.56, 0.05, 0.9, 0.05, "metalFlat", DARK);
            l.Box(0d, 1.24, -0.56, 0.34, 0.05, 0.05, "metalFlat", DARK);
            foreach (var k in new[] { -0.16, 0.16 }) l.Box(k, 1.16, -0.56, 0.04, 0.2, 0.04, "rubber", DARK);
            l.Solid(0d, 0.1, 0.56, 0.5, 1.4, SolidCollider.Clip);
        }

        /// <summary>Escada de estoque com rodas e patamar.</summary>
        private static void StockLadder(LevelBuilder b, double x, double z, string face)
        {
            var l = new LocalBuilder(b, x, 0d, z, face);
            int t = 0x2f5a86;
            for (double i = 0d; i < 6d; i++)
            {
                l.Box(0d, 0.25 + i * 0.27, 0.75 - i * 0.24, 0.62, 0.04, 0.24, "grate", 0x9aa3a5);
                foreach (var k in new[] { -0.33, 0.33 }) l.Box(k, (0.25 + i * 0.27) / 2d, 0.75 - i * 0.24, 0.04, 0.25 + i * 0.27, 0.04, "metalFlat", t);
            }
            l.Box(0d, 1.6, -0.72, 0.62, 0.04, 0.44, "grate", 0x9aa3a5);
            foreach (var k in new[] { -0.33, 0.33 })
            {
                l.Box(k, 1.3, -0.92, 0.04, 2.6, 0.04, "metalFlat", t);
                l.Box(k, 2.1, -0.5, 0.04, 1.0, 0.04, "metalFlat", t);
                l.Box(k, 2.58, -0.71, 0.04, 0.04, 0.46, "metalFlat", t);
                foreach (var d in new[] { -0.92, 0.75 }) l.Cyl(k * 1.12, 0.09, d, 0.18, 0.05, "w", "rubber", DARK);
            }
            l.Box(0d, 2.58, -0.92, 0.66, 0.04, 0.04, "metalFlat", t);
            l.Solid(0d, -0.05, 0.72, 1.6, 1.8, SolidCollider.Clip);
        }

        /// <summary>Prensa de papelão com fardo.</summary>
        private static void Baler(LevelBuilder b, double x, double z, string face)
        {
            var l = new LocalBuilder(b, x, 0d, z, face);
            int g = 0x3f6b4c;
            foreach (var k in new[] { -0.86, 0.86 }) l.Box(k, 1.35, 0d, 0.16, 2.7, 1.0, "paintedSteel", g);
            l.Box(0d, 1.2, -0.42, 1.6, 2.4, 0.1, "paintedSteel", g);
            l.Box(0d, 2.62, 0d, 1.88, 0.2, 1.02, "paintedSteel", g);
            l.Box(0d, 0.12, 0d, 1.6, 0.24, 1d, "paintedSteel", DARK);
            l.Box(0d, 0.62, 0.02, 1.5, 0.74, 0.84, "crateFrame", 0xffe6c4);
            foreach (var h in new[] { 0.36, 0.5, 0.66, 0.8 }) l.Box(0d, h, 0.445, 1.46, 0.02, 0.01, "flat", 0x7c5f3a, SMALL);
            foreach (var k in new[] { -0.45, 0d, 0.45 }) l.Box(k, 0.62, 0.452, 0.02, 0.75, 0.01, "metalFlat", STEEL, SMALL);
            l.Box(0d, 1.72, 0d, 1.52, 0.12, 0.84, "metalFlat", STEEL);
            l.Cyl(0d, 2.15, 0d, 0.16, 0.8, "h", "metalFlat", 0xb4babc);
            l.Cyl(0d, 3.0, 0d, 0.3, 0.62, "h", "paintedSteel", g);
            l.Box(0d, 0.42, 0.5, 1.58, 0.36, 0.05, "paintedSteel", 0xc79a22);
            l.Box(0.86, 1.5, 0.53, 0.14, 0.34, 0.08, "flat", 0x2a2d2f);
            l.Cyl(0.86, 1.58, 0.58, 0.06, 0.03, "d", "flat", 0xc03020);
            l.Cyl(0.86, 1.46, 0.58, 0.05, 0.03, "d", "flat", 0x3f8a4c);
            l.Solid(0d, 0d, 1.9, 2.7, 1.02);
        }

        /// <summary>Fardo de papelão prensado.</summary>
        private static void Bale(LevelBuilder b, double x, double y, double z, string face)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Box(0d, 0.4, 0d, 1.4, 0.8, 0.8, "crateFrame", 0xf6d9b0);
            for (double i = 0d; i < 9d; i++) l.Box((i % 3d - 1d) * 0.02, 0.07 + i * 0.083, 0d, 1.43 + (i % 2d) * 0.03, 0.03, 0.82 + (i % 3d) * 0.02, "crateFrame", (i % 2d) != 0 ? 0xcfae84 : 0xffe9c8, SMALL);
            foreach (var k in new[] { -0.42, 0d, 0.42 }) l.Box(k, 0.4, 0d, 0.02, 0.83, 0.87, "metalFlat", STEEL, SMALL);
            l.Solid(0d, 0d, 1.4, 0.8, 0.82);
        }

        /// <summary>Envolvedora: mesa giratória e coluna.</summary>
        private static void Wrapper(LevelBuilder b, double x, double z, string face)
        {
            var l = new LocalBuilder(b, x, 0d, z, face);
            l.Cyl(0d, 0.05, 0.3, 1.7, 0.09, "h", "metalFlat", 0x6d7476);
            l.Box(0d, 0.05, -0.85, 1.0, 0.1, 0.8, "paintedSteel", 0xc8641e);
            l.Box(0d, 1.25, -0.95, 0.36, 2.4, 0.34, "paintedSteel", 0xc8641e);
            l.Box(0.02, 1.2, -0.74, 0.3, 0.6, 0.12, "paintedSteel", DARK);
            l.Cyl(0.02, 1.2, -0.6, 0.18, 0.52, "h", "flat", 0xc9d6da);
            l.Box(0.34, 1.35, -0.86, 0.26, 0.34, 0.16, "flat", 0x2a2d2f);
            l.Box(0.34, 1.42, -0.775, 0.16, 0.1, 0.01, "glowCyan", 0x9fd2e0, GLOW);
            l.Solid(0d, -0.95, 0.6, 2.4, 0.5);
        }

        /// <summary>Balança de piso com mostrador.</summary>
        private static void Scale(LevelBuilder b, double x, double z, string face)
        {
            var l = new LocalBuilder(b, x, 0d, z, face);
            l.Box(0d, 0.05, 0d, 1.3, 0.09, 1.3, "metalFlat", 0x767d80);
            l.Box(0d, 0.1, 0d, 1.22, 0.012, 1.22, "grate", 0x9aa3a5);
            l.Cyl(0.55, 0.6, -0.72, 0.06, 1.2, "h", "metalFlat", STEEL);
            l.Box(0.55, 1.25, -0.7, 0.34, 0.24, 0.12, "flat", 0x2a2d2f);
            l.Box(0.55, 1.27, -0.635, 0.24, 0.1, 0.01, "glowRed", 0xffffff, GLOW);
            l.Solid(0.55, -0.72, 0.2, 1.4, 0.2);
        }

        /// <summary>Gaiola de rodízios com pacotes.</summary>
        private static void Cage(LevelBuilder b, double x, double z, string face, double full)
        {
            var l = new LocalBuilder(b, x, 0d, z, face);
            int t = 0x9aa3a5;
            l.Box(0d, 0.17, 0d, 0.8, 0.04, 0.7, "metalFlat", t);
            foreach (var w in new[] { -0.38, 0.38 }) foreach (var d in new[] { -0.33, 0.33 }) { l.Box(w, 0.95, d, 0.035, 1.55, 0.035, "metalFlat", t); l.Cyl(w * 0.9, 0.07, d * 0.9, 0.13, 0.04, "w", "rubber", DARK); }
            foreach (var h in new[] { 0.45, 0.75, 1.05, 1.35, 1.7 }) { foreach (var w in new[] { -0.38, 0.38 }) l.Box(w, h, 0d, 0.02, 0.02, 0.66, "metalFlat", t, SMALL); l.Box(0d, h, -0.33, 0.76, 0.02, 0.02, "metalFlat", t, SMALL); }
            for (double i = 0d; i < 4d; i++)
            {
                double o = -0.22 + i * 0.15;
                foreach (var w in new[] { -0.38, 0.38 }) l.Box(w, 0.95, o, 0.014, 1.5, 0.014, "metalFlat", t, SMALL);
                l.Box(o, 0.95, -0.33, 0.014, 1.5, 0.014, "metalFlat", t, SMALL);
            }
            for (double i = 0d; i < full; i++) l.Prop("cardboard_box_01", ((i % 2d) != 0 ? 0.17 : -0.17), 0.19 + Math.Floor(i / 2d) * 0.35, 0d, 86d + ((i * 53d) % 12d), 1d);
            l.Solid(0d, 0d, 0.8, 1.7, 0.7);
        }

        /// <summary>Relógio de ponto com cartões.</summary>
        private static void TimeClock(LevelBuilder b, double x, double z, string face)
        {
            var l = new LocalBuilder(b, x, 0d, z, face);
            l.Box(0d, 1.5, 0.07, 0.3, 0.4, 0.14, "flat", 0xc4c6bd);
            l.Cyl(0d, 1.58, 0.145, 0.2, 0.01, "d", "flat", 0xf0eee2);
            l.Box(0d, 1.61, 0.152, 0.012, 0.07, 0.004, "flat", DARK, SMALL);
            l.Box(0.025, 1.58, 0.152, 0.05, 0.012, 0.004, "flat", DARK, SMALL);
            l.Box(0.55, 1.5, 0.03, 0.5, 0.62, 0.05, "metalFlat", 0x5a6265);
            for (double r = 0d; r < 4d; r++) for (double i = 0d; i < 4d; i++) if (((r * 4d + i) % 5d) != 0) l.Box(0.37 + i * 0.12, 1.28 + r * 0.15, 0.062, 0.09, 0.11, 0.01, "flat", ((r + i) % 3d) != 0 ? 0xe3d9b8 : 0xc9b48a, SMALL);
        }

        /// <summary>Placa de corredor pendurada: barra de cor e algarismo em estêncil.</summary>
        private static void AisleSign(LevelBuilder b, double x, double z, double n)
        {
            foreach (var k in new[] { -0.5, 0.5 }) b.Deco(V(x + k, 6.55, z), V(0.02, 2.5, 0.02), "metalFlat", new SolidOpts { Tint = DARK }.With(SMALL));
            b.Deco(V(x, 5.1, z), V(1.3, 0.8, 0.05), "paintedSteel", new SolidOpts { Tint = 0x1f4a63 });
            var on = (n) switch { 1 => "bc", 2 => "abged", 3 => "abgcd", _ => "" };
            foreach (var s in new[] { -1d, 1d })
            {
                double w = z + s * 0.03;
                void p(double dx, double y, double sx, double sy, int t = WHITE)
                {
                    b.Deco(V(x + s * dx, 5.1 + y, w), V(sx, sy, 0.008), "flat", new SolidOpts { Tint = t }.With(SMALL));
                }
                p(-0.54, 0d, 0.12, 0.7, 0xc79a22);
                var seg = new Dictionary<char, (double, double, double, double)> { ['a'] = (0d, 0.25, 0.28, 0.07), ['b'] = (0.12, 0.13, 0.07, 0.3), ['c'] = (0.12, -0.13, 0.07, 0.3), ['d'] = (0d, -0.25, 0.28, 0.07), ['e'] = (-0.12, -0.13, 0.07, 0.3), ['g'] = (0d, 0d, 0.28, 0.07) };
                foreach (char c in on) { var (dx, y, sx, sy) = seg[c]; p(dx, y, sx, sy); }
                p(0.42, 0.1, 0.26, 0.05);
                p(0.42, -0.02, 0.26, 0.05);
                p(0.36, -0.14, 0.14, 0.05);
            }
        }

        /// <summary>Papéis, papelão e cintas soltas no piso, e manchas de óleo.</summary>
        private static void Litter(LevelBuilder b, (double, double)[] spots, double y = 0d)
        {
            spots.Each((q, i) =>
            {
                var (x, z) = q;
                double a = (i * 2.4) % 6.28;
                double k = i % 4d;
                SolidOpts o = new SolidOpts { Ry = a, CastShadow = false };
                if (k == 0d) for (double j = 0d; j < 4d; j++) b.Deco(V(x + Math.Sin(a + j * 1.7) * 0.3 * j, y + 0.006 + j * 0.002, z + Math.Cos(a + j * 1.7) * 0.28 * j), V(0.21, 0.004, 0.297), "flat", new SolidOpts { Tint = (j % 2d) != 0 ? 0xe3dfd0 : 0xcfc8b0, Ry = a + j, CastShadow = false, Unlit = true });
                else
                    if (k == 1d)
                    {
                        b.Deco(V(x, y + 0.008, z), V(0.95, 0.012, 0.6), "crateFrame", new SolidOpts { Tint = 0xffe6c4 }.With(o));
                        b.Deco(V(x + 0.3, y + 0.02, z + 0.24), V(0.5, 0.01, 0.4), "crateFrame", new SolidOpts { Tint = 0xe9cba0, Ry = a + 0.5 }.With(o));
                    }
                    else
                        if (k == 2d) for (double j = 0d; j < 3d; j++) b.Deco(V(x + j * 0.09, y + 0.012 + j * 0.02, z + j * 0.13), V(1.1 - j * 0.2, 0.022, 0.1), "crateWood", new SolidOpts { Tint = 0xb59a78, Ry = a + j * 0.45 }.With(o));
                        else for (double j = 0d; j < 3d; j++) b.Cyl(V(x + j * 0.37, y + 0.003 + j * 0.001, z + (j % 2d) * 0.3), 0.9 - j * 0.26, 0.004, "puddle", new SolidOpts { Collider = SolidCollider.None, Tint = 0x4a4038, CastShadow = false });
            });
        }

        /// <summary>Galpão 12: expedição, manutenção, reciclagem e vestiário.</summary>
        public static void WarehouseClutter(LevelBuilder b)
        {
            // Oeste: manutenção sob as janelas.
            Workbench(b, -21.1, 0d, 12.2, "e");
            WeldCart(b, -21d, 0d, 13.9, "e");
            Scaffold(b, -20.7, 0d, 17d, 3d, "e");
            Engine(b, -18d, 0d, 19.2, "n");
            ChainHoist(b, -18d, 19.2);
            Lockers(b, -14.8, 0d, 20.5, "n", 4d, 0x7a5a3a);
            b.Prop("metal_tool_chest", -20.9, 0d, 10d, 90d, 1.2).Prop("old_tyre", -20.8, 0d, 7.4, 0d).Prop("old_tyre", -20.8, 0.17, 7.42, 40d).Prop("old_tyre", -20.8, 0.34, 7.38, 70d).Prop("old_tyre", -20.2, 0d, 6.4, 10d).Prop("worn_metal_rack", -21.1, 0d, 5d, 90d).Prop("barrel_01", -21d, 0d, 1.8, 0d).Prop("barrel_03", -21d, 0d, 1.1, 40d).Prop("barrel_01", -20.3, 0d, 1.4, 80d).Prop("portable_generator", -20.8, 0d, -0.9, 90d);
            // Oeste: reciclagem.
            Baler(b, -20.9, -13d, "e");
            Bale(b, -20.8, 0d, -10.6, "e");
            Bale(b, -20.8, 0.8, -10.7, "e");
            Bale(b, -19.7, 0d, -10.6, "e");
            Bale(b, -20.7, 0d, -16.8, "n");
            Pallets(b, -17.9, -9.2, 9d);
            Pallets(b, -16.5, -9.4, 5d);
            Spool(b, -14.2, -12.6, 1.3, true, 0x33393c);
            Spool(b, -14d, -14.2, 1.1, true, 0x7a3a20);
            b.Prop("industrial_storage_cart", -17.6, 0d, -14.4, 80d).Prop("cardboard_box_01", -17.6, 1.0, -14.4, 20d, 1.2).Prop("trashbag", -19.2, 0d, -15.6, 0d).Prop("trashbag", -18.7, 0d, -15.9, 70d).Prop("trash_can_rust", -21d, 0d, -19.3, 90d);
            // Leste: expedição junto às docas.
            Wrapper(b, 18.9, 5.4, "w");
            Load(b, 18.6, 0.1, 5.4, "w", 4d);
            Scale(b, 18.8, -3.4, "w");
            Charger(b, 21.3, -6.4, "w");
            Charger(b, 21.3, -8d, "w");
            Load(b, 20.6, 0d, -11d, "w", 3d);
            Load(b, 20.6, 0d, -12.6, "w", 4d, 0xf2dcc0);
            Load(b, 19.1, 0d, -11.2, "w", 2d);
            PalletJack(b, 17.2, -11.4, "e");
            PalletJack(b, 11.6, 5.4, "s", 0x2f5a86);
            foreach (var z in new[] { -4.35, 0.35, 7.65, 12.35 }) for (double i = 0d; i < 2d; i++) b.Deco(V(21.5, 0.45 + i * 0.6, z), V(0.16, 0.5, 0.26), "rubber", new SolidOpts { Tint = DARK });
            // Leste: canto do descanso.
            Vending(b, 21.2, 0d, 19d, "w", 0x1f3d50);
            Vending(b, 21.2, 0d, 17.8, "w", 0x7a2a22);
            Seats(b, 17.4, 0d, 20.4, "n", 0x2f6b6b);
            Whiteboard(b, 14.6, 0d, 20.76, "n");
            TimeClock(b, 11.6, 20.8, "n");
            Bins(b, 19.6, 0d, 20.5, "n");
            // Corredores: escada de estoque, paleteira, carga à espera e placas.
            StockLadder(b, 1.7, -8.4, "s");
            StockLadder(b, -5.4, 8.6, "n");
            PalletJack(b, -4.2, 0.2, "e");
            Load(b, 5d, 0d, -4.6, "e", 3d);
            Load(b, 5d, 0d, -6d, "e", 2d, 0xf2dcc0);
            Load(b, -8.5, 0d, 13.4, "w", 3d);
            Load(b, 0.6, 0d, 0.4, "n", 2d);
            foreach (var z in new[] { 14.6, -14.6 })
                (new[] { -6.5, -1.8, 3d }).Each((x, i) =>
                {
                    AisleSign(b, x, z, (new[] { 1d, 2d, 3d })[(int)(i)]);
                });
            foreach (var x in new[] { -6.5, -1.8, 3d })
                foreach (var z in new[] { 2.7, 14.3, -2.7, -14.3 })
                {
                    b.Deco(V(x - 0.55, 0.22, z), V(0.2, 0.44, 0.2), "flat", new SolidOpts { Tint = 0xc08c18 });
                    b.Deco(V(x + 0.55, 0.22, z), V(0.2, 0.44, 0.2), "flat", new SolidOpts { Tint = 0xc08c18 });
                    foreach (var k in new[] { -0.55, 0.55 }) b.Deco(V(x + k, 0.24, z), V(0.204, 0.1, 0.204), "flat", new SolidOpts { Tint = 0x1c1d1c }.With(SMALL));
                }
            // Junto à parede da doca, dos dois lados.
            Load(b, -7d, 0d, 20.1, "n", 4d);
            Load(b, -5.5, 0d, 20.1, "n", 3d, 0xf2dcc0);
            Load(b, -1.4, 0d, 20.1, "n", 2d);
            Pallets(b, 1.8, 20.1, 6d);
            Cage(b, -9.2, 20.3, "n", 6d);
            Cage(b, -10.2, 20.3, "n", 4d);
            Load(b, -12d, 0d, 28.6, "n", 4d);
            Load(b, -10.4, 0d, 28.7, "n", 3d);
            Pallets(b, -8.6, 28.8, 10d);
            Load(b, 9.6, 0d, 28.8, "n", 2d);
            Cage(b, 16.4, 22d, "s", 6d);
            Cage(b, 17.4, 22d, "s", 3d);
            Cage(b, 18.4, 22d, "s", 6d);
            Lockers(b, 20.9, 0d, 26.6, "w", 6d);
            Workbench(b, -6.2, 0d, 21.8, "s");
            Bins(b, -9d, 0d, 21.6, "s");
            TimeClock(b, 11.4, 21.2, "s");
            PalletJack(b, 0.6, 26.6, "w");
            foreach (var (x, z) in new[] { (2.4, 28d), (7.6, 28d), (2.6, 18.8), (9.6, 18.8), (19.6, 0.4), (19.6, 7.7) }) Cone(b, x, z);
            // Norte, sob a passarela.
            Spool(b, -11.4, -28.9, 1.4, true, 0x33393c);
            Pallets(b, -9.6, -28.9, 8d);
            Load(b, -6d, 0d, -28.9, "s", 3d);
            Load(b, -4.4, 0d, -28.9, "s", 2d);
            Scaffold(b, 3.2, 0d, -26d, 2.2, "s");
            WeldCart(b, 5.9, 0d, -28.6, "s");
            b.Prop("barrel_01", -2.6, 0d, -29d, 0d).Prop("barrel_01", -1.9, 0d, -29.1, 50d).Prop("barrel_03", -2.3, 0d, -28.4, 20d).Prop("wooden_military_crate", 0.6, 0d, -29d, 0d).Prop("wooden_military_crate", 0.6, 0.47, -29d, 5d).Prop("wooden_crate_01", 2d, 0d, -29d, 10d).Prop("steel_frame_shelves_03", 7.8, 0d, -29.3, 0d);
            b.Prop("security_camera_01", -9.4, 5.6, 20.7, 180d).Prop("security_camera_01", 9.6, 5d, 21.3, 0d).Prop("power_box_01", -21.6, 1.4, 3.8, 90d).Prop("power_box_01", 21.6, 1.5, 3d, -90d).Prop("wetfloorsign_01", 7d, 0d, 12d, 40d).Prop("plastic_crate_02", 11d, 0d, 7.2, 10d).Prop("plastic_crate_02", 11d, 0.25, 7.2, 22d).Prop("industrial_pastic_container", 12d, 0d, -10.4, 10d).Prop("industrial_pastic_container", 12d, 0.42, -10.4, 4d).Prop("industrial_pastic_container", 12.7, 0d, -10.6, 30d).Prop("fluorescent", 14.6, 4.6, 19d, 0d);
            Litter(b, new[] { (-9.4, 17.6), (6.2, 16.8), (-11.6, -10.8), (15.6, -3.4), (0.2, 16.6), (-18.4, -12d), (-3.6, -6.4), (-18.4, 14.6), (7.2, -12.4), (18.4, -9.4), (-9.6, -17.6), (16.4, 14.6), (9d, 23.4), (-12d, 23.6), (-4.4, 11.4), (2d, 24.8) });
            // Triagem: gaiolas e carga.
            for (double i = 0d; i < 5d; i++) Cage(b, 38d + i, 13.2, "n", new[] { 6d, 4d, 6d, 0d, 5d }[(int)(i)]);
            Load(b, 48d, 0d, 12.8, "n", 3d);
            Load(b, 49.6, 0d, 12.8, "n", 4d);
            Load(b, 34d, 0d, -28.6, "s", 4d);
            Load(b, 35.6, 0d, -28.6, "s", 3d);
            Load(b, 37.2, 0d, -28.6, "s", 2d);
            Bale(b, 44d, 0d, -28.8, "s");
            Bale(b, 44d, 0.8, -28.8, "s");
            PalletJack(b, 39.4, -26d, "e");
            StockLadder(b, 52.2, 4.6, "n");
            Scale(b, 41.4, -2.6, "s");
            Vending(b, 24d, 0d, -29.2, "s", 0x1f3d50);
            Lockers(b, 26d, 0d, -29.4, "s", 5d);
            Whiteboard(b, 30d, 0d, 13.76, "n");
            Litter(b, new[] { (33.2, 8d), (38.6, -12d), (48.6, -7d), (31d, -25d), (40d, 4.4), (51.4, 10d), (33.4, -16d), (42.6, -22d) });
        }
    }
}
