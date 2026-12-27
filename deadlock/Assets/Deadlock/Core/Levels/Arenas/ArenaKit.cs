using System;
using System.Collections.Generic;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>Peças das fases novas. Nada aqui sorteia: a posição decide as variações.</summary>
    public static class ArenaKit
    {
        public static readonly SolidOpts Ghost = new SolidOpts { Collider = SolidCollider.None };
        public static SolidOpts Tint(int c) => new SolidOpts { Tint = c };
        public static Gap Hole(double a, double b, double h = 3) => new Gap { A = a, B = b, Y1 = h };
        /// <summary>Janela sem vidro.</summary>
        public static Gap Sill(double a, double b, double y0 = 1.05, double y1 = 2.2) => new Gap { A = a, B = b, Y0 = y0, Y1 = y1, Bare = true };
        public static Gap Window(double a, double b, double y0 = 1, double y1 = 2.2) => new Gap { A = a, B = b, Y0 = y0, Y1 = y1 };
        public static Gap Door(double a, double b, bool ajar = true) => new Gap { A = a, B = b, Y1 = 2.4, Ajar = ajar };

        /// <summary>Desenha em outro lugar: o que `draw` montar em volta da origem vai para (x, y, z), girado em quartos de volta.</summary>
        public static void Put(LevelBuilder b, double x, double y, double z, int quarter, Action draw)
        {
            int s0 = b.Solids.Count, p0 = b.Props.Count, l0 = b.Lights.Count, h0 = b.Shafts.Count, d0 = b.Fixtures.Doors.Count, g0 = b.Fixtures.Panes.Count, e0 = b.Fixtures.Belts.Count, n0 = b.Spawns.Count, k0 = b.Pickups.Count, m0 = b.Models.Count;
            draw();
            quarter = ((quarter % 4) + 4) % 4;
            double c = quarter == 0 ? 1 : quarter == 2 ? -1 : 0, n = quarter == 1 ? 1 : quarter == 3 ? -1 : 0; float turn = (float)(quarter * Math.PI / 2);
            Vec3 Spin(Vec3 v) => V(v.X * c + v.Z * n, v.Y, -v.X * n + v.Z * c);
            Vec3 At(Vec3 v) => Spin(v) + V(x, y, z);
            for (int i = s0; i < b.Solids.Count; i++)
            {
                var s = b.Solids[i]; s.P = At(s.P);
                if (s.Rx == 0 && s.Rz == 0) { if (quarter % 2 == 1) s.S = new Vec3(s.S.Z, s.S.Y, s.S.X); } else s.Ry += turn;
            }
            for (int i = p0; i < b.Props.Count; i++) { b.Props[i].P = At(b.Props[i].P); b.Props[i].Ry += turn; }
            for (int i = m0; i < b.Models.Count; i++) { b.Models[i].P = At(b.Models[i].P); b.Models[i].Ry += turn; }
            for (int i = l0; i < b.Lights.Count; i++) { b.Lights[i].P = At(b.Lights[i].P); b.Lights[i].Dir = Spin(b.Lights[i].Dir); }
            for (int i = h0; i < b.Shafts.Count; i++) b.Shafts[i].P = At(b.Shafts[i].P);
            for (int i = d0; i < b.Fixtures.Doors.Count; i++) { var d = b.Fixtures.Doors[i]; d.P = At(d.P); d.Ry += turn; }
            for (int i = g0; i < b.Fixtures.Panes.Count; i++) { var g = b.Fixtures.Panes[i]; g.P = At(g.P); g.Ry += turn; }
            for (int i = e0; i < b.Fixtures.Belts.Count; i++) { var e = b.Fixtures.Belts[i]; e.X += (float)x; e.Y += (float)y; e.Z0 += (float)z; e.Z1 += (float)z; e.Panel += V(x, y, z); }
            for (int i = n0; i < b.Spawns.Count; i++) { var s = b.Spawns[i]; s.P = At(s.P); s.Yaw += turn; for (int k = 0; k < s.Patrol.Count; k++) s.Patrol[k] = At(s.Patrol[k]); }
            for (int i = k0; i < b.Pickups.Count; i++) b.Pickups[i].P = At(b.Pickups[i].P);
        }
        public static void Lift(LevelBuilder b, double y, Action draw) => Put(b, 0, y, 0, 0, draw);

        /// <summary>Rampa: (x, z) é o meio da base; sobe na direção `dir`.</summary>
        public static void Ramp(LevelBuilder b, double x, double z, string dir, double width, double y0, double y1, double run, string mat = "concreteWorn", int tint = 0xffffff)
        {
            double ux = dir == "+x" ? 1 : dir == "-x" ? -1 : 0, uz = dir == "+z" ? 1 : dir == "-z" ? -1 : 0, ang = Math.Atan2(y1 - y0, run), len = JsMath.Hypot(run, y1 - y0), th = 0.16;
            double ry = dir == "-z" ? 0 : dir == "+z" ? Math.PI : dir == "-x" ? Math.PI / 2 : -Math.PI / 2;
            b.Box(V(x + ux * run / 2, (y0 + y1) / 2 - th / 2 / Math.Cos(ang), z + uz * run / 2), V(width, th, len), mat, new SolidOpts { Rx = ang, Ry = ry, Tint = tint });
            // Enchimento por baixo, em degraus que não aparecem por cima.
            int n = (int)Math.Max(2, Math.Ceiling((y1 - y0) / 0.25));
            for (int i = 0; i < n; i++)
            {
                double d = (i + 0.5) * run / n, top = y0 + (y1 - y0) * i / n - 0.02;
                if (top - y0 < 0.05) continue;
                b.Deco(V(x + ux * d, (y0 + top) / 2, z + uz * d), ux != 0 ? V(run / n, top - y0, width - 0.02) : V(width - 0.02, top - y0, run / n), mat, Tint(tint));
            }
            foreach (int k in new[] { -1, 1 })
                b.Deco(V(x + ux * run / 2 + (ux != 0 ? 0 : k * (width / 2 - 0.05)), (y0 + y1) / 2 + 0.03, z + uz * run / 2 + (ux != 0 ? k * (width / 2 - 0.05) : 0)), V(0.1, 0.05, len), "paintedSteel", new SolidOpts { Rx = ang, Ry = ry, Tint = 0xc79a22 });
        }

        /// <summary>Muro de divisa: painéis com pilar e pingadeira. Alto o bastante para ninguém ver o lado de fora.</summary>
        public static void Border(LevelBuilder b, double x0, double z0, double x1, double z1, double h = 5, string mat = "concreteDark", int tint = 0xffffff, params Gap[] gaps)
        {
            b.Wall(x0, z0, x1, z1, 0, h, mat, new SolidOpts { T = 0.4, Tint = tint, Gaps = gaps });
            bool ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0); double a = ax ? Math.Min(x0, x1) : Math.Min(z0, z1), len = ax ? Math.Abs(x1 - x0) : Math.Abs(z1 - z0); int n = (int)Math.Max(1, JsMath.Round(len / 5));
            for (int i = 0; i <= n; i++)
            {
                double o = i * len / n; bool open = false;
                foreach (var g in gaps) if (o > g.A - 0.3 && o < g.B + 0.3) open = true;
                if (!open) b.Deco(ax ? V(a + o, h / 2, z0) : V(x0, h / 2, a + o), V(0.56, h + 0.1, 0.56), "concrete", Tint(tint));
            }
            b.Deco(ax ? V(a + len / 2, h + 0.06, z0) : V(x0, h + 0.06, a + len / 2), ax ? V(len + 0.4, 0.12, 0.6) : V(0.6, 0.12, len + 0.4), "concrete", Tint(tint));
        }

        /// <summary>Cobertura leve sobre postes, com calha.</summary>
        public static void Canopy(LevelBuilder b, double x0, double z0, double x1, double z1, double y, int tint, double step = 6, double foot = 0, bool wallX0 = false, bool wallX1 = false)
        {
            b.Block(x0, y, z0, x1, y + 0.12, z1, "sheet", Tint(tint));
            foreach (double x in new[] { x0, x1 }) b.Deco(V(x, y + 0.02, (z0 + z1) / 2), V(0.14, 0.3, z1 - z0 + 0.1), "paintedSteel", Tint(0x3f474b));
            foreach (double z in new[] { z0, z1 }) b.Deco(V((x0 + x1) / 2, y + 0.02, z), V(x1 - x0 + 0.1, 0.3, 0.14), "paintedSteel", Tint(0x3f474b));
            int n = (int)Math.Max(1, JsMath.Round((z1 - z0) / step));
            for (int i = 0; i <= n; i++)
            {
                double z = z0 + 0.3 + (z1 - z0 - 0.6) * i / n;
                b.Deco(V((x0 + x1) / 2, y - 0.1, z), V(x1 - x0, 0.2, 0.12), "paintedSteel", Tint(0x4b5453));
                foreach (int k in new[] { 0, 1 }) if (!(k == 0 ? wallX0 : wallX1)) b.Box(V(k == 0 ? x0 + 0.3 : x1 - 0.3, (foot + y) / 2, z), V(0.2, y - foot, 0.2), "paintedSteel", Tint(0x4b5453));
            }
        }

        /// <summary>Linha de trem ao longo de Z: dormentes e trilhos rentes ao chão, sem atrapalhar o passo.</summary>
        public static void Track(LevelBuilder b, double x, double z0, double z1, double y = 0) =>
            b.Model($"rail_track_{JsMath.Round((z1 - z0) * 10):0}", V(x, y, (z0 + z1) / 2), () => TrackParts(b, x, z0, z1, y));
        private static void TrackParts(LevelBuilder b, double x, double z0, double z1, double y)
        {
            for (double z = z0 + 0.4; z < z1; z += 0.8) b.Deco(V(x, y + 0.02, z), V(2.5, 0.06, 0.26), "wood", Tint(0x7d6a58));
            foreach (double k in new[] { -0.8, 0.8 }) b.Deco(V(x + k, y + 0.09, (z0 + z1) / 2), V(0.08, 0.12, z1 - z0), "metalFlat", Tint(0x8a7f75));
        }

        /// <summary>Vagão de carga ao longo de Z. Kind: "box" fechado, "tank" tanque, "hopper" caçamba, "flat" plataforma baixa que se pode cobrir por cima.</summary>
        public static void Freight(LevelBuilder b, double x, double z, double len, string kind, int tint, double y = 0) =>
            b.Model($"wagon_{kind}_{JsMath.Round(len * 10):000}_{tint:x6}", V(x, y, z), () => FreightParts(b, x, z, len, kind, tint, y));
        private static void FreightParts(LevelBuilder b, double x, double z, double len, string kind, int tint, double y)
        {
            const double W = 2.8; double z0 = z - len / 2, z1 = z + len / 2;
            // Chassi, truques e engates. O vão entre os truques deixa ver e atirar por baixo.
            b.Block(x - 1.3, y + 0.85, z0, x + 1.3, y + 1.1, z1, "paintedSteel", Tint(0x34393b));
            foreach (int k in new[] { -1, 1 })
            {
                double t = z + k * (len / 2 - 1.6);
                b.Block(x - 1.05, y, t - 1.1, x + 1.05, y + 0.85, t + 1.1, "metalFlat", Tint(0x2b2e30));
                foreach (int s in new[] { -1, 1 }) foreach (double d in new[] { -0.65, 0.65 }) b.Cyl(V(x + s * 0.8, y + 0.55, t + d), 0.86, 0.14, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Rz = Math.PI / 2, Tint = 0x5b5048 });
                b.Deco(V(x, y + 0.95, z + k * (len / 2 + 0.25)), V(0.3, 0.26, 0.5), "metalFlat", Tint(0x3a3d3f));
            }
            if (kind == "box")
            {
                b.Block(x - W / 2, y + 1.1, z0 + 0.05, x + W / 2, y + 3.7, z1 - 0.05, "sheet", Tint(tint));
                b.Deco(V(x, y + 3.78, z), V(W - 0.3, 0.16, len - 0.2), "sheet", Tint(tint));
                foreach (int k in new[] { -1, 1 })
                {
                    b.Deco(V(x + k * (W / 2 + 0.04), y + 2.35, z), V(0.08, 2.3, 2.4), "paintedSteel", Tint(tint));
                    foreach (double yy in new[] { 1.2, 3.55 }) b.Deco(V(x + k * (W / 2 + 0.06), y + yy, z + 0.8), V(0.1, 0.08, 4.4), "metalFlat", Tint(0x3a3f41));
                    b.Deco(V(x + k * (W / 2 + 0.09), y + 2.2, z - 0.9), V(0.06, 0.5, 0.08), "metalFlat", Tint(0xb9b6a8));
                }
            }
            else if (kind == "tank")
            {
                b.Cyl(V(x, y + 2.35, z), 2.5, len - 0.6, "paintedSteel", new SolidOpts { Rx = Math.PI / 2, Tint = tint });
                b.Cyl(V(x, y + 3.75, z), 0.8, 0.5, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = tint });
                foreach (double d in new[] { -0.3, 0.3 }) b.Deco(V(x, y + 1.15, z + d * len), V(2.6, 0.3, 0.3), "metalFlat", new SolidOpts { Tint = 0x4a4f51, Collider = SolidCollider.None });
                b.Deco(V(x, y + 3.62, z), V(0.7, 0.05, len - 1), "grate", Tint(0xffffff));
            }
            else if (kind == "hopper")
            {
                foreach (int k in new[] { -1, 1 }) b.Block(x + k * W / 2 - 0.06, y + 1.1, z0 + 0.1, x + k * W / 2 + 0.06, y + 2.75, z1 - 0.1, "rustSteel", Tint(tint));
                foreach (int k in new[] { -1, 1 }) b.Block(x - W / 2, y + 1.1, z + k * (len / 2 - 0.1) - 0.06, x + W / 2, y + 2.75, z + k * (len / 2 - 0.1) + 0.06, "rustSteel", Tint(tint));
                b.Block(x - W / 2 + 0.1, y + 1.1, z0 + 0.2, x + W / 2 - 0.1, y + 2.4, z1 - 0.2, "gravel", Tint(0x9a8f84));
                for (double d = -len / 2 + 0.8; d < len / 2; d += 1.4) foreach (int k in new[] { -1, 1 }) b.Deco(V(x + k * (W / 2 + 0.09), y + 1.9, z + d), V(0.08, 1.6, 0.12), "rustSteel", Tint(tint));
            }
            else b.Deco(V(x, y + 1.13, z), V(W, 0.08, len), "wood");
        }

        /// <summary>Letra A ou B em barras, no plano local (w para a direita de quem lê, h para cima).</summary>
        private static void Glyph(char c, double s, Action<double, double, double, double> bar)
        {
            double t = s * 0.2, w = s * 0.62;
            bar(-w / 2 + t / 2, 0, t, s); bar(0, s / 2 - t / 2, w - t * 2, t); bar(0, 0, w - t * 2, t);
            if (c == 'A') bar(w / 2 - t / 2, 0, t, s);
            else { bar(0, -s / 2 + t / 2, w - t * 2, t); bar(w / 2 - t / 2, s * 0.25, t, s * 0.32); bar(w / 2 - t / 2, -s * 0.25, t, s * 0.32); }
        }
        /// <summary>Placa do ponto na parede: `face` é para onde ela olha.</summary>
        public static void SiteSign(LevelBuilder b, char letter, double x, double y, double z, string face, double size = 1.6)
        {
            var l = new LocalBuilder(b, x, y, z, face);
            l.Box(0, 0, 0.03, size * 1.25, size * 1.35, 0.06, "paintedSteel", 0x1d2226);
            l.Box(0, 0, 0.05, size * 1.13, size * 1.23, 0.06, "paintedSteel", 0xd9a520);
            Glyph(letter, size * 0.9, (w, h, sw, sh) => l.Box(w, h, 0.075, sw, sh, 0.04, "flat", 0x15181a));
        }
        /// <summary>Pintura do ponto no chão: moldura falhada e a letra no meio, ou deslocada (`dx`, `dz`) quando há algo em cima.</summary>
        public static void SiteFloor(LevelBuilder b, char letter, Area a, double at = 0.02, double dx = 0, double dz = 0)
        {
            double y = a.Y + at; const int ink = 0xd9a520;
            for (double x = a.X0 + 0.5; x < a.X1 - 0.4; x += 1.6) foreach (double z in new double[] { a.Z0, a.Z1 }) b.Deco(V(x + 0.4, y, z), V(1, 0.02, 0.16), "flat", new SolidOpts { Tint = ink, CastShadow = false });
            for (double z = a.Z0 + 0.5; z < a.Z1 - 0.4; z += 1.6) foreach (double x in new double[] { a.X0, a.X1 }) b.Deco(V(x, y, z + 0.4), V(0.16, 0.02, 1), "flat", new SolidOpts { Tint = ink, CastShadow = false });
            Glyph(letter, 2.6, (w, h, sw, sh) => b.Deco(V(a.Center.X + dx + w, y, a.Center.Z + dz - h), V(sw, 0.02, sh), "flat", new SolidOpts { Tint = ink, CastShadow = false }));
        }

        /// <summary>Fileira de barreiras de concreto.</summary>
        public static void Barriers(LevelBuilder b, double x, double z, int n, bool alongX, double y = 0)
        {
            for (int i = 0; i < n; i++) { double o = (i - (n - 1) / 2.0) * 1.62; b.Prop("concrete_road_barrier_02", x + (alongX ? o : 0), y, z + (alongX ? 0 : o), (alongX ? 0 : 90) + (i % 2 == 0 ? 1.5 : -1.5)); }
        }
        /// <summary>Pilha de caixotes para abrigo: dois lado a lado e, se alta, um em cima.</summary>
        public static void Crates(LevelBuilder b, double x, double z, bool tall = false, double y = 0, bool alongX = true)
        {
            double ox = alongX ? 0.68 : 0, oz = alongX ? 0 : 0.68;
            b.Crate(x - ox, y, z - oz, 1.25, 0.03); b.Crate(x + ox, y, z + oz, 1.2, -0.04);
            if (tall) b.Crate(x - ox * 0.6, y + 1.25, z - oz * 0.6, 1, 0.14);
        }
        /// <summary>Mureta com topo de concreto, na altura do peito.</summary>
        public static void LowWall(LevelBuilder b, double x0, double z0, double x1, double z1, string mat = "brickPale", double h = 1.05, double y = 0, int tint = 0xffffff)
        {
            b.Wall(x0, z0, x1, z1, y, h, mat, new SolidOpts { T = 0.35, Tint = tint });
            bool ax = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0);
            b.Deco(V((x0 + x1) / 2, y + h + 0.03, (z0 + z1) / 2), ax ? V(Math.Abs(x1 - x0) + 0.1, 0.07, 0.45) : V(0.45, 0.07, Math.Abs(z1 - z0) + 0.1), "concrete");
        }

        /// <summary>Pórtico de carga sobre trilhos próprios: quatro pés, viga dupla e carro com gancho.</summary>
        public static void Gantry(LevelBuilder b, double x0, double x1, double z, double h, int tint = 0xc8741e) =>
            b.Model("gantry", V((x0 + x1) / 2, 0, z), () => GantryParts(b, x0, x1, z, h, tint));
        private static void GantryParts(LevelBuilder b, double x0, double x1, double z, double h, int tint)
        {
            foreach (double x in new[] { x0, x1 })
            {
                foreach (int k in new[] { -1, 1 }) b.Block(x - 0.22, 0, z + k * 2 - 0.22, x + 0.22, h, z + k * 2 + 0.22, "paintedSteel", Tint(tint));
                b.Deco(V(x, h * 0.55, z), V(0.24, 0.24, 4), "paintedSteel", Tint(tint)); b.Deco(V(x, 0.35, z), V(0.5, 0.5, 5), "paintedSteel", Tint(0x3a3f41));
            }
            foreach (int k in new[] { -1, 1 }) b.Block(x0 - 1.6, h, z + k * 0.9 - 0.25, x1 + 1.6, h + 0.9, z + k * 0.9 + 0.25, "paintedSteel", Tint(tint));
            foreach (double x in new[] { x0, x1 }) b.Block(x - 0.3, h, z - 2.3, x + 0.3, h + 0.5, z + 2.3, "paintedSteel", Tint(tint));
            double m = x0 + (x1 - x0) * 0.36;
            b.Deco(V(m, h + 1.1, z), V(1.8, 0.6, 2.4), "paintedSteel", Tint(0x3a4246)); b.Deco(V(m, h - 1.2, z), V(0.06, 2.4, 0.06), "metalFlat", Tint(0x22262a)); b.Deco(V(m, h - 2.5, z), V(0.4, 0.5, 0.3), "paintedSteel", Tint(0xd9a520));
        }

        /// <summary>Caixa-d'água sobre torre treliçada.</summary>
        public static void WaterTower(LevelBuilder b, double x, double z, double h, int tint = 0x8aa0a8) =>
            b.Model("water_tower", V(x, 0, z), () => WaterTowerParts(b, x, z, h, tint));
        private static void WaterTowerParts(LevelBuilder b, double x, double z, double h, int tint)
        {
            foreach (int kx in new[] { -1, 1 }) foreach (int kz in new[] { -1, 1 }) b.Block(x + kx * 1.5 - 0.14, 0, z + kz * 1.5 - 0.14, x + kx * 1.5 + 0.14, h, z + kz * 1.5 + 0.14, "paintedSteel", Tint(0x59626a));
            for (double y = 2.6; y < h; y += 2.6) foreach (int k in new[] { -1, 1 }) { b.Deco(V(x, y, z + k * 1.5), V(3, 0.1, 0.1), "paintedSteel", Tint(0x59626a)); b.Deco(V(x + k * 1.5, y, z), V(0.1, 0.1, 3), "paintedSteel", Tint(0x59626a)); }
            b.Block(x - 2.1, h, z - 2.1, x + 2.1, h + 0.2, z + 2.1, "grate");
            b.Cyl(V(x, h + 1.9, z), 4, 3.4, "sheet", Tint(tint)); b.Cyl(V(x, h + 3.75, z), 4.2, 0.3, "paintedSteel", Tint(0x4a5054)); b.Cyl(V(x, h + 1.9, z), 4.06, 0.5, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = 0xb8432a });
            b.Pipe(V(x, 0, z), V(x, h, z), 0.24, 0x6d777c);
        }

        /// <summary>Poste de luz baixo: haste e luminária, sem sombra em tempo real.</summary>
        public static void Lamp(LevelBuilder b, double x, double z, int color = 0xffc98a, double intensity = 200, double y = 0)
        {
            b.Prop("street_lamp_01", x, y, z);
            b.Light(V(x, y + 3.6, z), color, intensity, new LightOpts { Spot = true, Angle = 70, Range = 14 });
        }

        /// <summary>Piso de laje com vão de escada: quatro panos em volta do buraco.</summary>
        public static void Slab(LevelBuilder b, double x0, double z0, double x1, double z1, double y, string mat, double hx0, double hz0, double hx1, double hz1, double thick = 0.25)
        {
            void F(double a, double c, double d, double e) { if (d - a > 0.05 && e - c > 0.05) b.Floor(a, c, d, e, mat, y, thick); }
            F(x0, z0, x1, hz0); F(x0, hz1, x1, z1); F(x0, hz0, hx0, hz1); F(hx1, hz0, x1, hz1);
        }

        /// <summary>Forro de luz para uma sala: calhas em malha.</summary>
        public static void Tubes(LevelBuilder b, double x0, double z0, double x1, double z1, double y, double step = 6, int color = 0xdcecff, double intensity = 22, bool alongX = true)
        {
            int nx = (int)Math.Max(1, JsMath.Round((x1 - x0) / step)), nz = (int)Math.Max(1, JsMath.Round((z1 - z0) / step));
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) b.Tube(x0 + (i + 0.5) * (x1 - x0) / nx, y, z0 + (k + 0.5) * (z1 - z0) / nz, alongX, color, intensity);
        }
    }
}
