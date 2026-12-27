using System;
using System.Collections.Generic;
using static Deadlock.Core.Dsl;

namespace Deadlock.Core
{
    /// <summary>Monta uma fase em dados. Espelha src/levels/builder.ts.</summary>
    public sealed class LevelBuilder
    {
        public readonly List<Solid> Solids = new List<Solid>();
        public readonly List<PropInstance> Props = new List<PropInstance>(), Models = new List<PropInstance>();
        public readonly List<LevelLight> Lights = new List<LevelLight>();
        public readonly List<LightShaft> Shafts = new List<LightShaft>();
        // Sem campanha nada entra aqui; fica só porque ArenaKit.Put ainda percorre a lista.
        public readonly List<EnemySpawn> Spawns = new List<EnemySpawn>();
        public readonly List<PickupDef> Pickups = new List<PickupDef>();
        public readonly FixtureDefs Fixtures = new FixtureDefs();
        private int _doorways;

        private static string DoorOf(string mat)
        {
            switch (mat)
            {
                case "plaster": case "plasterBlue": case "plasterClean": return "office";
                case "brickPale": return "wood";
                case "labSteel": case "labWall": return "lab";
                // Casario das fases novas.
                case "plasterOchre": case "plasterRose": case "plasterWhite": case "plasterTerracotta": case "stone": case "stoneRubble": return "wood";
                default: return "steel";
            }
        }

        public LevelBuilder Box(Vec3 p, Vec3 s, string mat, SolidOpts o = null)
        {
            o ??= new SolidOpts();
            if (mat == "glass" && o.Shape != SolidShape.Cyl) return Glazing(p, s, o.Ry ?? 0);
            Solids.Add(new Solid
            {
                Shape = o.Shape ?? SolidShape.Box, P = p, S = s, Ry = (float)(o.Ry ?? 0), Rx = (float)(o.Rx ?? 0), Rz = (float)(o.Rz ?? 0), Mat = mat, Tint = o.Tint ?? 0xffffff,
                Collider = o.Collider ?? SolidCollider.World, Visible = o.Visible ?? true, Unlit = o.Unlit ?? false, CastShadow = o.CastShadow ?? true,
            });
            return this;
        }

        /// <summary>As peças criadas em `draw` colidem, mas quem aparece é o modelo `id`. Sem `draw`, é só desenho. `ry` em radianos.</summary>
        public void Model(string id, Vec3 p, Action draw = null, double ry = 0, double scale = 1)
        {
            int from = Solids.Count; draw?.Invoke();
            for (int i = from; i < Solids.Count; i++) Solids[i].Model = Models.Count;
            Models.Add(new PropInstance { Id = id, P = p, Ry = (float)ry, Scale = (float)scale });
        }

        /// <summary>Caixa por cantos opostos.</summary>
        public LevelBuilder Block(double x0, double y0, double z0, double x1, double y1, double z1, string mat, SolidOpts o = null) =>
            Box(V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(Math.Abs(x1 - x0), Math.Abs(y1 - y0), Math.Abs(z1 - z0)), mat, o);

        public LevelBuilder Cyl(Vec3 p, double d, double h, string mat, SolidOpts o = null) => Box(p, V(d, h, d), mat, new SolidOpts { Shape = SolidShape.Cyl }.With(o));

        /// <summary>Detalhe decorativo, sem colisão.</summary>
        public LevelBuilder Deco(Vec3 p, Vec3 s, string mat, SolidOpts o = null) => Box(p, s, mat, new SolidOpts { Collider = SolidCollider.None }.With(o));

        /// <summary>Só colisão, invisível.</summary>
        public LevelBuilder Clip(double x0, double y0, double z0, double x1, double y1, double z1, SolidCollider collider = SolidCollider.Clip) =>
            Block(x0, y0, z0, x1, y1, z1, "flat", new SolidOpts { Visible = false, Unlit = true, Collider = collider });

        public LevelBuilder Floor(double x0, double z0, double x1, double z1, string mat, double y = 0, double thick = 0.3, SolidOpts o = null) => Block(x0, y - thick, z0, x1, y, z1, mat, o);

        /// <summary>Parede reta (alinhada a X ou Z) com aberturas.</summary>
        public LevelBuilder Wall(double x0, double z0, double x1, double z1, double y, double h, string mat, SolidOpts o = null)
        {
            o ??= new SolidOpts();
            double t = o.T ?? 0.3;
            bool alongX = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0);
            double len = alongX ? Math.Abs(x1 - x0) : Math.Abs(z1 - z0), start = alongX ? Math.Min(x0, x1) : Math.Min(z0, z1);
            void Seg(double a, double b, double ya, double yb)
            {
                if (b - a < 0.01 || yb - ya < 0.01) return;
                if (alongX) Block(start + a, y + ya, z0 - t / 2, start + b, y + yb, z0 + t / 2, mat, o);
                else Block(x0 - t / 2, y + ya, start + a, x0 + t / 2, y + yb, start + b, mat, o);
            }
            double cursor = 0;
            var gaps = new List<Gap>(o.Gaps ?? Array.Empty<Gap>());
            gaps.Sort((p, q) => p.A.CompareTo(q.A));
            foreach (var g in gaps)
            {
                Seg(cursor, g.A, 0, h);
                Seg(g.A, g.B, 0, g.Y0 ?? 0);
                Seg(g.A, g.B, g.Y1 ?? h, h);
                cursor = g.B;
                if (!g.Bare) Opening(g, alongX, start, alongX ? z0 : x0, y, t, mat);
            }
            Seg(cursor, len, 0, h);
            return this;
        }

        /// <summary>Vidro: chapa fina vira painéis de até 1,7 m; caixa vira quatro lados.</summary>
        private LevelBuilder Glazing(Vec3 p, Vec3 s, double ry)
        {
            double w = s.X, h = s.Y, d = s.Z;
            void Side(double dx, double dz, double len, double a)
            {
                int n = (int)Math.Max(1, JsMath.Round(len / 1.5)); double c = Math.Cos(a), k = Math.Sin(a);
                for (int i = 0; i < n; i++) { double o = ((i + 0.5) / n - 0.5) * len; Fixtures.Panes.Add(new PaneDef { P = V(p.X + dx + c * o, p.Y, p.Z + dz - k * o), S = V(len / n, h, 0.02), Ry = (float)a }); }
            }
            if (d < 0.1) Side(0, 0, w, ry);
            else if (w < 0.1) Side(0, 0, d, ry + Math.PI / 2);
            else foreach (int k in new[] { -1, 1 }) { Side(0, k * d / 2, w, 0); Side(k * w / 2, 0, d, Math.PI / 2); }
            return this;
        }

        /// <summary>Porta, portão de enrolar ou janela, com a moldura, conforme o tamanho do vão.</summary>
        private void Opening(Gap g, bool alongX, double start, double line, double y, double t, string mat)
        {
            double y0 = g.Y0 ?? 0, y1 = g.Y1 ?? 0, W = g.B - g.A, H = y1 - y0, mid = start + (g.A + g.B) / 2;
            Vec3 At(double o, double yy, double d = 0) => alongX ? V(mid + o, y + yy, line + d) : V(line + d, y + yy, mid - o);
            void Trim(double o, double yy, double w, double h, double th, int tint, double d = 0) => Deco(At(o, yy, d), alongX ? V(w, h, th) : V(th, h, w), "metalFlat", new SolidOpts { Tint = tint, Unlit = true });
            double ry = alongX ? 0 : Math.PI / 2; string style = g.Door ?? DoorOf(mat); int group = _doorways;
            if (g.Shutter != null)
            {
                _doorways++;
                Fixtures.Doors.Add(new DoorDef { Kind = DoorKind.Lift, Style = DoorStyle.Steel, P = At(0, 0), Ry = (float)ry, W = (float)W, H = (float)H, Group = group, Hand = 1, Open = g.Shutter == "open" });
                // Guias laterais, caixa do rolo e botoeira dos dois lados.
                foreach (int k in new[] { -1, 1 })
                {
                    Trim(k * (W / 2 - 0.05), H / 2, 0.1, H, 0.2, 0x4a5052); Trim(k * (W / 2 + 0.05), H / 2, 0.14, H, t + 0.05, 0xc79a22);
                    double f = k * (t / 2 + 0.05); Trim(W / 2 + 0.42, 1.3, 0.2, 0.34, 0.1, 0xc4c6bd, f);
                    foreach (var (dy, c) in new[] { (0.08, 0x2f9a4a), (-0.05, 0xc02818) }) Trim(W / 2 + 0.42, 1.3 + dy, 0.07, 0.07, 0.13, c, f);
                }
                Trim(0, H - 0.17, W, 0.36, t + 0.12, 0x5d6466);
                return;
            }
            if (y0 == 0 && y1 >= 2 && y1 <= 2.65 && W >= 0.9 && W <= 2.45)
            {
                _doorways++;
                const double J = 0.06;
                int tint = style == "steel" ? 0x59626a : style == "office" ? 0xb8b4a8 : style == "lab" ? 0xaab4b8 : 0x6b4a30; double clear = W - J * 2; int leaves = clear > 1.35 ? 2 : 1;
                foreach (int k in new[] { -1, 1 }) Trim(k * (W / 2 - J / 2), y1 / 2, J, y1, t + 0.05, tint);
                Trim(0, y1 - J / 2, clear, J, t + 0.05, tint);
                var st = style == "steel" ? DoorStyle.Steel : style == "office" ? DoorStyle.Office : style == "lab" ? DoorStyle.Lab : DoorStyle.Wood;
                for (int i = 0; i < leaves; i++)
                {
                    bool right = i == 1;
                    Fixtures.Doors.Add(new DoorDef { Kind = DoorKind.Swing, Style = st, P = At((right ? 1 : -1) * (clear / 2), 0), Ry = (float)(ry + (right ? Math.PI : 0)), W = (float)(clear / leaves - 0.006), H = (float)(y1 - J - 0.01), Group = group, Hand = right ? -1 : 1, Open = g.Ajar });
                }
                return;
            }
            if (y0 < 0.6 || y0 > 1.5 || y1 > 3.5) return;
            {
                const double F = 0.06; int n = (int)Math.Max(1, JsMath.Round(W / 1.5)); int tint = style == "wood" ? 0x5f4630 : style == "steel" ? 0x4a5254 : 0xb4b9b8;
                foreach (double yy in new[] { y0 + F / 2, y1 - F / 2 }) Trim(0, yy, W, F, 0.1, tint);
                for (int i = 0; i <= n; i++) Trim(((double)i / n - 0.5) * (W - F), (y0 + y1) / 2, F, H - F * 2, i % n != 0 ? 0.07 : 0.1, tint);
                Glazing(At(0, (y0 + y1) / 2), alongX ? V(W, H - F, 0.02) : V(0.02, H - F, W), 0);
            }
        }

        /// <summary>Quatro paredes em volta de um retângulo.</summary>
        public LevelBuilder Room(double x0, double z0, double x1, double z1, double y, double h, string mat, RoomGaps gaps = null, SolidOpts o = null)
        {
            gaps ??= new RoomGaps(); double t = o?.T ?? 0.3;
            SolidOpts With(Gap[] g, double d) { var r = o == null ? new SolidOpts() : o.Clone(); r.Gaps = g == null ? null : Array.ConvertAll(g, q => q.Shift(d)); return r; }
            Wall(x0 - t / 2, z0, x1 + t / 2, z0, y, h, mat, With(gaps.N, t / 2));
            Wall(x0 - t / 2, z1, x1 + t / 2, z1, y, h, mat, With(gaps.S, t / 2));
            Wall(x0, z0 + t / 2, x0, z1 - t / 2, y, h, mat, With(gaps.W, -t / 2));
            Wall(x1, z0 + t / 2, x1, z1 - t / 2, y, h, mat, With(gaps.E, -t / 2));
            return this;
        }

        /// <summary>Escada: (x,z) é o centro da base do primeiro degrau; sobe na direção `dir` ("+x", "-x", "+z", "-z").</summary>
        public LevelBuilder Stairs(double x, double z, string dir, double width, double y0, double y1, double run, string mat, StairOpts o = null)
        {
            o ??= new StairOpts();
            int n = (int)Math.Max(2, JsMath.Round((y1 - y0) / 0.19));
            double dy = (y1 - y0) / n, dz = run / n;
            double ux = dir == "+x" ? 1 : dir == "-x" ? -1 : 0, uz = dir == "+z" ? 1 : dir == "-z" ? -1 : 0;
            bool alongX = ux != 0;
            // Degrau de grade é vazado; os outros têm espelho.
            bool open = mat == "grate";
            for (int i = 0; i < n; i++)
            {
                double d = (i + 0.5) * dz, top = y0 + (i + 1) * dy, h = o.Solid ? top - y0 : open ? 0.07 : dy + 0.03;
                Deco(V(x + ux * d, top - h / 2, z + uz * d), alongX ? V(dz + 0.02, h, width) : V(width, h, dz + 0.02), mat, new SolidOpts { Tint = o.Tint });
            }
            // Rampa de colisão contínua sob os degraus: o topo passa pelas quinas.
            double ang = Math.Atan2(y1 - y0, run), len = JsMath.Hypot(run, y1 - y0) + 0.12, th = 0.16;
            double cx = x + ux * run / 2, cz = z + uz * run / 2, cy = (y0 + y1) / 2 - th / 2 / Math.Cos(ang);
            double ry = dir == "-z" ? 0 : dir == "+z" ? Math.PI : dir == "-x" ? Math.PI / 2 : -Math.PI / 2;
            Box(V(cx, cy, cz), V(width, th, len), "flat", new SolidOpts { Rx = ang, Ry = ry, Visible = false, Unlit = true });
            if (!o.Solid)
            {
                // Vigas dos lados e, com espelho, a laje por baixo: começam onde já não furam o piso.
                double hyp = JsMath.Hypot(run, y1 - y0), cos = run / hyp;
                void Lean(double low, double thick, double off, double wide)
                {
                    double t0 = Math.Min(0.6, low / (y1 - y0)), t = (1 + t0) / 2, y = y0 + (y1 - y0) * t - low + thick / 2 / cos;
                    Deco(V(x + ux * run * t + (alongX ? 0 : off), y, z + uz * run * t + (alongX ? off : 0)), V(wide, thick, (1 - t0) * hyp), mat == "grate" ? "metalFlat" : mat, new SolidOpts { Rx = ang, Ry = ry, Tint = mat == "grate" ? 0x4a4d4c : o.Tint });
                }
                if (!open) Lean(dy + 0.12 / cos, 0.12, 0, width - 0.04);
                foreach (int side in new[] { -1, 1 }) Lean(dy + 0.16 / cos, open ? 0.2 : 0.3, side * (width / 2 + 0.005), 0.05);
            }
            if (!o.Rail) return this;
            foreach (int side in new[] { -1, 1 })
            {
                double ox = alongX ? 0 : side * (width - 0.06) / 2, oz = alongX ? side * (width - 0.06) / 2 : 0;
                Deco(V(cx + ox, (y0 + y1) / 2 + 0.95, cz + oz), V(0.05, 0.05, len), "metalFlat", new SolidOpts { Rx = ang, Ry = ry, Tint = 0x4a4d4c, Unlit = true });
                for (int i = 0; i <= 4; i++) { double f = i / 4.0; Deco(V(x + ux * run * f + ox, y0 + (y1 - y0) * f + 0.47, z + uz * run * f + oz), V(0.04, 0.95, 0.04), "metalFlat", new SolidOpts { Tint = 0x4a4d4c, Unlit = true }); }
                const double w = 0.06;
                if (alongX) Clip(Math.Min(x, x + ux * run), y0, z + oz - w / 2, Math.Max(x, x + ux * run), y1 + 1, z + oz + w / 2);
                else Clip(x + ox - w / 2, y0, Math.Min(z, z + uz * run), x + ox + w / 2, y1 + 1, Math.Max(z, z + uz * run));
            }
            return this;
        }

        /// <summary>Guarda-corpo reto com colisão só de movimento.</summary>
        public LevelBuilder Rail(double x0, double z0, double x1, double z1, double y, int tint = 0x4a4d4c)
        {
            bool alongX = Math.Abs(x1 - x0) >= Math.Abs(z1 - z0);
            double len = JsMath.Hypot(x1 - x0, z1 - z0), cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            foreach (double h in new[] { 1.05, 0.55 }) Deco(V(cx, y + h, cz), alongX ? V(len, 0.05, 0.05) : V(0.05, 0.05, len), "metalFlat", new SolidOpts { Tint = tint, Unlit = true });
            int n = (int)Math.Max(1, JsMath.Round(len / 1.6));
            for (int i = 0; i <= n; i++) Deco(V(x0 + (x1 - x0) * i / n, y + 0.52, z0 + (z1 - z0) * i / n), V(0.05, 1.05, 0.05), "metalFlat", new SolidOpts { Tint = tint, Unlit = true });
            return alongX
                ? Clip(Math.Min(x0, x1), y, cz - 0.04, Math.Max(x0, x1), y + 1.15, cz + 0.04)
                : Clip(cx - 0.04, y, Math.Min(z0, z1), cx + 0.04, y + 1.15, Math.Max(z0, z1));
        }

        /// <summary>Caixote grande de madeira com travessas.</summary>
        public LevelBuilder Crate(double x, double y, double z, double s = 1.2, double ry = 0, double? height = null)
        {
            double h = height ?? s, fw = 0.1 * s, c = Math.Cos(ry), n = Math.Sin(ry), e = s / 2 - fw / 2;
            Box(V(x, y + h / 2, z), V(s * 0.96, h * 0.96, s * 0.96), "crateWood", new SolidOpts { Ry = ry });
            void At(double dx, double dy, double dz, double sx, double sy, double sz) => Deco(V(x + dx * c + dz * n, y + dy, z - dx * n + dz * c), V(sx, sy, sz), "crateFrame", new SolidOpts { Ry = ry });
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) At(sx * e, h / 2, sz * e, fw, h, fw);
            foreach (double yy in new[] { fw / 2, h - fw / 2 })
                foreach (int k in new[] { -1, 1 })
                {
                    At(0, yy, k * e, s - fw * 2, fw, fw);
                    At(k * e, yy, 0, fw, fw, s - fw * 2);
                }
            return this;
        }

        /// <summary>Contêiner marítimo de 6 m (comprimento em X quando AlongZ é falso). Open deixa atravessar por dentro. O modelo muda o que se vê; a caixa que colide é sempre a mesma.</summary>
        public LevelBuilder Container(double x, double y, double z, int tint, ContainerOpts o = null)
        {
            o ??= new ContainerOpts();
            double L = o.Len; const double W = 2.44, H = 2.59, e = 0.14; bool ax = o.AlongZ; const SolidCollider none = SolidCollider.None; const int STEEL = 0x8b8f8d, HOLE = 0x0d0f10;
            void Part(double lx, double ly, double lz, double sx, double sy, double sz, string mat, SolidCollider? col = null, int? t = null, bool shadow = true) =>
                Box(ax ? V(x + lz, y + ly, z + lx) : V(x + lx, y + ly, z + lz), ax ? V(sz, sy, sx) : V(sx, sy, sz), mat, new SolidOpts { Tint = t ?? tint, Collider = col, CastShadow = shadow });
            void Fine(double lx, double ly, double lz, double sx, double sy, double sz, string mat, int? t = null) => Part(lx, ly, lz, sx, sy, sz, mat, none, t, false);
            void Rod(double lx, double lz, double d, double h, int t) => Cyl(ax ? V(x + lz, y + H / 2, z + lx) : V(x + lx, y + H / 2, z + lz), d, h, "metalFlat", new SolidOpts { Tint = t, Collider = none, CastShadow = false });

            // Tudo varia com a posição, sem sorteio.
            int v = (int)Math.Abs(JsMath.Round(x * 7 + z * 13 + y * 5)); var kind = o.Kind;
            if (kind == ContainerKind.Auto) kind = new[] { ContainerKind.Dry, ContainerKind.SideDoor, ContainerKind.Dry, ContainerKind.Reefer, ContainerKind.Patched, ContainerKind.OpenTop, ContainerKind.Dry }[v % 7];
            if (kind == ContainerKind.Reefer && !o.Open) tint = new[] { 0xd6d8d2, 0xc4ccce, 0xd4cdbc }[v % 3];
            int front = v / 3 % 2 == 0 ? 1 : -1, ink = new[] { 0xdcdad0, 0xd8c9a0, 0x23282a }[v % 3];

            // Porta de duas folhas numa face: `end` nas pontas, senão numa lateral. `at` é a distância do centro, `mid` o meio da porta.
            void Doors(bool end, int k, double at, double mid, double wide)
            {
                void Put(double off, double ly, double u, double thick, double sy, double su, string mat, int? t = null) { if (end) Fine(k * (at + off), ly, mid + u, thick, sy, su, mat, t); else Fine(mid + u, ly, k * (at + off), su, sy, thick, mat, t); }
                Put(-0.038, H / 2, 0, 0.012, H - 0.3, wide, "flat", 0x15181a); double leaf = wide / 2 - 0.03;
                foreach (int j in new[] { -1, 1 })
                {
                    double c = j * wide / 4; Put(-0.032, H / 2, c, 0.03, H - 0.34, leaf, "rustSteel");
                    foreach (double ly in new[] { 0.62, 1.295, 1.97 }) Put(-0.016, ly, c, 0.012, 0.42, leaf - 0.16, "rustSteel");
                    foreach (double ly in new[] { 0.45, 1.3, 2.15 }) Put(-0.012, ly, j * (wide / 2 - 0.02), 0.035, 0.1, 0.09, "metalFlat", 0x5d605f);
                    foreach (double r in new[] { 0.23, 0.76 })
                    {
                        double u = j * wide / 2 * r; if (end) Rod(k * (at + 0.004), mid + u, 0.034, H - 0.2, STEEL); else Rod(mid + u, k * (at + 0.004), 0.034, H - 0.2, STEEL);
                        foreach (double ly in new[] { 0.17, H - 0.17 }) Put(0, ly, u, 0.05, 0.07, 0.11, "metalFlat", 0x5d605f);
                        foreach (double ly in new[] { 0.5, 1.6 }) Put(0.002, ly, u, 0.046, 0.045, 0.085, "metalFlat", 0x6d716f);
                        Put(0.018, r < 0.5 ? 1.13 : 1.0, u + j * 0.15, 0.022, 0.03, 0.34, "metalFlat", STEEL);
                    }
                }
                if (end) { Put(-0.008, 2.03, wide / 4, 0.006, 0.07, 0.62, "flat", ink); Put(-0.008, 1.9, wide / 4 - 0.08, 0.006, 0.05, 0.44, "flat", ink); foreach (double ly in new[] { 1.42, 1.34, 1.26, 1.18 }) Put(-0.008, ly, wide / 4 - 0.1, 0.006, 0.03, 0.36, "flat", ink); }
            }

            if (o.Open)
            {
                foreach (int k in new[] { -1, 1 }) Part(0, H / 2, k * (W / 2 - 0.04), L, H, 0.08, "container");
                Part(0, H - 0.04, 0, L, 0.08, W, "container");
                Part(0, 0.05, 0, L, 0.1, W - 0.1, "wood", t: 0xffffff);
                Tube(x, y + H - 0.08, z, !ax, 0xffe2b8, 9, 1.2);
            }
            else
            {
                bool cold = kind == ContainerKind.Reefer; Part(0, H / 2, 0, L - 0.1, H - 0.1, W - 0.1, cold ? "sheet" : "container");
                Doors(true, front, L / 2, 0, W - e * 2);
                int side = v / 5 % 2 == 0 ? 1 : -1;
                if (kind == ContainerKind.SideDoor) { double half = (L - e * 2) / 2; foreach (int j in new[] { -1, 1 }) Doors(false, side, W / 2, j * half / 2, half - 0.02); }
                if (cold)
                {
                    // Máquina de frio na ponta oposta às portas: grade, dois ventiladores, painel e o vão do compressor.
                    double at = -front * (L / 2 - 0.03); int f = -front;
                    Fine(at, H / 2, 0, 0.05, H - 0.34, W - 0.34, "metalFlat", 0xb9bebc); Fine(at + f * 0.024, 0.55, -0.2, 0.02, 0.62, 1.5, "flat", HOLE); for (int i = 0; i < 6; i++) Fine(at + f * 0.036, 0.3 + i * 0.1, -0.2, 0.012, 0.03, 1.5, "metalFlat", 0x7b807e);
                    foreach (int j in new[] { -1, 1 })
                    {
                        var turn = new SolidOpts { Collider = none, CastShadow = false, Rx = ax ? Math.PI / 2 : 0, Rz = ax ? 0 : Math.PI / 2 }; Vec3 At(double off) => ax ? V(x + j * 0.52, y + 1.85, z + at + f * off) : V(x + at + f * off, y + 1.85, z + j * 0.52);
                        Cyl(At(0.022), 0.78, 0.02, "metalFlat", new SolidOpts { Tint = 0x8f9492 }.With(turn)); Cyl(At(0.03), 0.68, 0.02, "flat", new SolidOpts { Tint = HOLE }.With(turn)); Cyl(At(0.038), 0.16, 0.02, "metalFlat", new SolidOpts { Tint = 0x9da19f }.With(turn));
                        foreach (double g in new[] { -0.2, 0, 0.2 }) { Fine(at + f * 0.046, 1.85 + g, j * 0.52, 0.008, 0.012, g == 0 ? 0.7 : 0.56, "metalFlat", STEEL); Fine(at + f * 0.046, 1.85, j * 0.52 + g, 0.008, g == 0 ? 0.7 : 0.56, 0.012, "metalFlat", STEEL); }
                    }
                    Fine(at + f * 0.03, 1.15, 0.72, 0.03, 0.42, 0.42, "metalFlat", 0xd8dbd6); Fine(at + f * 0.047, 1.24, 0.72, 0.006, 0.12, 0.22, "flat", 0x1c2a22); Fine(at + f * 0.03, 1.15, -0.3, 0.012, 0.1, 1.1, "flat", 0xc9a227);
                }
                if (kind == ContainerKind.OpenTop)
                {
                    // Teto de lona: arcos por baixo, aba caindo pelos lados e presilhas.
                    int cloth = new[] { 0x3f5a48, 0x35506b, 0x7a7566 }[v / 7 % 3]; Fine(0, H - 0.03, 0, L - 0.2, 0.03, W - 0.2, "canvas", cloth); for (int i = -3; i <= 3; i++) Fine(i * (L - 0.5) / 6, H - 0.012, 0, 0.07, 0.024, W - 0.22, "canvas", cloth);
                    foreach (int k in new[] { -1, 1 }) { Fine(0, H - 0.17, k * (W / 2 + 0.004), L - 0.36, 0.34, 0.014, "canvas", cloth); for (int i = -4; i <= 4; i++) Fine(i * (L - 0.7) / 8, H - 0.36, k * (W / 2 + 0.002), 0.025, 0.14, 0.018, "flat", 0xb9b19a); }
                }
                else for (int i = -4; i <= 4; i++) Fine(i * (L - 0.6) / 8, H - 0.043, 0, 0.12, 0.018, W - 0.3, "rustSteel");
                foreach (int k in new[] { -1, 1 })
                {
                    double w = k * (W / 2 - 0.045); int m = ax ? -k : k; if (kind == ContainerKind.SideDoor && k == side) continue;
                    if (kind != ContainerKind.OpenTop) { Part(m * -1.9, H - 0.42, w, 0.95, 0.12, 0.012, "flat", none, cold ? 0x2b3a46 : 0xdcdad0); Part(m * -2.05, H - 0.6, w, 0.6, 0.07, 0.012, "flat", none, cold ? 0x2b3a46 : 0xdcdad0); }
                    foreach (int j in new[] { -1, 1 }) { Fine(j * (L / 2 - 0.42), H - 0.36, k * (W / 2 - 0.035), 0.24, 0.13, 0.03, "metalFlat", 0x6d716f); Fine(j * (L / 2 - 0.42), H - 0.375, k * (W / 2 - 0.018), 0.2, 0.03, 0.006, "flat", HOLE); }
                    if (kind == ContainerKind.Patched) for (int i = 0; i < 3; i++) { int q = v + i * 5 + k * 3; double px = (i - 1) * 1.75 + (q % 5 - 2) * 0.12, py = 0.6 + q % 4 * 0.36, pw = 0.5 + q % 3 * 0.22, ph = 0.4 + q % 2 * 0.25; Fine(px, py, k * (W / 2 - 0.044), pw, ph, 0.014, "rustSteel", new[] { 0x7d7a72, 0x6b4a3a, 0x59666a }[q % 3]); }
                    else if (v % 3 == 0 && kind != ContainerKind.Reefer)
                    {
                        // Letreiro em estêncil: hastes e travessas formam as letras H L T.
                        void S(double lx, double ly, double sx, double sy) => Part(m * (0.6 + lx), H * 0.56 + ly, w, sx, sy, 0.012, "flat", none, ink);
                        S(-0.85, 0, 0.13, 0.7); S(-0.47, 0, 0.13, 0.7); S(-0.66, 0, 0.26, 0.13); S(-0.13, 0, 0.13, 0.7); S(0.08, -0.285, 0.3, 0.13); S(0.62, 0.09, 0.13, 0.26); S(0.62, -0.22, 0.13, 0.26); S(0.62, 0.285, 0.36, 0.13);
                    }
                    else if (v % 3 == 1) Part(0, H * 0.3, w, L - 0.5, 0.16, 0.012, "flat", none, cold ? 0x2f5f86 : ink);
                }
            }
            foreach (int kx in new[] { -1, 1 })
            {
                foreach (int kz in new[] { -1, 1 })
                {
                    Part(kx * (L - e) / 2, H / 2, kz * (W - e) / 2, e, H, e, "rustSteel", none);
                    // Cantoneira fundida, com o furo de amarração nas duas faces.
                    foreach (double ky in new[] { 0.06, H - 0.06 }) { Part(kx * (L / 2 - 0.082), ky, kz * (W / 2 - 0.075), 0.18, 0.126, 0.166, "rustSteel", none, 0x6f716e); Fine(kx * (L / 2 - 0.085), ky, kz * (W / 2 + 0.006), 0.08, 0.052, 0.006, "flat", HOLE); Fine(kx * (L / 2 + 0.006), ky, kz * (W / 2 - 0.075), 0.006, 0.052, 0.08, "flat", HOLE); }
                }
                foreach (double ky in new[] { e / 2, H - e / 2 }) if (!(o.Open && ky < 1)) Part(kx * (L - e) / 2, ky, 0, e, e, W - e * 2, "rustSteel", none);
            }
            foreach (int kz in new[] { -1, 1 })
            {
                foreach (double ky in new[] { e / 2, H - e / 2 }) Part(0, ky, kz * (W - e) / 2, L - e * 2, e, e, "rustSteel", none);
                foreach (int j in new[] { -1, 1 }) Fine(j * 0.95, 0.07, kz * (W / 2 + 0.001), 0.34, 0.09, 0.006, "flat", HOLE); // bolsa da empilhadeira
            }
            return this;
        }

        /// <summary>Cano horizontal ou vertical.</summary>
        public LevelBuilder Pipe(Vec3 p0, Vec3 p1, double d, int tint = 0x7c807c, string mat = "paintedSteel")
        {
            double dx = p1.X - p0.X, dy = p1.Y - p0.Y, dz = p1.Z - p0.Z, len = JsMath.Hypot(dx, dy, dz);
            double rz = Math.Abs(dx) > Math.Max(Math.Abs(dy), Math.Abs(dz)) ? Math.PI / 2 : 0, rx = Math.Abs(dz) > Math.Max(Math.Abs(dy), Math.Abs(dx)) ? Math.PI / 2 : 0;
            return Cyl((p0 + p1) * 0.5f, d, len, mat, new SolidOpts { Collider = SolidCollider.None, Tint = tint, Rx = rx, Rz = rz });
        }

        public LevelBuilder Prop(string id, double x, double y, double z, double ryDeg = 0, double scale = 1)
        {
            if (id == "covered_car" || id == "truck_cab" || id == "trailer" || id == "trailer_short") Fixtures.Vehicles.Add(new VehicleDef { Prop = Props.Count });
            Props.Add(new PropInstance { Id = id, P = V(x, y, z), Ry = (float)(ryDeg * Math.PI / 180), Scale = (float)scale });
            return this;
        }

        public LevelBuilder Light(Vec3 p, int color, double intensity, LightOpts o = null)
        {
            o ??= new LightOpts();
            Lights.Add(new LevelLight { Spot = o.Spot ?? false, P = p, Dir = o.Dir ?? V(0, -1, 0), Color = color, Intensity = (float)intensity, Range = (float)(o.Range ?? 14), Angle = (float)(o.Angle ?? 50), Realtime = o.Realtime ?? false, Flicker = o.Flicker ?? false });
            return this;
        }

        /// <summary>Luminária industrial pendente: objeto mais facho pré-calculado.</summary>
        public LevelBuilder HangingLamp(double x, double ceiling, double z, int color = 0xffd9a0, double intensity = 160, LightOpts o = null)
        {
            Prop("hanging_industrial_lamp", x, ceiling - 1.36, z);
            Light(V(x, ceiling - 0.95, z), color, intensity * 0.06); // luz que escapa para o teto
            return Light(V(x, ceiling - 1.45, z), color, intensity, new LightOpts { Spot = true, Angle = o?.Angle ?? 68, Range = o?.Range ?? 18, Realtime = o?.Realtime, Flicker = o?.Flicker, Dir = o?.Dir });
        }

        /// <summary>Calha fluorescente no teto.</summary>
        public LevelBuilder Tube(double x, double y, double z, bool alongX, int color = 0xdcecff, double intensity = 26, double len = 1.8, LightOpts o = null)
        {
            Deco(V(x, y - 0.04, z), alongX ? V(len + 0.1, 0.08, 0.26) : V(0.26, 0.08, len + 0.1), "flat", new SolidOpts { Tint = 0xb9bdbd, Unlit = true });
            string mat = color == 0xff3420 ? "glowRed" : "glowWhite";
            foreach (double k in new[] { -0.06, 0.06 }) Deco(V(x + (alongX ? 0 : k), y - 0.1, z + (alongX ? k : 0)), alongX ? V(len, 0.04, 0.04) : V(0.04, 0.04, len), mat, new SolidOpts { Unlit = true, CastShadow = false, Tint = color == 0xff3420 ? 0xffffff : color });
            return Light(V(x, y - 0.22, z), color, intensity, o);
        }

        public LevelBuilder Shaft(Vec3 p, Vec3 dir, double length, double w0, double w1, int color = 0xffe2b0, double opacity = 0.1)
        {
            Shafts.Add(new LightShaft { P = p, Dir = dir, Length = (float)length, W0 = (float)w0, W1 = (float)w1, Color = color, Opacity = (float)opacity });
            return this;
        }

        public LevelBuilder Pickup(PickupKind kind, double x, double y, double z) { Pickups.Add(new PickupDef { Kind = kind, P = V(x, y, z) }); return this; }

        /// <summary>Entrega as listas montadas à definição da fase.</summary>
        public LevelDef Build(LevelDef def)
        {
            def.Solids = Solids; def.Props = Props; def.Models = Models; def.Lights = Lights; def.Shafts = Shafts; def.Pickups = Pickups; def.Fixtures = Fixtures;
            return def;
        }
    }
}
