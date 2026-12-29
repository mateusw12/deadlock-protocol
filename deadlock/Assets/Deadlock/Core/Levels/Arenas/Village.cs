using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.ArenaKit;
using static Deadlock.Core.Alpine;

namespace Deadlock.Core
{
    /// <summary>
    /// Vila na montanha, 160 x 120 m, para Conquista com até 16 por time. Oeste é o ataque, leste a defesa; um riacho congelado corta o mapa em x 18..24.
    /// Norte alto (1,4 m) com celeiro e estalagem, colina da igreja (2,4 m) ao meio, praça no centro, serraria ao sul-oeste e ponte ao sul-leste.
    /// Planta em docs/unity/fases/village.svg.
    /// </summary>
    public static class ArenaVillage
    {
        /// <summary>Altura do planalto norte, do alto da igreja e do leito do riacho.</summary>
        private const double T = 1.4, K = 2.4, BED = -2.1;

        /// <summary>Só para medir e desenhar: a fase não serve ao modo Bomba, por isso fica fora de ArenaPlans.</summary>
        public static readonly ArenaPlan Plan = new ArenaPlan
        {
            Id = "village",
            Arena = new Arena(
                new BySite<Area>(new Area(-9, -9, 6, 6), new Area(24.5f, 9, 34, 22)),
                new BySide<Area>(new Area(-78, 6, -68, 28), new Area(68, 6, 78, 28))),
            Lanes = new[]
            {
                new Lane("Norte: celeiro, igreja e estalagem", V(-46, 1.4, -30), V(-21, 0, -35), V(-14, 2.4, -35), V(10, 2.4, -40), V(40, 1.4, -38), V(56, 1.4, -24)),
                new Lane("Centro: estrada, praça e ponte", V(-52, 0, 14), V(-24, 0, 10), V(-6, 0, 4), V(10, 0, 13), V(21, 0, 14), V(42, 0, 14), V(58, 0, 15)),
                new Lane("Sul: serraria e vau", V(-58, 0, 38), V(-40, 0, 46), V(-16, 0, 44), V(8, 0, 48), V(16, 0, 56), V(26, 0, 57), V(36, 0, 44), V(58, 0, 30)),
            },
            // Tirados de ArenaSurvey.Scatter.
            Solo = new[]
            {
                V(-42.25, 1.4, -56.75), V(50.75, 1.4, -56.25), V(-4.25, 0, -20.75), V(-45.75, 0, -9.75), V(30.75, 0, -0.75), V(70.75, 0, 5.75), V(-5.75, 0, 23.75), V(-67.25, 0, 28.75),
                V(47.25, 0, 42.75), V(11.25, 0, -57.25), V(-64.75, 4.4, -32.25), V(10.25, 0, 57.75), V(74.75, 1.4, -29.25), V(-41.75, 0, 56.75), V(20.75, -2.1, 32.25), V(31.25, 0, -32.25),
                V(-78.75, 1.4, -57.75), V(77.75, 0, 56.75), V(-76.25, 0, -5.75), V(-21.75, 3, -3.75), V(-76.75, 0, 58.75), V(-28.25, 1.4, -31.75), V(-17.75, 0, -56.75), V(-47.25, 3, 19.25),
                V(41.75, 3, 22.75), V(11.75, 3, -6.25), V(-25.25, 0, 39.25), V(29.75, 3, 52.75), V(58.75, 4.4, -38.25), V(50.25, 1.4, -17.75), V(8.25, 3, 35.25), V(77.25, 1.4, -56.75),
            },
            Callouts = new[]
            {
                new Callout("Base oeste", "West base", -73, 0, 17), new Callout("Base leste", "East base", 73, 0, 17),
                new Callout("Serraria", "Sawmill", -40, 0, 30), new Callout("Celeiro", "Barn", -44, 1.4, -32), new Callout("Praça", "Square", -2, 0, -2),
                new Callout("Estalagem", "Inn", 48, 1.4, -32), new Callout("Ponte Velha", "Old bridge", 30, 0, 17), new Callout("Igreja", "Church", 6, 2.4, -34),
                new Callout("Cemitério", "Graveyard", -14, 2.4, -44), new Callout("Beco fundo", "Deep lane", -21, 0, -30), new Callout("Riacho", "Creek", 21, -2.1, -2),
                new Callout("Passarela", "Footbridge", 21, 0, -30), new Callout("Vau", "Ford", 18, 0, 55.5), new Callout("Bosque sul", "South woods", -8, 0, 52),
                new Callout("Bosque norte", "North woods", -68, 1.4, -50), new Callout("Prefeitura", "Town hall", -23, 0, -3), new Callout("Moinho", "Mill", 28, 0, 44),
                new Callout("Sítio", "Farmstead", -60, 1.4, -26), new Callout("Estábulo", "Stable", 66, 1.4, -26), new Callout("Portão da vila", "Village gate", -17, 0, 14),
                new Callout("Curral", "Paddock", 54, 0, 40),
            },
        };

        public static LevelDef Village()
        {
            var b = new LevelBuilder();
            Terrain(b); Borders(b); Creek(b); Roads(b);
            Church(b); Plaza(b); Barn(b); Sawmill(b); Inn(b); Bridge(b);
            Town(b); Bases(b); Woods(b); Cover(b); Screens(b); Ruin(b, -54.5, -30.8, T, false); Lights(b); Items(b);
            AlpineStreet.Dress(b);
            AlpineRooms.Dress(b);
            AlpineSnow.Dress(b);
            Hidden(b);
            var def = b.Build(new LevelDef
            {
                Index = 5, Id = "village", Name = "Vila na Montanha", Place = "Alto da serra · 16h50",
                Briefing = "Vila de pedra e madeira sob a neve. A igreja domina o centro, o riacho congelado divide as duas margens e cinco setores mudam de mão a cada investida.",
                BoundsMin = V(-83, -3, -63), BoundsMax = V(83, 17, 63),
                Env = new LevelEnv
                {
                    Hdri = "kloofendal_overcast_puresky", Sky = "kloppenheim_07_puresky", SkyIntensity = 1, EnvIntensity = 1.9f, HasSun = true, SunDir = V(0.62, -0.55, -0.3), SunColor = 0xffe4c4, SunIntensity = 4.8f,
                    FogColor = 0xaab6c6, FogNear = 50, FogFar = 260, Background = 0xaab6c6, Exposure = 1.22f, Fill = 0.55f, Particles = "snow", Reverb = 0.7f, Ambience = "port",
                },
                StartP = V(-73, 0, 17), StartYaw = (float)(-Math.PI / 2),
            });
            def.Sectors.Add(Sector(b, "base-attack", "Base oeste", -73, 0, 17, 8, -77.5, 7, -69, 27, 24));
            def.Sectors.Add(Sector(b, "sawmill", "Serraria", -38.5, 0, 30, 9, -45.5, 24, -31.5, 31, 16));
            def.Sectors.Add(Sector(b, "barn", "Celeiro", -44, T, -31, 9, -50, -34, -37, -25, 16));
            def.Sectors.Add(Sector(b, "square", "Praça da Matriz", -2, 0, -2, 10, -11, -9, 1, 4, 16));
            def.Sectors.Add(Sector(b, "inn", "Estalagem", 46, T, -31, 9, 40, -35, 54, -25, 16));
            def.Sectors.Add(Sector(b, "bridge", "Ponte Velha", 30, 0, 16, 9, 27, 19, 37, 28, 16));
            def.Sectors.Add(Sector(b, "base-defense", "Base leste", 73, 0, 17, 8, 69, 7, 77.5, 27, 24));
            return def;
        }

        /// <summary>Tira o desenho sem colisão que ficou inteiro dentro de um bloco maciço: ninguém vê.</summary>
        private static void Hidden(LevelBuilder b)
        {
            var mass = b.Solids.FindAll(s => s.Visible && s.Collider != SolidCollider.None && s.Shape == SolidShape.Box && s.Model < 0 && s.Ry == 0 && s.Rx == 0 && s.Rz == 0 && s.S.X * s.S.Y * s.S.Z > 0.2f);
            b.Solids.RemoveAll(s => s.Collider == SolidCollider.None && s.Model < 0 && s.Ry == 0 && s.Rx == 0 && s.Rz == 0 && mass.Exists(m =>
                Math.Abs(s.P.X - m.P.X) + s.S.X / 2 <= m.S.X / 2 && Math.Abs(s.P.Y - m.P.Y) + s.S.Y / 2 <= m.S.Y / 2 && Math.Abs(s.P.Z - m.P.Z) + s.S.Z / 2 <= m.S.Z / 2));
        }

        private static SectorDef Sector(LevelBuilder b, string id, string name, double x, double y, double z, float radius, double x0, double z0, double x1, double z1, int spawns) =>
            new SectorDef { Id = id, Name = name, P = V(x, y, z), Radius = radius, Spawns = Spots(b, x0, z0, x1, z1, y, spawns) };

        // ------------------------------------------------------------ terreno

        private static void Terrain(LevelBuilder b)
        {
            // Chão em duas margens e o leito entre elas.
            b.Block(-80, -3, -60, 18, 0, 60, "snow"); b.Block(24, -3, -60, 80, 0, 60, "snow"); b.Block(18, -3, -60, 24, BED, 60, "ice");
            // Planalto oeste, colina da igreja e planalto leste, com a face de pedra.
            Plateau(b, -79.8, -59.8, -24, -14, T); Plateau(b, -18, -48, 12, -22, K); Plateau(b, 34, -59.8, 79.8, -14, T);
            // Subidas do planalto oeste.
            foreach (double x in new[] { -62.0, -34.0 }) Slope(b, x, -8, "-z", 5, 0, T, 6, "snow");
            Slope(b, -18, -52, "-x", 5, 0, T, 6, "snow");
            // Colina: ladeira da praça, do norte, do riacho e escada de pedra no beco.
            Slope(b, 6, -12, "-z", 6, 0, K, 10, "cobble");
            Slope(b, -8, -56, "+z", 4.4, 0, K, 8, "snow");
            Slope(b, 17.4, -40, "-x", 3.4, 0, K, 5.4, "snow");
            b.Stairs(-23.2, -35, "+x", 2.6, 0, K, 5.2, "stoneBlocks", new StairOpts { Solid = true });
            // Subidas do planalto leste.
            foreach (double x in new[] { 40.0, 64.0 }) Slope(b, x, -8, "-z", 5, 0, T, 6, "snow");
            Slope(b, 28, -44, "+x", 5, 0, T, 6, "snow");
        }

        private static void Plateau(LevelBuilder b, double x0, double z0, double x1, double z1, double y)
        {
            b.Block(x0 + 0.05, 0, z0 + 0.05, x1 - 0.05, y, z1 - 0.05, "snow");
            // Arrimo: pedra por fora, um dedo abaixo do topo.
            foreach (double z in new[] { z0, z1 }) b.Deco(V((x0 + x1) / 2, (y - 0.04) / 2, z), V(x1 - x0 + 0.06, y - 0.04, 0.16), "stoneRustic");
            foreach (double x in new[] { x0, x1 }) b.Deco(V(x, (y - 0.04) / 2, (z0 + z1) / 2), V(0.16, y - 0.04, z1 - z0 + 0.06), "stoneRustic");
        }

        /// <summary>Ladeira: (x, z) é o meio do pé; a laje grossa esconde o vão de baixo.</summary>
        private static void Slope(LevelBuilder b, double x, double z, string dir, double width, double y0, double y1, double run, string mat)
        {
            double ux = dir == "+x" ? 1 : dir == "-x" ? -1 : 0, uz = dir == "+z" ? 1 : dir == "-z" ? -1 : 0, ang = Math.Atan2(y1 - y0, run), len = JsMath.Hypot(run, y1 - y0), th = 0.3;
            double ry = dir == "-z" ? 0 : dir == "+z" ? Math.PI : dir == "-x" ? Math.PI / 2 : -Math.PI / 2;
            b.Box(V(x + ux * run / 2, (y0 + y1) / 2 - th / 2 / Math.Cos(ang), z + uz * run / 2), V(width, th, len), mat, new SolidOpts { Rx = ang, Ry = ry });
            // Enchimento em degraus por baixo, que também para a bala.
            const int N = 8;
            for (int i = 1; i < N; i++)
            {
                double d = (i + 0.5) * run / N, top = y0 + (y1 - y0) * i / N - 0.12;
                if (top - y0 < 0.06) continue;
                b.Box(V(x + ux * d, (y0 + top) / 2, z + uz * d), ux != 0 ? V(run / N, top - y0, width - 0.06) : V(width - 0.06, top - y0, run / N), "stoneRustic");
            }
        }

        private static void Borders(LevelBuilder b)
        {
            foreach (double z in new[] { -60.2, 60.2 }) { b.Block(-80.4, BED, z - 0.3, 80.4, 6, z + 0.3, "stoneStacked"); b.Block(-80.5, 6, z - 0.4, 80.5, 6.18, z + 0.4, "snow"); }
            foreach (double x in new[] { -80.2, 80.2 }) { b.Block(x - 0.3, 0, -59.9, x + 0.3, 6, 59.9, "stoneStacked"); b.Block(x - 0.4, 6, -59.8, x + 0.4, 6.18, 59.8, "snow"); }
            // Paredão de rocha por fora, só desenho.
            for (int i = 0; i < 20; i++)
            {
                double x = -78 + i * 8.2, s = 1 + (i % 3) * 0.22;
                b.Prop(i % 2 == 0 ? "cliff_a" : "cliff_b", x, -0.5, -65.5 - (i % 4), i * 67, s * 1.25);
                b.Prop(i % 2 == 0 ? "cliff_b" : "cliff_a", x + 3, -0.5, 65.5 + (i % 3), i * 41, s);
            }
            for (int i = 0; i < 14; i++)
            {
                double z = -55 + i * 8.4;
                b.Prop(i % 3 == 0 ? "cliff_c" : "cliff_a", -86 - (i % 3), -1, z, i * 53, i % 3 == 0 ? 0.9 : 1.2);
                b.Prop(i % 3 == 1 ? "cliff_c" : "cliff_b", 86 + (i % 2), -1, z + 3, i * 71, i % 3 == 1 ? 0.9 : 1.3);
            }
        }

        private static void Creek(LevelBuilder b)
        {
            // Margens de pedra, com falhas nos vaus.
            foreach (var (x, k) in new[] { (18.0, 1), (24.0, -1) })
                foreach (var (z0, z1) in new[] { (-53.0, 11.0), (17.0, 53.0) })
                {
                    b.Deco(V(x + k * 0.07, BED / 2 - 0.02, (z0 + z1) / 2), V(0.14, -BED - 0.04, z1 - z0), "stoneRustic");
                    for (double z = z0 + 1.2; z < z1 - 0.6; z += 3.7) b.Prop(((int)(z * 7)) % 2 == 0 ? "rock_d" : "rock_e", x + k * 0.75, BED, z, z * 47, 0.8);
                }
            // Vaus: descida e subida nas duas margens.
            foreach (double z in new[] { -56.0, 56.0 }) { Slope(b, 21, z, "-x", 5.6, BED, 0, 3, "snow"); Slope(b, 21, z, "+x", 5.6, BED, 0, 3, "snow"); }
            // Rampas encostadas na margem, no meio do caminho.
            Slope(b, 19, -12, "+z", 2, BED, 0, 5, "snow"); Slope(b, 23, 27, "-z", 2, BED, 0, 5, "snow");
            // Gelo rachado e pedras no leito: cobertura para quem vem por baixo.
            foreach (var (x, z, t) in new[] { (20.0, -44.0, 30.0), (22.2, -20.0, 140.0), (21.8, -2.0, 75.0), (22.0, 6.0, 200.0), (20.2, 27.0, 20.0), (22.4, 34.0, 95.0), (21.0, 44.0, 160.0) }) b.Prop("boulder_c", x, BED, z, t, 1.5);
            // Pilares de uma ponte caída, de um lado e de outro: cortam a linha de tiro ao longo do riacho.
            foreach (var (x0, x1, z) in new[] { (17.4, 20.8, 35.4), (20.8, 24.4, -16.0), (17.6, 21.2, 3.0) })
            {
                b.Block(x0, BED, z - 1, x1, 2.7, z + 1, "stoneBlocks"); b.Block(x0 - 0.1, 2.7, z - 1.1, x1 + 0.1, 2.88, z + 1.1, "snow");
            }
            // Passarela de madeira no norte.
            b.Block(17.6, -0.22, -31.4, 24.4, 0.02, -28.6, "wood");
            foreach (double z in new[] { -31.3, -28.7 }) { b.Rail(17.8, z, 24.2, z, 0.02, 0x5b4636); foreach (double x in new[] { 19.8, 22.2 }) b.Block(x - 0.15, BED, z - 0.15, x + 0.15, -0.22, z + 0.15, "woodDark"); }
        }

        private static void Roads(LevelBuilder b)
        {
            void Road(double x0, double z0, double x1, double z1, string mat = "snowRoad", double top = 0.02) => b.Deco(V((x0 + x1) / 2, top - 0.02, (z0 + z1) / 2), V(x1 - x0, 0.04, z1 - z0), mat);
            // Estrada principal, contornando o mercado coberto no portão da vila.
            Road(-66, 11.5, -24, 16.5); Road(-24, 7, -9, 11.5); Road(-24, 11.5, -20.5, 16.5); Road(-9, 11.5, 18, 16.5); Road(24, 11.5, 66, 16.5);
            Road(-4.5, 7, 0.5, 11.5, "cobble", 0.015);
            Road(-12, -11, 10, 9, "cobble", 0.012);
            Road(-42, -8, -38, 11.5); Road(36, -8, 40, 11.5); Road(-42, 16.5, -38, 24); Road(48, 16.5, 52, 34);
            b.Deco(V(-44, T - 0.008, -30), V(14, 0.04, 8), "snowRoad");
            b.Deco(V(48, T - 0.008, -30), V(16, 0.04, 9), "snowRoad");
        }

        // ------------------------------------------------------------ igreja e praça

        private static void Church(LevelBuilder b)
        {
            const double y = K;
            // Nave.
            b.Deco(V(-4, y + 0.015, -36.5), V(11.6, 0.03, 14.6), "stoneFloor");
            Gap Arch(double a) => new Gap { A = a, B = a + 1.1, Y0 = 1.6, Y1 = 4.4, Bare = true };
            Gap Gate(double a, double w = 1.8) => new Gap { A = a, B = a + w, Y1 = 2.5, Ajar = true, Door = "wood" };
            b.Wall(-10.2, -44, 2.2, -44, y, 5.6, "stoneBlocks", new SolidOpts { T = 0.45, Gaps = new[] { Arch(2.2), Gate(5.2, 2), Arch(9.2) } });
            b.Wall(-10.2, -29, 2.2, -29, y, 5.6, "stoneBlocks", new SolidOpts { T = 0.45, Gaps = new[] { Gate(1.4, 1.4), Gate(9.6, 1.4) } });
            b.Wall(-10, -43.8, -10, -29.2, y, 5.6, "stoneBlocks", new SolidOpts { T = 0.45, Gaps = new[] { Arch(2), Gate(6.4), Arch(11.4) } });
            b.Wall(2, -43.8, 2, -29.2, y, 5.6, "stoneBlocks", new SolidOpts { T = 0.45, Gaps = new[] { Arch(4.2), Gate(6.4), Arch(9.2) } });
            Alpine.Roof(b, -10, -44, 2, -29, y + 5.6, "stoneBlocks", 0xffffff, false);
            foreach (double z in new[] { -41.0, -38.6, -34.4, -32.0 }) foreach (double x in new[] { -7.4, -0.6 }) { b.Block(x - 1.1, y, z - 0.22, x + 1.1, y + 0.55, z + 0.22, "woodDark"); b.Block(x - 1.1, y + 0.55, z + 0.1, x + 1.1, y + 1.05, z + 0.22, "woodDark"); }
            b.Block(-5.2, y, -43.4, -2.8, y + 1.1, -42.4, "stoneBlocks"); b.Deco(V(-4, y + 2.6, -43.7), V(0.2, 2.2, 0.1), "woodDark"); b.Deco(V(-4, y + 3.1, -43.7), V(1.2, 0.2, 0.1), "woodDark");
            b.Light(V(-4, y + 3.8, -36.5), 0xffb060, 60, new LightOpts { Range = 12 });
            // Torre na frente, maciça, com sineira e agulha.
            b.Block(-6.2, y, -28.8, -1.8, y + 11, -24.6, "stoneBlocks");
            foreach (double h in new[] { y + 5.4, y + 8.6, y + 11 }) b.Deco(V(-4, h, -26.7), V(4.7, 0.25, 4.5), "stoneRustic");
            foreach (double k in new[] { -1.0, 1.0 }) { b.Deco(V(-4, y + 9.7, -26.7 + k * 2.12), V(1.3, 1.7, 0.06), "windowDark"); b.Deco(V(-4 + k * 2.22, y + 9.7, -26.7), V(0.06, 1.7, 1.3), "windowDark"); }
            b.Deco(V(-4, y + 7, -24.55), V(1.5, 1.5, 0.08), "plasterClean"); b.Deco(V(-4, y + 7.3, -24.5), V(0.09, 0.62, 0.04), "woodDark"); b.Deco(V(-3.75, y + 7, -24.5), V(0.55, 0.09, 0.04), "woodDark");
            for (int i = 0; i < 7; i++) { double s = 4.6 - i * 0.62; b.Deco(V(-4, y + 11.35 + i * 0.62, -26.7), V(s, 0.62, s), "woodDark"); b.Deco(V(-4, y + 11.69 + i * 0.62, -26.7), V(s - 0.1, 0.08, s - 0.1), "snow"); }
            b.Deco(V(-4, y + 16.2, -26.7), V(0.12, 1.3, 0.12), "metalFlat", Tint(0x8a7a4a)); b.Deco(V(-4, y + 16.4, -26.7), V(0.7, 0.12, 0.12), "metalFlat", Tint(0x8a7a4a));
            // Cemitério e muro da colina.
            foreach (double z in new[] { -45.5, -41.5, -37.5, -33.5 }) foreach (double x in new[] { -16.2, -13.4 }) { b.Block(x - 0.45, y, z - 0.12, x + 0.45, y + 0.95, z + 0.12, "stoneRustic"); b.Deco(V(x, y + 0.99, z), V(0.95, 0.08, 0.28), "snow"); }
            // Ossuário: fecha a linha de tiro que passava por trás da igreja de um planalto ao outro.
            b.Block(-11.6, y, -47, -10.4, y + 3.2, -44.2, "stoneBlocks"); b.Block(-11.8, y + 3.2, -47.2, -10.2, y + 3.4, -44, "snow");
            StoneWall(b, -17.6, -47.6, -11, -47.6, y); StoneWall(b, -5, -47.6, 11.6, -47.6, y);
            StoneWall(b, -17.6, -47, -17.6, -37, y); StoneWall(b, -17.6, -33, -17.6, -22.4, y);
            StoneWall(b, 11.6, -47, 11.6, -42, y); StoneWall(b, 11.6, -38, 11.6, -22.4, y);
            StoneWall(b, -17.4, -22.4, -8, -22.4, y); StoneWall(b, -4, -22.4, 2.6, -22.4, y); StoneWall(b, 9.4, -22.4, 11.4, -22.4, y);
            Logs(b, 7.4, -34, 3, false, y); Crates(b, 6.4, -27, false, y); Hay(b, -13, -26, y, true, false); b.Prop("barrel_wood", 4, y, -43).Prop("barrel_wood", 4.8, y, -43.4, 40);
        }

        private static void Plaza(LevelBuilder b)
        {
            // Fonte congelada no meio da praça.
            b.Cyl(V(-2, 0.45, -2), 4.2, 0.9, "stoneBlocks"); b.Deco(V(-2, 0.91, -2), V(3.4, 0.06, 3.4), "ice", new SolidOpts { Shape = SolidShape.Cyl });
            b.Cyl(V(-2, 1.8, -2), 0.9, 1.8, "stoneBlocks"); b.Cyl(V(-2, 2.9, -2), 1.6, 0.35, "stoneRustic"); b.Deco(V(-2, 3.12, -2), V(1.5, 0.1, 1.5), "snow", new SolidOpts { Shape = SolidShape.Cyl });
            Kit.Stall(b, -8.5, -6.5, false, 0x8a3a2a); Kit.Stall(b, 5.5, -5.5, true, 0x2f5a4a); Kit.Stall(b, -8, 5.5, false, 0x3a5070);
            Cart(b, 4.5, 4.5, true); Crates(b, 8, -0.5, true, 0, false); StoneWall(b, -12, -11, -6, -11); StoneWall(b, -1, -11, 1.5, -11);
            b.Prop("bench_wood", -2, 0, 2.4, 0).Prop("bench_wood", -6, 0, -2, 90).Prop("barrel_wood", 2.6, 0, -8.6).Prop("barrel_wood", 3.4, 0, -8.2, 70).Prop("wooden_crate_01", -10.6, 0, 1, 20);
            Hay(b, -11, -2.5, 0, false); Logs(b, 1, 6.8, 2.6, true);
        }

        // ------------------------------------------------------------ setores

        private static void Barn(LevelBuilder b)
        {
            const double y = T;
            const double x0 = -51, x1 = -37, z0 = -46, z1 = -36;
            b.Deco(V((x0 + x1) / 2, y + 0.015, (z0 + z1) / 2), V(x1 - x0 - 0.3, 0.03, z1 - z0 - 0.3), "woodFloor");
            const string mat = "woodSiding"; const int red = 0xa5604a;
            b.Wall(x0 - 0.15, z0, x1 + 0.15, z0, y, 4.6, mat, new SolidOpts { Tint = red, Gaps = new[] { new Gap { A = 3, B = 4.4, Y1 = 2.5, Bare = true }, Sill(9, 11, 1.1, 2.3) } });
            b.Wall(x0 - 0.15, z1, x1 + 0.15, z1, y, 4.6, mat, new SolidOpts { Tint = red, Gaps = new[] { Sill(1.5, 3.3, 1.1, 2.3), Hole(5.4, 9, 3.4), Sill(11.2, 13, 1.1, 2.3) } });
            foreach (double x in new[] { x0, x1 }) b.Wall(x, z0 + 0.15, x, z1 - 0.15, y, 4.6, mat, new SolidOpts { Tint = red, Gaps = new[] { Hole(3.6, 6.2, 3) } });
            Alpine.Roof(b, x0, z0, x1, z1, y + 4.6, mat, red, false);
            foreach (double x in new[] { -46.5, -41.5 }) b.Block(x - 0.15, y, -41.15, x + 0.15, y + 4.6, -40.85, "woodDark");
            Hay(b, -48.6, -43.8, y); Hay(b, -39.6, -38.6, y, false); Hay(b, -44, -44.6, y, true, false); Cart(b, -46.5, -38.8, true, y); Crates(b, -38.6, -44, false, y);
            b.Prop("barrel_wood", -50, y, -37).Prop("ladder_wood", -41.5, y, -40.5, 0);
            b.Light(V(-44, y + 3.8, -41), 0xffb060, 40, new LightOpts { Range = 11 });
            // Terreiro do setor.
            Cart(b, -47, -30, true, y); Hay(b, -39, -28.5, y); Logs(b, -51.5, -27, 3.2, false, y); Crates(b, -34.5, -34, true, y, false); StoneWall(b, -46, -23.5, -40, -23.5, y); Fence(b, -55, -36, -55, -48, y);
            b.Prop("bucket_wood", -43, y, -34).Prop("barrel_wood_small", -42.3, y, -34.2);
        }

        private static void Sawmill(LevelBuilder b)
        {
            // Galpão aberto da serra: pilares, meia parede e telhado.
            const double x0 = -46, x1 = -33, z0 = 33, z1 = 42;
            foreach (double x in new[] { x0, -41.6, -37.4, x1 }) foreach (double z in new[] { z0, z1 }) b.Block(x - 0.18, 0, z - 0.18, x + 0.18, 3.4, z + 0.18, "woodDark");
            foreach (double z in new[] { z0, z1 }) b.Block(x0 - 0.2, 3.2, z - 0.16, x1 + 0.2, 3.45, z + 0.16, "woodDark");
            b.Wall(x0, z1, -37.4, z1, 0, 2.4, "woodSiding", new SolidOpts { T = 0.2 }); b.Wall(x0, z0 + 0.2, x0, z1 - 0.2, 0, 1.2, "woodSiding", new SolidOpts { T = 0.2 });
            Alpine.Roof(b, x0, z0, x1, z1, 3.45, "woodSiding", 0xffffff, false);
            b.Block(-42.5, 0, 36.6, -37.5, 0.8, 38, "woodDark"); b.Cyl(V(-40, 1.1, 37.3), 1.2, 0.06, "metalFlat", new SolidOpts { Rx = Math.PI / 2, Collider = SolidCollider.None, Tint = 0x9aa0a4 });
            Logs(b, -44, 39.8, 3.4, true); Logs(b, -35.4, 36, 4, false); b.Light(V(-40, 3, 37.5), 0xffb060, 35, new LightOpts { Range = 10 });
            // Pátio das toras.
            Logs(b, -46.5, 26.5, 5, true, 0, 4); Logs(b, -33.5, 27.5, 4.4, false, 0, 4); Logs(b, -40, 22, 4, true); Cart(b, -37, 31, true); Crates(b, -48.6, 31, true, 0, false);
            b.Prop("tree_stump", -43.5, 0, 30, 20).Prop("fallen_trunk", -36, 0, 46, 10).Prop("barrel_wood", -47.5, 0, 34).Prop("barrel_stove", -31.5, 0, 33);
            Fence(b, -50, 46, -38, 46);
        }

        private static void Inn(LevelBuilder b)
        {
            const double y = T;
            House(b, 42, -48, 54, -38, y, 2, "plasterWhitewash", "swe");
            // Alpendre da entrada.
            foreach (double x in new[] { 43.0, 48.0, 53.0 }) b.Block(x - 0.12, y, -35.62, x + 0.12, y + 2.7, -35.38, "woodDark");
            b.Block(42, y + 2.7, -38.2, 54, y + 2.86, -35.2, "woodDark"); b.Deco(V(48, y + 2.9, -36.7), V(12, 0.08, 3), "snow");
            b.Prop("table_round", 45, y, -36.8).Prop("barrel_wood", 52.4, y, -37).Prop("bench_wood", 50, y, -37.4, 180);
            Cart(b, 41, -28, true, y); Crates(b, 55.5, -31, true, y, false); StoneWall(b, 44, -22.6, 52, -22.6, y); Hay(b, 57, -38, y, false); Logs(b, 39, -35.5, 3, false, y);
            Crates(b, 50.5, -30.5, false, y); b.Prop("barrel_wood", 48.5, y, -27).Prop("barrel_wood", 49.3, y, -26.6, 40).Prop("wooden_crate_01", 46, y, -30.5, 70);
        }

        private static void Bridge(LevelBuilder b)
        {
            // Tabuleiro de pedra sobre o riacho, com pilares e parapeito.
            b.Block(17.6, -0.2, 11, 24.4, 0.02, 17, "cobbleLarge");
            foreach (double z in new[] { 11.2, 16.8 }) { StoneWall(b, 17.6, z, 24.4, z, 0.02, 1); b.Block(20.4, BED, z - 0.3, 21.6, -0.2, z + 0.3, "stoneBlocks"); }
            Cart(b, 30, 19, true); Crates(b, 27.5, 12, false); StoneWall(b, 32, 8, 32, 11.4); StoneWall(b, 32, 18, 32, 22); Hay(b, 35, 18.5, 0, false);
            b.Prop("barrel_wood", 25.4, 0, 18.6).Prop("barrel_wood", 25.4, 0, 9.4, 30).Prop("concrete_road_barrier_02", 34.5, 0, 12.4, 90);
        }

        // ------------------------------------------------------------ casario

        private static void Town(LevelBuilder b)
        {
            // Norte-oeste, no planalto.
            House(b, -66, -34, -57, -26, T, 2, "plasterOchre", "se");
            House(b, -36, -57, -29, -51, T, 1, "woodSiding", "se", 0xb89878);
            House(b, -33, -28, -26.5, -19, T, 1, "stoneRustic", "wsn");
            House(b, -76, -24, -69, -18, T, 1, "woodSiding", "es", 0xa89070);
            // Em volta da praça.
            House(b, -28, -12, -18, 3, 0, 2, "plasterOchre", "nes");
            House(b, -16.5, -21, -8.5, -14, 0, 1, "stoneRustic", "swe");
            House(b, 9.5, -10, 16, 1, 0, 2, "plasterRose", "ws");
            House(b, -13, 20, -3, 28, 0, 2, "woodSiding", "nes", 0xc0a080);
            House(b, 3, 20, 12, 27, 0, 1, "plasterOchre", "nw");
            // Portão da vila: mercado coberto que quebra a visão da estrada.
            b.Room(-20.5, 11.5, -13, 18.5, 0, 3.2, "stoneBlocks", new RoomGaps { N = new[] { Sill(2.6, 4.9) }, S = new[] { Hole(2.6, 4.9, 2.6) }, W = new[] { Hole(0.8, 3, 2.6) }, E = new[] { Hole(4, 6.2, 2.6) } }, new SolidOpts { T = 0.35 });
            Alpine.Roof(b, -20.5, 11.5, -13, 18.5, 3.2, "stoneBlocks", 0xffffff, false); b.Prop("barrel_wood", -18.8, 0, 13).Prop("wooden_crate_02", -14.4, 0, 17, 90);
            // Oeste e serraria.
            House(b, -59, 21, -51, 28, 0, 1, "woodSiding", "es", 0xb09070);
            House(b, -30, 20, -22, 29, 0, 2, "stoneRustic", "nwe");
            House(b, -27, 37, -19, 45, 0, 1, "plasterBlue", "ne");
            House(b, -56, -3, -48, 7, 0, 2, "plasterOchre", "sen");
            House(b, -36, -1, -29, 6, 0, 1, "woodSiding", "ws", 0x9a7a60);
            House(b, -61, 41, -54, 48, 0, 1, "stoneRustic", "ne");
            // Margem leste.
            House(b, 27, -4, 34, 4, 0, 1, "stoneRustic", "se");
            House(b, 37, 21, 45, 30, 0, 2, "plasterOchre", "nwe");
            House(b, 27, 29, 33, 36, 0, 1, "woodSiding", "wn", 0xb89878);
            House(b, 44, -4, 53, 5, 0, 2, "stoneStacked", "swn");
            House(b, 57, -2, 64, 7, 0, 1, "woodSiding", "ws", 0xa08868);
            House(b, 53, 22, 62, 29, 0, 1, "plasterOchre", "nw");
            House(b, 55, 46, 63, 53, 0, 1, "stoneRustic", "nw");
            House(b, 26, -24, 32, -17, 0, 1, "plasterRose", "es");
            // Quadras entre os setores.
            House(b, -74, -10, -66, -3, 0, 1, "stoneRustic", "se");
            House(b, -47, -12, -40, -3, 0, 2, "woodSiding", "we", 0xb09070);
            House(b, -50, 17, -43, 23, 0, 2, "plasterOchre", "nw");
            House(b, -13, 32, -5, 40, 0, 1, "stoneRustic", "se");
            House(b, 7, 30, 14, 37, 0, 2, "woodSiding", "ws", 0x9a7a60);
            House(b, 45, 38, 52, 45, 0, 1, "plasterOchre", "en");
            House(b, 67, 38, 74, 45, 0, 1, "woodSiding", "ws", 0xb89878);
            House(b, -63, -47, -55, -40, T, 2, "stoneRustic", "se");
            House(b, 56, -43, 63, -35, T, 2, "woodSiding", "ws", 0xa08868);
            House(b, 66, -23, 73, -17, T, 1, "plasterOchre", "ws");
            House(b, 37, -12, 43, -5, 0, 1, "stoneRustic", "ne");
            // Moinho com roda d'água no riacho.
            House(b, 26, 47, 33, 55, 0, 2, "stoneBlocks", "ne");
            b.Cyl(V(24.9, 0.9, 51), 4.2, 0.5, "woodDark", new SolidOpts { Rz = Math.PI / 2, Collider = SolidCollider.None });
            for (int i = 0; i < 8; i++) b.Deco(V(24.9, 0.9, 51), V(0.7, 4.5, 0.18), "wood", new SolidOpts { Rx = i * Math.PI / 8 });
            // Planalto leste.
            House(b, 37, -26, 44, -20, T, 1, "stoneRustic", "se");
            House(b, 61, -54, 70, -46, T, 2, "plasterBlue", "sw");
            House(b, 71, -36, 78, -28, T, 1, "woodSiding", "ws", 0x9a7a60);
            House(b, 37, -58, 45, -52, T, 1, "woodSiding", "se", 0xb89878);
            // Estábulo aberto.
            const double y = T;
            b.Wall(60, -31, 71, -31, y, 2.8, "woodSiding", new SolidOpts { T = 0.2, Gaps = new[] { Sill(2, 4), Sill(7, 9) } });
            foreach (double x in new[] { 60.0, 63.6, 67.4, 71.0 }) b.Block(x - 0.12, y, -25.12, x + 0.12, y + 2.6, -24.88, "woodDark");
            foreach (double x in new[] { 60.0, 71.0 }) b.Wall(x, -30.9, x, -27, y, 2.6, "woodSiding", new SolidOpts { T = 0.2 });
            b.Block(59.7, y + 2.6, -31.3, 71.3, y + 2.8, -24.6, "woodDark"); b.Deco(V(65.5, y + 2.85, -28), V(11.6, 0.1, 6.7), "snow");
            Hay(b, 62, -29.6, y); Hay(b, 69, -29.6, y, true, false); b.Prop("barrel_wood", 66, y, -30.2).Prop("bucket_wood", 64.5, y, -26.4);
        }

        private static void Bases(LevelBuilder b)
        {
            foreach (int k in new[] { -1, 1 })
            {
                double wall = k * 66, back = k * 79.8;
                // Frente com duas saídas e um anteparo atrás de cada; norte e sul com uma.
                b.Wall(wall, 2, wall, 32, 0, 3.2, "stoneStacked", new SolidOpts { T = 0.6, Gaps = new[] { Hole(3, 7, 3.2), Hole(22, 26, 3.2) } });
                foreach (double z in new[] { 2.0, 32 }) b.Wall(Math.Min(wall + k * 0.3, back), z, Math.Max(wall + k * 0.3, back), z, 0, 3.2, "stoneStacked", new SolidOpts { T = 0.6, Gaps = new[] { Hole(k < 0 ? 6 : 4.1, k < 0 ? 9.4 : 7.5, 3.2) } });
                foreach (double z in new[] { 7.0, 26.0 }) StoneWall(b, k * 62.5, z - 3.4, k * 62.5, z + 3.4, 0, 2.2);
                foreach (double z in new[] { 2.0, 15.5, 32 }) { b.Block(wall - 0.5, 0, z - 0.5, wall + 0.5, 4, z + 0.5, "stoneBlocks"); b.Block(wall - 0.6, 4, z - 0.6, wall + 0.6, 4.16, z + 0.6, "snow"); }
                Crates(b, k * 69, 17, true, 0, false); Crates(b, k * 74, 5.5, false); Hay(b, k * 74, 29, 0); b.Prop("barrel_wood", k * 78.6, 0, 16).Prop("barrel_wood", k * 78.6, 0, 17, 60).Prop("wooden_military_crate", k * 78.4, 0, 19.5, 90);
                // Bandeira do time.
                b.Cyl(V(k * 78, 3, 10), 0.14, 6, "metalFlat", new SolidOpts { Tint = 0x70767a });
                b.Deco(V(k * 77.2, 5.3, 10), V(1.5, 0.95, 0.04), "canvas", Tint(k < 0 ? 0xc0452e : 0x2f7a46));
            }
        }

        private static void Woods(LevelBuilder b)
        {
            foreach (var (x, z) in new[] { (-77.0, -56.0), (-70.0, -57.0), (-74.0, -49.0), (-65.0, -52.0), (-77.0, -41.0), (-68.0, -43.0), (-60.0, -55.0), (-52.0, -54.0), (-45.0, -56.0), (-58.0, -46.0), (-76.0, -33.0), (-71.0, -12.0) })
                Pine(b, x, z, z < -14 ? T : 0, 6.5 + Math.Abs(x * 7 + z) % 3);
            foreach (var (x, z) in new[] { (-76.0, 39.0), (-70.0, 46.0), (-75.0, 55.0), (-66.0, 55.0), (-49.0, 54.0), (-43.0, 51.0), (-33.0, 55.0), (-25.0, 52.0), (-14.0, 55.0), (-9.0, 49.0), (-2.0, 54.0), (7.0, 56.0), (13.0, 51.0), (38.0, 54.0), (45.0, 50.0), (68.0, 56.0), (75.0, 50.0), (71.0, 42.0), (76.0, 36.0), (-73.0, -4.0), (73.0, -4.0), (76.0, -11.0), (-18.0, 48.0), (44.0, 57.0) })
                Pine(b, x, z, 0, 6 + Math.Abs(x * 3 + z * 5) % 3.5);
            foreach (var (x, z) in new[] { (50.0, -57.0), (57.0, -55.0), (74.0, -56.0), (76.0, -46.0), (73.0, -21.0), (57.0, -18.0) }) Pine(b, x, z, T, 6 + Math.Abs(x + z) % 3);
            foreach (var (x, z, t) in new[] { (-71.0, -36.0, 20.0), (-62.0, -50.0, 200.0), (-55.0, 52.0, 70.0), (-25.0, 58.0, 130.0), (2.0, 48.0, 260.0), (65.0, 48.0, 15.0), (72.0, 34.0, 310.0) }) Rocks(b, x, z, z < -14 ? T : 0, t);
            foreach (var (x, z) in new[] { (-30.0, 50.0), (-6.0, 45.0), (11.0, 47.0), (41.0, 47.0), (-66.0, 39.0) }) b.Prop("fallen_trunk", x, 0, z, (x * 13) % 180, 1.1);
            foreach (var (x, z) in new[] { (-48.0, 50.0), (-15.0, 51.0), (6.0, 52.0), (-72.0, 50.0), (70.0, 51.0), (40.0, 57.0) }) b.Prop("shrub_snow", x, 0, z, x * 29, 1.6);
        }

        /// <summary>Abrigos soltos nos trechos abertos, a cada 6 a 10 m.</summary>
        private static void Cover(LevelBuilder b)
        {
            // Estrada.
            Cart(b, -55, 12.4, true); Crates(b, -46, 15.6, true); StoneWall(b, -36, 10.4, -31, 10.4); Cart(b, -26, 15.4, true); Crates(b, -6, 15.8, false); StoneWall(b, -1, 9.8, 4, 9.8); Cart(b, 9, 12.6, true);
            Cart(b, 45, 15.6, true); Crates(b, 55, 12.2, true); StoneWall(b, 39, 10.4, 43, 10.4); Logs(b, 60, 18.5, 3, true);
            // Encosta sul do planalto e os pés das ladeiras.
            foreach (var (x, z) in new[] { (-72.0, -7.0), (-50.0, -10.0), (-20.0, -18.0), (31.0, -10.0), (48.0, -10.0), (72.0, -8.0) }) Hay(b, x, z, 0);
            StoneWall(b, -58, -9, -52, -9); StoneWall(b, -47, -6, -43, -6); StoneWall(b, 54, -8, 59, -8); Logs(b, -21, -6, 3.4, false); Logs(b, 16.4, 6, 3, false); Logs(b, 26, -36, 3, false); Crates(b, 27, -53, true, 0, false); Cart(b, 30, -50, false);
            // Beco fundo e norte.
            Crates(b, -22.6, -25, false); Logs(b, -19, -44, 3, false); Hay(b, -22.5, -58, 0); Cart(b, -2, -55.5, true); Crates(b, 8, -55, true); Logs(b, 13, -50, 3, false);
            // Alto oeste e leste.
            StoneWall(b, -62, -40, -57, -40, T); Crates(b, -54, -20, true, T); Logs(b, -44, -18, 3.4, true, T); Cart(b, -58, -18, true, T); Crates(b, -28, -40, true, T); Hay(b, -27, -48, T, false); Logs(b, -45, -51, 3.4, true, T);
            StoneWall(b, 36, -32, 36, -28, T); Crates(b, 52, -19, false, T); Cart(b, 58, -43, false, T); Logs(b, 68, -40, 3.4, true, T); Hay(b, 52, -53, T); Crates(b, 74, -20, true, T, false); StoneWall(b, 55, -50, 55, -45, T);
            // Sul.
            foreach (var (x, z) in new[] { (-70.0, 36.0), (-50.0, 37.0), (-12.0, 36.0), (8.0, 36.0), (16.0, 24.0), (48.0, 38.0), (66.0, 37.0) }) Hay(b, x, z, 0, ((int)x) % 4 == 0);
            StoneWall(b, -20, 32, -15, 32); StoneWall(b, -3, 38, 3, 38); StoneWall(b, 13, 33, 16, 33); StoneWall(b, -54, 34, -50, 34); Logs(b, -10, 43, 3.6, true); Logs(b, 2, 33, 3, false); Crates(b, -34, 50, true); Crates(b, 14, 41, false);
            Fence(b, 49, 34, 60, 34); Fence(b, 49, 44, 60, 44); Fence(b, 60, 34, 60, 44); Cart(b, 40, 40, false); Logs(b, 35, 33, 3, false);
            // Base dos anteparos.
            foreach (int k in new[] { -1, 1 }) { Cart(b, k * 57, 24, false); Hay(b, k * 58, 4, 0, false); }
            foreach (var (x, z) in new[] { (-41.0, 3.0), (-33.0, 17.8), (33.0, -9.0), (-24.0, 33.0), (20.0, -12.0) }) if (z != -12) b.Prop("barrel_wood", x, 0, z).Prop("barrel_wood_small", x + 0.85, 0, z + 0.3, 30);
        }

        /// <summary>
        /// Anteparos altos que fecham as linhas longas e a vista de um setor para o outro. As posições saíram de
        /// ConquestLayoutTests.SugereAnteparos (x, altura do piso, z, ao longo de X).
        /// </summary>
        private static void Screens(LevelBuilder b)
        {
            var at = new (double X, double Y, double Z, bool AlongX)[]
            {
                (12, 0, 8, false), (-15, 0, 5, false), (6, 0, 44, false), (-6, 0, 53, false), (-60, 0, -7, true),
                (12, 0, -16, false), (-3, 0, -10, false), (-39, T, -52, false), (-3, 0, 8, false), (3, 0, -1, false),
                (0, 0, 26, false), (36, T, -46, false), (39, 0, 8, true), (-39, 0, 8, true), (-39, 0, 53, false),
                (-63, 0, -1, true), (30, 0, 26, true), (48, 0, 53, false), (-36, 0, 23, false), (-30, T, -34, false),
                (60, T, -19, false), (30, 0, 38, true), (51, 0, 20, false), (12, 0, 53, true), (-57, 0, 35, false),
                (-36, T, -19, false), (-15, 0, 47, false), (51, 0, 8, true), (-48, 0, 41, false), (-24, 0, 8, true),
                (66, 0, -7, true), (-63, T, -19, false), (30, 0, 44, true), (-63, 0, 53, false), (-72, 0, 44, true),
                (6, 0, -52, true), (42, 0, 35, true), (-30, T, -43, true), (-51, T, -16, true), (-15, 0, -7, false),
                (-30, 0, 41, false), (57, T, -49, false), (39, T, -16, true), (-33, 0, -7, true), (-69, T, -49, false),
                (54, 0, 32, true), (51, T, -16, true), (39, 0, 50, true), (72, 0, 8, true), (30, 0, -34, false),
                (-51, T, -34, true), (-3, 0, -19, true), (-57, T, -52, false), (-48, 0, 50, true), (-39, T, -31, true),
                (-69, 0, 53, false), (-18, 0, 26, false), (-69, T, -40, true), (63, 0, 38, false), (72, T, -43, true),
                (-12, 0, 54, false), (0, 0, 40, true), (30, 0, 6, true), (-12, 0, -54, false), (-45, 0, 8, false),
                (39, 0, 2, true), (48, T, -54, false), (9, K, -40, true), (31.5, 0, -12, true), (36, 0, 40, false),
                (57, T, -24, false), (-9, 0, 0, false), (51, 0, 54, false), (-18, 0, 34, true), (42, T, -32, true),
                (-60, 0, 54, false), (-60, 0, 36, false), (63, T, -16, false), (0, 0, 54, false), (-66, 0, 46, false),
                (-27, T, -54, false), (30, 0, -6, true), (-66, T, -18, false), (39, T, -46, false), (48, 0, -12, true),
                (-3, 0, -16, true), (72, 0, 0, true), (-54, T, -54, false), (-69, 0, 26, true), (-57, T, -24, true),
                // Faixa norte e a linha da praça à ponte, que a busca não fecha.
                (-44, T, -55.5, false), (-20, 0, -55.5, false), (13, 0, -56, false), (53, T, -55.5, false), (14.5, 0, 3, false),
                (-55, 0, 56.5, false), (-20, 0, 56.5, false), (3.5, 0, 56.5, false), (40, 0, 56.5, false), (14.5, 0, 23, true), (49.5, 0, 35.5, true), (9.5, 0, 4.5, false), (2.5, 0, 7.5, false), (27, 0, -38, true), (14.5, 0, -45, true), (-27, T, -34, false), (-21, 0, 6, true), (12, 0, 56, true), (-66, T, -46, false), (-45, T, -48, true), (-33, T, -48, true),
                (-45, T, -26, true), (39, 0, 4, true), (-54, 0, -12, true), (51, 0, 36, true), (69, 0, 52, true), (39, T, -18, true), (42, 0, 32, true), (-20.5, 0, -12.5, false), (-13, 0, 0.8, false), (15.5, 0, -14, false),
            };
            for (int i = 0; i < at.Length; i++)
            {
                var (x, y, z, ax) = at[i];
                // No bosque das bordas, só pinheiros; na vila, muro, lenha e parede de rancho se revezam.
                int kind = Math.Abs(z) >= 44 ? 0 : i % 4;
                if (kind == 0) Thicket(b, x, z, y, ax);
                else if (kind == 1) Ruin(b, x, z, y, ax);
                else if (kind == 2) Woodshed(b, x, z, y, ax);
                else TallLogs(b, x, z, y, ax);
            }
        }

        private static void Lights(LevelBuilder b)
        {
            foreach (var (x, z) in new[] { (-58.0, 17.6), (-34.0, 17.6), (-9.0, 10.2), (8.0, 17.6), (26.0, 10.2), (48.0, 17.6), (-12.0, 8.0), (16.6, 8.6) }) Lamp(b, x, z, 0xffc27a, 120);
        }

        private static void Items(LevelBuilder b)
        {
            foreach (var (x, y, z, face, kind) in new[] { (-49.5, 0.0, 6.85, "n", "extinguisher_old"), (-18.15, 3.6, 2.0, "w", "extinguisher_old"), (-10.5, 0.0, 27.85, "n", "fire_extinguisher"), (31.85, 0.0, -22.0, "w", "fire_extinguisher"), (7.15, 0.0, 35.0, "e", "extinguisher_old") }) Clutter.Extinguisher(b, x, y, z, face, kind);
            foreach (var (k, x, y, z) in new[]
            {
                (PickupKind.Ammo, -40.0, 0.0, 35.0), (PickupKind.Health, -55.0, 0.0, 24.5), (PickupKind.Ammo, -44.0, T, -41.0), (PickupKind.Health, -62.0, T, -30.0),
                (PickupKind.Armor, -4.0, K, -40.0), (PickupKind.Ammo, -2.0, 0.0, 4.5), (PickupKind.Health, -23.0, 0.0, -4.0), (PickupKind.Armor, 21.0, BED, 22.0),
                (PickupKind.Ammo, 47.0, T, -43.0), (PickupKind.Health, 48.0, 0.0, 0.0), (PickupKind.Ammo, 41.0, 0.0, 25.0), (PickupKind.Health, 65.5, T, -28.0),
            }) b.Pickup(k, x, y, z);
        }
    }
}
