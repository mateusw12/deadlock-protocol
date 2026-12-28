using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;
using static Deadlock.Core.Alpine;

namespace Deadlock.Core
{
    /// <summary>
    /// Cidade destruída, 160 x 120 m, para Conquista com até 16 por time. As metades são espelhadas em X (os tempos de chegada ficam iguais):
    /// hospital e metrô a oeste, praça ao meio, banco e posto a leste. Prédios arruinados com térreo mobiliado, entulho e carcaças fecham as ruas.
    /// Planta em docs/unity/fases/ruins.svg.
    /// </summary>
    public static class ArenaRuins
    {
        private static readonly int[] Sides = { -1, 1 }; private const int TRIM = RuinsKit.TRIM;

        /// <summary>
        /// Modo Bomba, só na metade leste (da base oeste o ataque levaria mais de 30 s): o ataque nasce na praça, a defesa na base leste.
        /// A na travessa do Banco Central, B no tanque do Posto. Áreas escolhidas por tempo de chegada, abrigo, linhas de visão e partidas só de bots:
        /// pontos mais afastados um do outro (Banco e bombas do Posto) davam 7 a 8 vitórias do ataque em cada 10.
        /// </summary>
        public static readonly Arena Bomb = new Arena(
            new BySite<Area>(new Area(33, -18.5f, 43, -9.5f), new Area(43, 19.5f, 53, 28.5f)),
            new BySide<Area>(new Area(-12, 3, 0, 17), new Area(67.5f, -6, 77.5f, 10)));

        /// <summary>Só para medir e desenhar a Conquista; as áreas da Bomba são as de Bomb, por isso fica fora de ArenaPlans.</summary>
        public static readonly ArenaPlan Plan = new ArenaPlan
        {
            Id = "ruins",
            Arena = new Arena(
                new BySite<Area>(new Area(-8, -10, 8, 10), new Area(34, 26, 44, 38)),
                new BySide<Area>(new Area(-78, -10, -68, 10), new Area(68, -10, 78, 10))),
            Lanes = new[]
            {
                new Lane("Norte: hospital, avenida de cima e banco", V(-60, 0, -36), V(-40, 0, -34), V(-18, 0, -34), V(0, 0, -34), V(18, 0, -34), V(40, 0, -34), V(60, 0, -36)),
                new Lane("Centro: praça", V(-58, 0, 7), V(-36, 0, 1), V(-10, 0, 0), V(0, 0, 8), V(10, 0, 0), V(36, 0, 1), V(58, 0, 7)),
                new Lane("Sul: metrô, fundos e posto", V(-60, 0, 32), V(-38, 0, 33), V(-16, 0, 34), V(0, 0, 33), V(16, 0, 34), V(38, 0, 33), V(60, 0, 32)),
            },
            // Tirados de ArenaSurvey.Scatter.
            Solo = new[]
            {
                V(-7.75, 0, 53.75), V(-58.25, 0, -2.25), V(58.25, 0, -2.25), V(44.75, 0, 56.75), V(-23.75, 0, -58.25), V(47.25, 0, -58.25), V(22.25, 0, -21.75), V(-18.25, 0, -9.25),
                V(-47.75, 0, 57.75), V(24.25, 0, 18.75), V(-78.75, 0, -58.75), V(11.75, 0, -56.75), V(-78.25, 0, 32.75), V(76.75, 0, 33.25), V(-8.75, 0, 21.25), V(78.75, 0, -36.75),
                V(-54.75, 0, -35.75), V(-2.25, 0, -32.75), V(-38.25, 0, 28.25), V(19.25, 0, 58.25), V(-78.75, 0, -18.75), V(-27.25, 0, -32.25), V(50.25, 0, 26.25), V(50.75, 0, -29.75),
                V(78.75, 0, -12.75), V(-77.25, 0, 11.25), V(-25.75, 0, 12.75), V(8.25, 0, 35.75), V(9.75, 0, 0.25), V(68.25, 0, 17.25), V(35.25, 0, 0.25), V(-6.25, 0, -57.25),
            },
            Callouts = new[]
            {
                new Callout("Base oeste", "West base", -73, 0, 0), new Callout("Base leste", "East base", 73, 0, 0),
                new Callout("Hospital", "Hospital", -40, 0, -34), new Callout("Metrô", "Subway", -38, 0, 32), new Callout("Praça", "Square", 0, 0, -8),
                new Callout("Banco", "Bank", 40, 0, -34), new Callout("Posto", "Gas station", 38, 0, 32), new Callout("Avenida norte", "North avenue", 0, 0, -34),
                new Callout("Fundos", "Back lots", 0, 0, 33),
            },
        };

        public static LevelDef Ruins()
        {
            var b = new LevelBuilder();
            Ground(b); Borders(b); Blocks(b); Flags(b); Plaza(b); Bases(b); Cover(b); Screens(b); Lights(b); Street(b); Wires(b); Items(b);
            SiteFloor(b, 'A', Bomb.Sites.A, 0.04, 3.7, -1.5); SiteFloor(b, 'B', Bomb.Sites.B, 0.04, 3.4, 2);
            var def = b.Build(new LevelDef
            {
                Index = 7, Id = "ruins", Name = "Cidade Destruída", Place = "Centro velho · 17h40",
                Briefing = "O centro da cidade virou escombro. Prédios abertos, carcaças nas avenidas e cinco setores entre o hospital, a praça e o posto.",
                BoundsMin = V(-83, -1, -63), BoundsMax = V(83, 17, 63),
                Env = new LevelEnv
                {
                    Hdri = "kloofendal_48d_partly_cloudy_puresky", Sky = "kloofendal_48d_partly_cloudy_puresky", SkyIntensity = 0.9f, EnvIntensity = 2.4f, HasSun = true, SunDir = V(-0.62, -0.46, -0.3),
                    SunColor = 0xffd6a8, SunIntensity = 4.8f, FogColor = 0xb2aa9e, FogNear = 45, FogFar = 240, Background = 0xb0a494, Exposure = 1.14f, Fill = 0.6f, Shade = 2.6f, Indoor = 0.8f, Particles = "ash", Reverb = 0.8f, Ambience = "city",
                },
                StartP = V(-73, 0, 0), StartYaw = (float)(-Math.PI / 2),
            });
            def.Sectors.Add(Sector(b, "base-attack", "Base oeste", -73, 0, 8, -78, -10, -69, 10, 24));
            def.Sectors.Add(Sector(b, "hospital", "Hospital", -40, -34, 9, -45, -38, -35, -30, 16));
            def.Sectors.Add(Sector(b, "subway", "Estação do metrô", -38, 32, 9, -43, 28, -33, 36, 16));
            def.Sectors.Add(Sector(b, "square", "Praça da República", 0, 0, 10, -8, -10, 8, 10, 16));
            def.Sectors.Add(Sector(b, "bank", "Banco Central", 40, -34, 9, 35, -38, 45, -30, 16));
            def.Sectors.Add(Sector(b, "fuel", "Posto", 38, 32, 9, 33, 28, 43, 36, 16));
            def.Sectors.Add(Sector(b, "base-defense", "Base leste", 73, 0, 8, 69, -10, 78, 10, 24));
            return def;
        }

        private static SectorDef Sector(LevelBuilder b, string id, string name, double x, double z, float radius, double x0, double z0, double x1, double z1, int spawns) =>
            new SectorDef { Id = id, Name = name, P = V(x, 0, z), Radius = radius, Spawns = Spots(b, x0, z0, x1, z1, 0, spawns) };

        private static double Hash(double x, double z) { double v = Math.Sin(x * 12.9898 + z * 78.233) * 43758.5453; return v - Math.Floor(v); }

        private static void Ground(LevelBuilder b)
        {
            b.Block(-80, -1, -60, 80, 0, 60, "asphalt", Tint(0xb8b2a8));
            ArenaFinish.Patches(b, -78, -58, 78, 58, -0.002, "concreteWorn", 0x8f887c, 60);
            // Faixas gastas das duas avenidas e da travessa do meio.
            foreach (double z in new[] { -34.6, 33.6 }) for (double x = -72; x < 74; x += 9) CityStreets.Stripe(b, x, z, 3.4, 0.16);
            foreach (int s in Sides) foreach (double z in new[] { -37.5, -36.6, -35.7, 35, 35.9, 36.8 }) CityStreets.Stripe(b, s * 29.6, z, 2.6, 0.42);
            for (double z = -52; z < 56; z += 9) if (Math.Abs(z) > 14) CityStreets.Stripe(b, 0, z, 0.16, 3.2);
            foreach (var (x, z, r) in new[] { (-52.0, -31.5, 1.9), (-24.5, -40.5, 1.5), (9.5, -31.0, 1.8), (30.5, -41.5, 1.6), (53.0, -31.0, 1.4), (-34.0, -7.0, 1.7), (-13.0, 5.5, 1.3), (12.5, -5.5, 1.6), (35.0, 7.5, 1.4), (48.5, 16.0, 1.8), (-47.5, 18.0, 1.5), (-57.0, 29.5, 1.8), (-10.0, 37.0, 1.6), (12.0, 31.5, 1.4), (29.0, 38.5, 1.7), (57.0, 35.5, 1.9), (-36.0, 50.5, 1.6), (36.5, -49.0, 1.5), (72.0, -44.0, 1.8), (-71.0, 44.0, 1.7) }) RuinsKit.Crater(b, x, z, r);
            for (int i = 0; i < 46; i++) RuinsKit.Bits(b, -77 + Hash(i, 1.7) * 154, -57 + Hash(2.3, i) * 114, 0.9);
            // Mato nas rachaduras.
            for (int i = 0; i < 60; i++) { double h = Hash(i, 9.1); b.Prop(h < 0.2 ? "shrub_low" : "grass_tuft", -78 + Hash(i, 4.4) * 156, 0, -58 + Hash(6.2, i) * 116, h * 360, 0.6 + h * 0.6); }
            foreach (var (x, z) in new[] { (-55.0, -40.0), (-20.0, 30.0), (18.0, -38.0), (46.0, 8.0), (-44.0, 10.0), (12.0, 56.0), (64.0, -20.0), (-64.0, 26.0) }) ArenaFinish.Drain(b, x, z);
        }

        private static void Borders(LevelBuilder b)
        {
            foreach (double z in new[] { -60.2, 60.2 }) b.Block(-80.4, 0, z - 0.3, 80.4, 6, z + 0.3, "brickPale", Tint(0xa89c90));
            foreach (int k in Sides) b.Block(k * 80.2 - 0.3, 0, -59.9, k * 80.2 + 0.3, 6, 59.9, "brickPale", Tint(0xa89c90));
            // Muro: embasamento, pilares, capa quebrada, reboco caído e entulho no pé.
            foreach (int k in Sides)
            {
                b.Deco(V(0, 0.35, k * 59.86), V(159.6, 0.7, 0.12), "concreteDark", Tint(0xa8a296)); b.Deco(V(k * 79.86, 0.35, 0), V(0.12, 0.7, 119.4), "concreteDark", Tint(0xa8a296));
                for (int i = 0; i < 24; i++)
                {
                    double o = -76 + i * 6.6, h = Hash(i, k); b.Deco(V(o, 3, k * 59.82), V(0.6, 6, 0.24), "brickPale", Tint(0x9a8e82)); if (h > 0.2) b.Deco(V(o + 3.3, 6.12, k * 60.2), V(5.4 + h, 0.24, 0.86), "concrete", new SolidOpts { Tint = TRIM, Rz = (h - 0.6) * 0.02 });
                    // Reboco que sobrou no muro: placa grossa de borda quebrada.
                    if (h < 0.6) RuinsKit.Flake((q, y, d, w, hh, t, m, c) => b.Deco(V(q, y, k * (59.9 - d)), V(w, hh, t), m, Tint(c)), o + 2.3 + h * 2, 2.5 + h * 3, 1.9, 0.75 + h * 0.8, 0.015, "plaster", 0xb0a48e, h * 9, null, 0, 0.035);
                    if (i % 3 == 1) RuinsKit.Slope(b, o + 3, k * 59.8, 3.6, k > 0 ? 'n' : 's');
                    if (i > 16) continue; double q = -55 + i * 6.6; b.Deco(V(k * 79.82, 3, q), V(0.24, 6, 0.6), "brickPale", Tint(0x9a8e82)); if (h > 0.25) b.Deco(V(k * 80.2, 6.12, q + 3.3), V(0.86, 0.24, 5.4 + h), "concrete", new SolidOpts { Tint = TRIM, Rx = (h - 0.6) * 0.02 });
                    if (h > 0.5) RuinsKit.Flake((p, y, d, w, hh, t, m, c) => b.Deco(V(k * (79.9 - d), y, p), V(t, hh, w), m, Tint(c)), q + 3, 1.6 + h * 2, 2, 1.1, 0.015, "plaster", 0xb0a48e, h * 9, null, 0, 0.035); if (i % 3 == 0) RuinsKit.Slope(b, k * 79.8, q + 3, 3.4, k > 0 ? 'w' : 'e');
                }
            }
            // Fachadas partidas encostadas no muro; dali para fora é o entorno (RuinsYard).
            string[] mats = { "brickPale", "plaster", "plasterOchre", "concrete" }; int[] tints = { 0xc0ae9c, 0xb0a698, 0xb8a486, 0xa8a094 };
            for (int i = 0; i < 9; i++)
            {
                double x = -84 + i * 19.0; int q = i % 4, p = (i + 2) % 4;
                RuinsKit.Hulk(b, x, -76, x + 14, -64, 3 + i % 3, mats[q], tints[q], "s", false, 5.4); RuinsKit.Hulk(b, x + 3, 64, x + 16, 76, 3 + (i + 1) % 3, mats[p], tints[p], "n", false, 5.4);
            }
            for (int i = 0; i < 6; i++)
            {
                double z = -58 + i * 20.0; int q = (i + 1) % 4, p = (i + 3) % 4;
                RuinsKit.Hulk(b, -96, z, -84, z + 15, 3 + i % 2, mats[q], tints[q], "e", false, 5.4); RuinsKit.Hulk(b, 84, z + 2, 96, z + 17, 3 + (i + 1) % 2, mats[p], tints[p], "w", false, 5.4);
            }
        }

        private static void Blocks(LevelBuilder b)
        {
            foreach (int s in Sides)
            {
                void Solid(double a0, double z0, double a1, double z1, int floors, string mat, int tint, bool shops = false, string faces = "nsew")
                {
                    double x0 = Math.Min(s * a0, s * a1), x1 = Math.Max(s * a0, s * a1); RuinsKit.Hulk(b, x0, z0, x1, z1, floors, mat, tint, faces, shops); RuinsKit.Walk(b, x0, z0, x1, z1);
                    RuinsKit.Slope(b, (x0 + x1) / 2 + 1.5, z1 + 0.05, 4.2, 's'); RuinsKit.Slope(b, x0 - 0.05, (z0 + z1) / 2 - 1, 3.4, 'w'); RuinsKit.Slope(b, x1 + 0.05, (z0 + z1) / 2 + 1.4, 3.2, 'e');
                }
                void Open(double a0, double z0, double a1, double z1, string mat, int tint, RuinUse use) { double x0 = Math.Min(s * a0, s * a1), x1 = Math.Max(s * a0, s * a1); RuinsRooms.Shell(b, x0, z0, x1, z1, mat, tint, use); RuinsKit.Walk(b, x0, z0, x1, z1); }
                Solid(50, -58, 62, -46, 4, s < 0 ? "plaster" : "concrete", 0xb4aa9a, s > 0, "sew");
                Open(51, -28, 62, -16, "brickPale", 0xd8c8b8, s < 0 ? RuinUse.Clinic : RuinUse.Office);
                Open(52, -10, 62, 4, s < 0 ? "plaster" : "brick", 0xc8c0b4, s < 0 ? RuinUse.School : RuinUse.Office);
                Solid(50, 12, 62, 24, 3, s < 0 ? "concrete" : "brick", 0xb8ae9e, s < 0);
                Open(50, 40, 62, 52, "concrete", 0xc0bab0, s < 0 ? RuinUse.Depot : RuinUse.Workshop);
                Open(22, -56, 32, -44, "plasterOchre", 0xb8aa98, s < 0 ? RuinUse.Office : RuinUse.School);
                Open(20, -24, 32, -12, s < 0 ? "brick" : "brickPale", 0xd0c4b8, s < 0 ? RuinUse.Shop : RuinUse.Cafe);
                Solid(16, -7, 28, 5, 3, s < 0 ? "brick" : "plaster", 0xbcb0a0, true);
                Open(20, 12, 32, 22, "plaster", 0xbcb6aa, s < 0 ? RuinUse.Home : RuinUse.Shop);
                Open(18, 42, 30, 54, "brickPale", 0xc4b4a4, s < 0 ? RuinUse.Workshop : RuinUse.Depot);
                Solid(4, -52, 14, -40, 4, s < 0 ? "concrete" : "plasterOchre", 0xb0a898, true);
                Open(5, -27, 14, -15, "plasterBlue", 0xa8aaa8, s < 0 ? RuinUse.Cafe : RuinUse.Clinic);
                Open(6, 15, 14, 28, "brick", 0xc8b8a8, s < 0 ? RuinUse.Home : RuinUse.School);
                Solid(4, 39, 14, 52, 3, s < 0 ? "plaster" : "brickPale", 0xb8ac9c);
            }
        }

        /// <summary>Cada setor de fora da praça tem a sua cara: ambulâncias, entrada do metrô, fachada do banco e bombas do posto.</summary>
        private static void Flags(LevelBuilder b)
        {
            // Hospital: o prédio atrás, marquise com a cruz, tenda de triagem com macas e ambulâncias.
            RuinsKit.Hulk(b, -47, -57.5, -34.5, -48, 4, "plaster", 0xccc8bc, "sew"); RuinsKit.Walk(b, -47, -57.5, -34.5, -48, 1.2); RuinsKit.Slope(b, -44.6, -47.9, 3.4, 's');
            b.Block(-43, 2.9, -48, -38.4, 3.2, -46.2, "concrete", Tint(0xb0aca0)); foreach (double x in new[] { -42.7, -38.7 }) b.Block(x - 0.16, 0, -46.6, x + 0.16, 2.9, -46.28, "concrete", Tint(0xa8a498)); b.Deco(V(-40.7, 1.35, -47.97), V(3, 2.7, 0.05), "flat", Tint(RuinsKit.DARK)); b.Deco(V(-41.7, 1.2, -47.7), V(1.1, 2.3, 0.05), "paintedSteel", new SolidOpts { Tint = 0x9aa29c, Ry = 0.5 });
            b.Deco(V(-40.7, 3.7, -46.35), V(4.4, 0.85, 0.12), "paintedSteel", new SolidOpts { Tint = 0xc4c2b6, Rz = 0.04 }); foreach (bool up in new[] { true, false }) b.Deco(V(-42.2, 3.66, -46.27), up ? V(0.17, 0.6, 0.03) : V(0.6, 0.17, 0.03), "paintedSteel", Tint(0xa82a22)); foreach (double x in new[] { -41.2, -40.7, -40.2, -39.7, -39.2 }) b.Deco(V(x, 3.7, -46.27), V(0.3, 0.42, 0.03), "flat", Tint(0x3a4a5a));
            Canopy(b, -46, -41.5, -36, -38, 2.8, 0xc8c4ba, 4); foreach (double x in new[] { -46.0, -36.0 }) b.Deco(V(x, 1.75, -39.3), V(0.03, 2.1, 1.7), "canvas", new SolidOpts { Tint = 0xa8a898, Rz = 0.05 });
            RuinsKit.Wreck(b, -34.2, -25.8, true, 2); RuinsKit.Wreck(b, -46, -26, false, 2);
            foreach (double x in new[] { -44.5, -42.0, -39.5 }) { b.Deco(V(x, 0.5, -39.8), V(0.8, 0.1, 2), "canvas", Tint(0x8a9a8a)); b.Deco(V(x, 0.6, -40.55), V(0.6, 0.14, 0.4), "canvas", Tint(0xb0b4a8)); foreach (int k in Sides) { b.Deco(V(x + k * 0.38, 0.44, -39.8), V(0.04, 0.04, 2.1), "metalFlat", Tint(0x8a9092)); b.Deco(V(x, 0.22, -39.8 + k * 0.8), V(0.7, 0.44, 0.04), "metalFlat", Tint(0x5a5f62)); } b.Deco(V(x + 0.55, 0.95, -40.5), V(0.03, 1.9, 0.03), "metalFlat", Tint(0x8a9092)); b.Deco(V(x + 0.55, 1.75, -40.44), V(0.13, 0.22, 0.05), "canvas", Tint(0xc4ccc0)); }
            b.Prop("medical_box", -37, 0, -39.5).Prop("medical_box", -37.2, 0.1, -39.4, 40).Prop("medical_box", -43.3, 0, -40.6, 70);
            // Metrô: boca da estação com cobertura partida, escada, catracas, totem e mapa.
            Canopy(b, -44, 37, -36, 41, 2.7, 0x3f6a5a, 4); b.Deco(V(-37.2, 2.2, 39), V(2.6, 0.1, 3.8), "sheet", new SolidOpts { Tint = 0x3a5a4e, Rz = -0.5 });
            LowWall(b, -44, 37.4, -41, 37.4, "tilesGreen"); LowWall(b, -39, 37.4, -36, 37.4, "tilesGreen");
            for (int i = 0; i < 6; i++) { b.Deco(V(-40, 0.03 + i * 0.001, 37.6 + i * 0.55), V(2, 0.02, 0.3), "concreteDark", Tint(0x3a3834)); b.Deco(V(-40, 0.034 + i * 0.001, 37.78 + i * 0.55), V(2, 0.02, 0.05), "flat", Tint(0xb89a30)); } b.Deco(V(-40, 0.028, 39), V(2.3, 0.02, 3.7), "flat", Tint(0x1c1a18)); foreach (int k in Sides) b.Pipe(V(-40 + k * 1.2, 0.95, 37.5), V(-40 + k * 1.2, 0.95, 40.8), 0.05, 0x7a8280);
            foreach (double x in new[] { -43.2, -42.4, -41.6 }) { b.Deco(V(x, 0.5, 39.2), V(0.26, 1.0, 1.1), "paintedSteel", Tint(0x8a9290)); b.Deco(V(x + 0.3, 0.7, 39.2), V(0.36, 0.05, 0.05), "metalFlat", new SolidOpts { Tint = 0xb0b4b2, Rz = 0.3 }); }
            b.Deco(V(-44.05, 1.75, 38.9), V(0.06, 1.2, 1.7), "paintedSteel", Tint(0xb8b4a6)); b.Deco(V(-44.1, 1.75, 38.9), V(0.02, 1.0, 1.5), "flat", Tint(0x9aa8a0)); foreach (var (h, c) in new[] { (0.25, 0xa83a2a), (-0.05, 0x2a5a8a), (-0.3, 0x3a7a4a) }) b.Deco(V(-44.115, 1.75 + h, 38.9), V(0.01, 0.05, 1.3), "flat", new SolidOpts { Tint = c, Rx = h });
            b.Cyl(V(-34.9, 1.9, 40.6), 0.16, 3.8, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = 0x3f4a48, Rz = 0.09 }); b.Deco(V(-35.1, 3.9, 40.6), V(1.1, 1.1, 0.16), "paintedSteel", new SolidOpts { Tint = 0x2a4a7a, Rz = 0.09 }); foreach (int f in Sides) { foreach (int k in Sides) { b.Deco(V(-35.1 + k * 0.32, 3.9, 40.6 + f * 0.09), V(0.13, 0.76, 0.02), "flat", new SolidOpts { Tint = 0xd8d4c4, Rz = 0.09 }); b.Deco(V(-35.1 + k * 0.15, 4.02, 40.6 + f * 0.092), V(0.12, 0.5, 0.02), "flat", new SolidOpts { Tint = 0xd8d4c4, Rz = 0.09 + k * -0.55 }); } }
            // Banco: o prédio atrás, colunata com frontão partido, uma coluna no chão e cofres arrombados.
            RuinsKit.Hulk(b, 34.5, -57.5, 47, -48, 3, "plasterClean", 0xc8c0b0, "sew"); RuinsKit.Walk(b, 34.5, -57.5, 47, -48, 1.2); RuinsKit.Slope(b, 44.4, -47.9, 3.4, 's'); b.Deco(V(40.6, 1.6, -47.96), V(2.6, 3.1, 0.06), "flat", Tint(RuinsKit.DARK)); b.Deco(V(39.6, 1.5, -47.6), V(1.2, 2.9, 0.1), "woodDark", new SolidOpts { Tint = 0x9a7a5a, Ry = -0.6 });
            foreach (double x in new[] { 34.0, 37.0, 43.0, 46.0 }) { b.Cyl(V(x, 1.9, -41.5), 0.9, 3.8, "plasterClean", Tint(0xd8d0c0)); b.Block(x - 0.6, 3.8, -42.1, x + 0.6, 4.1, -40.9, "plasterClean", Tint(0xd8d0c0)); b.Deco(V(x, 0.12, -41.5), V(1.2, 0.24, 1.2), "concrete", Tint(0xc8c0b0)); b.Cyl(V(x, 0.32, -41.5), 1.04, 0.16, "concrete", new SolidOpts { Collider = SolidCollider.None, Tint = 0xc8c0b0 }); }
            foreach (var (x, w, t) in new[] { (35.5, 4.2, 0.0), (44.5, 4.2, 0.02) }) { b.Deco(V(x, 4.45, -41.5), V(w, 0.7, 1.1), "concrete", new SolidOpts { Tint = 0xc8c0b0, Rz = t }); b.Deco(V(x, 4.86, -41.5), V(w + 0.3, 0.14, 1.4), "concrete", new SolidOpts { Tint = 0xb8b0a0, Rz = t }); } b.Deco(V(40.2, 0.5, -43.2), V(3.0, 0.7, 1.1), "concrete", new SolidOpts { Tint = 0xc8c0b0, Rz = 0.18, Ry = 0.3 });
            b.Cyl(V(40, 0.45, -41), 0.9, 4, "plasterClean", new SolidOpts { Rz = Math.PI / 2, Tint = 0xc8c0b0 });
            b.Block(48, 0, -40, 49, 1.6, -38.4, "paintedSteel", Tint(0x3a4246)); b.Deco(V(47.96, 0.85, -39.2), V(0.04, 1.3, 1.3), "flat", Tint(RuinsKit.DARK)); b.Deco(V(47.6, 0.85, -40.1), V(0.7, 1.3, 0.12), "paintedSteel", new SolidOpts { Tint = 0x4a5458, Ry = 0.4 }); b.Cyl(V(47.5, 0.95, -40.2), 0.3, 0.08, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Rx = Math.PI / 2, Tint = 0xa8a49a }); for (int i = 0; i < 12; i++) b.Deco(V(46.2 + Hash(i, 3) * 2, 0.026 + i * 0.0006, -39.6 + Hash(3, i) * 2.2), V(0.16, 0.003, 0.08), "flat", new SolidOpts { Tint = 0x8a9a7a, Ry = i * 1.7, CastShadow = false });
            // Posto: cobertura com um lado no chão, bombas, totem de preços e um tanque.
            Canopy(b, 32, 37.5, 44, 41.5, 3.6, 0xb85a20, 4); b.Deco(V(38, 3.66, 37.46), V(12.2, 0.55, 0.1), "paintedSteel", Tint(0xc8c0b0)); b.Deco(V(38, 3.66, 37.4), V(12.2, 0.16, 0.03), "paintedSteel", Tint(0xb84a1e)); b.Deco(V(42.6, 2.9, 39.5), V(2.6, 0.08, 3.6), "sheet", new SolidOpts { Tint = 0x9a5a34, Rz = -0.62 });
            foreach (double x in new[] { 35.0, 38.0, 41.0 })
            {
                b.Block(x - 0.3, 0, 38.9, x + 0.3, 1.5, 39.5, "paintedSteel", Tint(x == 38 ? 0x4a3a30 : 0xc8401e)); b.Deco(V(x, 0.07, 39.2), V(1.3, 0.14, 1.5), "concrete", Tint(0xb0a89a)); b.Deco(V(x, 1.62, 39.2), V(0.7, 0.24, 0.66), "paintedSteel", Tint(0xc4bcac));
                foreach (int k in Sides) { b.Deco(V(x, 1.15, 39.2 + k * 0.31), V(0.36, 0.3, 0.02), "windowDark"); b.Deco(V(x, 0.62, 39.2 + k * 0.31), V(0.46, 0.5, 0.02), "flat", Tint(0xd0c8b8)); b.Deco(V(x + 0.34, 0.95, 39.2 + k * 0.14), V(0.06, 0.3, 0.08), "rubber", Tint(0x22201e)); } RuinsKit.Cable(b, V(x + 0.36, 0.9, 39.1), V(x + 0.7, 0.05, 38.6), 0.1, 3);
            }
            b.Cyl(V(31.4, 2.4, 42.6), 0.2, 4.8, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Tint = 0x6a6e6a, Rz = -0.06 }); b.Deco(V(31.6, 4.6, 42.6), V(1.7, 2.2, 0.24), "paintedSteel", new SolidOpts { Tint = 0xb85a20, Rz = -0.06 }); foreach (int f in Sides) for (int i = 0; i < 3; i++) b.Deco(V(31.56 + i * 0.03, 5.1 - i * 0.55, 42.6 + f * 0.13), V(1.3, 0.38, 0.02), "flat", new SolidOpts { Tint = i == 0 ? 0xd8d0bc : 0x1c1a18, Rz = -0.06 });
            b.Deco(V(38, 0.0165, 36.4), V(3.4, 0.004, 1.9), "flat", new SolidOpts { Tint = 0x2a2622, CastShadow = false });
            b.Cyl(V(47, 1, 27), 1.8, 4.4, "rustSteel", new SolidOpts { Rx = Math.PI / 2, Tint = 0xb0a090 }); foreach (int k in Sides) { b.Deco(V(47, 0.3, 27 + k * 1.4), V(1.5, 0.6, 0.22), "concrete", Tint(0xa8a090)); b.Cyl(V(47, 1, 27 + k * 1.1), 1.84, 0.1, "paintedSteel", new SolidOpts { Collider = SolidCollider.None, Rx = Math.PI / 2, Tint = 0x6a5a4a }); } b.Cyl(V(47, 1.98, 27), 0.5, 0.2, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x5a5a54 });
            foreach (int s in Sides)
            {
                // Abrigo dentro do próprio setor, em volta da bandeira.
                LowWall(b, s * 37, -36.5, s * 37, -33, "brickPale"); LowWall(b, s * 41.5, -31, s * 44.5, -31, "brickPale");
                RuinsKit.Pile(b, s * 43, -36, false, true); Barriers(b, s * 36, -31.5, 2, true);
                LowWall(b, s * 35, 31, s * 35, 34.5, "brickPale"); LowWall(b, s * 39.5, 29.5, s * 42.5, 29.5, "brickPale");
                Crates(b, s * 41, 34, true, 0, false); Barriers(b, s * 36.5, 36.5, 2, true);
                Sandbags(b, s * 36, -28, 3, true); Sandbags(b, s * 45, -34, 3, false); Sandbags(b, s * 33, 28, 3, false); Sandbags(b, s * 44, 34, 3, false); Sandbags(b, s * 38, 25, 3, true);
                RuinsKit.Pile(b, s * 47, -30, true, true); RuinsKit.Pile(b, s * 34, -39.4, true, false); Crates(b, s * 46.5, 39, false);
            }
        }

        private static void Sandbags(LevelBuilder b, double x, double z, double len, bool alongX) => Kit.Sandbags(b, x, z, len, alongX, 3);

        private static void Plaza(LevelBuilder b)
        {
            b.Deco(V(0, 0.022, 0), V(31, 0.008, 27), "pavers", new SolidOpts { Tint = 0xa8a094, CastShadow = false });
            // Monumento partido.
            b.Block(-2.2, 0, -2.2, 2.2, 0.6, 2.2, "plasterClean"); b.Block(-1.5, 0.6, -1.5, 1.5, 1.9, 1.5, "plasterClean"); b.Block(-0.65, 1.9, -0.65, 0.65, 4.6, 0.65, "concrete");
            b.Box(V(3.6, 0.5, 2.6), V(3.4, 0.9, 1.0), "concrete", new SolidOpts { Ry = 0.5 });
            RuinsKit.Bits(b, 2.8, -3, 1); RuinsKit.Bits(b, -3, 2.8, 1); RuinsKit.Bits(b, 5.2, 3.6, 1.2);
            // Pedestal com placa e degraus partidos; bancos da praça revirados e chafariz seco.
            foreach (int k in Sides) { b.Deco(V(0, 1.25, k * 1.52), V(1.5, 0.7, 0.05), "metalFlat", Tint(0x6a5a3a)); b.Deco(V(k * 1.52, 1.3, 0), V(0.05, 0.9, 2.2), "concrete", Tint(0xb0a898)); b.Deco(V(0, 1.95, k * 1.5), V(3.2, 0.14, 0.2), "concrete", Tint(0xc0b8a8)); b.Deco(V(k * 1.5, 1.95, 0), V(0.2, 0.14, 2.8), "concrete", Tint(0xc0b8a8)); b.Deco(V(0, 0.16, k * 2.45), V(5.4, 0.32, 0.5), "concrete", Tint(0xb0a898)); }
            b.Deco(V(0.05, 4.75, 0), V(0.9, 0.5, 0.8), "concrete", new SolidOpts { Rz = 0.35, Ry = 0.4 }); RuinsKit.Rebars(b, 0, 4.7, 0, 0.5, 0.6, 3, 0.8); b.Deco(V(5.3, 0.35, 3.5), V(0.8, 0.7, 0.8), "concrete", new SolidOpts { Ry = 0.9, Rx = 0.4 });
            foreach (int s in Sides)
            {
                RuinsKit.Slope(b, s * 10 + 0.18, -6.5, 2.6, 'e'); RuinsKit.Slope(b, s * 10 - 0.18, 6.2, 2.4, 'w'); for (int i = 0; i < 3; i++) b.Deco(V(s * (8.6 - i * 0.03), 0.08 + i * 0.1, -s * 11.4), V(1.7, 0.05, 0.13), "wood", new SolidOpts { Tint = RuinsKit.WOOD, Ry = 0.5 + i * 0.1, Rx = 0.4 * i });
                LowWall(b, s * 10, -9, s * 10, -4, "concreteWorn"); LowWall(b, s * 10, 4, s * 10, 9, "concreteWorn");
                LowWall(b, s * 3, s * 11, s * 7, s * 11, "concreteWorn");
                b.Prop("tree_c", s * 13.3, 0, s * 10.7, s > 0 ? 100 : -130, 0.75).Prop("planter_box_02", s * 7, 0, -s * 7).Prop("bench", s * 6, 0, s * 6, s * 45);
            }
        }

        private static void Bases(LevelBuilder b)
        {
            foreach (int k in Sides)
            {
                double wall = k * 66;
                b.Wall(wall, -16, wall, 16, 0, 3.4, "concrete", new SolidOpts { T = 0.6, Gaps = new[] { Hole(5, 9, 3.4), Hole(23, 27, 3.4) } });
                foreach (double z in new[] { -16.0, 16 }) b.Wall(Math.Min(wall + k * 0.3, k * 79.9), z, Math.Max(wall + k * 0.3, k * 79.9), z, 0, 3.4, "concrete", new SolidOpts { T = 0.6, Gaps = new[] { Hole(4, 8, 3.4) } });
                // Acabamento do muro da base: capa, embasamento, listras do time, marcas de bala e arame no alto.
                foreach (var (a, c) in new[] { (-16.0, -11.0), (-7.0, 7.0), (11.0, 16.0) })
                {
                    double m = (a + c) / 2, len = c - a; b.Deco(V(wall, 3.45, m), V(0.78, 0.12, len + 0.1), "concrete", Tint(TRIM)); b.Deco(V(wall, 0.25, m), V(0.72, 0.5, len), "concreteDark", Tint(0xa8a296)); b.Deco(V(wall, 1.9, m), V(0.62, 0.34, len - 0.3), "paintedSteel", Tint(k < 0 ? 0x8a4a3a : 0x4a6a52));
                    foreach (int f in Sides) { double o = m + f * len * 0.24; b.Deco(V(wall + f * 0.306, 2.5, o), V(0.012, 0.7, 0.9), "brick", new SolidOpts { Tint = 0xa89484, Rx = 0.4 + Hash(o, k) }); b.Deco(V(wall + f * 0.306, 1.1, o + 0.7), V(0.012, 0.5, 0.6), "brick", new SolidOpts { Tint = 0xa89484, Rx = Hash(k, o) }); }
                    foreach (double h in new[] { 3.7, 3.95 }) b.Deco(V(wall, h, m), V(0.02, 0.02, len), "metalFlat", Tint(0x4a4640)); for (double o = a + 0.3; o < c; o += 2.6) b.Deco(V(wall, 3.75, o), V(0.05, 0.6, 0.05), "metalFlat", new SolidOpts { Tint = 0x4a4640, Rz = k * 0.2 });
                }
                RuinsKit.Slope(b, wall - k * 0.35, -5, 3.6, k > 0 ? 'w' : 'e'); RuinsKit.Slope(b, wall - k * 0.35, 13.4, 3, k > 0 ? 'w' : 'e');
                // Mesa de comando debaixo da lona, com mapa e rádio.
                foreach (double z in new[] { -9.0, 9.0 }) Barriers(b, k * 62.5, z, 4, false);
                LowWall(b, k * 62.8, -3.5, k * 62.8, 3.5, "concrete", 2.4);
                b.Deco(V(k * 74.6, 0.76, 14.4), V(1.7, 0.06, 0.8), "wood", Tint(RuinsKit.WOOD)); foreach (int q in Sides) b.Deco(V(k * 74.6 + q * 0.7, 0.37, 14.4), V(0.06, 0.74, 0.7), "wood", Tint(0x6a543c)); b.Deco(V(k * 74.4, 0.797, 14.4), V(0.9, 0.012, 0.6), "canvas", Tint(0xb8ac88)); b.Deco(V(k * 75.1, 0.92, 14.5), V(0.34, 0.24, 0.24), "paintedSteel", Tint(0x4a5440)); b.Deco(V(k * 75.2, 1.4, 14.5), V(0.015, 0.8, 0.015), "metalFlat", Tint(0x3a3a38));
                Canopy(b, Math.Min(k * 73, k * 79.6), 11, Math.Max(k * 73, k * 79.6), 15.4, 2.8, 0x586048, 4);
                Crates(b, k * 76, -12.5, true); Crates(b, k * 76, 13, false); Kit.Sandbags(b, k * 68.5, 0, 4, false, 3);
                b.Prop("ammo_crate", k * 78.6, 0, -6, 90).Prop("wooden_military_crate", k * 78.6, 0, 5, 90).Prop("portable_generator", k * 71, 0, 14);
                // Bandeira do time.
                b.Cyl(V(k * 78, 3, 9), 0.14, 6, "metalFlat", Tint(0x70767a));
                b.Deco(V(k * 77.2, 5.3, 9), V(1.5, 0.95, 0.04), "canvas", Tint(k < 0 ? 0xc0452e : 0x2f7a46));
            }
        }

        /// <summary>Abrigos soltos nos trechos abertos.</summary>
        private static void Cover(LevelBuilder b)
        {
            foreach (int s in Sides)
            {
                foreach (var (x, z) in new[] { (12.0, -34.0), (27.0, -37.0), (56.0, -34.0), (17.0, 33.0), (27.0, 35.0), (57.8, 33.0), (38.0, -6.0), (45.0, 12.0), (38.0, -18.0), (16.0, -52.0), (45.0, 51.0), (36.0, 52.0), (40.0, -52.0), (70.0, -36.0), (70.0, 34.0) })
                {
                    // Escombro alto, carro queimado ou escombro baixo; caixotes só perto das bases, onde alguém os trouxe.
                    bool tall = Hash(x, z) > 0.5, ax = Hash(z, x) > 0.5;
                    if (x > 69) Crates(b, s * x, z, tall, 0, ax); else if (tall || Hash(x + z, 3) < 0.4) RuinsKit.Pile(b, s * x, z, ax, tall); else RuinsKit.Car(b, s * x, z, ax);
                }
                foreach (var (x, z) in new[] { (33.0, -2.0), (47.0, -2.0), (9.0, -56.0), (9.0, 56.0), (68.0, -52.0), (68.0, 48.0), (36.0, 13.0), (48.0, -16.0), (70.0, -24.0), (70.0, 24.0) })
                    Barriers(b, s * x, z, 2, Hash(x, z) > 0.5);
                foreach (var (x, z) in new[] { (15.0, -44.0), (48.0, -50.0), (36.0, 45.0), (13.0, 53.0), (64.0, 8.0), (34.0, 8.0) }) b.Prop("barrel_01", s * x, 0, z).Prop("barrel_03", s * (x + 0.8), 0, z + 0.3, 30);
                foreach (var (x, z) in new[] { (33.0, -12.5), (49.0, 46.0), (15.0, 12.0), (63.0, -44.0), (2.5, -46.0), (19.0, 30.0) }) b.Prop("trashbag", s * x, 0, z).Prop("trashbag", s * (x + 0.5), 0, z + 0.3, 50).Prop("trash_can_rust", s * x, 0, z - 0.9, 10);
            }
        }

        /// <summary>
        /// Anteparos altos que fecham as linhas longas e a vista de um setor para o outro. As posições saíram de
        /// ConquestLayoutTests.SugereAnteparos (x, z, ao longo de X) e o tipo se reveza.
        /// </summary>
        private static void Screens(LevelBuilder b)
        {
            var at = new (double X, double Z, bool AlongX)[]
            {
                (0, -34, false), (0, 32, false), (39, 2, true), (-42, 0, true), (0, 8, false), (3, -10, false),
                (0, 54, false), (-21, 36, false), (-24, -32, false), (45, 6, true), (-9, 2, true), (24, -34, false),
                (33, 6, true), (0, 16, true), (-45, 8, true), (-30, -38, false), (-36, 4, true), (-30, 28, false),
                (72, -6, true), (48, 34, false), (30, -30, false), (-72, 8, true), (9, -2, true), (63, -30, true),
                (42, -20, false), (-15, -12, true), (-45, 24, true), (18, 14, false), (0, -26, true), (24, 36, false),
                (-54, -40, false), (15, -12, true), (-45, -16, false), (-42, 54, false), (51, -40, false), (-51, 34, false),
                (-18, 20, false), (42, 54, false), (69, 30, true), (-63, -30, true), (39, -12, true), (-18, -24, false),
                (42, 20, true), (30, 30, false), (-36, -12, false), (0, -54, false), (51, -12, true), (-27, 18, true),
                (-3, -16, false), (48, -24, false), (66, 26, true), (66, -42, false), (0, 0, false), (42, 44, true),
                (-66, 40, false), (21, 24, true), (-66, 26, true), (18, -38, false), (-39, 20, true), (0, 0, false),
                (-33, 44, false), (45, -8, true), (-75, -10, true), (33, 46, false), (-27, -16, true), (27, -16, true),
                (-45, -8, true), (-9, -32, false), (72, -20, true), (72, 6, false), (-9, 12, true), (-66, 54, false),
                (-9, -2, true), (0, 0, false), (27, -42, true), (-30, -6, false), (72, 22, true), (-27, 8, true),
                (-72, 30, true), (30, -6, false), (66, 40, false), (-54, -12, true), (0, 24, true), (51, 10, true),
                (18, -24, false), (-6, 34, false), (-75, -36, true), (57, -20, true), (-48, -36, false), (66, 54, false),
                (-33, 36, false), (36, -26, true), (39, 10, false), (6, -30, true), (-48, 28, true), (6, 30, true), (-39, 10, false), (-69, -30, false), (-42, 46, false), (63, -36, false),
            };
            // Entre a praça e a avenida de cima, para o hospital e o banco não verem a praça.
            foreach (int k in Sides) RuinsKit.Facade(b, k * 10, -13, true, "brickPale", 0xc0b0a0);
            // Faixas rentes aos muros norte e sul, que a busca não alcança.
            foreach (double x in new[] { -48.5, -18.0, 0.0, 19.0, 48.5 }) RuinsKit.Facade(b, x, -56.2, false, "brickPale", 0xc0b0a0); foreach (double x in new[] { -46.0, -16.0, 2.0, 16.0, 47.0 }) RuinsKit.Facade(b, x, 56.2, false, "concrete", 0xa8a298);
            for (int i = 0; i < at.Length; i++)
            {
                var (x, z, ax) = at[i]; if (x == 0 && z == 0) continue; // lugar tomado pelo hospital e pelo banco
                switch (i % 4)
                {
                    case 0: RuinsKit.Mound(b, x, z, ax); break;
                    case 1: RuinsKit.Facade(b, x, z, ax, "brickPale", 0xc0b0a0); break;
                    case 2: RuinsKit.Wreck(b, x, z, ax, i / 4 % 2); break;
                    default: RuinsKit.Facade(b, x, z, ax, "concrete", 0xa8a298); break;
                }
            }
        }

        private static void Lights(LevelBuilder b)
        {
            foreach (var (x, z) in new[] { (-56.0, -38.0), (-18.0, -38.0), (18.0, -30.0), (56.0, -38.0), (-56.0, 33.0), (-18.0, 36.0), (18.0, 31.0), (56.0, 33.0), (-13.0, -10.0), (13.0, 10.0) }) b.Prop("street_lamp_01", x, 0, z); // sem luz: a cidade está sem energia
            // Tambores com fogo nos cantos da praça.
            foreach (var (x, z) in new[] { (-12.0, 8.0), (12.0, -8.0) })
            {
                b.Prop("barrel_01", x, 0, z); b.Deco(V(x, 0.92, z), V(0.36, 0.1, 0.36), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false });
                b.Light(V(x, 1.4, z), 0xff8830, 40, new LightOpts { Range = 9, Flicker = true });
            }
        }

        /// <summary>Pontos de ônibus, pilhas de pneu e sucata encostados nos prédios fechados, só onde sobra lugar. Iguais nos dois lados, para a cobertura não pender.</summary>
        private static void Street(LevelBuilder b)
        {
            bool Free(double x, double z, double w, double d) => !b.Solids.Exists(s => s.Collider != SolidCollider.None && s.P.Y + s.S.Y / 2 > 0.1 && s.P.Y - s.S.Y / 2 < 2.5 && Math.Abs(s.P.X - x) < (s.S.X + w) / 2 && Math.Abs(s.P.Z - z) < (s.S.Z + d) / 2) && !b.Props.Exists(p => Math.Abs(p.P.X - x) < w / 2 + 0.4 && Math.Abs(p.P.Z - z) < d / 2 + 0.4);
            // Lugar pedido (lado leste), giro e o quanto pode correr rente à parede.
            foreach (var (id, x, z, alongX) in new[]
            {
                ("street_shelter", 22.0, 6.4, true), ("street_shelter", 9.0, -38.6, true), ("street_shelter", 56.0, 25.4, true), ("street_tires", 63.0, 15.0, false), ("street_tires", 15.0, -4.5, false), ("street_tires", 49.0, -55.0, false), ("street_tires", 3.0, 42.0, false), ("street_tires", 63.0, 43.0, false),
                ("street_junk", 11.0, 38.0, true), ("street_junk", 54.0, -45.0, true), ("street_junk", 29.2, -4.0, false), ("street_junk", 26.0, 41.0, true), ("street_junk", 63.2, -26.0, false), ("street_junk", 48.8, 21.0, false),
            })
            {
                double len = id == "street_shelter" ? 3.5 : id == "street_junk" ? 2.4 : 1.5, wide = id == "street_shelter" ? 1.9 : id == "street_junk" ? 1.7 : 1.5, w = alongX ? len : wide, d = alongX ? wide : len;
                for (int i = 0; i < 9; i++)
                {
                    double o = (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 0.9, px = x + (alongX ? o : 0), pz = z + (alongX ? 0 : o); if (!Free(px, pz, w + 0.1, d + 0.1) || !Free(-px, pz, w + 0.1, d + 0.1)) continue;
                    foreach (int s in Sides)
                    {
                        // As costas do abrigo ficam para a parede, que está do lado de menor z.
                        b.Model(id, V(s * px, 0, pz), () => { if (id == "street_shelter") b.Box(V(s * px, 1.2, pz - 0.8), V(3.4, 2.4, 0.16), "rustSteel"); else b.Box(V(s * px, 0.42, pz), V(w - 0.3, 0.84, d - 0.3), "rubber"); }, (alongX ? 0 : Math.PI / 2) + (id != "street_shelter" && Hash(s * px, pz) < 0.5 ? Math.PI : 0));
                    }
                    break;
                }
            }
        }

        /// <summary>Duas linhas de postes tortos ao longo das avenidas; alguns fios caíram.</summary>
        private static void Wires(LevelBuilder b)
        {
            var hard = b.Solids.FindAll(s => s.Collider != SolidCollider.None && s.P.Y + s.S.Y / 2 > 0.1 && s.P.Y - s.S.Y / 2 < 7);
            bool Free(double x, double z) => !hard.Exists(s => { double r = s.Ry != 0 || s.Rx != 0 || s.Rz != 0 ? Math.Max(s.S.X, Math.Max(s.S.Y, s.S.Z)) : 0; return Math.Abs(s.P.X - x) < Math.Max(s.S.X, r) / 2 + 0.7 && Math.Abs(s.P.Z - z) < Math.Max(s.S.Z, r) / 2 + 0.7; }) && !b.Props.Exists(p => Vec3.Flat(p.P, V(x, 0, z)) < 1.4f);
            foreach (double line in new[] { -29.2, 38.4 })
            {
                Vec3? last = null; int n = 0;
                for (double want = -70; want < 74; want += 20)
                {
                    double x = double.NaN, z = 0; foreach (double dz in new[] { 0, 0.8, -0.8, 1.6 }) { for (int i = 0; i < 9 && double.IsNaN(x); i++) { double t = want + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 0.8; if (Free(t, line + dz)) { x = t; z = line + dz; } } }
                    if (double.IsNaN(x)) continue; n++; double lean = n % 4 == 2 ? 0.3 : 0.03 + Hash(x, z) * 0.09; Vec3 tip = RuinsKit.Pole(b, x, z, lean, Hash(z, x) * 6.28);
                    if (last is Vec3 q) foreach (int k in Sides)
                    {
                        Vec3 side = V(0, 0.1, k * 0.65); if (n % 3 == 0 && k > 0) { RuinsKit.Cable(b, q + side, V(q.X + 5.5, 0.04, line + 1.6), 0.5, 5); RuinsKit.Cable(b, V(q.X + 5.5, 0.03, line + 1.6), V(q.X + 8, 0.03, line + 0.4), 0, 2); } else RuinsKit.Cable(b, q + side, tip + side, 1.0 + Hash(x, k) * 0.9, 6);
                    }
                    last = tip;
                }
            }
        }

        private static void Items(LevelBuilder b)
        {
            foreach (int s in Sides) foreach (var (k, x, z) in new[]
            {
                (PickupKind.Ammo, 44.0, -26.0), (PickupKind.Health, 56.0, -22.0), (PickupKind.Armor, 7.0, -37.0), (PickupKind.Ammo, 44.0, 22.0), (PickupKind.Health, 26.0, 33.0), (PickupKind.Ammo, 14.0, 5.0),
            }) b.Pickup(k, s * x, 0, z);
        }
    }
}
