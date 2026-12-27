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
        private static readonly int[] Sides = { -1, 1 };

        /// <summary>Só para medir e desenhar: a fase não serve ao modo Bomba, por isso fica fora de ArenaPlans.</summary>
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
            Ground(b); Borders(b); Blocks(b); Flags(b); Plaza(b); Bases(b); Cover(b); Screens(b); Lights(b); Items(b);
            var def = b.Build(new LevelDef
            {
                Index = 7, Id = "ruins", Name = "Cidade Destruída", Place = "Centro velho · 17h40",
                Briefing = "O centro da cidade virou escombro. Prédios abertos, carcaças nas avenidas e cinco setores entre o hospital, a praça e o posto.",
                BoundsMin = V(-83, -1, -63), BoundsMax = V(83, 17, 63),
                Env = new LevelEnv
                {
                    Hdri = "kloofendal_48d_partly_cloudy_puresky", Sky = "kloofendal_48d_partly_cloudy_puresky", SkyIntensity = 0.9f, EnvIntensity = 1.6f, HasSun = true, SunDir = V(-0.62, -0.46, -0.3),
                    SunColor = 0xffd6a8, SunIntensity = 4.8f, FogColor = 0xb0a494, FogNear = 45, FogFar = 240, Background = 0xb0a494, Exposure = 1.05f, Fill = 0.42f, Particles = "ash", Reverb = 0.8f, Ambience = "city",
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
            // Calçadas das avenidas, rentes ao chão.
            foreach (double z in new[] { -40.0, -30.5, 29.0, 38.0 }) b.Deco(V(0, 0.02, z), V(159, 0.008, 2.2), "pavers", new SolidOpts { Tint = 0xb0a89c, CastShadow = false });
            ArenaFinish.Patches(b, -78, -58, 78, 58, 0, "concreteWorn", 0x8f887c, 90);
            ArenaFinish.Patches(b, -78, -58, 78, 58, 0.004, "soil", 0x8a7a66, 60);
            for (int i = 0; i < 150; i++)
            {
                double x = -77 + Hash(i, 1.7) * 154, z = -57 + Hash(2.3, i) * 114;
                ArenaFinish.Rubble(b, x, z);
            }
            foreach (var (x, z) in new[] { (-55.0, -40.0), (-20.0, 30.0), (18.0, -38.0), (46.0, 8.0), (-44.0, 10.0), (12.0, 56.0), (64.0, -20.0), (-64.0, 26.0) }) ArenaFinish.Drain(b, x, z);
        }

        private static void Borders(LevelBuilder b)
        {
            foreach (double z in new[] { -60.2, 60.2 }) b.Block(-80.4, 0, z - 0.3, 80.4, 6, z + 0.3, "brickPale", Tint(0xa89c90));
            foreach (int k in Sides) b.Block(k * 80.2 - 0.3, 0, -59.9, k * 80.2 + 0.3, 6, 59.9, "brickPale", Tint(0xa89c90));
            // Quarteirões de fora, só para o horizonte.
            var styles = new[] { new FacadeStyle { Mat = "brickPale", Trim = 0x8f867a }, new FacadeStyle { Mat = "plaster", Trim = 0x7c766c }, new FacadeStyle { Mat = "concreteDark", Trim = 0x8a857c } };
            for (int i = 0; i < 9; i++)
            {
                double x = -84 + i * 19.0;
                Kit.Building(b, x, -76, x + 14, -64, 2 + i % 3, styles[i % 3], "s");
                Kit.Building(b, x + 3, 64, x + 16, 76, 2 + (i + 1) % 3, styles[(i + 1) % 3], "n");
            }
            for (int i = 0; i < 6; i++)
            {
                double z = -58 + i * 20.0;
                Kit.Building(b, -96, z, -84, z + 15, 2 + i % 3, styles[(i + 2) % 3], "e");
                Kit.Building(b, 84, z + 2, 96, z + 17, 2 + (i + 1) % 3, styles[i % 3], "w");
            }
        }

        private static void Blocks(LevelBuilder b)
        {
            var brick = new FacadeStyle { Mat = "brickPale", Trim = 0x9a9084 };
            var plaster = new FacadeStyle { Mat = "plaster", Trim = 0x86807a };
            var grey = new FacadeStyle { Mat = "concrete", Trim = 0x8a857c, Shops = true };
            foreach (int s in Sides)
            {
                void Solid(double a0, double z0, double a1, double z1, double floors, FacadeStyle st) => Kit.Building(b, Math.Min(s * a0, s * a1), z0, Math.Max(s * a0, s * a1), z1, floors, st);
                void Open(double a0, double z0, double a1, double z1, string mat, int tint, int use) => Shell(b, Math.Min(s * a0, s * a1), z0, Math.Max(s * a0, s * a1), z1, mat, tint, use);
                Solid(50, -58, 62, -46, 3, s < 0 ? plaster : grey);
                Open(51, -28, 62, -16, "brickPale", 0xd8c8b8, 0);
                Open(52, -10, 62, 4, s < 0 ? "plaster" : "brick", 0xc8c0b4, 1);
                Solid(50, 12, 62, 24, 2, s < 0 ? grey : brick);
                Open(50, 40, 62, 52, "concrete", 0xc0bab0, 3);
                Open(22, -56, 32, -44, "plasterOchre", 0xb8aa98, 1);
                Open(20, -24, 32, -12, s < 0 ? "brick" : "brickPale", 0xd0c4b8, 2);
                Solid(16, -7, 28, 5, 2, s < 0 ? brick : plaster);
                Open(20, 12, 32, 22, "plaster", 0xbcb6aa, 0);
                Open(18, 42, 30, 54, "brickPale", 0xc4b4a4, 3);
                Solid(4, -52, 14, -40, 3, s < 0 ? grey : plaster);
                Open(5, -27, 14, -15, "plasterBlue", 0xa8aaa8, 2);
                Open(6, 15, 14, 28, "brick", 0xc8b8a8, 0);
                Solid(4, 39, 14, 52, 2, s < 0 ? plaster : brick);
            }
        }

        /// <summary>
        /// Prédio arruinado: térreo aberto por quatro vãos, com janelas e mobília conforme o uso (0 moradia, 1 escritório, 2 loja, 3 depósito);
        /// em cima, paredes quebradas em alturas diferentes e um resto de laje.
        /// </summary>
        private static void Shell(LevelBuilder b, double x0, double z0, double x1, double z1, string mat, int tint, int use)
        {
            const double H = 3.2, T = 0.3; double lx = x1 - x0, lz = z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            Gap[] Side(double len)
            {
                var door = new Gap { A = len / 2 - 1.2, B = len / 2 + 1.2, Y1 = 2.5, Bare = true };
                if (len < 11) return new[] { Sill(1.2, 2.6), door, Sill(len - 2.6, len - 1.2) };
                return new[] { Sill(1.4, 3.2), door, Sill(len - 3.2, len - 1.4) };
            }
            b.Room(x0, z0, x1, z1, 0, H, mat, new RoomGaps { N = Side(lx), S = Side(lx), W = Side(lz), E = Side(lz) }, Tint(tint));
            // Alto quebrado: pedaços de 2 m, alguns com vão de janela.
            void Ragged(bool alongX, double line, double a, double z)
            {
                int n = (int)Math.Max(1, (z - a) / 2); double w = (z - a) / n;
                for (int i = 0; i < n; i++)
                {
                    double o = a + (i + 0.5) * w, h = Hash(o, line) * 3.6; if (h < 0.7) continue;
                    void Piece(double at, double len, double y0, double y1) => b.Box(alongX ? V(at, (y0 + y1) / 2, line) : V(line, (y0 + y1) / 2, at), alongX ? V(len, y1 - y0, T) : V(T, y1 - y0, len), mat, Tint(tint));
                    if (i % 2 == 1 && h > 2.3) { Piece(o - w * 0.36, w * 0.28, H, H + h); Piece(o + w * 0.36, w * 0.28, H, H + h); Piece(o, w * 0.44, H, H + 0.9); Piece(o, w * 0.44, H + 2.2, H + h); }
                    else { Piece(o, w, H, H + h); b.Deco(alongX ? V(o - w * 0.18, H + h + 0.14, line) : V(line, H + h + 0.14, o - w * 0.18), alongX ? V(w * 0.4, 0.28, T * 0.96) : V(T * 0.96, 0.28, w * 0.4), mat, Tint(tint)); }
                }
            }
            Ragged(true, z0, x0 - T / 2, x1 + T / 2); Ragged(true, z1, x0 - T / 2, x1 + T / 2); Ragged(false, x0, z0 + T / 2, z1 - T / 2); Ragged(false, x1, z0 + T / 2, z1 - T / 2);
            b.Block(x0 + 0.15, 2.96, z0 + 0.15, x1 - 0.15, 3.16, z0 + lz * 0.3, "concreteWorn", Tint(0xa8a298));
            // Ferragem à mostra na borda da laje e um pedaço caído.
            for (double x = x0 + 0.6; x < x1 - 0.5; x += 0.9) b.Deco(V(x, 3.02, z0 + lz * 0.3 + 0.16), V(0.03, 0.03, 0.34), "metalFlat", new SolidOpts { Tint = 0x5a3a2a, Rx = Hash(x, z0) * 0.8 });
            // Piso.
            b.Deco(V(cx, 0.014, cz), V(lx - T, 0.012, lz - T), use == 0 ? "woodFloor" : use == 1 ? "tilesOld" : use == 2 ? "tilesFloor" : "concreteWorn", new SolidOpts { Tint = 0x9c948a, CastShadow = false });
            // Mobília nos cantos, fora do caminho das portas.
            double ax = x0 + 1.1, bx = x1 - 1.1, az = z0 + 1.0, bz = z1 - 1.0;
            switch (use)
            {
                case 0:
                    b.Prop("cafe_table", ax + 0.5, 0, az + 0.6).Prop("cafe_chair", ax + 1.3, 0, az + 0.7, -80).Prop("cafe_chair", ax + 0.4, 0, az + 1.5, 190);
                    b.Prop("drawer_cabinet", bx - 0.2, 0, z0 + 0.45).Prop("wooden_crate_01", ax, 0, bz).Prop("television_02", ax, 0.35, bz, 160).Prop("potted_plant_02", bx, 0, bz);
                    b.Deco(V(bx - 1.4, 0.3, bz - 0.1), V(2, 0.36, 0.9), "canvas", Tint(0x6a5648)).Deco(V(bx - 1.4, 0.62, bz + 0.3), V(2, 0.6, 0.18), "canvas", Tint(0x5a483c));
                    b.Clip(bx - 2.4, 0, bz - 0.55, bx - 0.4, 0.6, bz + 0.4, SolidCollider.World);
                    break;
                case 1:
                    b.Prop("metal_office_desk", ax + 0.8, 0, az + 0.2).Prop("classic_laptop", ax + 0.8, 0.79, az + 0.2, 10).Prop("cafe_chair", ax + 0.8, 0, az + 1.2, 180);
                    b.Prop("metal_office_desk", bx - 0.8, 0, bz - 0.2, 180).Prop("cafe_chair", bx - 0.8, 0, bz - 1.2);
                    b.Prop("drawer_cabinet", bx - 0.2, 0, z0 + 0.45).Prop("cardboard_box_01", ax, 0, bz).Prop("cardboard_box_01", ax + 0.55, 0, bz - 0.1, 30).Prop("cardboard_box_01", ax + 0.2, 0.35, bz, 70).Prop("potted_plant_02", ax, 0, bz - 1);
                    break;
                case 2:
                    b.Prop("steel_frame_shelves_01", ax, 0, z0 + 0.45).Prop("steel_frame_shelves_01", ax + 1.2, 0, z0 + 0.45).Prop("steel_frame_shelves_01", bx, 0, z1 - 0.45, 180);
                    b.Prop("plastic_crate_02", bx, 0, az).Prop("plastic_crate_02", bx - 0.6, 0, az + 0.1, 25).Prop("plastic_crate_02", bx - 0.2, 0.26, az, 60).Prop("cardboard_box_01", ax, 0, bz).Prop("wooden_crate_01", ax + 1, 0, bz, 15);
                    break;
                default:
                    b.Prop("barrel_01", ax, 0, az).Prop("barrel_03", ax + 0.75, 0, az + 0.1).Prop("wooden_crate_01", bx, 0, az).Prop("wooden_crate_01", bx, 0.35, az, 20);
                    b.Prop("worn_metal_rack", ax, 0, z1 - 0.5, 180).Prop("wooden_crate_02", bx, 0, bz - 0.2).Prop("cardboard_box_01", ax + 1.1, 0, bz).Prop("plastic_crate_02", bx - 1, 0, bz);
                    break;
            }
            ArenaFinish.Rubble(b, bx + 0.3, cz + lz * 0.28); ArenaFinish.Rubble(b, ax - 0.3, cz - lz * 0.22); ArenaFinish.Rubble(b, cx + lx * 0.25, z1 - 0.6);
            // Luz do céu pelo rombo e uma lâmpada falhando sob a laje.
            b.Shaft(V(cx + lx * 0.15, 4.2, cz + lz * 0.1), V(-0.45, -0.85, -0.25), 4.6, 1.6, 2.6, 0xffdcb0, 0.07);
            b.Light(V(cx, 2.6, z0 + lz * 0.18), 0xffc890, 14, new LightOpts { Range = 7, Flicker = use % 2 == 0 });
        }

        /// <summary>Cada setor de fora da praça tem a sua cara: ambulâncias, entrada do metrô, fachada do banco e bombas do posto.</summary>
        private static void Flags(LevelBuilder b)
        {
            // Hospital: tenda de triagem e ambulâncias.
            Canopy(b, -46, -41.5, -36, -38, 2.8, 0xc8c4ba, 4);
            Wreck(b, -34.2, -27, 0, true, 0xc8c6c0, 0xb02a20); Wreck(b, -46, -26, 0, false, 0xc8c6c0, 0xb02a20);
            foreach (double x in new[] { -44.5, -42.0, -39.5 }) b.Deco(V(x, 0.45, -39.8), V(0.8, 0.14, 2), "canvas", Tint(0x8a9a8a)).Deco(V(x, 0.2, -39.8), V(0.6, 0.36, 1.8), "metalFlat", Tint(0x5a5f62));
            b.Prop("medical_box", -37, 0, -39.5).Prop("medical_box", -37.2, 0.1, -39.4, 40);
            // Metrô: boca da estação com cobertura e grades.
            Canopy(b, -44, 37, -36, 41, 2.7, 0x3f6a5a, 4);
            LowWall(b, -44, 37.4, -41, 37.4, "tilesGreen"); LowWall(b, -39, 37.4, -36, 37.4, "tilesGreen");
            for (int i = 0; i < 6; i++) b.Deco(V(-40, 0.03 + i * 0.001, 37.6 + i * 0.55), V(2, 0.02, 0.3), "concreteDark", Tint(0x3a3834));
            // Banco: colunata caída na frente e cofres.
            foreach (double x in new[] { 34.0, 37.0, 43.0, 46.0 }) { b.Cyl(V(x, 1.9, -41.5), 0.9, 3.8, "stoneBlocks", Tint(0xd8d0c0)); b.Block(x - 0.6, 3.8, -42.1, x + 0.6, 4.1, -40.9, "stoneBlocks", Tint(0xd8d0c0)); }
            b.Cyl(V(40, 0.45, -41), 0.9, 4, "stoneBlocks", new SolidOpts { Rz = Math.PI / 2, Tint = 0xc8c0b0 });
            b.Block(48, 0, -40, 49, 1.6, -38.4, "paintedSteel", Tint(0x3a4246));
            // Posto: cobertura, bombas e um tanque.
            Canopy(b, 32, 37.5, 44, 41.5, 3.6, 0xb85a20, 4);
            foreach (double x in new[] { 35.0, 38.0, 41.0 }) { b.Block(x - 0.3, 0, 38.9, x + 0.3, 1.5, 39.5, "paintedSteel", Tint(0xc8401e)); b.Deco(V(x, 1.15, 38.88), V(0.36, 0.3, 0.02), "windowDark"); }
            b.Cyl(V(47, 1, 27), 1.8, 4.4, "rustSteel", new SolidOpts { Rx = Math.PI / 2, Tint = 0xb0a090 });
            foreach (int s in Sides)
            {
                // Abrigo dentro do próprio setor, em volta da bandeira.
                LowWall(b, s * 37, -36.5, s * 37, -33, "brickPale"); LowWall(b, s * 41.5, -31, s * 44.5, -31, "brickPale");
                Crates(b, s * 43, -36, true, 0, false); Barriers(b, s * 36, -31.5, 2, true);
                LowWall(b, s * 35, 31, s * 35, 34.5, "brickPale"); LowWall(b, s * 39.5, 29.5, s * 42.5, 29.5, "brickPale");
                Crates(b, s * 41, 34, true, 0, false); Barriers(b, s * 36.5, 36.5, 2, true);
                Sandbags(b, s * 36, -28, 3, true); Sandbags(b, s * 45, -34, 3, false); Sandbags(b, s * 33, 28, 3, false); Sandbags(b, s * 44, 34, 3, false); Sandbags(b, s * 38, 25, 3, true);
                Crates(b, s * 47, -30, true); Crates(b, s * 34, -40, false); Crates(b, s * 46.5, 39, false);
            }
        }

        private static void Sandbags(LevelBuilder b, double x, double z, double len, bool alongX) => Kit.Sandbags(b, x, z, len, alongX, 3);

        /// <summary>Carcaça de ônibus ou caminhão: tapa a vista e a bala. `quarter` não se aplica; o comprimento segue `alongX`.</summary>
        private static void Wreck(LevelBuilder b, double x, double z, double y, bool alongX, int body, int stripe)
        {
            const double L = 6.4, W = 2.4;
            Vec3 At(double o, double h, double d = 0) => alongX ? V(x + o, y + h, z + d) : V(x + d, y + h, z + o);
            Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l);
            b.Box(At(0, 1.0, 0), Size(L, 1.3, W), "rustSteel", Tint(body));
            b.Box(At(0, 2.45, 0), Size(L - 0.3, 0.3, W - 0.1), "rustSteel", Tint(body));
            for (int i = 0; i < 6; i++) { double o = -L / 2 + 0.3 + i * (L - 0.6) / 5; b.Box(At(o, 1.98, 0), Size(0.18, 0.66, W - 0.12), "paintedSteel", Tint(0x3a3c3c)); }
            b.Box(At(0, 1.98, 0), Size(L - 0.6, 0.66, W - 0.5), "flat", Tint(0x14161a));
            foreach (double d in new[] { -W / 2 - 0.012, W / 2 + 0.012 }) b.Deco(At(0, 1.3, d), Size(L - 0.1, 0.16, 0.02), "flat", Tint(stripe));
            foreach (double o in new[] { -L / 2 + 1.1, L / 2 - 1.1 }) foreach (int k in Sides)
                b.Deco(At(o, 0.45, k * (W / 2 - 0.1)), Size(0.9, 0.9, 0.3), "rubber", new SolidOpts { Tint = 0x26282a });
            b.Clip(Math.Min(At(-L / 2, 0).X, At(L / 2, 0).X) - (alongX ? 0 : W / 2), y, Math.Min(At(-L / 2, 0).Z, At(L / 2, 0).Z) - (alongX ? W / 2 : 0),
                Math.Max(At(-L / 2, 0).X, At(L / 2, 0).X) + (alongX ? 0 : W / 2), y + 0.34, Math.Max(At(-L / 2, 0).Z, At(L / 2, 0).Z) + (alongX ? W / 2 : 0), SolidCollider.World);
        }

        /// <summary>Monte de escombro alto: blocos empilhados, lajes tombadas e ferro torto.</summary>
        private static void Mound(LevelBuilder b, double x, double z, bool alongX)
        {
            Vec3 Size(double l, double h, double w) => alongX ? V(l, h, w) : V(w, h, l);
            Vec3 At(double o, double h, double d = 0) => alongX ? V(x + o, h, z + d) : V(x + d, h, z + o);
            b.Box(At(0, 0.55), Size(6.6, 1.1, 1.8), "concreteWorn", Tint(0x8c857a));
            b.Box(At(-0.1, 1.6), Size(6.2, 1.0, 1.3), "brick", Tint(0xa89888));
            b.Box(At(0.3, 2.45), Size(2.6, 0.7, 0.9), "concreteDark", Tint(0x9a948a));
            foreach (int k in Sides)
            {
                b.Deco(At(k * 2.6, 1.45, 0.2 * k), Size(1.9, 0.18, 1.5), "concrete", new SolidOpts { Ry = k * 0.3, Tint = 0x9a948a });
                b.Deco(At(k * 0.9, 2.5, k * 0.35), Size(0.04, 1.1, 0.04), "metalFlat", new SolidOpts { Rz = k * 0.5, Tint = 0x5a3a2a });
                ArenaFinish.Rubble(b, At(k * 1.8, 0, 1.3).X, At(k * 1.8, 0, 1.3).Z); ArenaFinish.Rubble(b, At(-k * 1.2, 0, -1.3).X, At(-k * 1.2, 0, -1.3).Z);
            }
        }

        /// <summary>Resto de parede de fachada, com janelas vazias.</summary>
        private static void Facade(LevelBuilder b, double x, double z, bool alongX, string mat, int tint)
        {
            double[] heights = { 3.4, 2.6, 4.2, 2.3 };
            for (int i = 0; i < 4; i++)
            {
                double o = -2.625 + i * 1.75, h = heights[(i + (int)Math.Abs(x + z)) % 4];
                b.Box(alongX ? V(x + o, h / 2, z) : V(x, h / 2, z + o), alongX ? V(1.75, h, 0.45) : V(0.45, h, 1.75), mat, Tint(tint));
                if (h > 3) foreach (int k in Sides) b.Deco(alongX ? V(x + o, 2.3, z + k * 0.23) : V(x + k * 0.23, 2.3, z + o), alongX ? V(0.8, 0.9, 0.02) : V(0.02, 0.9, 0.8), "windowDark");
            }
            ArenaFinish.Rubble(b, x + (alongX ? 2 : 0.8), z + (alongX ? 0.8 : 2));
        }

        private static void Plaza(LevelBuilder b)
        {
            b.Deco(V(0, 0.022, 0), V(31, 0.008, 27), "pavers", new SolidOpts { Tint = 0xa8a094, CastShadow = false });
            // Monumento partido.
            b.Block(-2.2, 0, -2.2, 2.2, 0.6, 2.2, "stoneBlocks"); b.Block(-1.5, 0.6, -1.5, 1.5, 1.9, 1.5, "stoneBlocks"); b.Block(-0.65, 1.9, -0.65, 0.65, 4.6, 0.65, "stone");
            b.Box(V(3.6, 0.5, 2.6), V(3.4, 0.9, 1.0), "stone", new SolidOpts { Ry = 0.5 });
            ArenaFinish.Rubble(b, 2.8, -3); ArenaFinish.Rubble(b, -3, 2.8); ArenaFinish.Rubble(b, 5.2, 3.6);
            foreach (int s in Sides)
            {
                LowWall(b, s * 10, -9, s * 10, -4, "stoneBlocks"); LowWall(b, s * 10, 4, s * 10, 9, "stoneBlocks");
                LowWall(b, s * 3, s * 11, s * 7, s * 11, "stoneBlocks");
                b.Prop("tree_a", s * 12.5, 0, s * 11.5, s * 70, 0.9).Prop("planter_box_02", s * 7, 0, -s * 7).Prop("bench", s * 6, 0, s * 6, s * 45);
            }
        }

        private static void Bases(LevelBuilder b)
        {
            foreach (int k in Sides)
            {
                double wall = k * 66;
                b.Wall(wall, -16, wall, 16, 0, 3.4, "concrete", new SolidOpts { T = 0.6, Gaps = new[] { Hole(5, 9, 3.4), Hole(23, 27, 3.4) } });
                foreach (double z in new[] { -16.0, 16 }) b.Wall(Math.Min(wall + k * 0.3, k * 79.9), z, Math.Max(wall + k * 0.3, k * 79.9), z, 0, 3.4, "concrete", new SolidOpts { T = 0.6, Gaps = new[] { Hole(4, 8, 3.4) } });
                foreach (double z in new[] { -9.0, 9.0 }) Barriers(b, k * 62.5, z, 4, false);
                LowWall(b, k * 62.8, -3.5, k * 62.8, 3.5, "concrete", 2.4);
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
                foreach (var (x, z) in new[] { (12.0, -34.0), (27.0, -37.0), (56.0, -34.0), (17.0, 33.0), (27.0, 35.0), (56.0, 33.0), (38.0, -6.0), (45.0, 12.0), (38.0, -18.0), (16.0, -52.0), (45.0, 51.0), (36.0, 52.0), (40.0, -52.0), (70.0, -36.0), (70.0, 34.0) })
                    Crates(b, s * x, z, Hash(x, z) > 0.5, 0, Hash(z, x) > 0.5);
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
                (-3, -16, false), (48, -24, false), (66, 26, true), (66, -42, false), (-36, -46, false), (42, 44, true),
                (-66, 40, false), (21, 24, true), (-66, 26, true), (18, -38, false), (-39, 20, true), (-45, -46, true),
                (-33, 44, false), (45, -8, true), (-75, -10, true), (33, 46, false), (-27, -16, true), (27, -16, true),
                (-45, -8, true), (-9, -32, false), (72, -20, true), (72, 6, false), (-9, 12, true), (-66, 54, false),
                (-9, -2, true), (39, -44, true), (27, -42, true), (-30, -6, false), (72, 22, true), (-27, 8, true),
                (-72, 30, true), (30, -6, false), (66, 40, false), (-54, -12, true), (0, 24, true), (51, 10, true),
                (18, -24, false), (-6, 34, false), (-75, -36, true), (57, -20, true), (-48, -36, false), (66, 54, false),
                (-33, 36, false), (36, -26, true), (39, 10, false), (6, -30, true), (-48, 28, true), (6, 30, true), (-39, 10, false), (-69, -30, false), (-42, 46, false), (63, -36, false),
            };
            // Entre a praça e a avenida de cima, para o hospital e o banco não verem a praça.
            foreach (int k in Sides) Facade(b, k * 10, -13, true, "brickPale", 0xc0b0a0);
            // Faixas rentes aos muros norte e sul, que a busca não alcança.
            foreach (double x in new[] { -48.0, -18.0, 0.0, 19.0, 45.0 }) { Facade(b, x, -56.2, false, "brickPale", 0xc0b0a0); Facade(b, x + 2, 56.2, false, "concrete", 0xa8a298); }
            for (int i = 0; i < at.Length; i++)
            {
                var (x, z, ax) = at[i];
                switch (i % 4)
                {
                    case 0: Mound(b, x, z, ax); break;
                    case 1: Facade(b, x, z, ax, "brickPale", 0xc0b0a0); break;
                    case 2: Wreck(b, x, z, 0, ax, i % 8 == 2 ? 0x9a5a3a : 0x6a7a80, 0x2a2c2e); break;
                    default: Facade(b, x, z, ax, "concrete", 0xa8a298); break;
                }
            }
        }

        private static void Lights(LevelBuilder b)
        {
            foreach (var (x, z) in new[] { (-56.0, -38.0), (-18.0, -38.0), (18.0, -30.0), (56.0, -38.0), (-56.0, 33.0), (-18.0, 36.0), (18.0, 31.0), (56.0, 33.0), (-13.0, -10.0), (13.0, 10.0) }) Lamp(b, x, z, 0xffb468, 110);
            // Tambores com fogo nos cantos da praça.
            foreach (var (x, z) in new[] { (-12.0, 8.0), (12.0, -8.0) })
            {
                b.Prop("barrel_01", x, 0, z); b.Deco(V(x, 0.92, z), V(0.36, 0.1, 0.36), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false });
                b.Light(V(x, 1.4, z), 0xff8830, 40, new LightOpts { Range = 9, Flicker = true });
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
