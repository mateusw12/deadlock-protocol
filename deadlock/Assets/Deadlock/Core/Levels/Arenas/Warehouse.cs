using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Noise;
using static Deadlock.Core.Kit;
using static Deadlock.Core.Details;
using static Deadlock.Core.ArenaKit;

namespace Deadlock.Core
{
    /// <summary>
    /// Galpão 12: terminal de carga no fim da tarde. Oeste, o pátio ferroviário; centro, o galpão, um metro acima do chão; leste, o prédio administrativo.
    /// Plano e planta em docs/unity/fases/warehouse.*.
    /// </summary>
    public static class ArenaWarehouse
    {
        /// <summary>Piso do galpão e da plataforma; piso do mezanino e da passarela; segundo andar da administração.</summary>
        private const double H = 1, M = 4.6, U = 3.6;
        private const int RUST = 0x9c4a2f, BLUE = 0x35586b, GREEN = 0x4c6b4a, OCHRE = 0xb58a3a, TEAL = 0x3d6f73, STEEL = 0x5a6360;

        public static readonly ArenaPlan Plan = new ArenaPlan
        {
            Id = "warehouse",
            Arena = new Arena(
                // A: transbordo, sob o pórtico, entre as duas linhas. B: triagem, entre o galpão e a administração.
                new BySite<Area>(new Area(-37.5f, -10.5f, -28, 1.5f), new Area(22.5f, -11, 33, 0)),
                // Ataque: atrás das carretas do pátio sul. Defesa: doca norte, atrás do muro.
                new BySide<Area>(new Area(-6, 41, 6, 46), new Area(-6, -43, 6, -38))),
            Lanes = new[]
            {
                new Lane("Pátio ferroviário", V(-29, 0, 29), V(-31, 0, 12), V(-31, 0, -14), V(-25, 0, -29)),
                new Lane("Galpão", V(-8, 1, 22), V(-3, 1, 11), V(-2, 1, 0), V(4.5, 1, -11), V(10.5, 1, -22)),
                new Lane("Rua da administração", V(24, 0, 33), V(26, 0, 12), V(22, 0, -14), V(22.5, 0, -25)),
            },
            // Tirados de ArenaSurvey.Scatter e conferidos em ArenaLayoutTests.
            Solo = new[]
            {
                V(-37.75, 0, -24.25), V(-16.75, 1, 17.75), V(12.75, 0, -45.75), V(-60.75, 0, 56.25), V(51.25, 0, -20.75), V(-57.75, 0, 10.75),
                V(60.25, 0, 35.75), V(24.25, 0, 61.75), V(20.25, 0, 5.75), V(-22.25, 0, 66.25), V(-4.75, 1, -16.25), V(-64.75, 0, -46.75),
                V(63.25, 0, 66.75), V(52.75, 3.6, 10.25), V(-36.75, 0, 37.75), V(43.75, 0, -46.75), V(-64.75, 0, -15.25), V(-33.25, 0, 0.75),
                V(33.25, 0, 31.25), V(-0.75, 0, 44.25), V(-60.25, 0, 32.25), V(26.75, 0, -25.75), V(-31.75, 0, -46.25), V(63.75, 0, -0.75),
                V(-44.75, 0, 65.75), V(38.75, 0, -5.75), V(-21.25, 1, -10.25), V(64.75, 0, -45.75), V(-37.25, 0, 18.75), V(-3.25, 0, 25.75),
                V(-49.75, 0, -4.75), V(-19.75, 0, -33.75),
            },
            Callouts = new[]
            {
                new Callout("Pátio sul", "South yard", 14, 0, 47), new Callout("Oficina", "Workshop", -41, 0, 37), new Callout("Portão ferroviário", "Rail gate", -29, 0, 30),
                new Callout("Contêineres", "Containers", -33, 0, 13), new Callout("Linha 3", "Track 3", -50, 0, -14), new Callout("Transbordo", "Transfer", -32, 0, -12),
                new Callout("Plataforma", "Platform", -21, 1, 9), new Callout("Doca", "Dock", 2, 1, 18), new Callout("Estantes", "Racks", 2, 1, 0), new Callout("Depósito", "Store", -4, 1, -17),
                new Callout("Mezanino", "Mezzanine", 0, 4.6, -17), new Callout("Passarela", "Footbridge", -26, 4.6, -18), new Callout("Cabine", "Signal box", -36, 4.6, -18),
                new Callout("Estacionamento", "Car park", 40, 0, 24), new Callout("Portaria", "Gatehouse", 24, 0, 36), new Callout("Triagem", "Sorting", 28, 0, -12), new Callout("Saguão", "Lobby", 46, 0, 7),
                new Callout("Administração", "Offices", 46, 3.6, -14), new Callout("Doca norte", "North dock", 0, 0, -36), new Callout("Rua norte", "North street", 40, 0, -29),
                new Callout("Refeitório", "Canteen", -50, 0, 58), new Callout("Armazém velho", "Old store", -59, 0, 7), new Callout("Desvio norte", "Siding", -43.5, 0, -35), new Callout("Sucata", "Scrapyard", 42, 0, 53), new Callout("Rua dos fundos", "Back street", 60, 0, 3), new Callout("Garagem", "Garage", 30, 0, -40),
            },
        };

        public static LevelDef Warehouse()
        {
            Reseed(1207);
            var b = new LevelBuilder();
            Ground(b); Borders(b);
            SouthYard(b); Workshop(b); RailYard(b);
            Lift(b, H, () => Shell(b)); Lift(b, H, () => Inside(b)); Outworks(b);
            Triage(b); Offices(b); CarPark(b); North(b);
            OldStore(b); Canteen(b); Scrapyard(b); BackStreet(b); Garage(b); Siding(b);
            Items(b);
            Finish(b);
            return b.Build(new LevelDef
            {
                Index = 0, Id = "warehouse", Name = "Galpão 12", Place = "Distrito industrial · 17h40",
                Briefing = "Terminal de carga entre a linha férrea e a administração. O galpão corta o mapa ao meio: quem manda nas estantes escolhe por onde entrar.",
                BoundsMin = V(-67, -1, -49), BoundsMax = V(67, 13, 69),
                Env = new LevelEnv
                {
                    Hdri = "empty_warehouse_01", Sky = "kloppenheim_07_puresky", SkyIntensity = 1, EnvIntensity = 2.2f, HasSun = true, SunDir = V(0.52, -0.8, -0.18), SunColor = 0xffd6a0, SunIntensity = 7,
                    FogColor = 0x6a5a48, FogNear = 45, FogFar = 220, Background = 0x8a7860, Exposure = 1.1f, Fill = 0.34f, Particles = "dust", Reverb = 1.3f, Ambience = "warehouse",
                },
                StartP = V(0, 0, 41), StartYaw = 0,
            });
        }

        /// <summary>Acabamento sem colisão: a planta e a cobertura não mudam.</summary>
        private static void Finish(LevelBuilder b)
        {
            ArenaFinish.Walls(b); ArenaFinish.Columns(b);
            // Galpão: juntas na laje, remendos e a trilha gasta das empilhadeiras.
            ArenaFinish.Joints(b, -18, -24, 18, 24, H, 6);
            ArenaFinish.Patches(b, -17, -23, 17, 23, H, "concreteWorn", 0xb8b4aa, 22);
            foreach (double x in new[] { -8.2, -7.0, 9.6, 10.8 }) b.Deco(V(x, H + 0.009, 2), V(0.32, 0.003, 30), "concreteWorn", new SolidOpts { Tint = 0x77726a, CastShadow = false });
            // Vãos do galpão e da administração com batente; dutos sob o telhado.
            foreach (var (x, z, w, h) in new (double, double, double, double)[] { (-8, 24, 4, 2.4), (7.75, 24, 3.5, 3.2), (-10.25, -24, 3.5, 3.2), (10.5, -24, 3, 3.2) }) ArenaFinish.Frame(b, x, z, w, h, true, H);
            foreach (var (x, z, w, h) in new (double, double, double, double)[] { (-18, -15, 2, 2.2), (-18, 3.75, 3.5, 3.2), (-18, 11, 2, 2.2), (18, -8.7, 1.8, 2.2), (18, 9, 3.2, 2.8), (18, 15, 2, 2.2) }) ArenaFinish.Frame(b, x, z, w, h, false, H);
            ArenaFinish.Frame(b, 36, -5.9, 3, 2.8, false, 0, 0.3); ArenaFinish.Frame(b, 54, -6.35, 2.5, 2.8, false, 0, 0.3);
            ArenaFinish.Frame(b, 45.7, 12, 3.4, 2.8, true, 0, 0.3); ArenaFinish.Frame(b, 41.2, -22, 3.2, 2.8, true, 0, 0.3);
            ArenaFinish.Duct(b, -15.5, 7.2, -23, 23, 9); ArenaFinish.Duct(b, 15.5, 7.2, -23, 23, 9);
            // Escritórios: barrado nas paredes de reboco e manchas de infiltração no forro.
            ArenaFinish.Dado(b, 36, -22, 54, 12, 0x6f8481);
            ArenaFinish.Patches(b, 37, -21, 53, 11, U - 0.262, "plasterOchre", 0xb4a084, 9);
            // Pátios e ruas: remendos no asfalto, bueiros, sarjeta, mato e entulho junto aos muros.
            ArenaFinish.Patches(b, -28, 36, 28, 66, 0, "asphalt", 0x8a8a86, 26);
            ArenaFinish.Patches(b, -64, -47, 64, -32, 0, "asphalt", 0x8a8a86, 24);
            ArenaFinish.Patches(b, 55, -22, 66, 26, 0, "asphalt", 0x8a8a86, 8);
            foreach (var (x, z) in new (double, double)[] { (-8, 44), (10, 55), (-20, 63), (40, 40), (-30, -38), (20, -40), (48, -36), (60, 4), (30, 22), (-60, 20) }) ArenaFinish.Drain(b, x, z);
            ArenaFinish.Kerb(b, -65, 67.6, 65, 67.6); ArenaFinish.Kerb(b, -65, -47.6, 13, -47.6); ArenaFinish.Kerb(b, 65.6, -46, 65.6, 66);
            ArenaFinish.Weeds(b, -65, 68, 65, 68, -0.55); ArenaFinish.Weeds(b, -66, 47, -66, 67, 0.55); ArenaFinish.Weeds(b, 66, -46, 66, 66, -0.55);
            ArenaFinish.Weeds(b, -64, -48, 12, -48, 0.55); ArenaFinish.Weeds(b, -52, -28, -52, 26, 0.6);
            foreach (var (x, z) in new (double, double)[] { (-64.8, 52), (-64.6, 66.6), (64.6, 30), (64.8, -44), (-44, -46.8), (10, 66.8), (-52.9, -2), (31, 58) }) ArenaFinish.Rubble(b, x, z);
        }

        // ------------------------------------------------------------ chão e divisas

        private static void Ground(LevelBuilder b)
        {
            b.Floor(-67, 28, 67, 69, "asphalt"); // pátio sul, oficina e sucata
            b.Floor(18, 12, 54, 28, "asphalt"); // estacionamento
            b.Floor(-53, -30, -18, 28, "gravel"); // ferrovia
            b.Floor(-18, 24, 18, 28, "concreteWorn"); // avental da doca sul
            b.Block(-18, -0.3, -24, 18, H, 24, "concreteFloor"); // laje do galpão
            b.Floor(18, -24, 36, 12, "pavers");
            b.Floor(36, -22, 54, 12, "tilesFloor"); b.Floor(54, -24, 67, 28, "asphalt"); // rua dos fundos
            b.Floor(-67, -30, -53, 28, "concreteWorn"); // armazém velho
            b.Floor(36, -24, 54, -22, "asphalt");
            b.Floor(-67, -49, 67, -30, "asphalt"); b.Floor(-18, -30, 67, -24, "asphalt");
            // Laje do transbordo, com rebaixo pintado, e faixas do pátio.
            b.Deco(V(-32.5, 0.012, -5), V(9, 0.025, 13), "concreteWorn");
            SiteFloor(b, 'A', Plan.Arena.Sites.A, 0.035); SiteFloor(b, 'B', Plan.Arena.Sites.B);
            foreach (double x in new[] { -13.5, -4.5, 4.5, 13.5 }) Hazard(b, x - 0.15, 24.3, x + 0.15, 34);
        }

        private static void Borders(LevelBuilder b)
        {
            Border(b, -30, 46, -30, 68, 5, "concreteDark", 0xffffff, Hole(8, 12.6, 3.4)); Border(b, -66, 68, 66, 68); Border(b, -66, 46, -66, 68); Border(b, 66, -48, 66, 68); Border(b, 14, -48, 66, -48); Border(b, 14, -48, 14, -34);
            Border(b, -66, -48, 14, -48); Border(b, -66, -48, -66, -30);
            Border(b, 32, 34, 32, 68, 5, "concreteDark", 0xffffff, Hole(13, 18, 3.6)); Border(b, 32, 34, 54, 34, 5, "concreteDark", 0xffffff, Hole(9.5, 14, 3.4));
            Border(b, 54, 12, 54, 34, 5, "concreteDark", 0xffffff, Hole(5, 9.5, 3.4));
            Border(b, -52, -30, -30, -30, 5, "concreteDark", 0xffffff, Hole(3.4, 8.2, 3.8)); Border(b, -30, -40, -30, -30, 5, "concreteDark", 0xffffff, Hole(1, 5, 3.4)); Border(b, -14, -48, -14, -40);
        }

        // ------------------------------------------------------------ sul: base do ataque

        private static void SouthYard(LevelBuilder b)
        {
            // Muro do portão ferroviário: do galpão à oficina.
            b.Wall(-31.5, 28, -17.2, 28, 0, 4, "concrete", new SolidOpts { T = 0.35, Gaps = new[] { Hole(0.5, 5.5, 3.4) } });
            b.Deco(V(-28.5, 3.7, 28.25), V(6, 0.5, 0.12), "paintedSteel", Tint(0xc79a22)); SiteSign(b, 'A', -22, 2.4, 28.2, "s", 1.4);
            // Carretas: uma na doca, as outras tapam a base das portas do galpão.
            Put(b, -0.8, 0, 28.5, 2, () => Truck(b, 0, 0, true, true, 8.5));
            Truck(b, -13.5, 36.5, true, false, 11); Put(b, 11.5, 0, 36.9, 0, () => Truck(b, 0, 0, true, false, 8.5));
            Put(b, 1.5, 0, 48.6, 1, () => Truck(b, 0, 0, true, true));
            Truck(b, -12, 60, false, false, 8.5); Truck(b, 17.4, 57.3, true); Crates(b, 4.6, 57.6, true); b.Container(-26.8, 0, 59.4, 0x7d7f55, new ContainerOpts { AlongZ = true }); Barriers(b, 26.8, 60.4, 2, false); Crates(b, 29.6, 47.6, true, 0, false); Crates(b, -2.6, 63.8); Mast(b, 3, 64.8, 9);
            b.Container(-22.5, 0, 40, BLUE, new ContainerOpts { AlongZ = true }); b.Container(-22.5, 2.6, 40.3, RUST, new ContainerOpts { AlongZ = true });
            b.Container(-24, 0, 50.5, GREEN); b.Container(25.6, 0, 43.6, OCHRE, new ContainerOpts { AlongZ = true }); b.Container(26.4, 0, 52, BLUE, new ContainerOpts { AlongZ = true, Open = true });
            Crates(b, -20.8, 32.5, true); Crates(b, 17.6, 40, false, 0, false); Barriers(b, -8, 33.5, 2, true); Barriers(b, 6.2, 32.6, 2, true); Barriers(b, 19.5, 30.6, 2, false);
            Pallets(b, 28.6, 39.5, 5); Pallets(b, 28.7, 41.2, 3); b.Prop("barrel_01", -28.9, 0, 47.4, 20).Prop("barrel_03", -28.8, 0, 48.3, 70).Prop("barrel_03", 30.9, 0, 44.8, 5);
            Guardhouse(b, 27.8, 28.8, 31, 32.6);
            Mast(b, -17.5, 47, 9); Mast(b, 17.5, 47, 9); Mast(b, 19.6, 35.6, 9);
            foreach (var (x, z) in new (double, double)[] { (-17, 30.2), (16.6, 32.2), (30.2, 37.6) }) Cone(b, x, z);
            // Muro da portaria, entre o pátio e o estacionamento.
            b.Wall(18, 34, 32, 34, 0, 4, "concrete", new SolidOpts { T = 0.35, Gaps = new[] { Hole(3.5, 9, 3.4) } });
            b.Deco(V(24.2, 3.7, 34.25), V(6.4, 0.5, 0.12), "paintedSteel", Tint(TEAL)); SiteSign(b, 'B', 29.4, 2.3, 34.2, "s", 1.4);
        }

        /// <summary>Oficina de vagões: caminho curto e coberto do pátio sul à Linha 3.</summary>
        private static void Workshop(LevelBuilder b)
        {
            const double h = 5.6;
            b.Wall(-52, 46, -30, 46, 0, h, "brick", new SolidOpts { T = 0.4, Gaps = new[] { Hole(1.4, 4.6, 3.2) } }); b.Wall(-52, 28, -52, 46, 0, h, "brick", new SolidOpts { T = 0.4, Gaps = new[] { Hole(10, 13, 3) } });
            b.Wall(-30.2, 28, -30.2, 46, 0, h, "brick", new SolidOpts { T = 0.4, Gaps = new[] { Hole(8.5, 12.5, 3.2) } });
            b.Wall(-52, 28, -31.5, 28, 0, h, "brick", new SolidOpts { T = 0.4, Gaps = new[] { Hole(2.6, 7.4, 4), Door(16.4, 18) } });
            b.Block(-52.3, h, 27.7, -29.9, h + 0.2, 46.3, "corrugated"); for (double z = 30.5; z < 46; z += 4.6) Truss(b, -51.8, -30.4, h - 1.1, z);
            Track(b, -47, 28.5, 45); Freight(b, -47, 40.2, 8, "hopper", RUST);
            b.Block(-41.6, 0, 33.4, -41.2, 2.5, 41, "brickPainted"); // parede da ferramentaria
            Clutter.Workbench(b, -40.8, 0, 38.6, "e"); Clutter.Lockers(b, -34, 0, 45.6, "n", 4); Clutter.Wheelset(b, -37.4, 0, 41.8, "s"); Clutter.WeldCart(b, -43, 0, 45, "n");
            Crates(b, -34.6, 34.2, false); b.Prop("metal_tool_chest", -51.2, 0, 33.2, 90, 1.3).Prop("steel_frame_shelves_03", -38, 0, 28.7, 0).Prop("barrel_01", -31.4, 0, 45, 0);
            foreach (var (x, z) in new (double, double)[] { (-36.0, 37.0), (-46.0, 33.0) }) b.HangingLamp(x, h - 0.2, z, 0xffd2a0, 700);
        }

        // ------------------------------------------------------------ oeste: ferrovia e ponto A

        private static void RailYard(LevelBuilder b)
        {
            Track(b, -26, -29.6, 27.5); Track(b, -40, -29.6, 27.5); Track(b, -47, -29.6, 28.5);
            // Linha 1, encostada na plataforma: a falha entre os vagões é a escada, ao sul do ponto.
            Freight(b, -26, 15.8, 10, "box", RUST); Freight(b, -26, -2.6, 13, "box", 0x7d7f55); Freight(b, -26, -14.4, 9.6, "tank", 0xb9bdb6);
            // Linha 2 separa o transbordo da Linha 3; passa-se nas falhas.
            Freight(b, -40, 17.5, 12, "box", GREEN); Freight(b, -40, 5, 9, "hopper", OCHRE); Freight(b, -40, -9.4, 11, "box", BLUE); Freight(b, -40, -24, 9, "tank", 0x8f9a8c);
            Freight(b, -47, 13.5, 10, "flat", 0xffffff); b.Container(-47, 1.18, 13.5, TEAL, new ContainerOpts { AlongZ = true }); Freight(b, -47, -7.5, 12, "hopper", RUST);
            Gantry(b, -38.3, -27.7, -1.5, 7.2);
            // Ponto A: contêineres e carga largada no meio do transbordo.
            b.Container(-34.4, 0, -7.6, OCHRE); b.Container(-34, 2.6, -7.6, RUST); Crates(b, -29.2, -4.4, true, 0, false); Crates(b, -35.4, -1.4, true);
            SiteSign(b, 'A', -34, 3.9, -6.33, "s", 1.8); SiteSign(b, 'A', -34, 3.9, -8.87, "n", 1.8);
            Spool(b, -36.6, -10, 1.5, true, 0x7a5a3a);
            // Aproximação sul: pilhas que quebram a visão do portão até o ponto.
            b.Container(-35, 0, 20, BLUE, new ContainerOpts { AlongZ = true }); b.Container(-35, 2.6, 19.6, 0x7d7f55, new ContainerOpts { AlongZ = true });
            b.Container(-31, 0, 13.4, GREEN); Barriers(b, -29.6, 20.6, 2, true); Clutter.Sleepers(b, -36.8, 0, 12.4, "e"); Pallets(b, -37.4, 7.4, 5); b.Container(-31.4, 0, 3.6, BLUE);
            // Aproximação norte.
            b.Container(-32, 0, -23.4, RUST, new ContainerOpts { AlongZ = true, Open = true }); Barriers(b, -29.6, -15, 2, true); Clutter.Sleepers(b, -35.6, 0, -27.6, "s"); Crates(b, -22, -26.4, false);
            // Linha 3: a visão longa, com três paradas.
            Barriers(b, -50.4, 3.8, 1, true); Crates(b, -50.6, -17.4, false); Clutter.Sleepers(b, -44, 0, 23, "e"); Crates(b, -44.4, -15.4, true); b.Prop("utility_box_02", -51.3, 0, -3, 90);
            Mast(b, -43.4, 24.6, 9); Mast(b, -37.4, -15.6, 9); Mast(b, -23, 24.5, 9);
            // Cabine de sinalização: base cega, sala com janelas para o transbordo.
            b.Model("signal_cabin", V(-36.2, 0, -18.8), () =>
            {
                b.Block(-38.4, 0, -21, -34, M - 0.25, -16.6, "brick"); b.Block(-38.6, M - 0.25, -21.2, -33.8, M, -16.4, "wood");
                b.Room(-38.3, -20.9, -34.1, -16.7, M, 2.7, "wood", new RoomGaps { S = new[] { Sill(0.5, 3.7) }, W = new[] { Sill(1, 3.2) }, E = new[] { Hole(1.4, 3.1, 2.2) }, N = new[] { Window(1, 3.2) } }, new SolidOpts { T = 0.18, Tint = 0xc9d2c4 });
                b.Block(-38.9, M + 2.7, -21.5, -33.5, M + 2.95, -16.1, "sheet", Tint(TEAL));
            });
            b.Tube(-36.2, M + 2.62, -18.8, true, 0xffe3bd, 20);
            b.Prop("metal_office_desk", -37, M, -20.2, 180, 0.8);
        }

        // ------------------------------------------------------------ centro: galpão (coordenadas com o piso em zero)

        private static void Shell(LevelBuilder b)
        {
            void Side(double x0, double z0, double x1, double z1, Gap[] low, Gap[] high)
            {
                b.Wall(x0, z0, x1, z1, 0, 3.4, "brick", new SolidOpts { T = 0.4, Gaps = low });
                b.Wall(x0, z0, x1, z1, 3.4, 5.6, "corrugated", new SolidOpts { T = 0.25, Gaps = high });
                // Vidraça alta e fosca: deixa a luz e fecha a visão que atravessaria o galpão.
                bool ax = z0 == z1;
                foreach (var g in high ?? Array.Empty<Gap>())
                {
                    if (g.Y0 < 1) continue;
                    double m = (ax ? x0 : z0) + (g.A + g.B) / 2; b.Box(ax ? V(m, 6.8, z0) : V(x0, 6.8, m), ax ? V(g.B - g.A, 2, 0.08) : V(0.08, 2, g.B - g.A), "windowDark", Tint(0xc9b48a));
                    for (double o = -2; o <= 2; o++) b.Deco(ax ? V(m + o * 1.2, 6.8, z0) : V(x0, 6.8, m + o * 1.2), ax ? V(0.07, 2, 0.14) : V(0.14, 2, 0.07), "metalFlat", Tint(0x2c302f));
                }
            }
            Gap Glass(double a) => new Gap { A = a, B = a + 5, Y0 = 2.4, Y1 = 4.4, Bare = true };
            // Sul: porta da rampa, doca com carreta, porta da escada.
            Side(-18, 24, 18, 24, new[] { Hole(8, 12, 2.4), new Gap { A = 15.8, B = 18.6, Y1 = 3, Shutter = "closed" }, Hole(24, 27.5, 3.2) }, new[] { Glass(4), Glass(26) });
            Side(-18, -24, 18, -24, new[] { Hole(6, 9.5, 3.2), Hole(27, 30, 3.2) }, null);
            // Oeste: plataforma. A abertura alta é a passarela.
            Side(-18, -24, -18, 24, new[] { Door(8, 10), Hole(26, 29.5, 3.2), Door(34, 36) }, new[] { new Gap { A = 4.9, B = 6.9, Y0 = 0.2, Y1 = 2.6, Bare = true }, Glass(16), Glass(28), Glass(38) });
            Side(18, -24, 18, 24, new[] { Door(14.4, 16.2, false), Hole(31.4, 34.6, 2.8), Door(38, 40) }, new[] { Glass(6), Glass(24) });
            // Telhado com lanternim envidraçado.
            foreach (var (x0, x1) in new[] { (-18.4, -3.0), (3.0, 18.4) }) b.Block(x0, 9, -24.4, x1, 9.2, 24.4, "corrugated");
            b.Block(-3.2, 10.6, -24.4, 3.2, 10.75, 24.4, "corrugated"); foreach (int k in new[] { -1, 1 }) for (double z = -24; z <= 24; z += 6) b.Box(V(k * 3.08, 9.9, z), V(0.14, 1.5, 0.14), "paintedSteel", Tint(0x4b5453));
            for (double z = -21; z <= 21; z += 6) Truss(b, -17.8, 17.8, 7.9, z);
            foreach (double z in new[] { -20.0, -8, 4, 16 }) b.Shaft(V(-1.5, 9.6, z), V(0.52, -0.8, -0.18), 11, 2, 2.6, 0xffd9a0, 0.07);
            // Número do galpão nas fachadas.
            foreach (var (z, f) in new[] { (24.2, "s"), (-24.2, "n") })
            {
                var l = new LocalBuilder(b, 0, 6.4, z, f); int ink = 0xe6dcc4;
                l.Box(-1.1, 0, 0.03, 0.5, 2.8, 0.06, "flat", ink); l.Box(1.1, 1.15, 0.03, 1.7, 0.5, 0.06, "flat", ink); l.Box(1.1, 0, 0.03, 1.7, 0.5, 0.06, "flat", ink); l.Box(1.1, -1.15, 0.03, 1.7, 0.5, 0.06, "flat", ink);
                l.Box(1.7, 0.58, 0.03, 0.5, 0.65, 0.06, "flat", ink); l.Box(0.5, -0.58, 0.03, 0.5, 0.65, 0.06, "flat", ink);
            }
        }

        private static void Inside(LevelBuilder b)
        {
            // Doca sul: as portas de fora nunca ficam em linha com as de dentro.
            b.Wall(-17.8, 12, 17.8, 12, 0, 5, "brickPainted", new SolidOpts { T = 0.35, Gaps = new[] { Hole(12.6, 16.6, 3.4), Hole(28.8, 32.2, 3.2) } });
            b.Container(-14.6, 0, 17.8, GREEN, new ContainerOpts { AlongZ = true }); Crates(b, -5.6, 15, true); Crates(b, 9, 18.8, true); Forklift(b, 13.6, 18.4, true); Pallets(b, 5, 14.4, 5); Crates(b, 9, 14.4, true);
            Clutter.Load(b, 0.6, 0, 16.8, "s", 3); b.Prop("hand_truck", 16.9, 0, 22.8, 200).Prop("barrel_01", -17, 0, 22.9, 0).Prop("barrel_03", -16.2, 0, 23, 30);
            // Salão das estantes: corredores norte-sul, com travessas desencontradas.
            Rack(b, -10.5, -7.4, 1); Rack(b, -10.5, 5, 10.4); Rack(b, -5.4, -4, 7.6); Rack(b, 2.2, -7.4, -1.4); Rack(b, 2.2, 1.8, 10); Rack(b, 7.6, -4.6, 4); Rack(b, 12.6, 3, 10.6);
            Crates(b, 12.8, -7.6, true); Sandbags(b, -1.6, 4.2, 3, true); Crates(b, 4.9, 7.8, true, 0, false); Crates(b, -14.4, 10, true); b.Prop("wooden_military_crate", 5, 0, 11, 6).Prop("ammo_crate", 16.8, 0, 1, 80).Prop("industrial_storage_cart", -7.8, 0, -8.3, 10);
            Forklift(b, 15.6, 5.8, true, 0x9a3b22); Hazard(b, -17.4, 1.6, -11.4, 1.8); Hazard(b, -17.4, 5.9, -11.4, 6.1); b.Prop("overhead_crane", 0, 4.1, 2);
            // Depósito norte, sob o mezanino.
            b.Wall(-17.8, -10, 17.8, -10, 0, 3.35, "brickPainted", new SolidOpts { T = 0.3, Gaps = new[] { Hole(3.6, 6.6, 2.7), Hole(20.8, 24.4, 2.7), Sill(10, 13), Sill(29.4, 32.6) } });
            b.Block(-8.4, 0, -20.4, -8.1, 3.35, -14.6, "plaster"); b.Block(1, 0, -23.8, 1.3, 3.35, -18, "plaster");
            Crates(b, -13.4, -14, true); Crates(b, -3.4, -14.2); Crates(b, 6.2, -20.6, true, 0, false); Clutter.Load(b, -2.4, 0, -20.4, "s", 4);
            b.Prop("steel_frame_shelves_03", -4.6, 0, -23.3, 0).Prop("worn_metal_rack", -16.4, 0, -11, 180).Prop("steel_frame_shelves_01", 17.4, 0, -13, -90).Prop("barrel_01", 16.9, 0, -23, 0).Prop("barrel_01", 16.8, 0, -22.2, 50);
            // Mezanino, com escada no salão e outra no depósito.
            b.Block(-17.8, 3.35, -23.8, 8, U, -10, "grate");
            foreach (double x in new[] { -4.0, 3.4, 7.8 }) b.Box(V(x, 1.68, -12.2), V(0.24, 3.35, 0.24), "paintedSteel", Tint(STEEL));
            b.Stairs(-16.8, -3.8, "-z", 1.7, 0, U, 6.2, "grate", new StairOpts { Rail = true });
            b.Stairs(14.2, -16.6, "-x", 1.7, 0, U, 6.2, "grate", new StairOpts { Rail = true });
            b.Rail(-15.9, -10, 8, -10, U); b.Rail(8, -10, 8, -15.7, U); b.Rail(8, -17.5, 8, -23.8, U);
            // Sala do encarregado: meia parede com vista para as estantes.
            b.Wall(-9, -23.8, -9, -10.4, U, 2.6, "plasterBlue", new SolidOpts { T = 0.15, Gaps = new[] { Hole(1.2, 2.9, 2.2), Hole(10, 11.8, 2.2), Sill(4.5, 8.5) } });
            Lift(b, U, () => { LowWall(b, -7, -10.4, -1, -10.4, "wood", 1.05); Crates(b, 4.6, -13.4); Crates(b, 0.6, -19, false, 0, false); });
            b.Prop("metal_office_desk", -14.6, U, -21.8, 0).Prop("drawer_cabinet", -11.4, U, -23.3, 0).Prop("classic_laptop", -14.8, U + 0.79, -21.8, 8).Prop("metal_office_desk", -13.4, U, -14.6, 90);
            // Luz.
            foreach (var (x, z) in new (double, double)[] { (-14.0, 4.0), (-2, -2), (5, 6), (14, -4), (-2, 9.5) }) b.HangingLamp(x, 7.8, z, 0xffd2a0, 850);
            b.HangingLamp(-9, 7.8, 18, 0xffd2a0, 700); b.HangingLamp(8, 7.8, 18, 0xffd2a0, 700);
            Tubes(b, -17, -23, 7, -11, 3.3, 7, 0xffd9a0, 18); b.Tube(13, 5.4, -14, true, 0xdcecff, 24); b.Tube(-13.4, U + 2.5, -17, true, 0xffe3bd, 22); b.Tube(-1, U + 3.2, -17, true, 0xffe3bd, 22);
        }

        /// <summary>Tudo que liga o piso alto do galpão ao chão: rampas, escadas, plataforma e passarela.</summary>
        private static void Outworks(LevelBuilder b)
        {
            Ramp(b, -8, 28.6, "-z", 4, 0, H, 4.6); b.Stairs(7.8, 26, "-z", 3.5, 0, H, 2, "concrete", new StairOpts { Solid = true });
            b.Block(-10.35, 0, 24.2, -10.05, 1.5, 28, "concrete"); b.Block(-5.95, 0, 24.2, -5.65, 1.5, 28, "concrete");
            Ramp(b, -10.25, -28.2, "+z", 3.5, 0, H, 4.2); b.Stairs(10.5, -26, "+z", 3, 0, H, 2, "concrete", new StairOpts { Solid = true });
            // Plataforma de carga coberta.
            b.Block(-24, 0, -18, -18, H, 16, "concreteWorn"); Hazard(b, -23.95, -18, -23.75, 16, H);
            Ramp(b, -21, 20.6, "-z", 4, 0, H, 4.6); b.Stairs(-21, -20.1, "+z", 3, 0, H, 2.1, "concrete", new StairOpts { Solid = true });
            b.Stairs(-26.1, 7.3, "+x", 5, 0, H, 2.1, "concrete", new StairOpts { Solid = true });
            Canopy(b, -24.4, -12, -18.2, 15.6, 4.3, TEAL, 7, H, false, true);
            Lift(b, H, () => { Crates(b, -20.6, 11, true, 0, false); Crates(b, -19.6, -5.4, false, 0, false); Clutter.Load(b, -22.4, 0, -12, "e", 3); b.Prop("trash_can_rust", -18.8, 0, 14.6, 90); });
            foreach (double z in new[] { -6.0, 4, 12 }) b.Tube(-21, 4.2, z, false, 0xffe3bd, 20);
            // Passarela do mezanino à cabine.
            b.Block(-34, M - 0.25, -19.2, -17.9, M, -17, "grate"); foreach (double x in new[] { -28.6, -23.2 }) b.Block(x - 0.16, 0, -18.26, x + 0.16, M - 0.25, -17.94, "paintedSteel", Tint(STEEL));
            foreach (var (x0, x1, z) in new (double, double, double)[] { (-34.0, -18.2, -17.0), (-31.9, -18.2, -19.2) }) { b.Rail(x0, z, x1, z, M); b.Block(x0, M, z - 0.03, x1, M + 0.55, z + 0.03, "sheet", Tint(OCHRE)); }
            b.Stairs(-33, -25.4, "+z", 1.8, 0, M, 6.2, "grate", new StairOpts { Rail = true });
            // Saídas do lado leste.
            b.Stairs(20, 9, "-x", 3.2, 0, H, 2, "concrete", new StairOpts { Solid = true }); b.Stairs(20, -8.7, "-x", 1.8, 0, H, 2, "concrete", new StairOpts { Solid = true }); b.Stairs(20, 15, "-x", 2.4, 0, H, 2, "concrete", new StairOpts { Solid = true });
            b.Block(18.2, 4.3, 6.8, 21.4, 4.45, 11.2, "sheet", Tint(OCHRE));
        }

        // ------------------------------------------------------------ leste: triagem (ponto B), administração e estacionamento

        private static void Triage(LevelBuilder b)
        {
            b.Wall(18.2, 12, 36, 12, 0, 4, "brickPale", new SolidOpts { T = 0.35, Gaps = new[] { Hole(5.6, 11, 3.2) } }); SiteSign(b, 'B', 31.4, 2.2, 12.2, "s", 1.4);
            b.Wall(18.2, -24, 36, -24, 0, 3.6, "brickPale", new SolidOpts { T = 0.35, Gaps = new[] { Hole(3, 7.6, 3.2) } });
            // Ponto B: carga de triagem, coberta por um telheiro.
            Canopy(b, 23, -11, 33, -0.4, 4.4, OCHRE, 5);
            Conveyor(b, 30.6, -9.6, -3.4); Crates(b, 25.6, -7.4, true); b.Container(30, 0, -1.7, TEAL); Clutter.Load(b, 25.2, 0, -4.2, "s", 3); PackingTable(b, 27.8, -10.1, 1);
            SiteSign(b, 'B', 28, 5.4, -0.3, "s", 1.6); SiteSign(b, 'B', 28, 5.4, -11.1, "n", 1.6);
            foreach (double z in new[] { -8.0, -3 }) b.Tube(28, 4.3, z, true, 0xffe3bd, 26);
            // Quebra de visão nas duas pontas do pátio.
            b.Container(22, 0, 3.2, BLUE); b.Wall(28.6, 3.2, 33.8, 3.2, 0, 2.7, "brickPale", new SolidOpts { T = 0.35 }); LowWall(b, 24.4, 8.2, 28, 8.2); Planter(b, 31.4, 8.8, 4, 1.6); foreach (var (x, r, s) in new[] { (29.7, 0, 1.0), (31.0, 0, 1.08), (32.9, 180, 1.0) }) b.Prop("ivy_wall", x, 0, r == 0 ? 3.375 : 3.025, r, s);
            LowWall(b, 21, -16.6, 26.6, -16.6); b.Prop("covered_car", 32.6, 0, -19.6, 80); Crates(b, 20, -20.4, true, 0, false); Barriers(b, 28.6, -14.2, 2, true);
            b.Prop("trash_can", 18.8, 0, 5.6, 90).Prop("bench", 35.2, 0, -14.6, -90);
            Lamp(b, 19.2, -11.6); Lamp(b, 34.9, 3.4);
        }

        private static void Offices(LevelBuilder b)
        {
            const double x0 = 36, x1 = 54, z0 = -22, z1 = 12; var o = new SolidOpts { T = 0.3 }; var i = new SolidOpts { T = 0.18 };
            SolidOpts G(SolidOpts s, params Gap[] g) { var r = s.Clone(); r.Gaps = g; return r; }
            // Térreo: saguão ao sul, corredor para a triagem, arquivo ao norte.
            b.Wall(x0, z0, x0, z1, 0, U, "stone", G(o, Hole(14.6, 17.6, 2.8), Window(3, 8), Window(26.5, 31)));
            b.Wall(x1, z0, x1, z1, 0, U, "stone", G(o, Window(3, 7.5), Hole(14.4, 16.9, 2.8), Window(27, 31)));
            b.Wall(x0, z1, x1, z1, 0, U, "stone", G(o, Hole(8, 11.4, 2.8), Window(13, 16.5)));
            b.Wall(x0, z0, x1, z0, 0, U, "stone", G(o, Hole(3.6, 6.8, 2.8), Window(9, 14)));
            b.Wall(x0, -3.6, 49.6, -3.6, 0, U - 0.25, "plasterClean", G(i, Hole(5.4, 8, 2.6), Hole(11.6, 13.42, 2.6)));
            b.Wall(x0, -8.6, x1, -8.6, 0, U - 0.25, "plasterClean", G(i, Hole(3.4, 6, 2.6), Hole(12.4, 15, 2.6)));
            b.Wall(44.6, -21.8, 44.6, -8.7, 0, U - 0.25, "plasterClean", G(i, Hole(7.4, 10, 2.6)));
            // Laje com vão da escada; andar de cima com janelas e sacada para a triagem.
            Slab(b, x0 + 0.15, z0 + 0.15, x1 - 0.15, z1 - 0.15, U, "tilesFloor", 50, -2.85, 53.8, 3.6);
            b.Stairs(52.6, 3.6, "-z", 1.9, 0, U, 6.4, "stone", new StairOpts { Rail = true }); b.Block(50.9, 0, -2.8, 51.4, U - 0.3, 3.4, "plasterClean");
            b.Rail(50, -2.85, 50, 3.6, U); b.Rail(50, 3.6, 53.7, 3.6, U); b.Rail(50, -2.85, 51.6, -2.85, U);
            b.Wall(x0, z0, x0, z1, U, 3.2, "plasterBlue", G(o, Window(2.5, 7.5), Sill(10, 14.4), Sill(17.6, 21), Hole(29.2, 30.9, 2.3)));
            b.Wall(x1, z0, x1, z1, U, 3.2, "plasterBlue", G(o, Window(3, 8), Window(12, 17), Window(25, 30)));
            b.Wall(x0, z1, x1, z1, U, 3.2, "plasterBlue", o); foreach (double x in new[] { 40.4, 48.6 }) b.Deco(V(x, U + 1.6, z1 + 0.13), V(5, 1.3, 0.08), "windowDark"); b.Wall(x0, z0, x1, z0, U, 3.2, "plasterBlue", G(o, Window(2, 7), Window(10, 15)));
            b.Wall(x0, 4, 48, 4, U, 2.9, "plasterClean", G(i, Hole(8, 10, 2.3))); b.Wall(43.4, -21.8, 43.4, -6, U, 2.9, "plasterClean", G(i, Hole(3, 5, 2.3), Hole(11, 13.4, 2.3)));
            b.Block(x0 - 0.3, U + 3.2, z0 - 0.3, x1 + 0.3, U + 3.45, z1 + 0.3, "concrete"); foreach (double z in new[] { z0 - 0.2, z1 + 0.2 }) b.Deco(V(45, U + 3.75, z), V(18.6, 0.6, 0.2), "concrete"); foreach (double x in new[] { x0 - 0.2, x1 + 0.2 }) b.Deco(V(x, U + 3.75, -5), V(0.2, 0.6, 34.6), "concrete");
            b.Deco(V(x0 - 0.18, U - 0.1, -5), V(0.1, 0.35, 34), "paintedSteel", Tint(TEAL)); b.Deco(V(45, U - 0.1, z1 + 0.18), V(18, 0.35, 0.1), "paintedSteel", Tint(TEAL));
            // Escada de incêndio até a triagem.
            b.Block(34, U - 0.2, 6.6, 35.85, U, 9.6, "grate"); b.Block(34.1, 0, 9.3, 34.3, U - 0.2, 9.5, "paintedSteel", Tint(STEEL)); b.Stairs(35, 0.4, "+z", 1.6, 0, U, 6.2, "grate", new StairOpts { Rail = true });
            b.Rail(34, 6.7, 34, 9.6, U); b.Rail(34, 9.6, 35.8, 9.6, U);
            // Mobília do térreo.
            b.Block(42, 0, 5.4, 47, 1.1, 6.2, "wood"); foreach (double x in new[] { 40.0, 48.6 }) b.Box(V(x, (U - 0.25) / 2, 2), V(0.6, U - 0.25, 0.6), "stone");
            Clutter.Seats(b, 37.2, 0, 4, "e", "waiting_seats_used"); Clutter.Vending(b, 53.3, 0, 8.6, "w", "vending_used"); b.Prop("potted_plant_02", 36.9, 0, 11.1, 0).Prop("potted_pachira", 53.0, 0, 11.0, 60);
            Clutter.Lockers(b, 41, 0, -21.4, "s", 3); foreach (double z in new[] { -18.6, -15.8 }) b.Prop("metal_office_desk", 40.4, 0, z, 0); foreach (double z in new[] { -19.4, -16.4, -11.4 }) b.Prop("steel_frame_shelves_03", 48.8, 0, z, 0); b.Prop("drawer_cabinet", 53.4, 0, -14, -90);
            b.Prop("trash_can", 37, 0, -8.1, 0);
            // Mobília de cima.
            foreach (var (x, z) in new (double, double)[] { (39.4, -16.6), (39.4, -10.6), (47.6, -17.2), (50.8, -12.2), (47.2, -10) }) b.Prop("metal_office_desk", x, U, z, 90);
            b.Prop("drawer_cabinet", 52.9, U, -21.3, 0).Prop("drawer_cabinet", 44.1, U, -19.4, 90).Prop("worn_metal_rack", 36.7, U, -4.5, 90).Prop("steel_frame_shelves_01", 42.4, U, -21.4, 0);
            b.Box(V(41.6, U + 0.4, 8), V(4.4, 0.8, 1.5), "wood"); Clutter.Whiteboard(b, 40, U, 4.12, "s");
            Tubes(b, 37, -21, 53, -9, U - 0.3, 7); Tubes(b, 37, -3, 49, 11, U - 0.3, 7); b.Tube(42, U - 0.3, -6.1, true); b.Tube(50, U - 0.3, -6.1, true);
            Tubes(b, 37, -21, 53, 3, U + 3.1, 8); Tubes(b, 37, 5, 53, 11, U + 3.1, 8);
        }

        private static void CarPark(LevelBuilder b)
        {
            for (double x = 36.6; x < 53; x += 3.2) foreach (double z in new[] { 15.2, 30.4 }) b.Deco(V(x, 0.012, z), V(0.12, 0.02, 5), "flat", new SolidOpts { Tint = 0xd8d2c0, CastShadow = false });
            foreach (var (x, z, r) in new (double, double, double)[] { (38.2, 16.4, 0.0), (51, 16.4, 180), (41.4, 30.2, 180), (44.6, 30.4, 0) }) b.Prop("covered_car", x, 0, z, r);
            WaterTower(b, 50.6, 23.4, 9.5);
            Planter(b, 42.4, 22.8, 7, 1.8); BareTree(b, 24, 19.4); BareTree(b, 52.4, 31.6, 4.4, 0, 170, false); b.Container(22.4, 0, 25.6, RUST); b.Container(33.2, 0, 22.2, GREEN); LowWall(b, 28.6, 16.4, 33.4, 16.4); Barriers(b, 34.6, 27.6, 2, false);
            b.Prop("utility_box_02", 34, 0, 12.5, 0).Prop("hydrant", 19, 0, 30).Prop("trash_can", 48.6, 0, 12.6, 0); Clutter.Bins(b, 53.2, 0, 27.6, "w");
            Lamp(b, 35.4, 19.4); Lamp(b, 37.6, 26.2); Mast(b, 20, 21.6, 8);
        }

        // ------------------------------------------------------------ norte: base da defesa

        private static void North(LevelBuilder b)
        {
            // Muro da doca: a base fica atrás, e se sai pelas pontas.
            Building(b, -29.6, -47.6, -14.4, -40, 2, new FacadeStyle { Mat = "brickPale", Trim = 0xc9c1ae }, "s");
            b.Block(-5.5, 0, -34.2, 6, 3.4, -33.8, "concrete"); b.Container(-9.9, 0, -44.8, GREEN, new ContainerOpts { AlongZ = false }); b.Container(10.6, 0, -43.5, BLUE, new ContainerOpts { AlongZ = true });
            Barriers(b, -4, -35.2, 2, true); Pallets(b, 5, -35, 4); Crates(b, 9.4, -30.4); Crates(b, 11.4, -34.2, true); Crates(b, -6.8, -32.8, true); Crates(b, 3.2, -29.6);
            // Portão da ferrovia, com vista cortada para a rua norte.
            b.Wall(-18, -40, -18, -24.2, 0, 4, "concrete", new SolidOpts { T = 0.35, Gaps = new[] { Hole(2, 7, 3.4) } }); SiteSign(b, 'A', -17.8, 2.4, -30, "e", 1.4);
            b.Wall(-30, -30, -18.2, -30, 0, 4, "concrete", new SolidOpts { T = 0.35, Gaps = new[] { Hole(3, 8, 3.4) } });
            Crates(b, -28.4, -37.6, true); b.Prop("covered_car", -21.6, 0, -33, 24); Barriers(b, -22.6, -36.9, 1, true);
            // Rua norte até a administração.
            b.Wall(18, -34, 18, -24, 0, 4, "concrete", new SolidOpts { T = 0.35, Gaps = new[] { Hole(2.4, 7.4, 3.4) } }); SiteSign(b, 'B', 17.8, 2.4, -25.3, "w", 1.2);
            b.Container(29.4, 0, -28.9, OCHRE, new ContainerOpts { AlongZ = true }); Crates(b, 47.6, -26.4, true); BareTree(b, 51.6, -31); Clutter.Bins(b, 36.6, 0, -33.2, "s"); Barriers(b, 24.6, -31.6, 2, true);
            Mast(b, 12, -36, 9); Mast(b, -16.4, -38.6, 9); Lamp(b, 42.6, -23.4); Lamp(b, 26, -25);
        }

        private static void Items(LevelBuilder b)
        {
            foreach (var (x, y, z, face, kind) in new[] { (37.0, 0.0, -21.85, "s", "fire_extinguisher"), (43.31, 3.6, -15.5, "w", "extinguisher_co2"), (-44.0, 0.0, 45.8, "n", "extinguisher_old"), (20.5, 0.0, 11.83, "n", "extinguisher_co2"), (-34.0, 0.0, -18.5, "e", "extinguisher_old") }) Clutter.Extinguisher(b, x, y, z, face, kind);
            foreach (var (x, y, z) in new (double, double, double)[] { (-34.0, 0.0, 24.6), (-50.6, 0, -24), (3.4, H, 22.8), (16.6, H, -20.6), (50, 0, 20), (39, 0, -27), (-13, H + U, -19), (52, 0, 47), (-58, 0, -14), (-14, 0, 64), (-47, 0, 58.6) }) b.Pickup(PickupKind.Ammo, x, y, z);
            foreach (var (x, y, z) in new (double, double, double)[] { (-36.4, M, -18.6), (0, H, 0), (45, U, 8.0 + 2.2), (-36, 0, 44) }) b.Pickup(PickupKind.Armor, x, y, z);
            foreach (var (x, y, z) in new (double, double, double)[] { (-43.6, 0.0, 6), (-21, H, -14), (16.8, H, -4), (35, 0, -21), (46, 0, -6), (28, 0, 38), (0, 0, -31.4), (-64, 0, 4), (60, 0, 18), (46, 0, -41) }) b.Pickup(PickupKind.Health, x, y, z);
        }

        // ------------------------------------------------------------ anel de fora: caminhos de flanco

        /// <summary>Armazém velho: corre por dentro, paralelo à Linha 3, com janelas para ela.</summary>
        private static void OldStore(LevelBuilder b)
        {
            const double h = 5.4;
            b.Wall(-52, -30, -52, 28, 0, h, "brickPale", new SolidOpts { T = 0.4, Gaps = new[] { Hole(6, 9.4, 3), Sill(14, 18), Hole(27, 30.4, 3), Sill(36, 40), Hole(47.4, 50.8, 3) } });
            b.Wall(-66, -30, -66, 28, 0, h, "brickPale", new SolidOpts { T = 0.4 }); b.Wall(-66, -30, -52, -30, 0, h, "brickPale", new SolidOpts { T = 0.4, Gaps = new[] { Hole(7, 10, 3) } }); b.Wall(-66, 28, -52, 28, 0, h, "brickPale", new SolidOpts { T = 0.4, Gaps = new[] { Hole(2.4, 5.4, 3) } });
            b.Wall(-65.8, 9.6, -52.2, 9.6, 0, h, "plaster", new SolidOpts { T = 0.25, Gaps = new[] { Hole(2, 5, 2.9) } }); b.Wall(-65.8, -10.4, -52.2, -10.4, 0, h, "plaster", new SolidOpts { T = 0.25, Gaps = new[] { Hole(8.4, 11.4, 2.9) } });
            b.Block(-66.3, h, -30.3, -51.7, h + 0.2, 28.3, "corrugated"); for (double z = -26; z < 28; z += 6) Truss(b, -65.8, -52.2, h - 1.1, z);
            foreach (double z in new[] { -22.0, -4, 4, 20 }) b.Block(-59.25, 0, z - 0.25, -58.75, h, z + 0.25, "brickPale");
            Rack(b, -63.4, 12, 22); Crates(b, -56.4, 15, true, 0, false); b.Container(-61.4, 0, 0, RUST); Crates(b, -55, 5.6); Spool(b, -64.2, 6.8, 1.6, false, 0x7a5a3a); Crates(b, -55.4, -6.8, true);
            Rack(b, -56.2, -26, -18); Crates(b, -63, -16.4, true); Pallets(b, -61.4, -26.6, 5); Clutter.Load(b, -64, 0, -6.6, "e", 3); b.Prop("barrel_01", -65.2, 0, -28.8, 0).Prop("barrel_03", -64.4, 0, -29.1, 30).Prop("covered_car", -55.6, 0, 24.6, 86);
            foreach (var (x, z) in new (double, double)[] { (-59, 14.5), (-59, 0.6), (-59, -17) }) b.HangingLamp(x, h - 0.2, z, 0xffd2a0, 650);
        }

        /// <summary>Refeitório e vestiário dos ferroviários, no canto sudoeste: flanco por trás da oficina.</summary>
        private static void Canteen(LevelBuilder b)
        {
            const double h = 3.4;
            b.Wall(-66, 28, -66, 46, 0, 5, "concreteDark", new SolidOpts { T = 0.4 });
            // Pátio do refeitório ao norte e a leste; o prédio ocupa o canto.
            b.Room(-62, 52, -44, 64, 0, h, "plasterOchre", new RoomGaps { N = new[] { Hole(12.6, 15.4, 2.8), Window(2, 5), Window(7, 10) }, E = new[] { Hole(7.4, 10.2, 2.8), Window(1.6, 4.6) }, W = new[] { Hole(2, 4.6, 2.8) } });
            b.Wall(-54.6, 52.2, -54.6, 63.8, 0, h - 0.2, "tilesWhite", new SolidOpts { T = 0.18, Gaps = new[] { Hole(7.6, 10, 2.6) } });
            b.Deco(V(-53, 0.008, 58), V(17.7, 0.016, 11.7), "tilesFloor"); b.Block(-62.4, h, 51.6, -43.6, h + 0.22, 64.4, "concrete");
            Clutter.Lockers(b, -58.4, 0, 63.6, "n", 4); Clutter.Lockers(b, -59, 0, 58, "s", 3); b.Prop("bench", -58, 0, 60.6, 0).Prop("bench", -58.6, 0, 55.4, 0);
            foreach (var (x, z) in new (double, double)[] { (-51.4, 55), (-51.4, 60.4), (-47.6, 61) }) b.Box(V(x, 0.39, z), V(2.2, 0.78, 0.9), "wood"); b.Block(-49.4, 0, 56.2, -45.8, 1.05, 57, "tilesWhite"); Clutter.Vending(b, -44.6, 0, 53, "w");
            Tubes(b, -61, 53, -45, 63, h - 0.02, 6);
            Freight(b, -60, 38.4, 9, "box", RUST); Track(b, -60, 28.6, 45.8); Crates(b, -55, 43.6, true); Barriers(b, -56, 31.6, 2, true); b.Container(-37.6, 0, 57.4, TEAL, new ContainerOpts { AlongZ = true }); Crates(b, -34.6, 49.6, true, 0, false); Planter(b, -40, 49.2, 4, 1.6); b.Prop("covered_car", -36.4, 0, 65, 88);
            Crates(b, -64, 49.6, false); BareTree(b, -56.6, 48.8, 5); Clutter.Bins(b, -46, 0, 66.6, "n"); Barriers(b, -63.8, 60, 1, true); Mast(b, -41.4, 65.6, 8); Mast(b, -64.6, 30, 8);
        }

        /// <summary>Sucata e balança, no canto sudeste: liga o pátio sul à rua dos fundos.</summary>
        private static void Scrapyard(LevelBuilder b)
        {
            b.Block(38, 0, 46, 50, 0.22, 49.6, "antislip"); Hazard(b, 38, 45.8, 50, 45.98); Hazard(b, 38, 49.62, 50, 49.8); Put(b, 44.4, 0.22, 47.8, 0, () => Truck(b, 0, 0, false, false, 8.5));
            b.Wall(54, 34, 54, 41, 0, 5, "concreteDark", new SolidOpts { T = 0.4 }); b.Wall(54, 41, 60.4, 41, 0, 5, "concreteDark", new SolidOpts { T = 0.4 });
            b.Container(37, 0, 56, GREEN, new ContainerOpts { AlongZ = true }); b.Container(37, 2.6, 56.4, OCHRE, new ContainerOpts { AlongZ = true }); b.Container(46, 0, 58.6, RUST); b.Container(46.4, 0, 61.2, BLUE); b.Container(46, 2.6, 59.9, TEAL); b.Container(57.4, 0, 52, RUST, new ContainerOpts { AlongZ = true, Open = true }); b.Container(62.6, 0, 47, BLUE, new ContainerOpts { AlongZ = true });
            Pallets(b, 35, 39.6, 6); Crates(b, 40.6, 38.4, true); Crates(b, 55, 61.4, true, 0, false); b.Prop("covered_car", 49.6, 0, 38, 20).Prop("covered_car", 62.4, 0, 60.2, -30); Barriers(b, 51.6, 53.6, 2, false); Clutter.Wheelset(b, 34, 0, 62.6, "e"); Clutter.Sleepers(b, 40.6, 0, 63.6, "n");
            Mast(b, 52.4, 43.2, 9); Mast(b, 34.4, 50.6, 9); Mast(b, 60.4, 56.4, 9);
        }

        /// <summary>Rua dos fundos: atrás da administração, do canto sudeste ao nordeste.</summary>
        private static void BackStreet(LevelBuilder b)
        {
            // Dois portões desencontrados cortam a rua, que senão se veria de ponta a ponta.
            b.Wall(54, -16, 60.2, -16, 0, 4, "concrete", new SolidOpts { T = 0.35 }); b.Wall(57.1, 14, 66, 14, 0, 4, "concrete", new SolidOpts { T = 0.35 });
            b.Container(57.6, 0, 27.4, OCHRE, new ContainerOpts { AlongZ = true }); Barriers(b, 63.4, 21, 2, true); b.Prop("covered_car", 63.2, 0, 10.4, 176); Crates(b, 57, 6.8, true, 0, false); Put(b, 62.6, 0, -7, 0, () => Truck(b, 0, 0, true, false, 8.5));
            Crates(b, 56.4, -11.6, false, 0, false); Planter(b, 56, -1.4, 1.6, 4); Barriers(b, 57.6, -19.6, 2, true); b.Container(63.4, 0, -25, GREEN, new ContainerOpts { AlongZ = true }); b.Prop("covered_car", 57.2, 0, -30.4, -12); Crates(b, 55, -39, true); Barriers(b, 61.8, -40.2, 2, true);
            foreach (double z in new[] { 12.4, -14.6, -33.6 }) Lamp(b, 65, z); Clutter.Bins(b, 65, 0, 2.6, "w"); BareTree(b, 64.4, 33.4, 5, 0, 90);
        }

        /// <summary>Garagem coberta ao norte da rua: atalho da base da defesa à rua dos fundos.</summary>
        private static void Garage(LevelBuilder b)
        {
            const double h = 4.6;
            b.Wall(14.2, -34, 50, -34, 0, h, "factory", new SolidOpts { T = 0.35, Gaps = new[] { Hole(8.6, 13, 3.2), Hole(25.6, 30, 3.2) } }); b.Wall(50, -48, 50, -34, 0, h, "factory", new SolidOpts { T = 0.35, Gaps = new[] { Hole(4.4, 8.8, 3.2) } });
            b.Wall(14, -48, 14, -34, 0, h, "factory", new SolidOpts { T = 0.42, Gaps = new[] { Hole(8.4, 11.6, 3) } });
            b.Block(13.7, h, -48.2, 50.3, h + 0.22, -33.7, "corrugated"); foreach (double x in new[] { 23.0, 32, 41 }) b.Block(x - 0.3, 0, -41.3, x + 0.3, h, -40.7, "concrete");
            foreach (var (x, z, r) in new (double, double, double)[] { (19, -44.6, 2), (27.4, -44.8, -3), (45.6, -36.8, 90), (36.2, -44.8, 4) }) b.Prop("covered_car", x, 0, z, r);
            Crates(b, 32, -37.2, true); Crates(b, 41, -44.4, false, 0, false); Clutter.Workbench(b, 48.2, 0, -47.2, "s"); Clutter.Lockers(b, 17, 0, -34.6, "n", 4); Barriers(b, 20.8, -38.4, 1, false); b.Prop("barrel_01", 49.2, 0, -45, 0);
            Tubes(b, 16, -47, 49, -35, h - 0.05, 9);
        }

        /// <summary>Desvio norte: a Linha 3 continua além do muro e dá a volta até a base da defesa.</summary>
        private static void Siding(LevelBuilder b)
        {
            Crates(b, -58.6, -40.4, true); b.Container(-55, 0, -44.6, BLUE); Clutter.Sleepers(b, -63.8, 0, -36, "e"); Barriers(b, -54.4, -33.4, 1, false);
            Track(b, -47, -47, -30.4); Track(b, -40, -47, -30.4); Freight(b, -40, -39.4, 9, "flat", 0xffffff); b.Container(-40, 1.18, -39.4, OCHRE, new ContainerOpts { AlongZ = true });
            Crates(b, -50, -38.4, true, 0, false); Barriers(b, -46.4, -43.4, 2, true); Clutter.Wheelset(b, -34, 0, -45.6, "s"); Crates(b, -34.4, -38.8); Mast(b, -36.6, -32.4, 9); b.Prop("utility_box_02", -31.2, 0, -44, -90);
        }
    }
}
