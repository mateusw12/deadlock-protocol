using System;
using System.Collections.Generic;
using System.Linq;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Noise;

namespace Deadlock.Core
{
    public static class Kit
    {
        /// <summary>Estante industrial ao longo de Z com carga.</summary>
        public static void Rack(LevelBuilder b, double x, double z0, double z1)
        {
            double w = 1.1;
            double n = JsMath.Max(1d, JsMath.Round((z1 - z0) / 2.7));
            double step = (z1 - z0) / n;
            for (double i = 0d; i <= n; i++)
            {
                double z = z0 + i * step;
                foreach (var k in new[] { -1d, 1d }) b.Box(V(x + (k * w) / 2d, 2.3, z), V(0.1, 4.6, 0.1), "paintedSteel", new SolidOpts { Tint = 0x2f5a86 });
                foreach (var y in new[] { 0.5, 2.1, 3.7 }) b.Deco(V(x, y, z), V(w, 0.05, 0.05), "paintedSteel", new SolidOpts { Tint = 0x2f5a86 });
            }
            foreach (var y in new[] { 1.55, 3.05 })
            {
                b.Box(V(x, y, (z0 + z1) / 2d), V(w, 0.06, z1 - z0), "crateWood");
                foreach (var k in new[] { -1d, 1d }) b.Deco(V(x + (k * w) / 2d, y - 0.07, (z0 + z1) / 2d), V(0.06, 0.13, z1 - z0), "paintedSteel", new SolidOpts { Tint = 0xc8641e });
            }
            for (double i = 0d; i < n; i++)
            {
                double z = z0 + (i + 0.5) * step;
                // Nível do chão: vãos abertos deixam ver (e atirar) através da estante.
                double r = Rnd();
                if (r < 0.45) b.Crate(x, 0d, z, 1.0, Rnd(-0.08, 0.08));
                else if (r < 0.7) { b.Prop("barrel_03", x, 0d, z - 0.4, Rnd(0d, 360d)); b.Prop("barrel_01", x, 0d, z + 0.4, Rnd(0d, 360d)); }
                foreach (var y in new[] { 1.58, 3.08 })
                {
                    double q = Rnd();
                    if (q < 0.35) b.Crate(x, y, z + Rnd(-0.3, 0.3), 0.85, Rnd(-0.1, 0.1));
                    else
                        if (q < 0.75)
                        {
                            double c = 1d + Math.Floor(Rnd(1d, 4d));
                            for (double j = 0d; j < c; j++) b.Prop("cardboard_box_01", x + Rnd(-0.15, 0.15), y, z - 0.8 + j * 0.6, Rnd(-15d, 15d), Rnd(1d, 1.3));
                        }
                        else if (q < 0.9) b.Prop("wooden_military_crate", x, y, z, 90d + Rnd(-6d, 6d));
                }
            }
        }

        public static void Pallet(LevelBuilder b, double x, double y, double z, double ry = 0d)
        {
            b.Deco(V(x, y + 0.07, z), V(1.2, 0.14, 1.0), "crateWood", new SolidOpts { Ry = ry, Tint = 0xb59a78 });
        }

        public static void Sandbags(LevelBuilder b, double x, double z, double len, bool alongX, double rows = 4d)
        {
            double n = JsMath.Round(len / 0.62);
            for (double r = 0d; r < rows; r++)
            {
                for (double i = 0d; i < n - (r % 2d); i++)
                {
                    double o = -len / 2d + 0.31 + (i + (r % 2d) * 0.5) * 0.62;
                    b.Deco(V(x + (alongX ? o : Rnd(-0.03, 0.03)), 0.1 + r * 0.19, z + (alongX ? Rnd(-0.03, 0.03) : o)), alongX ? V(0.6, 0.2, 0.4) : V(0.4, 0.2, 0.6), "canvas", new SolidOpts { Shape = SolidShape.Bag, Tint = (i + r) % 3 == 0 ? 0xb49c74 : (i + r) % 3 == 1 ? 0xa8946e : 0xbca680, Ry = Rnd(-0.08, 0.08) });
                }
            }
            double h = rows * 0.19;
            if (alongX) b.Clip(x - len / 2d, 0d, z - 0.2, x + len / 2d, h, z + 0.2, SolidCollider.World);
            else b.Clip(x - 0.2, 0d, z - len / 2d, x + 0.2, h, z + len / 2d, SolidCollider.World);
        }

        public static void Forklift(LevelBuilder b, double x, double z, bool alongZ, int tint = 0xd08a1c)
        {
            void P(double lx, double ly, double lz, double sx, double sy, double sz, string mat, int? tOr = null, SolidCollider col = SolidCollider.None)
            {
                int t = tOr ?? tint;
                b.Box(alongZ ? V(x + lx, ly, z + lz) : V(x + lz, ly, z + lx), alongZ ? V(sx, sy, sz) : V(sz, sy, sx), mat, new SolidOpts { Tint = t, Collider = col });
            }
            P(0d, 0.62, 0.35, 1.1, 0.75, 1.7, "paintedSteel", tint, SolidCollider.World);
            P(0d, 0.75, 1.1, 1.08, 0.8, 0.4, "paintedSteel", 0x33373a, SolidCollider.World);
            P(0d, 1.1, 0.35, 0.5, 0.25, 0.5, "rubber", 0x222222);
            P(0d, 1.45, 0.62, 0.48, 0.6, 0.12, "rubber", 0x222222);
            foreach (var k in new[] { -1d, 1d })
            {
                P(k * 0.5, 1.5, -0.35, 0.07, 1.4, 0.07, "metalFlat", 0x2c2f31);
                P(k * 0.5, 1.5, 1.05, 0.07, 1.4, 0.07, "metalFlat", 0x2c2f31);
                P(k * 0.3, 1.25, -0.62, 0.1, 2.4, 0.12, "metalFlat", 0x3a3d3f);
                P(k * 0.28, 0.1, -1.2, 0.12, 0.05, 1.1, "metalFlat", 0x55585a);
                foreach (var wz in new[] { -0.25, 0.95 }) P(k * 0.5, 0.28, wz, 0.24, 0.56, 0.56, "rubber", 0x303030);
            }
            P(0d, 2.2, 0.35, 1.1, 0.06, 1.5, "metalFlat", 0x2c2f31);
        }

        /// <summary>Treliça de telhado ao longo de X.</summary>
        public static void Truss(LevelBuilder b, double x0, double x1, double y, double z, int tint = 0x4b5453)
        {
            b.Deco(V((x0 + x1) / 2d, y, z), V(x1 - x0, 0.16, 0.18), "paintedSteel", new SolidOpts { Tint = tint });
            b.Deco(V((x0 + x1) / 2d, y + 0.9, z), V(x1 - x0, 0.16, 0.18), "paintedSteel", new SolidOpts { Tint = tint });
            double n = JsMath.Round((x1 - x0) / 1.8);
            double s = (x1 - x0) / n;
            for (double i = 0d; i < n; i++)
            {
                b.Deco(V(x0 + (i + 0.5) * s, y + 0.45, z), V(JsMath.Hypot(s, 0.9), 0.07, 0.07), "paintedSteel", new SolidOpts { Tint = tint, Rz = ((i % 2d) != 0 ? -1d : 1d) * Math.Atan2(0.9, s), Unlit = false });
            }
        }

        /// <summary>Vagão de metrô ao longo de X, atravessável por dentro. Piso em y.</summary>
        public static void Wagon(LevelBuilder b, double x, double y, double z, double len, int tint, bool openS, bool openN)
        {
            double w = 2.8;
            double h = 2.5;
            b.Box(V(x, y - 0.25, z), V(len, 0.5, w), "paintedSteel", new SolidOpts { Tint = 0x3a3f41 });
            b.Deco(V(x, y + 0.005, z), V(len - 0.1, 0.02, w - 0.2), "rubber", new SolidOpts { Tint = 0xffffff });
            b.Box(V(x, y + h + 0.06, z), V(len, 0.14, w), "paintedSteel", new SolidOpts { Tint = 0x8b8f8c });
            var doorAt = new[] { -len / 2d + 2.2, 0d, len / 2d - 2.2 };
            foreach (var k in new[] { -1d, 1d })
            {
                var open = k > 0d ? openS : openN;
                double zz = z + k * (w / 2d - 0.05);
                var gaps = doorAt.Select((d) => (new Gap { A = d + len / 2d - 0.75, B = d + len / 2d + 0.75, Y1 = 2.1 })).ToArray();
                // Abaixo das janelas, faixa colorida; acima, moldura.
                double c = 0d;
                foreach (var g in gaps.Append(new Gap { A = len, B = len, Y1 = 0d }))
                {
                    double mid = x - len / 2d + (c + g.A) / 2d;
                    double L = g.A - c;
                    if (L > 0.05)
                    {
                        b.Box(V(mid, y + 0.5, zz), V(L, 1.0, 0.1), "paintedSteel", new SolidOpts { Tint = tint });
                        b.Box(V(mid, y + 2.2, zz), V(L, 0.6, 0.1), "paintedSteel", new SolidOpts { Tint = 0xb9b6a8 });
                        b.Deco(V(mid, y + 1.45, zz), V(L, 0.9, 0.03), "glass", new SolidOpts { Unlit = true, CastShadow = false });
                        foreach (var e in new[] { -1d, 1d }) b.Box(V(mid + e * (L / 2d - 0.05), y + 1.45, zz), V(0.1, 0.9, 0.1), "paintedSteel", new SolidOpts { Tint = 0xb9b6a8 });
                    }
                    if (g.B > g.A)
                    {
                        double dx = x - len / 2d + (g.A + g.B) / 2d;
                        b.Box(V(dx, y + 2.3, zz), V(1.5, 0.4, 0.1), "paintedSteel", new SolidOpts { Tint = 0xb9b6a8 });
                        if (!(open)) b.Box(V(dx, y + 1.05, zz), V(1.5, 2.1, 0.08), "paintedSteel", new SolidOpts { Tint = 0x9a978a });
                    }
                    c = g.B;
                }
                // Bancos.
                foreach (var sx in new[] { -len / 4d + 0.35, len / 4d - 0.35 })
                {
                    b.Box(V(x + sx, y + 0.42, z + k * (w / 2d - 0.38)), V(1.9, 0.12, 0.5), "paintedSteel", new SolidOpts { Tint = 0x7a4a22 });
                    b.Deco(V(x + sx, y + 0.2, z + k * (w / 2d - 0.38)), V(1.7, 0.36, 0.3), "metalFlat", new SolidOpts { Tint = 0x444444 });
                }
            }
            foreach (var k in new[] { -1d, 1d })
            {
                foreach (var s in new[] { -1d, 1d }) b.Box(V(x + k * (len / 2d - 0.05), y + 1.25, z + s * (w / 2d - 0.5)), V(0.1, 2.5, 1.0), "paintedSteel", new SolidOpts { Tint = tint });
                b.Box(V(x + k * (len / 2d - 0.05), y + 2.3, z), V(0.1, 0.4, 1.0), "paintedSteel", new SolidOpts { Tint = tint });
                foreach (var wx in new[] { 0.24, 0.36 }) b.Deco(V(x + k * len * wx, y - 0.72, z), V(0.8, 0.8, 1.6), "rubber", new SolidOpts { Tint = 0x777777 });
            }
        }

        /// <summary>Prédio maciço de fundo com janelas nas quatro faces.</summary>
        public static void Building(LevelBuilder b, double x0, double z0, double x1, double z1, double floors, FacadeStyle st, string faces = "nsew")
        {
            double fh = 3.2;
            double h = floors * fh + 0.6;
            b.Block(x0, 0d, z0, x1, h, z1, st.Mat);
            b.Block(x0 - 0.18, h, z0 - 0.18, x1 + 0.18, h + 0.35, z1 + 0.18, "concrete", new SolidOpts { Collider = SolidCollider.None });
            b.Deco(V((x0 + x1) / 2d, 0.25, (z0 + z1) / 2d), V(x1 - x0 + 0.12, 0.5, z1 - z0 + 0.12), "concreteDark");
            foreach (string f in faces.Select(c => c.ToString()))
            {
                var alongX = (f == "n" || f == "s");
                double L = alongX ? x1 - x0 : z1 - z0;
                double @base = alongX ? (f == "n" ? z0 : z1) : f == "w" ? x0 : x1;
                double sign = f == "n" || f == "w" ? -1d : 1d;
                double n = JsMath.Max(1d, Math.Floor(L / 3d));
                double s = L / n;
                void put(double o, double y, double d, double w, double hh, double t, string mat, int tint = 0xffffff, bool unlit = true)
                {
                    double c = (alongX ? x0 : z0) + o;
                    double q = @base + sign * d;
                    b.Deco(alongX ? V(c, y, q) : V(q, y, c), alongX ? V(w, hh, t) : V(t, hh, w), mat, new SolidOpts { Tint = tint, Unlit = unlit });
                }
                // Cornija, cunhais e tubo de queda.
                put(L / 2d, h - 0.16, 0.16, L + 0.3, 0.3, 0.36, "concrete", st.Trim);
                put(L / 2d, h - 0.42, 0.08, L + 0.16, 0.14, 0.2, "concrete", st.Trim);
                for (double q = 0d; q < Math.Floor((h - 1d) / 0.52); q++) foreach (var e in new[] { 0d, 1d }) { double w = (q % 2d) != 0 ? 0.62 : 0.42; put((e) != 0 ? L - w / 2d + 0.05 : w / 2d - 0.05, 0.78 + q * 0.52, 0.02, w, 0.48, 0.1, "concrete", st.Trim); }
                put(s * (n > 2d ? 2d : 1d), h / 2d, 0.12, 0.11, h - 0.4, 0.11, "metalFlat", 0x5a5f5e);
                for (double fl = 0d; fl < floors; fl++)
                {
                    double y = 0.4 + fl * fh + 1.65;
                    if (fl > 0d) put(L / 2d, fl * fh + 0.35, 0.03, L, 0.16, 0.14, "concrete", st.Trim, false);
                    for (double i = 0d; i < n; i++)
                    {
                        double o = (i + 0.5) * s;
                        if (fl == 0d && st.Shops)
                        {
                            double ang = (alongX ? (f == "n" ? 180d : 0d) : f == "w" ? -90d : 90d);
                            double c = (alongX ? x0 : z0) + o;
                            double q = @base + sign * 0.2;
                            var id = Rnd() < 0.4 ? "shutter_window_graffiti" : Rnd() < 0.8 ? "shutter_window" : "shutter_door";
                            b.Prop(id, alongX ? c : q, id == "shutter_door" ? 0d : 0.45, alongX ? q : c, ang);
                            continue;
                        }
                        put(o, y, 0.0, 1.2, 1.5, 0.1, "windowDark");
                        foreach (var k in new[] { -1d, 1d }) put(o + k * 0.64, y, 0.03, 0.1, 1.66, 0.14, "flat", st.Trim);
                        put(o, y + 0.79, 0.03, 1.38, 0.1, 0.14, "flat", st.Trim);
                        put(o, y - 0.8, 0.07, 1.5, 0.1, 0.26, "concrete", st.Trim);
                        put(o, y, 0.05, 0.05, 1.5, 0.06, "flat", st.Trim);
                        put(o, y + 0.2, 0.05, 1.16, 0.04, 0.05, "flat", st.Trim);
                        double v = (i * 7d + fl * 3d + JsMath.Round(Math.Abs(x0 + z0))) % 11d;
                        if (v % 3d == 0d) foreach (var k in new[] { -1d, 1d }) put(o + k * 0.42, y, 0.052, 0.3, 1.46, 0.008, "flat", (v % 2d) != 0 ? 0x8f897b : 0x6f7a7c);
                        else if (v % 3d == 1d) put(o, y + 0.45, 0.052, 1.14, 0.56, 0.008, "flat", 0xa39c8a);
                        if (fl > 0d) put(o, y + 0.93, 0.1, 1.62, 0.12, 0.3, "concrete", st.Trim);
                        if (fl > 0d && v % 5d == 2d)
                        {
                            // Sacada com gradil e floreira.
                            put(o, y - 0.92, 0.42, 1.9, 0.12, 0.9, "concrete", st.Trim);
                            foreach (var k in new[] { -1d, 1d })
                            {
                                put(o + k * 0.7, y - 1.1, 0.2, 0.12, 0.26, 0.4, "concrete", st.Trim);
                                put(o + k * 0.92, y + 0.02, 0.42, 0.04, 0.04, 0.84, "metalFlat", 0x23282a);
                                foreach (var q2 in new[] { 0.12, 0.33, 0.54, 0.75 }) put(o + k * 0.92, y - 0.42, q2, 0.02, 0.88, 0.02, "metalFlat", 0x23282a);
                            }
                            put(o, y + 0.02, 0.84, 1.88, 0.05, 0.05, "metalFlat", 0x23282a);
                            for (double q2 = 0d; q2 < 13d; q2++) put(o - 0.9 + q2 * 0.15, y - 0.42, 0.84, 0.02, 0.88, 0.02, "metalFlat", 0x23282a);
                            put(o, y - 0.7, 0.66, 1.3, 0.2, 0.24, "flat", 0x8a4a34);
                            double c = (alongX ? x0 : z0) + o;
                            double q = @base + sign * 0.66;
                            foreach (var k in new[] { -0.36, 0.36 }) b.Prop(BLOOM[(int)(v % 3d)], alongX ? c + k : q, y - 0.62, alongX ? q : c + k, v * 30d + k * 200d, 0.62);
                        }
                        if (fl > 0d && Rnd() < 0.18)
                        {
                            double c = (alongX ? x0 : z0) + o + 1.0;
                            double q = @base + sign * 0.22;
                            b.Prop(Rnd() < 0.5 ? "aircon" : "aircon_rusted", alongX ? c : q, y - 1.1, alongX ? q : c, alongX ? (f == "n" ? 180d : 0d) : f == "w" ? -90d : 90d);
                        }
                    }
                }
            }
        }

        /// <summary>Árvore de calçada, com o canteiro em volta do tronco.</summary>
        public static void BareTree(LevelBuilder b, double x, double z, double h = 6d, double y = 0d, double turn = 0d, bool? wide = null)
        {
            for (double i = 0d; i < 27d; i++) Rnd();
            var broad = wide ?? JsMath.Round(Math.Abs(x * 3d + z)) % 3d == 0d;
            b.Prop(broad ? "tree_b" : "tree_a", x, y, z, (x * 47d + z * 31d) % 360d - turn, broad ? h / 4.7 : h / 4.9);
            b.Clip(x - 0.2, y, z - 0.2, x + 0.2, y + 3d, z + 0.2, SolidCollider.World);
            foreach (var k in new[] { -1d, 1d })
            {
                b.Deco(V(x + k * 0.84, y + 0.06, z), V(0.14, 0.14, 1.82), "concrete", new SolidOpts { Tint = 0xc9c4b8 });
                b.Deco(V(x, y + 0.06, z + k * 0.84), V(1.54, 0.14, 0.14), "concrete", new SolidOpts { Tint = 0xc9c4b8 });
            }
            b.Deco(V(x, y + 0.04, z), V(1.54, 0.08, 1.54), "soil");
            for (double i = 0d; i < 4d; i++) { double a = i * 1.7 + x; b.Prop((i % 2d) != 0 ? "grass_tuft" : "fern", x + Math.Sin(a) * 0.52, y + 0.07, z + Math.Cos(a) * 0.52, i * 97d, (i % 2d) != 0 ? 0.8 : 0.45); }
        }

        /// <summary>Bancada de laboratório ao longo de X.</summary>
        public static void LabBench(LevelBuilder b, double x, double z, double len, bool alongX = true)
        {
            b.Box(V(x, 0.45, z), alongX ? V(len, 0.86, 0.8) : V(0.8, 0.86, len), "flat", new SolidOpts { Tint = 0xc9d1d4 });
            b.Box(V(x, 0.91, z), alongX ? V(len + 0.1, 0.06, 0.9) : V(0.9, 0.06, len + 0.1), "flat", new SolidOpts { Tint = 0x2c3438 });
            double n = JsMath.Round(len / 0.9);
            for (double i = 0d; i < n; i++)
            {
                double o = -len / 2d + (i + 0.5) * (len / n);
                foreach (var k in new[] { -1d, 1d }) b.Deco(alongX ? V(x + o, 0.48, z + k * 0.405) : V(x + k * 0.405, 0.48, z + o), alongX ? V(len / n - 0.05, 0.72, 0.02) : V(0.02, 0.72, len / n - 0.05), "flat", new SolidOpts { Tint = 0xdbe2e4, Unlit = false });
            }
        }

        /// <summary>Rack de servidores: frente voltada para dirZ (+1/-1) ou dirX.</summary>
        public static void ServerRack(LevelBuilder b, double x, double z, string face)
        {
            b.Box(V(x, 1.05, z), face == "n" || face == "s" ? V(0.7, 2.1, 0.9) : V(0.9, 2.1, 0.7), "metalFlat", new SolidOpts { Tint = 0x23282b });
            double sx = face == "e" ? 1d : face == "w" ? -1d : 0d;
            double sz = face == "s" ? 1d : face == "n" ? -1d : 0d;
            for (double i = 0d; i < 9d; i++)
            {
                double y = 0.3 + i * 0.2;
                b.Deco(V(x + sx * 0.46, y, z + sz * 0.46), (sx) != 0 ? V(0.02, 0.15, 0.6) : V(0.6, 0.15, 0.02), "flat", new SolidOpts { Tint = 0x101416, Unlit = true });
                double o = Rnd(-0.2, 0.2);
                b.Deco(V(x + sx * 0.475 + ((sx) != 0 ? 0d : o), y, z + sz * 0.475 + ((sx) != 0 ? o : 0d)), (sx) != 0 ? V(0.01, 0.02, 0.1) : V(0.1, 0.02, 0.01), Rnd() < 0.8 ? "glowCyan" : "glowAmber", new SolidOpts { Unlit = true, CastShadow = false });
            }
        }

        /// <summary>Mesa com monitores acesos.</summary>
        public static void Workstation(LevelBuilder b, double x, double z, double ryDeg)
        {
            b.Prop("metal_office_desk", x, 0d, z, ryDeg);
            double a = (ryDeg * Math.PI) / 180d;
            (double, double) at(double dx, double dz) => (x + dx * Math.Cos(a) + dz * Math.Sin(a), z - dx * Math.Sin(a) + dz * Math.Cos(a));
            foreach (var dx in new[] { -0.35, 0.35 })
            {
                var (mx, mz) = at(dx, 0.1);
                b.Deco(V(mx, 1.08, mz), V(0.62, 0.38, 0.05), "flat", new SolidOpts { Ry = a, Tint = 0x15191b, Unlit = true });
                var (gx, gz) = at(dx, 0.07);
                b.Deco(V(gx, 1.08, gz), V(0.56, 0.32, 0.012), "glowCyan", new SolidOpts { Ry = a, Unlit = true, CastShadow = false, Tint = 0x9fd2e0 });
                b.Deco(V(mx, 0.84, mz), V(0.08, 0.14, 0.08), "flat", new SolidOpts { Ry = a, Tint = 0x15191b, Unlit = true });
            }
        }

        /// <summary>Carreta com baú (comprimento em Z quando alongZ; menos de 10 m usa o baú curto). `cab` engata o cavalo na frente (-eixo). A colisão são caixas simples: dá para rastejar e atirar por baixo.</summary>
        public static void Truck(LevelBuilder b, double x, double z, bool alongZ, bool cab = true, double len = 11d)
        {
            void hit(double l0, double l1, double y0, double y1, double w0, double w1)
            {
                b.Clip(alongZ ? x + w0 : x + l0, y0, alongZ ? z + l0 : z + w0, alongZ ? x + w1 : x + l1, y1, alongZ ? z + l1 : z + w1, SolidCollider.World);
            }
            double ry = alongZ ? 0d : 90d;
            double f = -len / 2d;
            b.Prop(len == 11d ? "trailer" : "trailer_short", x, 0d, z, ry);
            hit(f, -f, 1.05, 3.88, -1.25, 1.25);
            foreach (var s in new[] { -1d, 1d }) { double w = s * 1.0; hit(-f - 2.85, -f - 0.6, 0d, 1.05, w - 0.27, w + 0.27); hit(f + 3.4, f + 3.6, 0d, 1.05, s * 0.82 - 0.1, s * 0.82 + 0.1); }
            if (!(cab)) return;
            // O pino do baú fica sobre a quinta roda.
            double at = f + 0.07;
            double front = f - 3.0;
            var cars = b.Fixtures.Vehicles;
            var trailer = cars[(int)(cars.Count - 1d)];
            b.Prop("truck_cab", alongZ ? x : x + at, 0d, alongZ ? z + at : z, ry);
            trailer.Tow = cars.Count - 1;
            hit(front, f - 0.72, 0.5, 3.0, -1.2, 1.2);
            hit(f - 2.4, f - 0.72, 3.0, 3.65, -1.05, 1.05);
            hit(f - 0.72, f + 3.2, 0.7, 1.05, -0.5, 0.5);
            foreach (var s in new[] { -1d, 1d }) { hit(f - 2.55, f - 1.55, 0d, 0.5, s * 1.02 - 0.17, s * 1.02 + 0.17); hit(f + 0.72, f + 2.95, 0d, 1.05, s * 0.88 - 0.32, s * 0.88 + 0.32); }
        }

        /// <summary>Guarita de portaria: alvenaria com esquadrias, porta a oeste, laje com pingadeira e calha.</summary>
        public static void Guardhouse(LevelBuilder b, double x0, double z0, double x1, double z1)
        {
            double y = 0.12;
            double h = 2.7;
            double t = 0.18;
            int WALL = 0xd9d3c4;
            int BAND = 0x3d5f73;
            int FRAME = 0xb4b9b8;
            double L = x1 - x0;
            double D = z1 - z0;
            b.Block(x0 - 0.25, 0d, z0 - 0.25, x1 + 0.25, y, z1 + 0.25, "concrete");
            b.Floor(x0, z0, x1, z1, "tilesFloor", y + 0.01, 0.01);
            var wide = new Gap { A = 0.7, B = L - 0.7, Y0 = 0.95, Y1 = 2.1, Bare = true };
            var tall = new Gap { A = D - 2.2, B = D - 0.6, Y0 = 0.95, Y1 = 2.1, Bare = true };
            var door = new Gap { A = 0.7, B = 1.7, Y1 = 2.12, Ajar = true, Door = "steel" };
            b.Room(x0, z0, x1, z1, y, h, "plasterClean", new RoomGaps { N = new[] { wide }, S = new[] { wide }, W = new[] { door, tall }, E = new[] { tall } }, new SolidOpts { T = t, Tint = WALL });
            // Faixa pintada, rodapé e cunhais.
            void strip(double y0, double y1, double k, int tint, string mat)
            {
                foreach (var (z, s) in new[] { (z0, -1d), (z1, 1d) }) b.Deco(V((x0 + x1) / 2d, (y0 + y1) / 2d + y, z + s * t / 2d), V(L + t + k * 2d, y1 - y0, k * 2d), mat, new SolidOpts { Tint = tint });
                b.Deco(V(x1 + t / 2d, (y0 + y1) / 2d + y, (z0 + z1) / 2d), V(k * 2d, y1 - y0, D + t), mat, new SolidOpts { Tint = tint });
                b.Deco(V(x0 - t / 2d, (y0 + y1) / 2d + y, z0 + 0.35 - t / 4d), V(k * 2d, y1 - y0, 0.7 + t / 2d), mat, new SolidOpts { Tint = tint });
                b.Deco(V(x0 - t / 2d, (y0 + y1) / 2d + y, (z0 + 1.7 + z1) / 2d + t / 4d), V(k * 2d, y1 - y0, D - 1.7 + t / 2d), mat, new SolidOpts { Tint = tint });
            }
            strip(0d, 0.22, 0.02, 0x8c8a82, "concreteDark");
            strip(0.58, 0.86, 0.006, BAND, "paintedSteel");
            // Esquadrias: caixilho, montantes, peitoril e vidro que deixa atirar.
            void sash(bool alongX, double c, double a, double e, double @out)
            {
                void P(double o, double yy, double d, double w, double hh, double th, string mat, int tint = 0xb4b9b8)
                {
                    b.Deco(alongX ? V(o, y + yy, c + @out * d) : V(c + @out * d, y + yy, o), alongX ? V(w, hh, th) : V(th, hh, w), mat, new SolidOpts { Tint = tint, Unlit = true, CastShadow = mat != "glass" });
                }
                double m = (a + e) / 2d;
                double W = e - a;
                double n = JsMath.Max(2d, JsMath.Round(W / 0.95));
                foreach (var yy in new[] { 0.98, 2.07 }) P(m, yy, 0d, W, 0.07, 0.1, "metalFlat");
                for (double i = 0d; i <= n; i++) P(a + 0.035 + ((W - 0.07) * i) / n, 1.525, 0d, (i % n) != 0 ? 0.05 : 0.07, 1.1, (i % n) != 0 ? 0.07 : 0.1, "metalFlat");
                P(m, 1.525, 0d, W, 1.1, 0.012, "glass");
                P(m, 0.92, 0.1, W + 0.16, 0.06, 0.3, "concrete", 0xcfcabd);
            }
            sash(true, z0, x0 + wide.A, x0 + wide.B, -1d);
            sash(true, z1, x0 + wide.A, x0 + wide.B, 1d);
            sash(false, x0, z0 + tall.A, z0 + tall.B, -1d);
            sash(false, x1, z0 + tall.A, z0 + tall.B, 1d);
            double dz = z0 + 0.7;
            // Laje, platibanda, calha e descida.
            double top = y + h;
            b.Block(x0 - 0.55, top, z0 - 0.55, x1 + 0.55, top + 0.16, z1 + 0.55, "concrete", new SolidOpts { Tint = 0xd6d2c6 });
            foreach (var s in new[] { -1d, 1d })
            {
                b.Deco(V((x0 + x1) / 2d, top + 0.2, (z0 + z1) / 2d + s * (D / 2d + 0.52)), V(L + 1.16, 0.3, 0.07), "paintedSteel", new SolidOpts { Tint = BAND });
                b.Deco(V((x0 + x1) / 2d + s * (L / 2d + 0.52), top + 0.2, (z0 + z1) / 2d), V(0.07, 0.3, D + 0.98), "paintedSteel", new SolidOpts { Tint = BAND });
            }
            b.Pipe(V(x1 + 0.17, y, z1 + 0.17), V(x1 + 0.17, top, z1 + 0.17), 0.08, 0x9aa0a0);
            b.Pipe(V(x0 + 0.5, top + 0.1, z1 - 0.5), V(x0 + 0.5, top + 2.3, z1 - 0.5), 0.05, 0x8f9596);
            b.Prop("aircon", x1 + 0.3, y + 0.05, z0 + 1.2, 90d).Prop("security_camera_01", x0 - 0.1, top - 0.35, z1 - 0.1, -90d);
            b.Deco(V(x0 - 0.16, y + 2.36, dz + 0.5), V(0.14, 0.1, 0.34), "metalFlat", new SolidOpts { Tint = 0x2f3436, Unlit = true });
            b.Deco(V(x0 - 0.17, y + 2.3, dz + 0.5), V(0.1, 0.03, 0.28), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false });
            // Balizadores.
            foreach (var z in new[] { z0 - 0.5, z1 + 0.5 })
                foreach (var x in new[] { x0 - 0.9, x1 + 0.5 })
                {
                    b.Cyl(V(x, 0.5, z), 0.16, 1d, "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
                    b.Deco(V(x, 0.72, z), V(0.165, 0.14, 0.165), "flat", new SolidOpts { Shape = SolidShape.Cyl, Tint = 0x1d2022, Unlit = true });
                }
        }

        /// <summary>Poste com refletor.</summary>
        public static void Mast(LevelBuilder b, double x, double z, double h, int color = 0xffc27a, double intensity = 380d)
        {
            b.Cyl(V(x, h / 2d, z), 0.22, h, "metalFlat", new SolidOpts { Tint = 0x6a6f70 });
            b.Deco(V(x, h, z), V(1.6, 0.4, 0.4), "metalFlat", new SolidOpts { Tint = 0x3a3f41 });
            b.Deco(V(x, h - 0.22, z), V(1.4, 0.06, 0.3), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false, Tint = color });
            b.Light(V(x, h - 0.4, z), color, intensity, new LightOpts { Spot = true, Angle = 66d, Range = h * 2.8 });
        }

        private static readonly string[] BLOOM = new[] { "flowers_gazania", "flowers_yellow", "flowers_violet" };
        /// <summary>Canteiro de pedra: borda, terra, flores na frente, folhagem no meio e rochas.</summary>
        public static void Planter(LevelBuilder b, double x, double z, double w, double d, double y = 0d)
        {
            double n = JsMath.Max(1d, JsMath.Round(JsMath.Max(w, d) / 1.5));
            for (double i = 0d; i < n * 3d; i++) Rnd();
            b.Box(V(x, y + 0.27, z), V(w - 0.06, 0.54, d - 0.06), "stone");
            foreach (var k in new[] { -1d, 1d })
            {
                b.Deco(V(x, y + 0.6, z + k * (d / 2d - 0.16)), V(w + 0.08, 0.12, 0.4), "concrete", new SolidOpts { Tint = 0xd2cdc0 });
                b.Deco(V(x + k * (w / 2d - 0.16), y + 0.6, z), V(0.4, 0.12, d - 0.72), "concrete", new SolidOpts { Tint = 0xd2cdc0 });
            }
            b.Deco(V(x, y + 0.06, z), V(w + 0.12, 0.12, d + 0.12), "concreteDark");
            b.Deco(V(x, y + 0.57, z), V(w - 0.7, 0.08, d - 0.7), "soil");
            double @long = JsMath.Max(w, d);
            var alongX = w >= d;
            double top = y + 0.6;
            double v = JsMath.Round(Math.Abs(x + z * 3d));
            (double, double) at(double o, double c) => (alongX ? (x + o, z + c) : (x + c, z + o));
            void put(string id, double o, double c, double r, double s, double dy = 0d)
            {
                var (px, pz) = at(o, c);
                b.Prop(id, px, top + dy, pz, r, s);
            }
            // As flores ficam sobre a terra: em canteiro estreito a fileira chega para o meio, longe da borda de concreto.
            double lane = JsMath.Min(0.55, JsMath.Min(w, d) / 2d - 0.6);
            double m = JsMath.Round((@long - 1d) / 0.72);
            for (double i = 0d; i < m; i++)
            {
                double o = ((i + 0.5) / m - 0.5) * (@long - 0.9);
                double j = i + v;
                foreach (var k in new[] { -1d, 1d }) put(BLOOM[(int)((Math.Floor(j / 3d) + (k > 0d ? 1d : 0d)) % 3d)], o + ((j * 7d) % 5d - 2d) * 0.03, k * lane, j * 67d + k * 40d, 0.85 + ((j * 3d) % 4d) * 0.07);
                if (i % 3d == 1d) put((j % 2d) != 0 ? "fern" : i % 2d == 0d ? "calathea" : "anthurium", o, ((j * 5d) % 3d - 1d) * 0.1, j * 53d, 0.75);
                else
                    if (i % 3d == 2d) put((j % 2d) != 0 ? "bush_a" : "bush_c", o, 0d, j * 71d, 0.52);
                    else put("shrub_low", o, 0.05, j * 37d, 1.1);
                if (i % 4d == 0d) put("grass_tuft", o + 0.3, ((j % 2d) - 0.5) * 0.5, j * 91d, 0.9);
            }
            put((v % 2d) != 0 ? "rock_a" : "rock_b", @long * 0.27, 0d, v * 40d, 0.32, -0.08);
            put("boulder_c", @long * 0.27 - 0.75, 0.25, v * 70d, 0.5, -0.04);
            put("rock_c", -@long * 0.34, -0.1, v * 25d, 0.27, -0.06);
        }

        /// <summary>Barraca de feira com toldo.</summary>
        public static void Stall(LevelBuilder b, double x, double z, bool ry90, int tint, double y = 0d)
        {
            void S(double dx, double yy, double dz, double sx, double sy, double sz, string mat, double t, bool solid = false)
            {
                b.Box(ry90 ? V(x + dz, y + yy, z + dx) : V(x + dx, y + yy, z + dz), ry90 ? V(sz, sy, sx) : V(sx, sy, sz), mat, new SolidOpts { Tint = (int)t, Collider = solid ? SolidCollider.World : SolidCollider.None });
            }
            S(0d, 0.5, 0d, 2.6, 1d, 1d, "wood", 0xc9b79a, true);
            foreach (var k in new[] { -1.25, 1.25 }) foreach (var d in new[] { -0.9, 0.9 }) S(k, 1.2, d, 0.06, 2.4, 0.06, "metalFlat", 0x5a5f60);
            for (double i = 0d; i < 6d; i++) S(-1.17 + i * 0.468, 2.42, 0d, 0.46, 0.05, 2.1, "flat", (i % 2d) != 0 ? 0xd8d2c0 : tint);
            for (double i = 0d; i < 3d; i++) if (Rnd() < 0.7) b.Prop(Rnd() < 0.5 ? "plastic_crate_02" : "cardboard_box_01", x + (ry90 ? 0d : -0.8 + i * 0.8), y + 1d, z + (ry90 ? -0.8 + i * 0.8 : 0d), Rnd(-20d, 20d) + (ry90 ? 90d : 0d));
        }

        /// <summary>Muro com tela por cima.</summary>
        public static void Fence(LevelBuilder b, double x0, double z0, double x1, double z1, int tint = 0xffffff)
        {
            b.Wall(x0, z0, x1, z1, 0d, 2.4, "concrete", new SolidOpts { Tint = tint });
            var alongX = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0);
            double len = alongX ? Math.Abs(x1 - x0) : Math.Abs(z1 - z0);
            double n = Math.Floor(len / 1.9);
            for (double i = 0d; i < n; i++) { double o = (i + 0.5) * (len / n); b.Prop("chainlink", alongX ? JsMath.Min(x0, x1) + o : x0, 2.4, alongX ? z0 : JsMath.Min(z0, z1) + o, alongX ? 0d : 90d); }
        }
    }
}
