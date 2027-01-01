using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Noise;
using static Deadlock.Core.Kit;
using static Deadlock.Core.Details;
using static Deadlock.Core.Clutter;
using static Deadlock.Core.ArenaKit;
using static Deadlock.Core.Polar;

namespace Deadlock.Core
{
    /// <summary>
    /// Base na neve: estação polar de manhã, 61 x 63 m. No meio, o pavilhão com refeitório, enfermaria e sala de operações ligados por corredores;
    /// a oeste, o alojamento e o hangar do trator (A); a leste, os geradores, a estufa e o pátio de combustível (B).
    /// Ataque ao sul, no heliponto; defesa ao norte. Planta em docs/unity/fases/snowbase.svg.
    /// </summary>
    public static class ArenaSnowBase
    {
        /// <summary>Piso de cima (dormitório, passarela, telhado dos geradores) e espessura da laje.</summary>
        private const double U = 3.4, L = 0.25;
        private const int WHITE = 0xe2e6e4, SAND = 0xd8cdb4, MINT = 0xb4c8bc, SKY = 0xb8c8d0;
        private static readonly Vec3 Sun = V(-0.6, -0.5, -0.4);

        public static readonly ArenaPlan Plan = new ArenaPlan
        {
            Id = "snowbase",
            Arena = new Arena(
                new BySite<Area>(new Area(-23, -7.5f, -14, 1.5f), new Area(14, -7, 23, 2)),
                new BySide<Area>(new Area(-6, 25.5f, 6, 31), new Area(-6, -31, 6, -25.5f))),
            Lanes = new[]
            {
                new Lane("Alojamento e hangar", V(-9.2, 0, 26), V(-14, 0, 22), V(-14.6, 0, 15.5), V(-14.6, 0, 6.5), V(-18.5, 0, -2.5), V(-14.4, 0, -10.5), V(-14.6, 0, -15.5), V(-14, 0, -21), V(-9.2, 0, -26)),
                new Lane("Pavilhão central", V(-4.6, 0, 23), V(3.4, 0, 18.5), V(4.6, 0, 12), V(0.4, 0, 9.4), V(0.1, 0, 5.4), V(0, 0, 1.3), V(0, 0, -6), V(0, 0, -14.5), V(-1.4, 0, -21.3), V(4.6, 0, -23)),
                new Lane("Geradores e pátio de combustível", V(9.2, 0, 26), V(16.9, 0, 25), V(16.2, 0, 21.6), V(14.5, 0, 15.5), V(14.4, 0, 9), V(14.4, 0, 3.4), V(14.6, 0, -5.6), V(20.8, 0, -10.3), V(20.8, 0, -15.5), V(14.5, 0, -21), V(9.2, 0, -26)),
            },
            // Tirados de ArenaSurvey.Scatter (ARENA_SPOTS=snowbase).
            Solo = new[]
            {
                V(-3.25, 0, -4.75), V(26.25, 0.1, 27.75), V(-26.75, 0, 28.75), V(26.75, 0, -29.75), V(-28.75, 0, -29.25), V(0.25, 0, 22.25), V(-22.75, 3.4, 7.25), V(28.75, 0, -0.25),
                V(-3.75, 0, -30.25), V(13.25, 0, -15.25), V(13.25, 0, 11.25), V(-22.25, 0, -7.75), V(-13.25, 0, 11.75), V(-13.75, 0, -21.25), V(-29.25, 0, 6.25), V(10.75, 0, -29.75),
                V(24.25, 0, 15.25), V(-14.25, 0, 26.25), V(9.25, 0, -3.75), V(10.75, 0, 30.25), V(1.75, 0, -20.25), V(26.25, 0, -15.25), V(20.75, 0, 5.75), V(-12.25, 0, -10.75),
                V(3.25, 0, 5.25), V(-26.25, 0, -16.25), V(19.25, 0, -4.75), V(-21.75, 0, 18.25), V(-18.25, 0, -29.75), V(-20.25, 0, 3.25), V(24.75, 3.38, 7.25), V(12.25, 3.38, 7.25),
            },
            Callouts = new[]
            {
                new Callout("Heliponto", "Helipad", 0, 0, 28), new Callout("Portão norte", "North gate", 0, 0, -28), new Callout("Hangar", "Hangar", -17.5, 0, -2), new Callout("Pátio de combustível", "Fuel yard", 18.5, 0, -4.8),
                new Callout("Passarela", "Catwalk", -18, U, 4.6), new Callout("Oficina", "Workshop", -22, 0, 10), new Callout("Alojamento", "Bunkhouse", -13.5, 0, 9), new Callout("Dormitório", "Dorm", -21, U, 10),
                new Callout("Gelo", "Ice lab", -18, 0, -11.7), new Callout("Refeitório", "Mess hall", 0, 0, 9), new Callout("Corredor", "Corridor", 0, 0, 1.3), new Callout("Enfermaria", "Infirmary", -4, 0, -7), new Callout("Operações", "Operations", 3.2, 0, -6),
                new Callout("Geradores", "Generators", 22, 0, 9), new Callout("Baterias", "Batteries", 14.6, 0, 9), new Callout("Telhado", "Rooftop", 18, U, 9), new Callout("Estufa", "Greenhouse", 18.5, 0, -13),
                new Callout("Depósito", "Stores", 3, 0, 21), new Callout("Vestiário", "Locker room", -14, 0, 21), new Callout("Garagem", "Garage", 14.5, 0, 21), new Callout("Arsenal", "Armory", -3, 0, -21), new Callout("Gabinete", "Office", -14, 0, -21), new Callout("Rádio", "Radio room", 14.5, 0, -21),
                new Callout("Trincheira oeste", "West trench", -28.3, 0, 0), new Callout("Trincheira leste", "East trench", 28.6, 0, -8), new Callout("Pinhal", "Pines", -24, 0, 27), new Callout("Sucata", "Scrapyard", 24, 0, 27),
            },
        };

        public static LevelDef SnowBase()
        {
            Reseed(8317);
            var b = new LevelBuilder();
            Ground(b); Borders(b);
            Hangar(b); Bunkhouse(b); IceLab(b);
            MessHall(b); Infirmary(b); Operations(b); PavilionRoof(b);
            Yard(b); PowerHouse(b); Greenhouse(b);
            Stores(b); LockerRoom(b); Garage(b); Armory(b); Office(b); RadioRoom(b);
            Bases(b); Streets(b); Trenches(b); Overhead(b); Items(b);
            return b.Build(new LevelDef
            {
                Index = 8, Id = "snowbase", Name = "Base na Neve", Place = "Estação polar · 9h40",
                Briefing = "Estação de pesquisa isolada pelo gelo. Módulos aquecidos ligados por corredores curtos, um hangar com passarela e um pátio cheio de combustível: do lado de fora a neve entrega cada passo.",
                BoundsMin = V(-37, -1, -38), BoundsMax = V(37, 13, 38),
                Env = new LevelEnv
                {
                    Hdri = "kloofendal_overcast_puresky", Sky = "kloppenheim_07_puresky", SkyIntensity = 1, EnvIntensity = 2.2f, HasSun = true, SunDir = Sun, SunColor = 0xffdcb4, SunIntensity = 6,
                    FogColor = 0xb4c2d2, FogNear = 45, FogFar = 240, Background = 0xb0bed0, Exposure = 1.1f, Fill = 0.5f, Shade = 1.7f, Indoor = 0.3f, Particles = "snow", Reverb = 0.7f, Ambience = "port",
                },
                StartP = V(0, 0, 28), StartYaw = 0,
            });
        }

        /// <summary>O que se vê além do muro: planalto gelado, pinheiros ralos, dois acampamentos e a serra.</summary>
        public static Yard Around()
        {
            var y = new Yard(8318, 0xb8bfc8, -0.06, 0.4, 230, new Hills { Tint = 0xc4ccd8, H = 82 }, new[] { new Rect { X0 = -37, Z0 = -38, X1 = 37, Z1 = 38 } }) { Soil = "snow", Slope = "snow", Gain = 0.9 };
            void Fir(double x, double z, double h)
            {
                y.Clusters.Add(new Cluster { Kind = "fir", X = x, Z = z, H = h, At = y.Pieces.Count, Count = 9, Tint = 0x2c4434 }); y.Add("cyl", "plain", x, 0, z, 0.4, h * 0.3, 0.4, 0x4a3a2c);
                for (int i = 0; i < 4; i++) { double w = h * (0.42 - i * 0.08), at = h * (0.2 + i * 0.19); y.Add("box", "leaf", x, at, z, w, h * 0.16, w, 0x2c4434, x + i); y.Add("box", "plain", x, at + h * 0.16, z, w * 0.7, h * 0.025, w * 0.7, 0xd8dee8, x + i); }
            }
            for (int i = 0; i < 420; i++) { double x = y.Rnd(-220, 220), z = y.Rnd(-220, 220); if (y.Free(x, z, 9)) Fir(x, z, y.Rnd(6, 12)); }
            foreach (var (x, z, w, d, h) in new[] { (-62.0, 20.0, 12.0, 8.0, 4.0), (64, -26, 14, 9, 5), (58, 40, 9, 9, 4), (-54, -48, 10, 7, 4), (12, 74, 16, 8, 5), (-18, -78, 12, 8, 4) })
            { y.Shed(new Rect { X0 = x - w / 2, Z0 = z - d / 2, X1 = x + w / 2, Z1 = z + d / 2 }, h, 0xb4654a); y.Add("box", "plain", x, h + 0.5, z, w * 0.9, 0.3, d * 0.9, 0xdde3ec); }
            y.Tank(-70, 52, 14); y.Tank(78, 8, 12); y.Paint.Add(new Paint { X0 = -3, Z0 = 38, X1 = 3, Z1 = 300, Color = 0x8a9098 }); y.Paint.Add(new Paint { X0 = -3, Z0 = -300, X1 = 3, Z1 = -38, Color = 0x8a9098 });
            return y;
        }

        // ------------------------------------------------------------ chão e divisas

        private static void Ground(LevelBuilder b)
        {
            b.Floor(-36.5, -37.5, 36.5, 37.5, "snow");
            // Caminhos batidos pelas esteiras.
            void Path(double x0, double z0, double x1, double z1, double y = 0.012) => b.Deco(V((x0 + x1) / 2, y - 0.01, (z0 + z1) / 2), V(x1 - x0, 0.02, z1 - z0), "snow", new SolidOpts { Tint = 0xdde6f0, CastShadow = false });
            Path(-29.5, 14.6, 29.5, 17); Path(-29.5, -17, 29.5, -14.6); Path(-10.2, -14.6, -7.8, 14.6); Path(7.8, -14.6, 10.2, 14.6); Path(-29.4, -30, -27, 14.6); Path(-29.4, 17, -27, 30); Path(27.2, -30, 29.6, -17); Path(27.2, 17, 29.6, 30);
            Path(-27, 25.2, 27, 27.4); Path(-27, -27.4, 27, -25.2); b.Deco(V(18.2, 0.003, -2.3), V(5.6, 0.03, 4.6), "concreteWorn", new SolidOpts { CastShadow = false });
            // Marcas de esteira.
            foreach (double z in new[] { 15.3, 16.3, -15.3, -16.3 }) for (double x = -29; x < 29; x += 0.34) b.Deco(V(x, 0.014, z), V(0.12, 0.02, 0.44), "snowPacked", new SolidOpts { CastShadow = false });
            SiteFloor(b, 'A', Plan.Arena.Sites.A, 0.04); SiteFloor(b, 'B', Plan.Arena.Sites.B, 0.03);
        }

        private static void Borders(LevelBuilder b)
        {
            foreach (int k in new[] { -1, 1 })
            {
                Border(b, k * 30.7, -31.7, k * 30.7, 31.7, 5, "corrugatedTint", 0x9fb6c6); Border(b, -30.7, k * 31.7, 30.7, k * 31.7, 5, "corrugatedTint", 0x9fb6c6);
                b.Deco(V(k * 30.7, 5.24, 0), V(0.74, 0.26, 63.6), "snow"); b.Deco(V(0, 5.24, k * 31.7), V(61.6, 0.26, 0.74), "snow");
                for (double o = -29.2; o < 30; o += 3.9) { double r = Math.Abs(Math.Sin(o * 7.3 + k)); Drift(b, k * 30.5, o, 5.2, k > 0 ? 'w' : 'e', 0.7 + r * 0.8, 0.95 + r * 0.35); Drift(b, o, k * 31.5, 5.2, k > 0 ? 'n' : 's', 0.75 + r * 0.7, 1.0 + r * 0.3); }
                // Arame no alto e placas de aviso.
                foreach (double h in new[] { 5.35, 5.6, 5.85 }) { b.Deco(V(k * 30.7, h, 0), V(0.02, 0.02, 63), "metalFlat", Tint(0x6a7072)); b.Deco(V(0, h, k * 31.7), V(61, 0.02, 0.02), "metalFlat", Tint(0x6a7072)); }
                for (double o = -30; o <= 30; o += 5) { b.Deco(V(k * 30.7, 5.6, o), V(0.05, 0.8, 0.05), "metalFlat", Tint(0x4a5254)); b.Deco(V(o, 5.6, k * 31.7), V(0.05, 0.8, 0.05), "metalFlat", Tint(0x4a5254)); }
                for (double o = -33; o <= 34; o += 5.2) { Pine(b, k * 34.4, o + k, 0.8); Pine(b, o - k, k * 35.2, 1); }
                Mast(b, k * 29.6, -30.6, 7.5, 0xffd9a8, 260); Mast(b, k * 29.6, 30.6, 7.5, 0xffd9a8, 260);
            }
        }
        private static void Pine(LevelBuilder b, double x, double z, double s) => b.Prop("pine_snow", x, 0, z, Math.Abs(x * 37 + z * 17) % 360, s * (0.85 + Math.Abs(Math.Sin(x * 3 + z)) * 0.3));

        // ------------------------------------------------------------ oeste: ponto A

        /// <summary>Hangar do trator: treliças, claraboia, passarela em L e escada.</summary>
        private static void Hangar(LevelBuilder b)
        {
            const double x0 = -26, x1 = -11, z0 = -9.5, z1 = 5.5, H = 6.6; const string M = "corrugatedTint"; const int C = 0xb8694c;
            var south = new[] { Pass(-14.6, 2.2) }; var north = new[] { Pass(-22.6, 1.8, 2.5), Pass(-14.3, 2.2) }; var west = new[] { Leaf(3, 1.6) }; var east = new[] { Pass(1.4, 3.2, 3.2), Pass(-6.6, 2.2, 2.7) };
            Stretch(b, x0 - 0.15, z1, x1 + 0.15, z1, 0, U - L, M, C, 0.3, south); Stretch(b, x0 - 0.15, z1, x1 + 0.15, z1, U - L, H - U + L, M, C, 0.3, new Gap { A = -21, B = -19.5, Y0 = L, Y1 = L + 2.4, Bare = true });
            Stretch(b, x0 - 0.15, z0, x1 + 0.15, z0, 0, H, M, C, 0.3, north); Stretch(b, x0, z0 + 0.15, x0, z1 - 0.15, 0, H, M, C, 0.3, west); double[] high = { -7.6, -4.2, -0.8, 2.6 };
            Stretch(b, x1, z0 + 0.15, x1, z1 - 0.15, 0, 4.3, M, C, 0.3, east); Stretch(b, x1, z0 + 0.15, x1, z1 - 0.15, 4.3, H - 4.3, M, C, 0.3, Array.ConvertAll(high, c => new Gap { A = c - 1.2, B = c + 1.2, Y0 = 0.2, Y1 = 1.7, Bare = true }));
            foreach (double c in high)
            {
                b.Box(V(x1, 5.25, c), V(0.02, 1.46, 2.36), "glass"); foreach (double h in new[] { 4.5, 5.25, 6.0 }) b.Deco(V(x1, h, c), V(0.12, 0.07, 2.4), "metalFlat", Tint(0x4a5254)); foreach (double o in new[] { -1.17, 0, 1.17 }) b.Deco(V(x1, 5.25, c + o), V(0.12, 1.5, 0.07), "metalFlat", Tint(0x4a5254));
                b.Deco(V(x1 + 0.22, 4.52, c), V(0.2, 0.08, 2.5), "snow"); b.Shaft(V(x1 - 0.2, 5.25, c), Sun, 8, 1.4, 1.9, 0xffe2bc, 0.11);
            }
            // Base de concreto, colunas, treliças e telhado com claraboia.
            foreach (var (g, x) in new[] { (west, x0), (east, x1) }) Stretch(b, x, z0 + 0.15, x, z1 - 0.15, 0, 0.9, "concrete", 0xc8c8c2, 0.42, Array.ConvertAll(g, q => new Gap { A = q.A, B = q.B, Bare = true })); Stretch(b, x0, z0, x1, z0, 0, 0.9, "concrete", 0xc8c8c2, 0.42, Array.ConvertAll(north, q => new Gap { A = q.A, B = q.B, Bare = true }));
            b.Deco(V(-18.5, 0.014, -2), V(14.7, 0.028, 14.7), "concreteWorn", new SolidOpts { CastShadow = false }); ArenaFinish.Joints(b, x0 + 0.2, z0 + 0.2, x1 - 0.2, z1 - 0.2, 0.028, 3.6);
            foreach (double z in new[] { -8.2, -5.9, -2.5, 0.9 }) { Truss(b, x0 + 0.15, x1 - 0.15, 5.55, z, 0x6a7478); foreach (double x in new[] { x0 + 0.32, x1 - 0.32 }) HColumn(b, x, z, 5.5, 0x6a7478, 0.26); }
            Lid(b, x0 - 0.4, z0 - 0.4, x1 + 0.4, z1 + 0.4, H, new[] { -20.4, -8.4, -17.4, 4.4 }); foreach (double z in new[] { -6.8, -2.4, 2 }) b.Shaft(V(-18, H + 0.7, z), Sun, 9, 1.7, 2.3, 0xffe2bc, 0.12);
            foreach (double z in new[] { -5.9, 0.9 }) foreach (double x in new[] { -22.4, -14.4 }) b.HangingLamp(x, 5.6, z, 0xffdcae, 120);
            foreach (double z in new[] { 1.4, -6.6 }) { double w = z > 0 ? 3.2 : 2.2, h = z > 0 ? 3.2 : 2.7; ArenaFinish.Frame(b, x1, z, w, h, false); } b.Deco(V(-10.72, 3.45, 3.2), V(0.1, 0.12, 7), "metalFlat", Tint(0x3a4042)); b.Block(-10.8, 0.08, 3.15, -10.66, 3.35, 5.4, "sheet", Tint(ORANGE));
            // Passarela em L.
            b.Block(-25.85, U - 0.12, -1, -24.1, U, 5.35, "grate", Tint(0xffffff)); b.Block(-24.1, U - 0.12, 3.9, -11.15, U, 5.35, "grate", Tint(0xffffff)); b.Stairs(-24.97, -7.4, "+z", 1.5, 0, U, 6.4, "grate", new StairOpts { Rail = true });
            b.Rail(-24.1, -0.9, -24.1, 3.9, U, YELLOW); b.Rail(-24.1, 3.9, -11.2, 3.9, U, YELLOW); foreach (var (x, z) in new[] { (-24.15, -0.9), (-24.15, 3.95), (-19.8, 3.95), (-12.6, 3.95) }) { b.Block(x - 0.07, 0, z - 0.07, x + 0.07, U - 0.12, z + 0.07, "paintedSteel", Tint(YELLOW)); }
            for (double x = -23; x < -11.5; x += 1.6) b.Deco(V(x, U - 0.2, 4.62), V(0.1, 0.16, 1.4), "paintedSteel", Tint(0x59626a)); for (double z = -0.6; z < 5; z += 1.4) b.Deco(V(-24.97, U - 0.2, z), V(1.7, 0.16, 0.1), "paintedSteel", Tint(0x59626a));
            b.Prop("wooden_crate_01", -22.6, U, 5.0, 4).Prop("cardboard_box_01", -13, U, 5.0, 30).Prop("plastic_crate_02", -15.8, U, 5.05, 0);
            // Trator em manutenção e a oficina em volta.
            Snowcat(b, -21.3, -1.6, true); Crates(b, -16.6, -5.1, true); Crates(b, -17.6, -7.4, false); Sled(b, -16.8, 0.2, true, NAVY); Workbench(b, -18.6, 0, -8.85, "s"); WeldCart(b, -11.5, 0, -8.6, "w"); Lockers(b, -25.6, 0, -8.7, "e", 1, 0x4a6a78);
            b.Prop("metal_tool_chest", -20.6, 0, -8.7, 0).Prop("barrel_01", -12.0, 0, -4.2, 10).Prop("barrel_03", -12.0, 0, -3.4, 40).Prop("hand_truck", -12.2, 0, -1.4, 80).Prop("portable_generator", -18.6, 0, 1.6, 20).Prop("old_tyre", -23.4, 0, -7.0, 0).Prop("plastic_crate_02", -16.4, 0, -4.2, 15).Prop("cardboard_box_01", -14.0, 0, -5.4, 40).Prop("wooden_crate_01", -18.8, 0, 3.0, 8).Prop("cardboard_box_01", -13.4, 0, 4.4, 12);
            foreach (double z in new[] { -5.4, 2.2 }) b.Deco(V(-21.3, 0.034, z), V(2.8, 0.012, 0.12), "flat", new SolidOpts { Tint = YELLOW, CastShadow = false }); b.Deco(V(-21.0, 0.036, -0.6), V(1.4, 0.006, 0.9), "flat", new SolidOpts { Tint = 0x2a2826, CastShadow = false });
            SiteSign(b, 'A', -18.3, 4.2, -9.33, "s", 1.5); SiteSign(b, 'A', -10.84, 4.0, -2.6, "e", 1.2); Pipes(b, -25.76, -9.2, -25.76, 5.2, 2.75); ArenaFinish.Duct(b, -12.2, 5.0, -9, 5.2, 5.6); b.Prop("security_camera_01", -11.3, 3.8, 4.9, -90); Chart(b, -16.2, 1.7, -9.26, "s", 1.0, 0.7);
            Drifts(b, x1 + 0.16, 'e', (-5.3, -0.4)); Drifts(b, x0 - 0.16, 'w', (-9.4, 2.0), (4.0, 5.4)); WallLamp(b, x1 + 0.16, 3.4, -4.6, "e", 34);
        }
        /// <summary>Neve ao pé de trechos de parede ao longo de Z.</summary>
        private static void Drifts(LevelBuilder b, double x, char face, params (double a, double c)[] runs)
        {
            foreach (var (a, c) in runs) { int n = (int)Math.Max(1, JsMath.Round((c - a) / 2.4)); double s = (c - a) / n; for (int i = 0; i < n; i++) { double z = a + (i + 0.5) * s, r = Math.Abs(Math.Sin(z * 5.1 + x)); Drift(b, x, z, s + 0.1, face, 0.26 + r * 0.34, 0.6 + r * 0.45); } }
        }

        /// <summary>Alojamento: oficina de esquis e saguão embaixo, dormitório em cima com saída para a passarela.</summary>
        private static void Bunkhouse(LevelBuilder b)
        {
            const double x0 = -26, x1 = -11, z0 = 5.5, z1 = 14, h = U - L; const string M = "sheet"; const int C = 0x7a94a4;
            Module(b, x0, z0, x1, z1, h, C, "woodSiding", 0xd0b48c, "woodFloor", 0xffffff, null, new[] { Leaf(-22.6), Leaf(-14.4), Pane(-24.8, 1.2), Pane(-19.6, 1.8), Pane(-12.4, 1.2) }, new[] { Pane(8.6), Pane(11.8, 1.4) }, new[] { Leaf(11.2), Pane(7.8) }, "swe", null, true);
            b.Wall(-18.5, z0 + 0.15, -18.5, z1 - 0.15, 0, h, "plasterClean", new SolidOpts { T = 0.16, Tint = SAND, Gaps = new[] { Hole(0.55, 2.15, 2.5) } });
            Slab(b, x0 - 0.15, z0 + 0.15, x1 + 0.15, z1 + 0.15, U, "woodFloor", -18.4, 7.0, -16.95, 12.4, L); b.Stairs(-17.67, 12.6, "-z", 1.4, 0, U, 5.6, "wood"); b.Rail(-16.93, 7, -16.93, 12.4, U, 0x59626a); b.Rail(-18.4, 12.42, -16.95, 12.42, U, 0x59626a);
            // Embaixo, a oeste: oficina de esquis e secagem.
            Workbench(b, -25.35, 0, 9.4, "e"); Coats(b, -21, 13.72, "n", 4); Coats(b, -25.72, 12.6, "e", 4); Bazaar.Table(b, -21.4, 9.4, 2.2, 0.9, 0.86); foreach (int i in new[] { 0, 1, 2, 3, 4 }) b.Deco(V(-19.0 - i * 0.22, 0.98, 5.86), V(0.1, 1.9, 0.03), "wood", new SolidOpts { Tint = i % 2 == 0 ? ORANGE : NAVY, Rx = 0.08 });
            foreach (double o in new[] { -0.14, 0.14 }) b.Deco(V(-21.3, 0.92, 9.4 + o), V(1.8, 0.03, 0.1), "wood", Tint(ORANGE)); b.Prop("wooden_crate_01", -23.6, 0, 6.2, 5).Prop("cardboard_box_01", -23.4, 0.35, 6.2, 30).Prop("bucket_wood", -19.0, 0, 9.3, 0).Prop("barrel_stove", -19.3, 0, 12.9, 0).Prop("cafe_chair", -21.4, 0, 10.5, 180).Prop("plastic_crate_02", -24.8, 0, 6.2, 0);
            b.Cyl(V(-19.3, 2.0, 12.9), 0.15, 2.3, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = DARK }); b.Deco(V(-19.3, 0.5, 12.58), V(0.2, 0.14, 0.03), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false }); b.Light(V(-19.5, 0.8, 12.2), 0xff8a3a, 14, new LightOpts { Range = 5, Flicker = true });
            // A leste: saguão.
            Seats(b, -13.0, 0, 5.98, "s"); Coats(b, -11.24, 9.4, "w", 3); b.Prop("potted_plant_02", -11.8, 0, 13.3, 0).Prop("drawer_cabinet", -16.2, 0, 13.45, 180).Prop("cafe_table", -13.6, 0, 9.2, 0).Prop("cafe_chair", -13.6, 0, 8.2, 0).Prop("cafe_chair", -14.6, 0, 9.4, 80).Prop("cardboard_box_01", -15.8, 0, 12.2, 20); Radiator(b, -18.41, 13.2, "e"); Chart(b, -14.6, 1.75, 5.72, "s", 1.0, 0.8);
            foreach (var (x, z) in new[] { (-22.4, 8.4), (-22.4, 11.8), (-14, 7.6), (-14, 11.8) }) b.Tube(x, h - 0.16, z, true, 0xfff0dc, 22);
            // Dormitório.
            Stretch(b, x0 - 0.15, z1, x1 + 0.15, z1, U, 3, M, C, 0.3, Pane(-23.8), Slit(-20.4), Pane(-13.6, 1.8)); Stretch(b, x0, z0 + 0.15, x0, z1 - 0.15, U, 3, M, C, 0.3, Pane(8.2), Slit(11.4)); Stretch(b, x1, z0 + 0.15, x1, z1 - 0.15, U, 3, M, C, 0.3, Slit(8), Pane(11.4));
            Lid(b, x0 - 0.35, z0 + 0.16, x1 + 0.35, z1 + 0.35, U + 3); for (double x = -24.6; x < -11.5; x += 2.6) b.Deco(V(x, U + 2.9, 9.75), V(0.14, 0.2, 8.1), "wood", Tint(0xb89a74)); foreach (double x in new[] { x0, x1 }) b.Deco(V(x, U + 1.5, z1), V(0.42, 3, 0.42), "paintedSteel", Tint(0x59626a)); b.Deco(V(-18.5, U - 0.12, z1 + 0.16), V(15.4, 0.24, 0.08), "paintedSteel", Tint(ORANGE)); b.Deco(V(x1 + 0.16, U - 0.12, 9.75), V(0.08, 0.24, 8.3), "paintedSteel", Tint(ORANGE));
            b.Wall(-18.5, 8.3, -18.5, z1 - 0.15, U, 3, "woodSiding", new SolidOpts { T = 0.14, Tint = 0xd8c09c }); b.Deco(V(-18.5, U + 1.5, 8.26), V(0.22, 3, 0.12), "wood", Tint(OAK));
            int[] wool = { NAVY, 0x7a3a2c, 0x4a5a48 }; for (int i = 0; i < 2; i++) Bunk(b, -25.85, U, 7.0 + i * 5.6, "e", wool[i]); Bunk(b, -18.62, U, 10.0, "w", wool[2]); Bunk(b, -18.62, U, 12.6, "w", wool[0]); Bunk(b, -22.1, U, 13.84, "n", wool[1]);
            Bazaar.Rug(b, -22.2, 9.8, 2.6, 1.8, 0x7a3a2c, U); b.Prop("wooden_military_crate", -23.4, U, 6.0, 0).Prop("cardboard_box_01", -25.4, U, 9.6, 80).Prop("potted_plant_02", -25.4, U, 10.2, 20);
            Bazaar.Divan(b, -11.17, 9.9, "w", 2.4, 0x4a5a68, U); Bazaar.Table(b, -13, 9.9, 1.3, 0.7, 0.44, U); Bazaar.Rug(b, -13.2, 9.9, 2.6, 2.4, NAVY, U); Bazaar.Shelves(b, -14.8, U, 5.68, "s", 1.8, "cloth"); b.Prop("television_02", -15.6, U + 0.8, 13.4, 180).Prop("cafe_chair", -14.6, U, 12.0, 160); Bazaar.Table(b, -15.6, 13.45, 1.2, 0.6, 0.8, U); Radiator(b, -12.0, 13.83, "n", U); Chart(b, -11.17, U + 1.75, 6.6, "w", 0.9, 0.7);
            foreach (var (x, z) in new[] { (-22.2, 9.4), (-14, 8), (-14, 11.6) }) b.Tube(x, U + 2.8, z, true, 0xffe8cc, 22); b.Shaft(V(-13.6, U + 1.7, z1 - 0.2), Sun, 3.4, 1.1, 1.4, 0xffe2bc, 0.12); b.Shaft(V(-23.8, U + 1.7, z1 - 0.2), Sun, 3.4, 1.1, 1.4, 0xffe2bc, 0.12); b.Shaft(V(x1 - 0.2, U + 1.7, 8), Sun, 3.4, 1.0, 1.3, 0xffe2bc, 0.1);
            WallLamp(b, -14.4, 2.75, z1 + 0.16, "s"); WallLamp(b, -22.6, 2.75, z1 + 0.16, "s"); WallLamp(b, x1 + 0.16, 2.75, 11.2, "e");
        }

        /// <summary>Laboratório de gelo: testemunhos, bancada e câmara fria.</summary>
        private static void IceLab(LevelBuilder b)
        {
            const double h = 3.2; Module(b, -26, -14, -11, -9.5, h, PALE, "labWall", WHITE, "labFloor", 0xffffff, new[] { Leaf(-14.4), Pane(-23.6), Pane(-19) }, null, new[] { Pane(-11.8, 1.6) }, new[] { Leaf(-11.7) }, "nwe");
            IceRack(b, -25.8, -12.9, "e", 1.7); IceRack(b, -18.3, -9.7, "n", 3.2); LabBench(b, -18.9, -13.3, 3.4); LabBench(b, -23.6, -13.3, 2.8); CryoTank(b, -21, 0, -10.1, "n"); CryoTank(b, -20.35, 0, -10.1, "n"); Lockers(b, -11.98, 0, -13.5, "s", 2, 0xb4c0c4); Whiteboard(b, -24.6, 0, -9.7, "n");
            b.Prop("industrial_microscope", -19.9, 0.94, -13.3, 20).Prop("industrial_microscope", -23.8, 0.94, -13.3, -20).Prop("classic_laptop", -18.3, 0.94, -13.35, 0).Prop("medical_box", -22.6, 0.94, -13.2, 12).Prop("industrial_pastic_container", -16.8, 0, -13.4, 0).Prop("industrial_pastic_container", -21.4, 0, -13.4, 90).Prop("plastic_crate_02", -16.2, 0, -10.0, 10).Prop("cardboard_box_01", -11.7, 0, -10.3, 0);
            foreach (double o in new[] { 0.0, 0.18, 0.36 }) b.Cyl(V(-19.1 + o * 0.3, 1.0, -13.1 - o), 0.11, 0.8, "ice", new SolidOpts { Collider = SolidCollider.None, Rz = Math.PI / 2, Tint = 0xd8ecf4 });
            foreach (double x in new[] { -23.6, -18.6, -13.8 }) b.Tube(x, h - 0.18, -11.8, true, 0xdcecff, 24); Pipes(b, -21.2, -9.72, -15.4, -9.72, 2.85); WallLamp(b, -14.4, 2.75, -14.16, "n");
        }

        // ------------------------------------------------------------ pavilhão central

        private const double PH = 3.3;
        private static readonly Gap[] Mess = { Leaf(-4.6, 1.7), Leaf(4.6, 1.7), Pane(0, 2.6), Pane(-2.4, 1.2), Pane(2.4, 1.2) };
        /// <summary>Refeitório e cozinha, com claraboia sobre as mesas.</summary>
        private static void MessHall(LevelBuilder b)
        {
            Module(b, -7, 2.6, 7, 13, PH, PALE, "woodSiding", 0xd8bc94, "tilesFloor", 0xd0ccc0, null, Mess, new[] { Leaf(7.6, 1.7), Pane(11, 1.8), Pane(4.2, 1.2) }, new[] { Leaf(5.8, 1.7), Pane(9.8, 1.8) }, "swe", new[] { -2.0, 5.4, 2.0, 11.8 }, true);
            b.Wall(-6.85, 2.6, 6.85, 2.6, 0, PH, "plasterClean", new SolidOpts { T = 0.2, Tint = MINT, Gaps = new[] { Hole(6.0, 7.8, 2.5) } });
            Counter(b, -5.4, 2.72, "s", 2.6, "stove"); Counter(b, -2.7, 2.72, "s", 2.4, "sink"); Counter(b, -3.8, 5.3, "s", 4.4, "plain"); Bazaar.Shelves(b, 3.6, 0, 2.72, "s", 2.4, "medicine"); b.Deco(V(-3.8, 1.42, 5.5), V(4.2, 0.03, 0.5), "ice", Tint(0xb8ccd0)); foreach (double x in new[] { -5.8, -3.8, -1.8 }) b.Deco(V(x, 1.18, 5.34), V(0.03, 0.5, 0.03), "metalFlat", Tint(STEEL));
            MessTable(b, -3.6, 10.6, 3.0, true); MessTable(b, 3.3, 8.0, 2.8, true); MessTable(b, 0.4, 11.4, 2.6, true); b.Model("fridge_steel", V(5.9, 0, 2.98), () => b.Box(V(5.9, 0.97, 2.98), V(0.9, 1.94, 0.5), "metalFlat", Tint(0xc4caca))); Vending(b, 6.35, 0, 8.0, "w", "vending_used");
            b.Prop("cafe_chair", 4.9, 0, 9.4, 30).Prop("potted_plant_02", 6.3, 0, 12.4, 0).Prop("potted_plant_02", -6.3, 0, 12.4, 60).Prop("trash_can", 6.3, 0, 11.5, 90).Prop("plastic_crate_02", 1.8, 0, 3.0, 5).Prop("cardboard_box_01", 1.9, 0, 3.7, 25).Prop("television_02", -6.5, 2.0, 9.4, 90); b.Box(V(-6.62, 1.97, 9.4), V(0.46, 0.05, 0.5), "metalFlat", Tint(DARK));
            foreach (double z in new[] { 6.8, 10.6 }) foreach (double x in new[] { -4.4, 4.2 }) b.Tube(x, PH - 0.16, z, false, 0xffe8cc, 22); b.Tube(-3.6, PH - 0.16, 4.2, true, 0xf4f4ec, 22); foreach (double z in new[] { 6.6, 9, 11.2 }) b.Shaft(V(1.2, PH + 0.7, z), Sun, 4.6, 1.5, 2, 0xffe2bc, 0.13);
            foreach (double x in new[] { -2.2, 2.2 }) foreach (double z in new[] { 5.2, 12.0 }) if (z > 6 || x > 0) b.Block(x - 0.1, 0, z - 0.1, x + 0.1, PH, z + 0.1, "paintedSteel", Tint(0x8a9294));
            Radiator(b, 0, 12.77, "n", 0, 2.2); Chart(b, 6.77, 1.75, 3.9, "w", 1.1, 0.8); Bazaar.Rug(b, 4.6, 12.2, 1.6, 0.9, 0x3a3f42, 0.012); Bazaar.Rug(b, -4.6, 12.4, 1.6, 0.7, 0x3a3f42, 0.012); WallLamp(b, -4.6, 2.8, 13.16, "s"); WallLamp(b, 4.6, 2.8, 13.16, "s"); WallLamp(b, 7.16, 2.8, 5.8, "e"); WallLamp(b, -7.16, 2.8, 7.6, "w");
            // Corredor entre o refeitório e as salas, com saída a oeste.
            Module(b, -7, 0, 7, 2.6, PH, PALE, "plasterClean", MINT, "rubber", 0x8a9296, null, null, new[] { Leaf(1.3, 1.5) }, new Gap[0], "we", null, true);
            foreach (int k in new[] { -1, 1 }) b.Wall(k * 6.85, 0, k * 1.3, 0, 0, PH, "plasterClean", new SolidOpts { T = 0.16, Tint = MINT }); foreach (double z in new[] { 0.13, 2.45 }) foreach (int k in new[] { -1, 1 }) b.Deco(V(k * 4.1, 1.0, z), V(5.4, 0.14, 0.04), "wood", Tint(OAK));
            b.Tube(-4, PH - 0.16, 1.3, true, 0xf0f4f0, 22); b.Tube(3.6, PH - 0.16, 1.3, true, 0xf0f4f0, 22); Lockers(b, 5.8, 0, 0.36, "s", 4, ORANGE); b.Prop("bench_wood", -3.6, 0, 0.42, 0).Prop("cardboard_box_01", 6.4, 0, 2.2, 10).Prop("wooden_crate_01", -5.4, 0, 0.36, 0); Pipes(b, -6.7, 2.36, 2.4, 2.36, 2.8);
        }

        /// <summary>Enfermaria, a oeste do corredor norte.</summary>
        private static void Infirmary(LevelBuilder b)
        {
            Module(b, -7, -13, 7, 0, PH, PALE, "plasterClean", WHITE, "labFloor", 0xffffff, new[] { Leaf(0, 1.8), Pane(-4.2), Pane(4.2) }, null, new[] { Leaf(-10.6), Pane(-7.6), Pane(-3) }, new[] { Leaf(-3.6), Pane(-10), Pane(-7, 1.6) }, "nwe", null, true);
            b.Wall(-1.3, -12.85, -1.3, -0.08, 0, PH, "plasterClean", new SolidOpts { T = 0.16, Tint = WHITE, Gaps = new[] { new Gap { A = 7.5, B = 9.0, Y1 = 2.4, Ajar = true, Door = "lab" } } }); b.Wall(1.3, -12.85, 1.3, -0.08, 0, PH, "plasterClean", new SolidOpts { T = 0.16, Tint = SKY, Gaps = new[] { new Gap { A = 3.4, B = 4.9, Y1 = 2.4, Ajar = true, Door = "steel" } } });
            // Corredor norte: rodapé de borracha, canos e quadros.
            b.Deco(V(0, 0.034, -6.5), V(1.5, 0.012, 12.4), "rubber", new SolidOpts { Tint = 0x6f7a80, CastShadow = false }); foreach (int k in new[] { -1, 1 }) foreach (var (a, c) in k < 0 ? new[] { (-12.7, -5.5), (-3.7, -0.3) } : new[] { (-12.7, -9.6), (-7.8, -0.3) }) b.Deco(V(k * 1.19, 1.0, (a + c) / 2), V(0.04, 0.14, c - a), "wood", Tint(OAK));
            b.Tube(0, PH - 0.16, -3.2, false, 0xf0f4f0, 22); b.Tube(0, PH - 0.16, -9.8, false, 0xf0f4f0, 22); Pipes(b, -0.98, -12.6, -0.98, -0.2, 2.9); Chart(b, 1.2, 1.7, -4.4, "w", 1.1, 0.8);
            // Leitos com cortina, armário de remédio, mesa do médico.
            foreach (double z in new[] { -1.2, -3.4 }) Cot(b, -6.75, z - 0.1, "e"); Cot(b, -6.75, -5.7, "e"); foreach (double z in new[] { -2.4, -4.6 }) { b.Deco(V(-5.7, 1.35, z), V(2.0, 1.7, 0.03), "canvas", Tint(0xbfd4d0)); b.Deco(V(-5.7, 2.24, z), V(2.1, 0.03, 0.04), "metalFlat", Tint(STEEL)); }
            Bazaar.Shelves(b, -3.4, 0, -0.16, "n", 2.2, "medicine"); Bazaar.Shelves(b, -1.42, 0, -10.6, "w", 2.0, "medicine"); Bazaar.Table(b, -4.2, -12.3, 1.8, 0.8, 0.78); b.Prop("classic_laptop", -4.4, 0.79, -12.3, 180).Prop("office_chair_used", -4.2, 0, -11.4, 180).Prop("medical_box", -3.6, 0.79, -12.3, 10).Prop("potted_plant_02", -6.4, 0, -12.4, 0).Prop("cafe_chair", -2.0, 0, -8.4, -90).Prop("industrial_pastic_container", -1.8, 0, -2.4, 0).Prop("wetfloorsign_01", -3.2, 0, -8.6, 30);
            b.Deco(V(-6.76, 1.95, -9.2), V(0.04, 0.5, 0.5), "flat", Tint(0xe8ecea)); b.Deco(V(-6.73, 1.95, -9.2), V(0.03, 0.34, 0.11), "flat", Tint(0xb8322a)); b.Deco(V(-6.725, 1.95, -9.2), V(0.03, 0.11, 0.34), "flat", Tint(0xb8322a)); foreach (double z in new[] { -2.8, -7, -11 }) b.Tube(-3.8, PH - 0.16, z, true, 0xe8f2ff, 22);
            WallLamp(b, -7.16, 2.8, -10.6, "w"); WallLamp(b, 0, 2.8, -13.16, "n"); WallLamp(b, 7.16, 2.8, -3.6, "e");
        }

        /// <summary>Sala de operações: mesa do mapa, servidores e consoles.</summary>
        private static void Operations(LevelBuilder b)
        {
            Workstation(b, 5.9, -11.8, 0, true, "_used"); Workstation(b, 3.4, -11.8, 0, true, "_used"); foreach (double z in new[] { -1.0, -1.74 }) ServerRack(b, 1.9, z, "e"); ServerRack(b, 1.9, -2.48, "e"); RadioDesk(b, 5.4, -0.18, "n", 2.4); Whiteboard(b, 1.46, 0, -6.2, "e"); Bazaar.Table(b, 4.2, -6.6, 2.4, 1.3, 0.86);
            b.Deco(V(4.2, 0.875, -6.6), V(2.1, 0.02, 1.0), "flat", Tint(0xb8ccd4)); foreach (var (x, z, w, d) in new[] { (3.8, -6.5, 0.7, 0.5), (4.6, -6.8, 0.8, 0.4) }) b.Deco(V(x, 0.89, z), V(w, 0.016, d), "flat", Tint(0xe8ecec)); foreach (var (x, z) in new[] { (3.7, -6.4), (4.4, -6.9), (4.9, -6.5) }) b.Deco(V(x, 0.93, z), V(0.05, 0.07, 0.05), "flat", Tint(0xb8322a));
            b.Prop("office_chair_used", 3.5, 0, -10.8, 170).Prop("office_chair_used", 5.8, 0, -10.8, 200).Prop("office_chair_used", 5.2, 0, -1.4, 10).Prop("cardboard_box_01", 1.75, 0, -12.4, 0).Prop("potted_plant_02", 6.4, 0, -8.6, 0).Prop("drawer_cabinet", 1.72, 0, -11.2, 90).Prop("trash_can", 6.4, 0, -5.2, 90);
            b.HangingLamp(4.2, PH - 0.1, -6.6, 0xffdcae, 60); foreach (double z in new[] { -2.2, -10.6 }) b.Tube(4.4, PH - 0.16, z, true, 0xdcecff, 20); Radiator(b, 6.77, -10, "w"); Chart(b, 4.6, 1.8, -12.77, "s", 0.9, 0.7);
        }

        private static void PavilionRoof(LevelBuilder b)
        {
            Lid(b, -7.35, -13.35, 7.35, 13.35, PH, new[] { -2.0, 5.4, 2.0, 11.8 }); double y = PH + 0.2; Radome(b, -2.6, y, -7, 4.4); Antenna(b, 4.6, y, -9.4, 5.4);
            foreach (var (x, z) in new[] { (4.6, 2.0), (-4.8, 1.4), (4.4, -3.6) }) { b.Block(x - 0.7, y, z - 0.5, x + 0.7, y + 0.9, z + 0.5, "sheet", Tint(0xb4babb)); b.Cyl(V(x, y + 0.96, z), 0.8, 0.1, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = DARK }); b.Deco(V(x, y + 1.04, z), V(1.2, 0.08, 0.4), "snow"); }
            b.Cyl(V(-5.4, y + 1.0, 3.2), 0.24, 2, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x5a504a }); b.Cyl(V(-5.4, y + 2.1, 3.2), 0.4, 0.14, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x5a504a });
            foreach (int k in new[] { -1, 1 }) { b.Deco(V(k * 7.16, 2.98, 0), V(0.05, 0.3, 26.2), "paintedSteel", Tint(ORANGE)); b.Deco(V(0, 2.98, k * 13.16), V(14.2, 0.3, 0.05), "paintedSteel", Tint(ORANGE)); }
        }

        // ------------------------------------------------------------ leste: ponto B

        private static void Yard(LevelBuilder b)
        {
            const string M = "concrete"; var o = new SolidOpts { T = 0.4 }; o.Gaps = new[] { Pass(-7.2, 2.6, 3).Shift(9.3), Pass(1.5, 2.8, 3).Shift(9.3) }; b.Wall(11, -9.3, 11, 4.3, 0, 3.6, M, o); b.Deco(V(11, 3.7, -2.5), V(0.56, 0.18, 13.6), "snow"); o = new SolidOpts { T = 0.4, Gaps = new[] { Pass(-2.6, 3.2, 3).Shift(9.3) } }; b.Wall(26, -9.3, 26, 4.3, 0, 3.6, M, o); b.Deco(V(26, 3.7, -2.5), V(0.56, 0.18, 13.6), "snow");
            foreach (var (x, z, w) in new[] { (11.0, -7.2, 2.6), (11, 1.5, 2.8), (26, -2.6, 3.2) }) ArenaFinish.Frame(b, x, z, w, 3, false, 0, 0.4);
            FuelTank(b, 17.8, -8.0, 3.8, true); FuelTank(b, 23.9, 1.0, 4.2, false, 0xb8a888); Canopy(b, 15.6, -4.4, 20.8, -0.2, 3.5, 0x8d9598, 4.4); b.Deco(V(18.2, 3.72, -2.3), V(5.0, 0.18, 4.0), "snow"); Icicles(b, 15.6, -0.2, 20.8, -0.2, 3.36); b.Tube(18.2, 3.4, -2.3, true, 0xffe3bd, 26);
            // Bombas de abastecimento.
            b.Block(16.6, 0, -4.1, 19.8, 0.14, -3.1, "concrete"); foreach (double x in new[] { 17.3, 19.1 }) { b.Block(x - 0.3, 0.14, -3.85, x + 0.3, 1.6, -3.35, "paintedSteel", Tint(ORANGE)); foreach (int k in new[] { -1, 1 }) { b.Deco(V(x, 1.3, -3.6 + k * 0.26), V(0.44, 0.3, 0.02), "flat", Tint(0xe8e6da)); b.Deco(V(x, 0.8, -3.6 + k * 0.26), V(0.4, 0.4, 0.02), "metalFlat", Tint(STEEL)); } b.Deco(V(x + 0.34, 1.0, -3.6), V(0.08, 0.3, 0.12), "rubber", Tint(DARK)); b.Cyl(V(x + 0.36, 0.55, -3.6), 0.05, 0.8, "rubber", new SolidOpts { Collider = SolidCollider.None, Tint = DARK }); }
            Crates(b, 21.4, -6.4, true); Crates(b, 13.4, -2.2, true, 0, false); Load(b, 20.4, 0, 1.2, "s", 3); Load(b, 17.6, 0, 1.4, "s", 2); IceBlocks(b, 24.4, -6.6, false, true); Sandbags(b, 23.4, -4.4, 2.4, true, 5);
            b.Prop("barrel_01", 12.0, 0, -4.6, 0).Prop("barrel_01", 12.1, 0, -3.9, 40).Prop("barrel_03", 25.2, 0, -8.6, 0).Prop("barrel_01", 25.1, 0, -5.0, 30).Prop("propane_tank", 20.9, 0, -2.2, 0).Prop("propane_tank", 21.3, 0, -2.0, 50).Prop("wooden_crate_01", 16.4, 0, -5.4, 12).Prop("cardboard_box_01", 22.0, 0, -5.2, 40).Prop("plastic_crate_02", 14.4, 0, -1.4, 20).Prop("hand_truck", 18.9, 0, 2.6, 30).Prop("small_lpg_tank", 12.0, 0, 3.6, 0).Prop("small_lpg_tank", 12.6, 0, 3.8, 0);
            SiteSign(b, 'B', 11.24, 2.4, -2.8, "e", 1.2); SiteSign(b, 'B', 10.76, 2.4, -2.8, "w", 1.2); SiteSign(b, 'B', 26.24, 2.4, -6.6, "e", 1.2);
            b.Pipe(V(19.8, 1.4, -8.9), V(22.4, 1.4, -8.9), 0.12, YELLOW); b.Pipe(V(22.4, 0.1, -8.9), V(22.4, 1.4, -8.9), 0.12, YELLOW); ArenaFinish.Drain(b, 16, 2.6, 0.02, true); ArenaFinish.Drain(b, 22.4, -3.0, 0.02, true, false); Drifts(b, 11.2, 'e', (-5.7, -0.1)); Drifts(b, 10.8, 'w', (-5.7, -0.1)); Drifts(b, 26.2, 'e', (-9.2, -4.4), (-0.8, 4.4)); Drifts(b, 25.8, 'w', (-0.8, 4.2));
        }

        /// <summary>Casa de força: baterias e controle a oeste, geradores a leste, telhado de onde se vigia o pátio.</summary>
        private static void PowerHouse(LevelBuilder b)
        {
            const double x0 = 11, x1 = 26, z0 = 4.5, z1 = 14, h = U - L; const int C = 0x9aa08c;
            Module(b, x0, z0, x1, z1, h, C, "factory", 0xd8dcd4, "concreteWorn", 0xffffff, new[] { Pass(21.7, 2.0), Leaf(14.4), Pane(17.2, 1.6) }, new[] { Leaf(14.4), Leaf(22.6), Pane(18.4, 1.8), Pane(12.4, 1.2) }, new[] { Pane(8, 2), Leaf(11.4) }, new[] { Pane(9.4, 2) }, "snwe", null, true, "corrugatedTint");
            b.Wall(17.8, z0 + 0.15, 17.8, z1 - 0.15, 0, h, "brickPainted", new SolidOpts { T = 0.2, Tint = 0xd4d4c8, Gaps = new[] { Hole(3.6, 5.4, 2.6) } }); b.Block(x0 - 0.3, h, z0 - 0.3, x1 + 0.3, U - 0.02, z1 + 0.3, "concrete"); b.Deco(V(18.5, U - 0.02, 9.25), V(14.4, 0.04, 8.9), "snow");
            Genset(b, 22, 7.4, "s", h); Genset(b, 22, 11.2, "n", h, 0x9a5a3a); b.Prop("utility_box_02", 25.4, 0, 12.6, -90).Prop("utility_box_01", 25.5, 0, 6.4, -90).Prop("barrel_01", 18.4, 0, 13.3, 0).Prop("barrel_03", 19.1, 0, 13.4, 30).Prop("metal_tool_chest", 18.4, 0, 6.0, 90).Prop("plastic_crate_02", 25.4, 0, 9.2, 0).Prop("cardboard_box_01", 24.8, 0, 5.2, 10);
            foreach (double z in new[] { 7.4, 11.2 }) { b.Deco(V(22, 0.034, z), V(3.6, 0.012, 1.7), "metalFlat", new SolidOpts { Tint = 0x5a6062, CastShadow = false }); foreach (int k in new[] { -1, 1 }) b.Deco(V(22, 0.036, z + k * 0.9), V(3.6, 0.012, 0.08), "flat", new SolidOpts { Tint = YELLOW, CastShadow = false }); }
            // Baterias e painel.
            for (int i = 0; i < 4; i++) { double z = 5.1 + i * 0.8; if (i < 3) { b.Block(16.9, 0, z, 17.6, 1.7, z + 0.7, "paintedSteel", Tint(0x6a7470)); for (int r = 0; r < 3; r++) { b.Deco(V(16.88, 0.35 + r * 0.52, z + 0.35), V(0.03, 0.42, 0.6), "flat", Tint(0x2f3a38)); b.Deco(V(16.86, 0.48 + r * 0.52, z + 0.16), V(0.02, 0.05, 0.05), "glowCyan", new SolidOpts { Unlit = true, CastShadow = false, Tint = 0x7fd8a0 }); } } }
            var l = new LocalBuilder(b, 11.24, 0, 6.0, "e"); l.Solid(0, 0.25, 2.0, 2.0, 0.5); l.Box(0, 1.0, 0.25, 2.0, 2.0, 0.48, "paintedSteel", 0xb4bab0); for (int i = 0; i < 4; i++) { double w = -0.72 + i * 0.48; l.Cyl(w, 1.62, 0.5, 0.24, 0.03, "d", "flat", 0xf0ece0); l.Box(w, 1.64, 0.52, 0.015, 0.09, 0.01, "flat", 0xb8322a); l.Box(w, 1.26, 0.5, 0.06, 0.16, 0.06, "flat", i == 2 ? 0xb8322a : DARK); l.Box(w, 1.42, 0.5, 0.05, 0.05, 0.02, i == 1 ? "glowRed" : "glowAmber", 0xffffff, new SolidOpts { Unlit = true, CastShadow = false }); l.Box(w, 0.6, 0.495, 0.4, 0.8, 0.02, "metalFlat", 0x9aa09a); }
            Bazaar.Table(b, 12.4, 9.2, 1.8, 0.8, 0.8); b.Prop("classic_laptop", 12.2, 0.81, 9.2, 10).Prop("cafe_chair", 12.4, 0, 8.2, 0).Prop("worn_metal_rack", 17.3, 0, 12.9, -90).Prop("cardboard_box_01", 16.2, 0, 13.4, 0).Prop("wooden_crate_01", 12.0, 0, 13.3, 0).Prop("wetfloorsign_01", 16.0, 0, 9.2, 40); Shelf(b, 12.6, 4.75, "s"); Chart(b, 17.68, 1.75, 11.6, "w", 0.9, 0.7);
            foreach (var (x, z) in new[] { (14.4, 7.0), (14.4, 11.8), (20.6, 9.3), (24, 9.3) }) b.Tube(x, h - 0.18, z, true, 0xfff0d8, 26); Pipes(b, 18.02, 5, 18.02, 7.8, 2.8, 0xb0703a); b.Pipe(V(18.2, h - 0.35, 6.2), V(25.7, h - 0.35, 6.2), 0.2, 0xc8ccc8);
            // Telhado: guarda com neve, escapes, painéis e a escada pela trincheira leste.
            foreach (double z in new[] { z0, z1 }) { b.Wall(x0 - 0.12, z, x1 + 0.12, z, U, 1.05, "sheet", new SolidOpts { T = 0.2, Tint = C }); b.Deco(V(18.5, U + 1.1, z), V(15.4, 0.1, 0.34), "snow"); } b.Wall(x0, z0 + 0.1, x0, z1 - 0.1, U, 1.05, "sheet", new SolidOpts { T = 0.2, Tint = C }); b.Deco(V(x0, U + 1.1, 9.25), V(0.34, 0.1, 9.2), "snow"); b.Wall(x1, z0 + 0.1, x1, z1 - 0.1, U, 1.05, "sheet", new SolidOpts { T = 0.2, Tint = C, Gaps = new[] { Pass(1.35, 1.7, 1.05) } }); b.Deco(V(x1, U + 1.1, 10.4), V(0.34, 0.1, 7.0), "snow");
            b.Block(26.3, U - 0.16, 4.9, 28.0, U - 0.02, 6.7, "grate"); b.Stairs(27.25, 12.9, "-z", 1.4, 0, U, 6.2, "grate", new StairOpts { Rail = true }); b.Rail(27.96, 4.9, 27.96, 6.7, U, YELLOW); b.Rail(26.3, 4.92, 27.96, 4.92, U, YELLOW); foreach (double x in new[] { 26.4, 27.9 }) b.Block(x - 0.06, 0, 4.94, x + 0.06, U - 0.16, 5.06, "paintedSteel", Tint(YELLOW));
            foreach (double z in new[] { 7.2, 11.4 }) { b.Cyl(V(22.35, U + 0.9, z), 0.36, 1.8, "metalFlat", Tint(0x5a504a)); b.Cyl(V(22.35, U + 1.9, z), 0.56, 0.12, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x4a4340 }); }
            foreach (double x in new[] { 13.6, 16.2 }) { b.Box(V(x, U + 0.62, 11.6), V(2.2, 0.06, 1.5), "windowDark", new SolidOpts { Rx = 0.6, Collider = SolidCollider.None }); b.Deco(V(x, U + 0.66, 11.62), V(0.03, 0.06, 1.5), "metalFlat", new SolidOpts { Rx = 0.6, Tint = STEEL }); b.Clip(x - 1.1, U, 11, x + 1.1, U + 1.05, 12.2, SolidCollider.World); foreach (int k in new[] { -1, 1 }) { b.Deco(V(x + k * 0.9, U + 0.5, 11.1), V(0.05, 1.0, 0.05), "metalFlat", Tint(STEEL)); b.Deco(V(x + k * 0.9, U + 0.12, 12.1), V(0.05, 0.24, 0.05), "metalFlat", Tint(STEEL)); } }
            Crates(b, 14.4, 6.8, true, U); Crates(b, 19.2, 10.8, false, U, false); b.Block(18.2, U, 6.1, 19.8, U + 1.0, 7.1, "sheet", Tint(0xb4babb)); b.Deco(V(19, U + 1.05, 6.6), V(1.4, 0.1, 0.9), "snow"); b.Prop("plastic_crate_02", 24.8, U, 12.8, 10).Prop("cardboard_box_01", 12.2, U, 13.0, 40).Prop("wooden_crate_01", 24.2, U, 8.8, 70); WallLamp(b, 14.4, 2.7, z1 + 0.16, "s"); WallLamp(b, 22.6, 2.7, z1 + 0.16, "s"); WallLamp(b, 14.4, 2.7, z0 - 0.16, "n");
        }
        /// <summary>Estante de aço com caixas soltas.</summary>
        private static void Shelf(LevelBuilder b, double x, double z, string face)
        {
            double deg = face == "s" ? 0 : face == "n" ? 180 : face == "e" ? 90 : -90; b.Prop("steel_frame_shelves_01", x, 0, z + (face == "s" ? 0.28 : face == "n" ? -0.28 : 0), deg);
        }

        /// <summary>Estufa: parede de vidro, canteiros e luz de cultivo.</summary>
        private static void Greenhouse(LevelBuilder b)
        {
            const double h = 3.2; Module(b, 11, -14, 26, -9.5, h, PALE, "tilesWhite", 0xe4ece4, "tilesFloor", 0xc4c8bc,
                new[] { Leaf(20.8, 1.6, "lab"), Pane(13.6, 2.8, 0.9, 2.4), Pane(17.4, 2.8, 0.9, 2.4), Pane(23.8, 2.8, 0.9, 2.4) }, new[] { Leaf(20.8, 1.6, "lab"), Leaf(24.6, 1.5, "lab"), Pane(13.6, 2.8, 0.9, 2.4), Pane(17.2, 2.8, 0.9, 2.4), Pane(22.8, 1.4, 0.9, 2.4) }, new[] { Leaf(-11.75, 1.5, "lab") }, new[] { Pane(-11.75, 2.6, 0.9, 2.4) }, "nwe", new[] { 12.6, -12.5, 24.4, -11 });
            GrowBed(b, 15.8, -11.75, 5.0, 2.3); GrowBed(b, 23.4, -11.75, 3.0, 2.3); foreach (double x in new[] { 14.0, 17.0, 20.2, 23.2 }) b.Shaft(V(x + 0.6, h + 0.7, -11.4), Sun, 4.2, 1.3, 1.7, 0xffe8c8, 0.13);
            foreach (var (x, z, id) in new[] { (18.5, -13.4, "potted_plant_02"), (16.6, -13.45, "planter_pot_clay"), (17.0, -13.4, "planter_pot_clay"), (17.4, -13.5, "planter_pot_clay"), (17.9, -9.95, "planter_pot_clay"), (15.4, -10.0, "bucket_wood"), (12.0, -10.1, "cement_bag"), (25.4, -11.9, "industrial_pastic_container"), (18.8, -11.4, "plastic_crate_02"), (22.8, -10.0, "wooden_crate_01") }) b.Prop(id, x, 0, z, x * 30);
            b.Prop("potted_palm", 12.3, 0, -13.25, 350, 0.85).Prop("potted_pachira", 25.3, 0, -13.3, 180); foreach (var (x, z) in new[] { (13.0, -13.6), (25.0, -13.5), (18.9, -13.6), (14.6, -13.5) }) b.Prop("fern", x, 0, z, x * 50, 0.8); foreach (double x in new[] { 13.6, 17.2, 20.6, 24 }) foreach (double z in new[] { -13.4, -10.1 }) { if (x == 17.2 || x == 24) b.Prop("fern", x, 2.35, z, x * 40, 0.5); else b.Prop("ivy_hang", x, 1.85, z, x * 40, 0.9); b.Deco(V(x, 2.34, z), V(0.34, 0.16, 0.34), "wood", Tint(0x8a6a4a)); b.Deco(V(x, 2.8, z), V(0.012, 0.8, 0.012), "metalFlat", Tint(DARK)); }
            b.Tube(18.5, h - 0.16, -10.2, true, 0xf4fff0, 18); Pipes(b, 11.3, -13.72, 15.4, -13.72, 2.86); WallLamp(b, 20.8, 2.75, -14.16, "n"); WallLamp(b, 20.8, 2.75, -9.34, "s");
        }

        // ------------------------------------------------------------ módulos do sul

        private static void Stores(LevelBuilder b)
        {
            const double h = 3.4; Module(b, -8, 17.5, 8, 24, h, 0x8a9a8c, "corrugatedTint", 0xc4ccc4, "concreteWorn", 0xffffff, new[] { Leaf(3.4, 1.8), Pane(-3.6, 2.2) }, new[] { Leaf(-4.6, 1.8), Pane(2.6, 2.2) }, new[] { Pane(20.7) }, new[] { Leaf(21.4) }, "nswe", null, false, "corrugatedTint");
            b.Wall(-0.6, 17.65, -0.6, 21.8, 0, h, "plaster", new SolidOpts { T = 0.18, Tint = SAND }); b.Deco(V(-0.6, 1.7, 21.84), V(0.26, 3.4, 0.1), "paintedSteel", Tint(YELLOW));
            Load(b, -6.8, 0, 18.6, "s", 4); Load(b, -5.2, 0, 18.5, "s", 3); Load(b, -7.0, 0, 21.0, "e", 3); Crates(b, -3.0, 18.6, true); foreach (double z in new[] { 18.5, 19.7 }) b.Prop("steel_frame_shelves_01", -1.0, 0, z, -90);
            Shelf(b, 1.1, 23.8, "n"); Shelf(b, 5.0, 23.8, "n"); Shelf(b, 6.2, 23.8, "n"); b.Prop("ammo_crate", 0.4, 0, 18.1, 0).Prop("ammo_crate", 0.4, 0.3, 18.1, 6).Prop("cardboard_box_01", 0.0, 0, 20.2, 70).Prop("cardboard_box_01", 0.05, 0, 20.9, 85).Prop("wooden_crate_01", 5.4, 0, 18.0, 0).Prop("plastic_crate_02", 6.6, 0, 18.1, 0).Prop("hand_truck", 7.3, 0, 19.2, 60).Prop("barrel_wood", -7.3, 0, 23.3, 0).Prop("barrel_wood_small", -6.5, 0, 23.4, 0).Prop("cement_bag", 2.4, 0, 21.0, 20);
            Counter(b, 3.2, 21.1, "n", 1.8, "plain"); foreach (double x in new[] { -5.6, -2.4, 2.2, 5.8 }) b.Tube(x, h - 0.18, 20.8, false, 0xfff0d8, 24); Chart(b, 7.77, 1.75, 19.4, "w", 1.0, 0.8); WallLamp(b, -4.6, 2.8, 24.16, "s"); WallLamp(b, 3.4, 2.8, 17.34, "n");
        }

        private static void LockerRoom(LevelBuilder b)
        {
            const double h = 3.2; Module(b, -17.5, 17.5, -10.5, 24, h, ORANGE, "tilesWhite", 0xdce4e2, "tilesFloor", 0xb4bcbc, new[] { Leaf(-14.6), Pane(-12, 1.2) }, new[] { Leaf(-14), Pane(-16.4, 1.2) }, new[] { Pane(21, 1.6) }, new[] { Pane(20.4, 1.6) }, "nswe");
            Lockers(b, -17.0, 0, 18.5, "e", 3, 0x4a6a78); Lockers(b, -12.6, 0, 20.2, "w", 5, 0x4a6a78); Lockers(b, -12.1, 0, 20.2, "e", 5, 0x4a6a78); Coats(b, -11.0, 23.74, "n", 2); b.Prop("bench_wood", -15.8, 0, 20.6, 90).Prop("bench_wood", -11.1, 0, 19.0, 90).Prop("trash_can", -17.0, 0, 23.4, 90).Prop("plastic_crate_02", -16.9, 0, 19.7, 90).Prop("cardboard_box_01", -12.4, 0, 21.7, 10).Prop("wetfloorsign_01", -14.9, 0, 22.4, 10);
            // Pias com espelho e divisória do chuveiro.
            b.Wall(-17.35, 22.2, -15.9, 22.2, 0, 2.1, "tilesGreen", new SolidOpts { T = 0.14 }); var l = new LocalBuilder(b, -10.74, 0, 22.2, "w"); l.Solid(0, 0.22, 1.5, 0.9, 0.44); l.Box(0, 0.8, 0.22, 1.5, 0.16, 0.44, "flat", 0xecefec); foreach (double w in new[] { -0.38, 0.38 }) { l.Box(w, 0.885, 0.24, 0.46, 0.012, 0.28, "flat", 0xb8c4c4); l.Cyl(w, 0.98, 0.08, 0.03, 0.2, "h", "metalFlat", STEEL); l.Box(w, 1.6, 0.02, 0.56, 0.8, 0.02, "metalFlat", 0xc4d0d4); l.Box(w, 0.36, 0.14, 0.06, 0.72, 0.06, "metalFlat", STEEL); }
            foreach (double z in new[] { 19.4, 22.2 }) b.Tube(-14.2, h - 0.18, z, true, 0xe8f2ff, 24); Radiator(b, -17.27, 21.2, "e"); Pipes(b, -10.8, 17.8, -10.8, 23.7, 2.86); WallLamp(b, -14, 2.75, 24.16, "s"); WallLamp(b, -14.6, 2.75, 17.34, "n");
        }

        private static void Garage(LevelBuilder b)
        {
            const double h = 3.4; Module(b, 10.5, 17.5, 18.5, 24, h, 0x8a6a4e, "corrugatedTint", 0xc8c4b8, "concreteWorn", 0xffffff, new[] { Pass(14.5, 2.6, 2.8), Pane(17.2, 1.4) }, new[] { Leaf(16.9), Pane(12.2, 1.6) }, new[] { Pane(20) }, new[] { Leaf(21.6) }, "nswe", null, false, "corrugatedTint");
            Sled(b, 12.2, 19.4, true, ORANGE); Sled(b, 17.0, 19.2, true, NAVY, true); Workbench(b, 12.0, 0, 23.36, "n"); b.Prop("metal_tool_chest", 17.6, 0, 23.5, 180).Prop("old_tyre", 11.0, 0, 21.4, 90).Prop("old_tyre", 11.2, 0, 21.4, 90).Prop("barrel_03", 18.0, 0, 20.6, 0).Prop("propane_tank", 11.1, 0, 18.0, 0).Prop("wooden_crate_01", 14.2, 0, 23.3, 80).Prop("cardboard_box_01", 13.9, 0, 21.0, 25).Prop("plastic_crate_02", 14.6, 0, 20.4, 0).Prop("portable_generator", 14.9, 0, 22.4, 15);
            foreach (double z in new[] { 19.2, 22.2 }) b.Tube(14.5, h - 0.18, z, true, 0xfff0d8, 26); b.Deco(V(14.5, 0.034, 20.8), V(2.6, 0.01, 6), "metalFlat", new SolidOpts { Tint = 0x6a7072, CastShadow = false }); ArenaFinish.Frame(b, 14.5, 17.5, 2.6, 2.8, true); Chart(b, 10.77, 1.8, 22.2, "e", 0.9, 0.7); WallLamp(b, 16.9, 2.9, 24.16, "s"); WallLamp(b, 12.4, 2.9, 17.34, "n");
        }

        // ------------------------------------------------------------ módulos do norte

        private static void Armory(LevelBuilder b)
        {
            const double h = 3.4; Module(b, -8, -24, 8, -17.5, h, 0x7a8894, "corrugatedTint", 0xc4c8c4, "concreteWorn", 0xffffff, new[] { Leaf(4.6, 1.8), Pane(-2.6, 2.2) }, new[] { Leaf(-1.6, 1.8), Pane(3.6, 2.2) }, new[] { Leaf(-21.4) }, new[] { Pane(-20.7) }, "nswe", null, false, "corrugatedTint");
            b.Wall(0.6, -21.8, 0.6, -17.65, 0, h, "plaster", new SolidOpts { T = 0.18, Tint = SKY }); b.Deco(V(0.6, 1.7, -21.84), V(0.26, 3.4, 0.1), "paintedSteel", Tint(YELLOW));
            // Grade com fuzis na parede e caixas de munição.
            var l = new LocalBuilder(b, 0.7, 0, -19.6, "e"); l.Box(0, 1.5, 0.03, 3.0, 1.5, 0.04, "grate", 0xb4babb); for (int i = 0; i < 7; i++) { double w = -1.2 + i * 0.4; l.Box(w, 1.45, 0.1, 0.05, 1.0, 0.06, "metalFlat", DARK); l.Box(w, 1.08, 0.1, 0.06, 0.34, 0.09, "rubber", 0x2e3230); l.Box(w, 1.5, 0.15, 0.04, 0.2, 0.12, "metalFlat", DARK); } l.Box(0, 0.72, 0.1, 3.0, 0.04, 0.2, "metalFlat", STEEL);
            Load(b, 6.8, 0, -18.6, "n", 4); Load(b, 5.2, 0, -18.5, "n", 3); Crates(b, 2.6, -18.6, true); Crates(b, 6.9, -21.4, true, 0, false); Counter(b, -3.4, -21.1, "s", 1.8, "plain"); Shelf(b, -1.1, -23.8, "s"); Shelf(b, -5.0, -23.8, "s"); Shelf(b, -6.2, -23.8, "s");
            foreach (var (x, y, z, r) in new[] { (0.1, 0.0, -18.3, 90.0), (0.1, 0.3, -18.3, 84), (0.1, 0, -19.6, 90), (-4.2, 0, -18.1, 0), (2.2, 0, -23.4, 0) }) b.Prop("ammo_crate", x, y, z, r); b.Prop("wooden_military_crate", -6.4, 0, -18.1, 0).Prop("wooden_military_crate", -6.4, 0.47, -18.1, 4).Prop("cardboard_box_01", -7.4, 0, -19.4, 0).Prop("cardboard_box_01", 0.0, 0, -23.4, 20).Prop("plastic_crate_02", -7.4, 0, -23.4, 0).Prop("barrel_wood", 7.3, 0, -23.3, 0).Prop("wooden_crate_01", 3.0, 0, -23.5, 0);
            foreach (double x in new[] { -5.8, -2.2, 2.4, 5.6 }) b.Tube(x, h - 0.18, -20.8, false, 0xe8f0ff, 24); Chart(b, -7.77, 1.75, -19.0, "e", 1.0, 0.8); WallLamp(b, 4.6, 2.8, -24.16, "n"); WallLamp(b, -1.6, 2.8, -17.34, "s");
        }

        private static void Office(LevelBuilder b)
        {
            const double h = 3.2; Module(b, -17.5, -24, -10.5, -17.5, h, NAVY, "woodSiding", 0xd0ac7c, "woodFloor", 0xffffff, new[] { Leaf(-14), Pane(-11.9, 1.2), Pane(-16.4, 1.2) }, new[] { Leaf(-12.6), Pane(-15.4, 1.4) }, new[] { Pane(-20.6) }, new[] { Pane(-20.4, 1.6) }, "nswe");
            b.Prop("metal_office_desk", -12.0, 0, -20.4, -90).Prop("classic_laptop", -12.0, 0.79, -20.6, -80).Prop("office_chair_used", -11.1, 0, -20.4, -90).Prop("drawer_cabinet", -10.98, 0, -22.6, -90).Prop("potted_plant_02", -11.1, 0, -18.1, 0).Prop("cardboard_box_01", -14.8, 0, -18.1, 20).Prop("television_02", -16.9, 0.5, -18.1, 45).Prop("wooden_crate_01", -16.9, 0, -18.1, 0).Prop("cardboard_box_01", -12.6, 0, -23.4, 0);
            Bazaar.Divan(b, -17.27, -21.0, "e", 2.4, 0x7a3a2c); Bazaar.Rug(b, -14.6, -20.8, 2.4, 3.0, 0x7a3a2c, 0.018); Bazaar.Table(b, -15.6, -21, 0.7, 1.2, 0.44); Bazaar.Shelves(b, -16.4, 0, -23.77, "s", 1.4, "cloth"); Chart(b, -10.77, 1.9, -19.2, "w", 0.9, 0.8); Radiator(b, -17.27, -22.9, "e", 0, 0.8);
            foreach (double z in new[] { -19.4, -22.2 }) b.Tube(-14, h - 0.18, z, true, 0xffe8cc, 24); b.Deco(V(-12.3, 0.9, -19.8), V(0.12, 0.24, 0.12), "metalFlat", Tint(DARK)); b.Deco(V(-12.3, 1.04, -19.8), V(0.24, 0.1, 0.24), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false }); b.Light(V(-12.5, 1.2, -19.8), 0xffb468, 8, new LightOpts { Range = 4 }); WallLamp(b, -14, 2.75, -24.16, "n"); WallLamp(b, -12.6, 2.75, -17.34, "s");
        }

        private static void RadioRoom(LevelBuilder b)
        {
            const double h = 3.4; Module(b, 10.5, -24, 18.5, -17.5, h, 0xa0564a, "labWall", 0xd0d8d4, "rubber", 0x9aa2a4, new[] { Leaf(12.4), Pane(15, 1.6), Pane(17, 1.2) }, new[] { Leaf(14.5), Pane(17.2, 1.4) }, new[] { Leaf(-21.6) }, new[] { Pane(-20.6, 2) }, "nswe");
            RadioDesk(b, 18.27, -20.6, "w", 3.2); RadioDesk(b, 11.9, -17.74, "n", 2.2); foreach (double z in new[] { -19.6, -18.86 }) ServerRack(b, 11.2, z, "e"); ServerRack(b, 17.6, -23.3, "s"); ServerRack(b, 16.86, -23.3, "s"); Bazaar.Table(b, 14.6, -20.8, 1.6, 0.9, 0.8); Whiteboard(b, 14.8, 0, -23.76, "s");
            b.Prop("office_chair_used", 16.8, 0, -20.2, 90).Prop("office_chair_used", 16.8, 0, -21.6, 80).Prop("office_chair_used", 12.0, 0, -18.95, 10).Prop("classic_laptop", 14.4, 0.81, -20.8, 0).Prop("cardboard_box_01", 17.9, 0, -18.1, 0).Prop("potted_plant_02", 11.1, 0, -20.4, 0).Prop("television_02", 15.0, 0.81, -20.7, 190).Prop("plastic_crate_02", 13.3, 0, -18.2, 10); foreach (double z in new[] { -19.2, -22.2 }) b.Tube(14.4, h - 0.18, z, true, 0xe4eeff, 24);
            Antenna(b, 15.6, h + 0.2, -20.8, 6); b.Cyl(V(12.4, h + 0.7, -21.8), 0.12, 1, "metalFlat", Tint(STEEL)); b.Cyl(V(12.4, h + 1.4, -21.6), 1.8, 0.16, "plasterClean", new SolidOpts { Collider = SolidCollider.None, Rx = 0.9 }); b.Cyl(V(12.4, h + 1.72, -21.2), 0.05, 0.8, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Rx = 0.9, Tint = DARK }); WallLamp(b, 12.4, 2.9, -24.16, "n"); WallLamp(b, 14.5, 2.9, -17.34, "s");
        }

        // ------------------------------------------------------------ bases, ruas e trincheiras

        private static void Bases(LevelBuilder b)
        {
            // Heliponto ao sul: círculo, letra e luzes de borda.
            for (int i = 0; i < 28; i++) { double a = i * Math.PI / 14; b.Deco(V(Math.Cos(a) * 3.1, 0.022, 28.4 + Math.Sin(a) * 2.7), V(0.62, 0.02, 0.2), "flat", new SolidOpts { Tint = YELLOW, Ry = -a + Math.PI / 2, CastShadow = false }); if (i % 4 == 0) b.Deco(V(Math.Cos(a) * 3.6, 0.05, 28.4 + Math.Sin(a) * 2.95), V(0.12, 0.1, 0.12), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false }); }
            b.Deco(V(0, 0.014, 28.4), V(8, 0.02, 6), "concreteWorn", new SolidOpts { CastShadow = false }); foreach (int k in new[] { -1, 1 }) b.Deco(V(k * 0.7, 0.026, 28.4), V(0.34, 0.02, 2.4), "flat", new SolidOpts { Tint = 0xe8e6da, CastShadow = false }); b.Deco(V(0, 0.026, 28.4), V(1.06, 0.02, 0.34), "flat", new SolidOpts { Tint = 0xe8e6da, CastShadow = false });
            foreach (int k in new[] { -1, 1 })
            {
                // Biombos de chapa que separam a base das faixas laterais.
                foreach (int s in new[] { -1, 1 }) { double z0 = k * 27.7, z1 = k * 31.5; b.Wall(s * 9.4, Math.Min(z0, z1), s * 9.4, Math.Max(z0, z1), 0, 2.8, "concrete", new SolidOpts { T = 0.36, Tint = 0xc8ccc8 }); b.Deco(V(s * 9.4, 2.86, k * 29.6), V(0.5, 0.14, 3.9), "snow"); Drifts(b, s * 9.4 + 0.18, 'e', (k > 0 ? 27.8 : -31.4, k > 0 ? 31.4 : -27.8)); Drifts(b, s * 9.4 - 0.18, 'w', (k > 0 ? 27.8 : -31.4, k > 0 ? 31.4 : -27.8)); b.Wall(s * 19.4, Math.Min(k * 24, k * 28.2), s * 19.4, Math.Max(k * 24, k * 28.2), 0, 2.8, "concrete", new SolidOpts { T = 0.36, Tint = 0xc8ccc8 }); b.Deco(V(s * 19.4, 2.86, k * 26.1), V(0.5, 0.14, 4.3), "snow"); }
                Crates(b, -7.4, k * 26.6, true, 0, false); Berm(b, 7.6, k * 27.4, 2.6, false); IceBlocks(b, 0.6, k * 24.95, true); Flag(b, 8.4, k * 30.8, k > 0 ? ORANGE : NAVY); b.Prop("ammo_crate", -8.2, 0, k * 30.4, 80).Prop("wooden_crate_01", -8.6, 0, k * 29.3, 80).Prop("cardboard_box_01", 6.4, 0, k * 31.0, 30).Prop("barrel_03", 5.6, 0, k * 31.0, 0);
            }
            // Portão norte: folhas de aço e guarita de sacos.
            b.Deco(V(0, 1.7, -31.42), V(6.4, 3.4, 0.12), "sheet", Tint(0x6a7478)); foreach (double x in new[] { -3.2, 0, 3.2 }) b.Deco(V(x, 1.75, -31.34), V(0.18, 3.5, 0.14), "paintedSteel", Tint(YELLOW)); b.Deco(V(0, 3.5, -31.36), V(6.8, 0.22, 0.2), "paintedSteel", Tint(YELLOW)); b.Deco(V(0, 0.014, -28.4), V(7, 0.02, 6), "concreteWorn", new SolidOpts { CastShadow = false });
        }
        private static void Flag(LevelBuilder b, double x, double z, int tint)
        {
            b.Cyl(V(x, 3.2, z), 0.09, 6.4, "metalFlat", Tint(0xb4babb)); for (int i = 0; i < 6; i++) b.Deco(V(x - 0.15 - i * 0.24, 5.8 - i * 0.02, z + Math.Sin(i * 1.1) * 0.08), V(0.26, 0.95, 0.03), "canvas", new SolidOpts { Tint = i % 6 < 3 ? tint : 0xe4e4dc, Ry = Math.Cos(i * 1.1) * 0.35 });
        }

        private static void Streets(LevelBuilder b)
        {
            foreach (int k in new[] { -1, 1 })
            {
                double c = k * 15.75;
                // Anteparos desencontrados: a rua inteira nunca se vê de uma vez.
                void Fin(double x, double a, double e) { b.Wall(x, Math.Min(k * a, k * e), x, Math.Max(k * a, k * e), 0, 2.7, "concrete", new SolidOpts { T = 0.34, Tint = 0xc8ccc8 }); b.Deco(V(x, 2.76, k * (a + e) / 2), V(0.48, 0.14, Math.Abs(e - a) + 0.1), "snow"); }
                Fin(-18.4, 14.15, 15.9); Fin(18.6, 14.15, 15.9); Fin(10.2, 15.7, 17.4); Fin(-9.4, 15.8, 17.4);
                Berm(b, 0.2, c, 2.2, false, 1.05); Crates(b, -23.6, k * 16.9, true); IceBlocks(b, 23.2, k * 16.7, true, true); IceBlocks(b, 5.8, k * 14.3, true); b.Prop("barrel_01", -11.4, 0, k * 14.8, 0).Prop("wooden_crate_01", 12.2, 0, k * 14.6, 5).Prop("cardboard_box_01", -5.4, 0, k * 14.2, 30).Prop("trash_can_rust", 7.4, 0, k * 17.0, k * 90).Prop("plastic_crate_02", -16.6, 0, k * 17.0, 0);
                foreach (double x in new[] { -28.9, 28.9 }) Lamp(b, x, k * 14.7, 0xffc98a, 160);
            }
            // Ruas que margeiam o pavilhão, com anteparos atravessados e neve encostada.
            void Screen(double x, double z) { b.Wall(x - 1.15, z, x + 1.15, z, 0, 2.5, "concrete", new SolidOpts { T = 0.34, Tint = 0xc8ccc8 }); b.Deco(V(x, 2.57, z), V(2.44, 0.16, 0.5), "snow"); Drift(b, x, z - 0.17, 1.9, 'n', 0.6, 0.8); Drift(b, x, z + 0.17, 1.9, 's', 0.5, 0.7); }
            Sled(b, -8.0, -1.6, true, ORANGE, true); Screen(-8.15, 9.6); Screen(-9.8, -9.4); Crates(b, 9.8, 9.2, true); Sled(b, 9.9, 7.4, true, 0x4a5a48, true); Screen(8.15, -9.2); Berm(b, 9.6, -1.2, 1.8, true, 0.9);
            b.Prop("wooden_crate_01", -7.7, 0, 3.2, 90).Prop("cardboard_box_01", -10.4, 0, 9.2, 80).Prop("plastic_crate_02", 7.7, 0, 3.4, 90).Prop("propane_tank", 7.6, 0, -0.6, 0).Prop("propane_tank", 7.6, 0, -1.0, 40).Prop("barrel_03", -10.4, 0, -12.4, 0).Prop("trashbag", 7.8, 0, 12.4, 0).Prop("trashbag", 7.7, 0, 11.9, 60);
        }

        /// <summary>Corredores de neve ao longo do muro, com puxados que escondem o fim, pinheiros e sucata.</summary>
        private static void Trenches(LevelBuilder b)
        {
            void Shed(double x0, double z0, double x1, double z1, int tint) { b.Block(x0, 0, z0, x1, 2.7, z1, "corrugatedTint", Tint(tint)); Lid(b, x0 - 0.15, z0 - 0.2, x1 + 0.15, z1 + 0.2, 2.7, null, false); }
            Shed(-30.5, 7.6, -28.4, 10.4, 0x7a94a4); Shed(-30.5, -8.4, -28.5, -5.2, 0xb8694c); Shed(28.4, -10.6, 30.5, -7.4, 0x9aa08c); Shed(28.8, 15.2, 30.5, 18.4, 0x8a6a4e); foreach (var (x, z, f) in new[] { (-28.39, 9.0, "e"), (-28.49, -6.8, "e"), (28.39, -9.0, "w") }) { var l = new LocalBuilder(b, x, 0, z, f); l.Box(0, 1.05, 0.03, 1.0, 2.1, 0.06, "paintedSteel", 0x59626a); l.Box(0.36, 1.05, 0.08, 0.05, 0.14, 0.05, "metalFlat", STEEL); l.Box(0, 2.3, 0.05, 0.3, 0.14, 0.1, "glowWarm", 0xffffff, new SolidOpts { Unlit = true, CastShadow = false }); }
            Berm(b, -27.4, 0.0, 2.4, true, 1.1); Berm(b, -27.4, -10.6, 2.2, true, 1.1); Berm(b, 29.4, 1.6, 2.0, true, 1.1); Berm(b, 27.6, -5.6, 2.2, true, 1.1); Crates(b, -26.9, 5.4, false, 0, false); Crates(b, -29.4, 13.0, true, 0, false); foreach (var (x, z) in new[] { (-27.4, -13.2), (27.4, -13.4) }) { b.Wall(x - 1.3, z, x + 1.3, z, 0, 2.7, "concrete", new SolidOpts { T = 0.34, Tint = 0xc8ccc8 }); b.Deco(V(x, 2.76, z), V(2.7, 0.14, 0.48), "snow"); } IceBlocks(b, 29.2, 9.4, false); IceBlocks(b, -29.6, -2.6, false);
            // Pinhal a sudoeste e nordeste; sucata a sudeste e noroeste.
            foreach (var (x, z, s) in new[] { (-20.6, 19.4, 0.8), (-23.4, 21.6, 1.0), (-26.6, 19.8, 0.9), (-22.0, 24.6, 0.9), (-25.4, 27.0, 1.1), (-21.8, 29.4, 0.9), (-28.9, 24.2, 0.9), (20.8, -19.6, 0.9), (23.8, -21.4, 1.0), (26.4, -19.4, 0.8), (22.4, -24.6, 0.9), (25.6, -27.2, 1.0), (22.0, -29.6, 0.9), (29.0, -24.0, 0.9) }) { b.Clip(x - 0.2, 0, z - 0.2, x + 0.2, 4, z + 0.2, SolidCollider.World); Pine(b, x, z, s); }
            foreach (var (x, z, r) in new[] { (-24.6, 24.0, 20.0), (-20.6, 27.2, 80), (24.6, -24.2, 140), (21.2, -27.0, 40) }) b.Prop("boulder_b", x, -0.07, z, r, 0.7); b.Prop("fallen_trunk", -27.4, 0, 22.0, 60).Prop("tree_stump", -23.6, 0, 30.0, 0).Prop("fallen_trunk", 27.4, 0, -22.4, 120).Prop("tree_stump", 24.0, 0, -30.0, 40);
            foreach (int k in new[] { -1, 1 })
            {
                b.Container(k * 23.4, 0, k * 20.4, k > 0 ? 0x4a6a78 : 0x9a4a34); b.Deco(V(k * 23.4, 2.68, k * 20.4), V(5.8, 0.18, 2.3), "snow"); b.Container(k * 26.4, 0, k * 26.4, k > 0 ? 0x8a7a4a : 0x5a6a5a, new ContainerOpts { AlongZ = true, Open = true }); b.Deco(V(k * 26.4, 2.68, k * 26.4), V(2.3, 0.18, 5.8), "snow");
                Berm(b, k * 21.8, k * 29.6, 2.4, true, 1.05); Pallets(b, k * 21.6, k * 23.4, 5); b.Prop("old_tyre", k * 22.8, 0, k * 23.6, 0).Prop("old_tyre", k * 23.5, 0, k * 23.9, 70).Prop("barrel_01", k * 28.6, 0, k * 20.4, 0).Prop("barrel_01", k * 28.4, 0, k * 21.1, 0).Prop("wooden_crate_01", k * 24.0, 0, k * 30.8, 20).Prop("cardboard_box_01", k * 24.2, 0, k * 23.0, 0);
                Crates(b, k * 13.4, k * 29.6, true); Crates(b, k * -14.6, k * 29.4, true); Berm(b, k * 13.2, k * 25.2, 2.0, true, 0.95); Berm(b, k * -12.0, k * 26.6, 2.0, false, 0.95);
            }
        }

        /// <summary>Cabos, varal de bandeirolas e canos aquecidos entre os módulos.</summary>
        private static void Overhead(LevelBuilder b)
        {
            foreach (double z in new[] { -12.2, 12.6 }) foreach (int k in new[] { -1, 1 }) { b.Pipe(V(k * 7.2, 3.1, z), V(k * 10.9, 3.1, z), 0.3, 0xc8ccc8); b.Pipe(V(k * 7.2, 2.82, z), V(k * 10.9, 2.82, z), 0.14, ORANGE); b.Deco(V(k * 9.05, 3.28, z), V(3.5, 0.08, 0.26), "snow"); foreach (double x in new[] { 7.9, 10.2 }) b.Deco(V(k * x, 3.0, z), V(0.08, 0.62, 0.4), "metalFlat", Tint(0x59626a)); }
            foreach (int k in new[] { -1, 1 }) { foreach (double x in new[] { -5.0, 5.4 }) b.Pipe(V(x, 3.12, k * 13.2), V(x, 3.12, k * 17.4), 0.26, 0xc8ccc8); for (double x = -26; x < 27; x += 9) b.Deco(V(x, 6.2, k * 15.8), V(8.9, 0.02, 0.02), "metalFlat", Tint(0x202224)); Bazaar.Bulbs(b, -9, k * 25, 9, k * 25, 3.9, 0.5); }
            foreach (int k in new[] { -1, 1 }) for (int i = 0; i < 9; i++) b.Deco(V(-7.2 + i * 1.8, 4.5 - Math.Sin((i + 0.5) / 9 * Math.PI) * 0.4, k * 29.2), V(0.26, 0.34, 0.02), "canvas", new SolidOpts { Tint = i % 3 == 0 ? ORANGE : i % 3 == 1 ? 0xe4e4dc : NAVY, Rz = 0.1 }); foreach (int k in new[] { -1, 1 }) b.Deco(V(0, 4.52, k * 29.2), V(18.6, 0.02, 0.02), "metalFlat", Tint(0x202224));
        }

        private static void Items(LevelBuilder b)
        {
            foreach (var (x, y, z, face, kind) in new[] { (-25.66, 0.0, -1.5, "e", "fire_extinguisher"), (-14.0, 0.0, -17.65, "n", "extinguisher_co2"), (-11.15, 3.4, 4.5, "w", "fire_extinguisher"), (6.85, 0.0, 4.5, "w", "fire_extinguisher"), (17.7, 0.0, 10.5, "w", "extinguisher_co2") }) Clutter.Extinguisher(b, x, y, z, face, kind);
            foreach (var (x, y, z) in new[] { (-12.6, 0.0, 2.6), (-3.0, 0, 7.4), (24.8, 0, 7.8), (-27.2, 0, -14.6), (27.4, 0, 22.0), (-1.6, 0, -22.8) }) b.Pickup(PickupKind.Ammo, x, y, z);
            foreach (var (x, y, z) in new[] { (-3.6, 0.0, -5.0), (13.0, 0, 20.8), (-24.6, 0, -11.6), (13.0, 0, -10.6), (-23.0, U, 11.8) }) b.Pickup(PickupKind.Health, x, y, z);
            foreach (var (x, y, z) in new[] { (-22.4, U, 4.6), (21, U, 9.4), (0, 0, -1.2) }) b.Pickup(PickupKind.Armor, x, y, z);
        }
    }
}
