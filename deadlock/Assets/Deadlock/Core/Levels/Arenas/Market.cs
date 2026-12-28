using System;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Noise;
using static Deadlock.Core.Kit;
using static Deadlock.Core.Details;
using static Deadlock.Core.ArenaKit;
using static Deadlock.Core.Bazaar;

namespace Deadlock.Core
{
    /// <summary>
    /// Mercado e becos: cidade velha de manhã, 60 x 66 m. No meio, o mercado coberto; a oeste, a casa do tapeceiro e o pátio da fonte (A);
    /// a leste, a padaria com terraço e o pátio de carga (B). Ataque ao sul, defesa ao norte. Planta em docs/unity/fases/market.svg.
    /// </summary>
    public static class ArenaMarket
    {
        /// <summary>Piso de cima (galeria, passarela, sobrado, terraço), espessura da laje e altura do mercado.</summary>
        private const double U = 3.6, L = 0.25, R = 6.6;
        private const string OCHRE = "plasterOchre", ROSE = "plasterRose", WHITE = "plasterWhitewash", STONE = "stoneBlocks";
        private const int GREEN = 0x3f6a58, BLUE = 0x35607e, BROWN = 0x6b4a34;

        public static readonly ArenaPlan Plan = new ArenaPlan
        {
            Id = "market",
            Arena = new Arena(
                new BySite<Area>(new Area(-23, -7.5f, -14, 2), new Area(14, -7.5f, 23, 2)),
                new BySide<Area>(new Area(-7, 26, 5, 32), new Area(-7, -32, 5, -26))),
            Lanes = new[]
            {
                new Lane("Casa do tapeceiro e pátio da fonte", V(-10, 0, 26), V(-16.5, 0, 21), V(-18, 0, 13), V(-15.7, 0, 5), V(-19, 0, -5.5), V(-16.5, 0, -16), V(-16.5, 0, -21), V(-10, 0, -26)),
                new Lane("Mercado coberto", V(3.7, 0, 21), V(-4, 0, 14.5), V(0, 0, 6), V(-1, 0, -4), V(1.8, 0, -13), V(3.7, 0, -21)),
                new Lane("Padaria e pátio de carga", V(10, 0, 31), V(17.5, 0, 24), V(15.8, 0, 13), V(16.5, 0, 5), V(18, 0, -5), V(17.5, 0, -16), V(17.5, 0, -24), V(10, 0, -31)),
            },
            // Tirados de ArenaSurvey.Scatter (ARENA_SPOTS=market).
            Solo = new[]
            {
                V(-21.25, 0, -26.75), V(-13.25, 0, 20.25), V(28.25, 0, 26.75), V(28.25, 0, -31.75), V(15.25, 0, -1.25), V(-27.75, 0, -2.75), V(3.25, 0, -20.75),
                V(-17.25, 3.6, 7.75), V(7.75, 0, 28.75), V(-28.75, 0, 25.75), V(28.25, 0, 10.75), V(21.75, 0, -15.75), V(-10.25, 0, -4.75), V(0.75, 0, 12.25),
                V(-22.75, 0, 11.25), V(-6.75, 0, -30.75), V(-12.75, 0, -19.75), V(13.25, 0, -27.75), V(15.25, 0, 10.75), V(-28.25, 0, -17.25), V(17.25, 0, 28.25),
                V(-15.75, 0, 4.25), V(5.75, 0, -10.25), V(13.75, 0, 19.75), V(-6.75, 0, 3.75), V(22.25, 3.6, 11.75), V(-19.25, 0, -7.75),
            },
            Callouts = new[]
            {
                new Callout("Largo sul", "South square", -1, 0, 29), new Callout("Largo norte", "North square", -1, 0, -29), new Callout("Mercado", "Market hall", 0, 0, 0.5), new Callout("Galeria", "Gallery", -6.2, U, 6),
                new Callout("Pátio da fonte", "Fountain court", -21, 0, -6), new Callout("Pátio de carga", "Loading yard", 21, 0, 1), new Callout("Tapeceiro", "Carpet house", -20, 0, 6), new Callout("Sobrado", "Upper house", -20, U, 11),
                new Callout("Casa de chá", "Tea house", -20, 0, -11.2), new Callout("Padaria", "Bakery", 15, 0, 9), new Callout("Cobreiro", "Coppersmith", 21, 0, 9), new Callout("Terraço", "Terrace", 20, U, 8),
                new Callout("Especiarias", "Spice store", 15, 0, -11.2), new Callout("Barbearia", "Barber", -11, 0, 21), new Callout("Clínica", "Clinic", 12.4, 0, 24), new Callout("Pousada", "Guesthouse", 12.4, 0, -24), new Callout("Rádio", "Radio shop", -11, 0, -21),
                new Callout("Beco dos Tecidos", "Cloth alley", -10, 0, -2), new Callout("Beco das Especiarias", "Spice alley", 10, 0, -2), new Callout("Beco oeste", "West alley", -27.5, 0, 0), new Callout("Beco leste", "East alley", 27.8, 0, -8),
                new Callout("Rua sul", "South street", 0, 0, 16), new Callout("Rua norte", "North street", 0, 0, -16),
            },
        };

        public static LevelDef Market()
        {
            Reseed(4177);
            var b = new LevelBuilder();
            Ground(b); Ring(b); Blocks(b);
            Hall(b); Stalls(b); Gallery(b);
            Fountains(b); Carpets(b); TeaHouse(b);
            Yard(b); Bakery(b); SpiceStore(b);
            Barber(b); Clinic(b); Radio(b); Guesthouse(b);
            Squares(b); Alleys(b); Overhead(b); Items(b);
            return b.Build(new LevelDef
            {
                Index = 6, Id = "market", Name = "Mercado e Becos", Place = "Cidade velha · 10h20",
                Briefing = "Souk coberto no coração da cidade velha. Becos estreitos, casas em que se entra e um terraço sobre o pátio de carga: aqui a esquina seguinte está sempre a dez passos.",
                BoundsMin = V(-37, -1, -38), BoundsMax = V(37, 13, 38),
                Env = new LevelEnv
                {
                    Hdri = "kloppenheim_07_puresky", Sky = "kloppenheim_07_puresky", SkyIntensity = 1, EnvIntensity = 2, HasSun = true, SunDir = V(-0.42, -0.82, -0.3), SunColor = 0xffe6c0, SunIntensity = 7,
                    FogColor = 0xc8b498, FogNear = 50, FogFar = 260, Background = 0xc4b49a, Exposure = 1.08f, Fill = 0.38f, Particles = "dust", Reverb = 0.8f, Ambience = "city",
                },
                StartP = V(-1, 0, 28), StartYaw = 0,
            });
        }

        // ------------------------------------------------------------ chão, divisas e quadras

        private static void Ground(LevelBuilder b)
        {
            b.Floor(-36, -37, 36, 37, "cobble");
            void Pave(double x0, double z0, double x1, double z1, string mat, double y = 0.012) => b.Deco(V((x0 + x1) / 2, y - 0.01, (z0 + z1) / 2), V(x1 - x0, 0.02, z1 - z0), mat, new SolidOpts { CastShadow = false });
            Pave(-24.8, -8.9, -12.2, 3.3, "stoneFloor"); Pave(12.2, -8.9, 24.8, 3.3, "cobbleLarge"); Pave(-8.9, 24.2, 8.9, 33, "stoneFloor"); Pave(-8.9, -33, 8.9, -24.2, "stoneFloor");
            // Valeta no meio dos becos.
            foreach (double x in new[] { -10.0, 10 }) b.Deco(V(x, 0.004, 0), V(0.5, 0.02, 36), "stone", new SolidOpts { CastShadow = false }); foreach (double x in new[] { -27.8, 27.8 }) b.Deco(V(x, 0.004, 0), V(0.5, 0.02, 64), "stone", new SolidOpts { CastShadow = false });
            SiteFloor(b, 'A', Plan.Arena.Sites.A, 0.035); SiteFloor(b, 'B', Plan.Arena.Sites.B, 0.035);
            foreach (var (x, z) in new[] { (-9.9, 16.5), (9.9, -16.2), (-27.6, 18.0), (27.6, 3.0), (0.6, 16.4) }) b.Prop("manhole", x, 0, z, x * 9);
        }

        private static FacadeStyle Style(string mat, int trim, bool shops = false) => new FacadeStyle { Mat = mat, Trim = trim, Shops = shops };

        /// <summary>Casario em volta: ninguém passa e ninguém vê o lado de fora.</summary>
        private static void Ring(LevelBuilder b)
        {
            Building(b, -36, -33, -30, -13, 3, Style(OCHRE, 0xe0cfa8), "e"); Building(b, -36, -13, -30, 6, 2, Style(ROSE, 0xe6d6c4), "e"); Building(b, -36, 6, -30, 33, 3, Style(WHITE, 0xb8c4c8), "e");
            Building(b, 30, -33, 36, -6, 2, Style(WHITE, 0xb8c4c8), "w"); Building(b, 30, -6, 36, 14, 3, Style(OCHRE, 0xe0cfa8), "w"); Building(b, 30, 14, 36, 33, 2, Style(ROSE, 0xe6d6c4), "w");
            Building(b, -36, -37, -9, -33, 2, Style(ROSE, 0xe6d6c4), "s"); Building(b, -9, -37, 9, -33, 3, Style(STONE, 0xcabfa6, true), "s"); Building(b, 9, -37, 36, -33, 3, Style(OCHRE, 0xe0cfa8), "s");
            Building(b, -36, 33, -9, 37, 3, Style(OCHRE, 0xe0cfa8), "n"); Building(b, -9, 33, 9, 37, 2, Style(WHITE, 0xb8c4c8, true), "n"); Building(b, 9, 33, 36, 37, 2, Style(ROSE, 0xe6d6c4), "n");
        }

        /// <summary>Quadras maciças entre as ruas e as galerias em arco por onde se passa.</summary>
        private static void Blocks(LevelBuilder b)
        {
            foreach (int k in new[] { -1, 1 })
            {
                double A(double z) => k > 0 ? z : -z; // espelha norte e sul
                void B(double x0, double z0, double x1, double z1, double f, FacadeStyle s, string faces) => Building(b, x0, Math.Min(A(z0), A(z1)), x1, Math.Max(A(z0), A(z1)), f, s, k > 0 ? faces : faces.Replace('n', '#').Replace('s', 'n').Replace('#', 's'));
                B(-25, 18.5, -18, 24, k > 0 ? 2 : 3, Style(k > 0 ? ROSE : WHITE, 0xe6d6c4), "nswe"); B(19, 18.5, 25, 29, k > 0 ? 3 : 2, Style(k > 0 ? WHITE : OCHRE, 0xb8c4c8), "nswe");
                B(-6.5, 18.5, 2, 24, 3, Style(k > 0 ? OCHRE : ROSE, 0xe0cfa8, true), "nse"); B(5.5, 18.5, 9, 24, 3, Style(STONE, 0xcabfa6), "nsw"); B(-30, 28, -9, 33, 2, Style(k > 0 ? WHITE : STONE, 0xcabfa6), "ne");
                // Sobrado em arco sobre a passagem do meio.
                double c = A(21.25); b.Block(2, 3.4, c - 2.75, 5.5, 8.6, c + 2.75, k > 0 ? OCHRE : ROSE); foreach (double z in new[] { 18.5, 24.0 }) Arch(b, true, 3.75, A(z), 3.1, 2.1, 3.42, 0.5, STONE);
                b.Block(2, 0, A(18.5) - 0.2, 2.2, 3.4, A(18.5) + 0.2, STONE); b.Block(5.3, 0, A(18.5) - 0.2, 5.5, 3.4, A(18.5) + 0.2, STONE); b.Block(2, 0, A(24) - 0.2, 2.2, 3.4, A(24) + 0.2, STONE); b.Block(5.3, 0, A(24) - 0.2, 5.5, 3.4, A(24) + 0.2, STONE);
                foreach (double z in new[] { 18.5, 24.0 }) Shutters(b, 3.75, 5.6, A(z) + (z < 20 ? -k : k) * 0.02, (z < 20) == (k > 0) ? "n" : "s", GREEN); Lantern(b, 3.75, 3.4, c, 0.7, 22);
                // Arcos soltos que cortam as ruas compridas em trechos.
                foreach (var (x, off) in new[] { (-12.2, 0.35), (12.2, 1.2) })
                {
                    double z0 = k > 0 ? 14 : -18.5, z1 = k > 0 ? 18.5 : -13.5, len = z1 - z0, a = k > 0 ? off : len - off - 2.6;
                    b.Wall(x, z0, x, z1, 0, 4.4, STONE, new SolidOpts { T = 0.5, Gaps = new[] { Hole(a, a + 2.6, 3.2) } }); Arch(b, false, z0 + a + 1.3, x, 2.6, 2, 3.2, 0.5, STONE); b.Deco(V(x, 4.46, (z0 + z1) / 2), V(0.66, 0.12, len), "stone");
                }
            }
        }

        /// <summary>Casa em que se entra: paredes, piso, forro, cornija e, se pedido, um andar cego por cima.</summary>
        private static void Home(LevelBuilder b, double x0, double z0, double x1, double z1, double h, string mat, string floor, RoomGaps gaps, double above = 0, string upper = null)
        {
            b.Room(x0, z0, x1, z1, 0, h, mat, gaps); b.Deco(V((x0 + x1) / 2, 0.012, (z0 + z1) / 2), V(x1 - x0 - 0.3, 0.024, z1 - z0 - 0.3), floor);
            b.Block(x0 - 0.15, h, z0 - 0.15, x1 + 0.15, h + L, z1 + 0.15, "concrete"); b.Deco(V((x0 + x1) / 2, h + 0.1, (z0 + z1) / 2), V(x1 - x0 + 0.5, 0.18, z1 - z0 + 0.5), "stone");
            foreach (double x in new[] { x0, x1 }) b.Deco(V(x, 0.3, (z0 + z1) / 2), V(0.34, 0.02, z1 - z0), "stone");
            if (above <= 0) { Parapet(b, x0, z0, x1, z1, h + L, 0.7, mat); RoofJunk(b, (x0 + x1) / 2, (z0 + z1) / 2, h + L); return; }
            b.Block(x0, h + L, z0, x1, h + L + above, z1, upper ?? mat); Parapet(b, x0, z0, x1, z1, h + L + above, 0.5, upper ?? mat); double y = h + L + above / 2; int v = 0;
            for (double x = x0 + 1.5; x < x1 - 1; x += 2.7) foreach (var (z, f) in new[] { (z0 - 0.01, "n"), (z1 + 0.01, "s") }) Shutters(b, x, y, z, f, v % 2 == 0 ? GREEN : BLUE, v++ % 3 != 1);
            for (double z = z0 + 1.6; z < z1 - 1; z += 2.9) foreach (var (x, f) in new[] { (x0 - 0.01, "w"), (x1 + 0.01, "e") }) Shutters(b, x, y, z, f, v % 2 == 0 ? BROWN : GREEN, v++ % 3 != 0);
            RoofJunk(b, (x0 + x1) / 2, (z0 + z1) / 2, h + L + above);
        }

        // ------------------------------------------------------------ mercado coberto

        private static void Hall(LevelBuilder b)
        {
            const double x0 = -8, x1 = 8, z0 = -12.5, z1 = 13.5; var o = new SolidOpts { T = 0.4 };
            SolidOpts G(params Gap[] g) { var r = o.Clone(); r.Gaps = g; return r; }
            // Vãos do norte e do sul desencontrados, e janelas altas com treliça.
            b.Wall(x0, z1, x1, z1, 0, R, OCHRE, G(Hole(2.4, 5.6, 3.2), Hole(12.8, 15.4, 3.2))); b.Wall(x0, z0, x1, z0, 0, R, OCHRE, G(Hole(2.2, 5, 3.2), Hole(8.4, 11.2, 3.2)));
            b.Wall(x0, z0 + 0.2, x0, z1 - 0.2, 0, R, OCHRE, G(Hole(1.6, 4.2, 3), Hole(16.4, 19, 3), new Gap { A = 23.4, B = 25.2, Y0 = U, Y1 = U + 2.3, Bare = true }));
            b.Wall(x1, z0 + 0.2, x1, z1 - 0.2, 0, R, OCHRE, G(Hole(7.2, 10, 3.2), Hole(18.6, 21.2, 3.2)));
            foreach (var (c, w) in new[] { (-4.0, 3.2), (6.1, 2.6) }) Arch(b, true, c, z1, w, 2, 3.2, 0.4, OCHRE); foreach (var (c, w) in new[] { (-4.4, 2.8), (1.8, 2.8) }) Arch(b, true, c, z0, w, 2, 3.2, 0.4, OCHRE);
            foreach (var (c, w) in new[] { (-9.4, 2.6), (5.4, 2.6) }) Arch(b, false, c, x0, w, 1.9, 3, 0.4, OCHRE); foreach (var (c, w) in new[] { (-3.7, 2.8), (7.6, 2.6) }) Arch(b, false, c, x1, w, 2, 3.2, 0.4, OCHRE);
            b.Deco(V(0, 0.014, 0.5), V(15.6, 0.028, 25.6), "tilesFloor", Tint(0xd8c8a8));
            // Barrado de azulejo por dentro, faixa por fora.
            foreach (double z in new[] { z0, z1 }) b.Deco(V(0, 3.45, z), V(16.5, 0.16, 0.5), "stone"); foreach (double x in new[] { x0, x1 }) b.Deco(V(x, 3.45, 0.5), V(0.5, 0.16, 25.6), "stone");
            // Colunas com arcos ao longo da nave.
            foreach (int k in new[] { -1, 1 })
            {
                foreach (double z in new[] { -8.5, -3.5, 1.5, 6.5, 11 }) { b.Block(k * 4.4 - 0.24, 0, z - 0.24, k * 4.4 + 0.24, R, z + 0.24, STONE); foreach (double h in new[] { 0.2, 4.4 }) b.Deco(V(k * 4.4, h, z), V(0.68, h < 1 ? 0.4 : 0.2, 0.68), "stone"); }
                for (double z = -6; z < 10; z += 5) { b.Deco(V(k * 4.4, 6.1, z), V(0.36, 1.0, 4.52), OCHRE); Arch(b, false, z, k * 4.4, 4.5, 4.5, 5.62, 0.36, OCHRE); }
                b.Block(k > 0 ? 1.9 : -8.3, R, -12.8, k > 0 ? 8.3 : -1.9, R + 0.2, 13.8, "concrete"); b.Block(k * 1.9 - 0.12, R + 0.2, -12.8, k * 1.9 + 0.12, R + 0.55, 13.8, OCHRE);
                foreach (double z in new[] { -10.0, -4.0, 3.0, 9.5 }) { b.Deco(V(k * 5, R - 0.12, z), V(6.4, 0.24, 0.2), "woodDark"); }
            }
            // Lanternim: vão central aberto dos lados, com ripas por cima, por onde o sol entra em faixas.
            for (double z = -12.6; z <= 13.7; z += 2.92) foreach (int k in new[] { -1, 1 }) b.Block(k * 1.9 - 0.08, R + 0.55, z - 0.08, k * 1.9 + 0.08, R + 1.5, z + 0.08, "woodDark");
            b.Block(-2.2, R + 1.5, -12.9, 2.2, R + 1.62, 13.9, "sheet", Tint(0x7a5a44)); for (double z = -12.6; z <= 13.7; z += 1.46) b.Deco(V(0, R + 0.3, z), V(3.7, 0.12, 0.1), "woodDark");
            foreach (double z in new[] { -9.0, -3.5, 2, 7.5 }) b.Shaft(V(1.4, R + 1.2, z), V(-0.42, -0.82, -0.3), 8, 1.5, 2, 0xffe2b0, 0.12);
            Parapet(b, x0, z0, x1, z1, R + 0.2, 0.6, OCHRE);
            foreach (var (x, z) in new[] { (0.0, -9.6), (0, -1), (0, 8), (6.1, -8), (6.1, 3.4), (6.1, 11.4) }) Lantern(b, x, x == 0 ? R + 0.24 : R, z, x == 0 ? 2.6 : 2.8, 34, 9);
        }

        private static void Stalls(LevelBuilder b)
        {
            // Duas fileiras de bancas entre as colunas; a nave fica no meio.
            Stand(b, -3.6, -6, "e", "spice", SAFFRON); Stand(b, -3.6, 4, "e", "fruit", OLIVE); Stand(b, -3.7, 9, "e", "clay", TEAL);
            Stand(b, 3.6, -8.8, "w", "copper", WINE); Stand(b, 3.6, -1, "w", "fruit", WINE); Stand(b, 3.6, 4.2, "w", "cloth", INDIGO); Stand(b, 3.6, 9.2, "w", "spice", OLIVE);
            Stand(b, 7.2, -9.6, "w", "cloth", TEAL, false); Stand(b, 7.2, 2, "w", "clay", SAFFRON, false); Stand(b, 7.2, 10.8, "w", "fruit", INDIGO, false);
            Barrow(b, 0.2, -6.6, true, 0xc49a5a); Barrow(b, -0.5, 1.4, false, 0xa87a4a); Barrow(b, 0.6, 10.6, true, 0x9a8a5a);
            Sacks(b, 0.4, -9.6, "s", 4); Sacks(b, -7, -12.28, "s", 2); Sacks(b, 2.4, 1.8, "n", 2); Jar(b, 5.3, -6.2, 1.1); Jar(b, 5.2, -5.6, 0.8, 0, 0x9a5a34); Jar(b, 7.4, 4.4, 1.2); Jar(b, 7.5, -4.9, 1, 0, INDIGO);
            foreach (var (id, x, z, r) in new[] { ("plastic_crate_02", -2.0, -7.6, 20.0), ("wooden_crate_01", 2.2, 6.2, 70), ("cardboard_box_01", 5.6, 0.4, 10), ("plastic_crate_02", 5.8, 8.2, 85), ("cardboard_box_01", -2.0, 6.0, 40), ("wooden_crate_01", 6.6, -11.8, 5), ("plastic_crate_02", 2.3, -4.6, 33) }) b.Prop(id, x, 0, z, r);
            // Pilhas que cortam a nave de ponta a ponta.
            Crates(b, -0.4, 5.6, true); Crates(b, 6.4, -6.8, false, 0, false);
        }

        /// <summary>Galeria do lado oeste, sobre a fila de lojas, ligada ao sobrado pela passarela.</summary>
        private static void Gallery(LevelBuilder b)
        {
            b.Block(-7.8, U - L, 0.4, -4.9, U, 13.3, "woodDark"); for (double z = 1; z < 13.3; z += 1.5) b.Deco(V(-6.35, U - L - 0.09, z), V(2.9, 0.18, 0.14), "woodDark");
            b.Stairs(-6.9, -6, "+z", 1.5, 0, U, 6.4, "wood", new StairOpts { Rail = true }); b.Rail(-4.95, 0.45, -4.95, 13.3, U, 0x4a3a2c); b.Rail(-6.1, 0.45, -4.95, 0.45, U, 0x4a3a2c);
            Rolls(b, -7.75, 5, "e", U, 2.2); Shelves(b, -7.78, U, 8.4, "e", 2.2, "cloth", 1.9); b.Crate(-5.6, U, 8.6, 1.1, 0.05); Rug(b, -6.4, 11.6, 1.8, 2.6, WINE, U);
            HungRug(b, -6.6, U + 1.55, 13.28, "n", 1.5, 1.9, INDIGO); b.Prop("cardboard_box_01", -5.4, U, 3.4, 15); Lantern(b, -6.3, R, 8, 0.8, 22);
            // Embaixo: balcões encostados.
            Shelves(b, -7.78, 0, 1.6, "e", 2.2, "clay"); Shelves(b, -7.78, 0, 9.4, "e", 2.6, "spice"); Table(b, -6.3, 11.8, 1.6, 0.8); Lantern(b, -6.3, U - L, 6.4, 0.6, 18, 6);
            // Passarela sobre o Beco dos Tecidos.
            b.Block(-12, U - L, 11.1, -8, U, 12.9, "woodDark"); foreach (double z in new[] { 11.18, 12.82 }) { b.Wall(-11.85, z, -8.2, z, U, 0.95, "woodSiding", new SolidOpts { T = 0.12, Tint = 0xb08a68 }); b.Deco(V(-10, U + 0.98, z), V(3.7, 0.06, 0.2), "woodDark"); }
            Sail(b, -11.85, -8.2, 11, 13, U + 2.75, WINE); foreach (double x in new[] { -11.3, -8.7 }) b.Deco(V(x, U - L - 0.12, 12), V(0.16, 0.24, 1.9), "woodDark");
        }

        // ------------------------------------------------------------ oeste: ponto A

        private static void Fountains(LevelBuilder b)
        {
            // Muros do pátio: dois arcos para cada beco.
            b.Wall(-25, -9, -25, 3.5, 0, 4, STONE, new SolidOpts { T = 0.45, Gaps = new[] { Hole(4.6, 7.4, 3.1) } }); Arch(b, false, -3, -25, 2.8, 2, 3.1, 0.45, STONE); b.Deco(V(-25, 4.06, -2.75), V(0.62, 0.12, 12.4), "stone");
            b.Wall(-12, -9, -12, 3.5, 0, 4, STONE, new SolidOpts { T = 0.45, Gaps = new[] { Hole(1, 3.6, 3.1), Hole(8.6, 11.4, 3.1) } }); foreach (var (c, w) in new[] { (-6.7, 2.6), (1.0, 2.8) }) Arch(b, false, c, -12, w, 2, 3.1, 0.45, STONE); b.Deco(V(-12, 4.06, -2.75), V(0.62, 0.12, 12.4), "stone");
            Fountain(b, -18.4, -2.6); SiteSign(b, 'A', -11.74, 2.5, -2.8, "e", 1.2); SiteSign(b, 'A', -25.26, 2.5, 1.2, "w", 1.2);
            Crates(b, -22, -5.6, true); Crates(b, -15.2, 0.8, false, 0, false); Stand(b, -14.6, -5.4, "w", "fruit", WINE); Barrow(b, -21.6, 1.4, false, 0xb89a6a); LowWall(b, -18.8, -6.6, -16.6, -6.6, STONE); Sacks(b, -24.7, -7.2, "e", 2);
            b.Prop("bench", -23.9, 0, 0.9, 90).Prop("potted_plant_02", -24.3, 0, 2.8, 0).Prop("potted_plant_02", -12.8, 0, -2.6, 40); Jar(b, -12.7, -3.6, 1.2); Jar(b, -24.3, -0.8, 1.1, 0, TEAL);
            foreach (var (x, z, ry) in new[] { (-23.0, 2.2, -107.4), (-14.2, 1.8, -147.4) }) b.Prop("tree_b", x, 0, z, ry, 0.8);
        }

        /// <summary>Casa do tapeceiro: loja e tear embaixo, sala e quarto em cima, saída para a passarela.</summary>
        private static void Carpets(LevelBuilder b)
        {
            const double x0 = -25, x1 = -12, z0 = 3.5, z1 = 14; var i = new SolidOpts { T = 0.18 };
            b.Room(x0, z0, x1, z1, 0, U - L, ROSE, new RoomGaps { S = new[] { Door(6.3, 7.9), Window(2, 4.4), Window(9.6, 11.4) }, N = new[] { Door(8.4, 10.1), Window(2, 3.8), Window(5.2, 7) }, W = new[] { Hole(6.6, 8, 2.4) } });
            b.Deco(V(-18.5, 0.012, 8.75), V(12.7, 0.024, 10.2), "tilesFloor", Tint(0xc89a78));
            Slab(b, x0, z0, x1, z1, U, "woodFloor", -13.95, 4.6, -12.15, 10.4); b.Stairs(-13.1, 4.4, "+z", 1.5, 0, U, 6, "woodDark"); b.Rail(-13.97, 4.6, -13.97, 10.4, U, 0x4a3a2c); b.Rail(-13.97, 4.62, -12.2, 4.62, U, 0x4a3a2c);
            b.Room(x0, z0, x1, z1, U, 3, ROSE, new RoomGaps { N = new[] { Sill(1.8, 3.4), Sill(5.4, 7), Window(9, 10.4) }, S = new[] { Sill(2.4, 4), Window(6, 7.6) }, W = new[] { Sill(3, 4.6), Window(7.6, 9) }, E = new[] { Hole(7.75, 9.25, 2.3) } });
            b.Block(x0 - 0.2, U + 3, z0 - 0.2, x1 + 0.2, U + 3.22, z1 + 0.2, "concrete"); Parapet(b, x0, z0, x1, z1, U + 3.22, 0.6, ROSE); RoofJunk(b, -20, 9, U + 3.22);
            foreach (double z in new[] { z0, z1 }) b.Deco(V(-18.5, U - 0.12, z), V(13.5, 0.2, 0.46), "stone"); foreach (double x in new[] { x0, x1 }) b.Deco(V(x, U - 0.12, 8.75), V(0.46, 0.2, 10.4), "stone");
            // Térreo: loja ao sul, teares ao norte.
            b.Wall(-24.85, 8.6, -14.2, 8.6, 0, U - L, "plaster", new SolidOpts { T = 0.18, Gaps = new[] { Hole(6.4, 8.6, 2.5) } });
            Rug(b, -20, 11.4, 3.4, 2.4, WINE); Rug(b, -16.8, 6.2, 1.8, 2.8, INDIGO, 0.004); Rolls(b, -24.8, 12, "e"); Rolls(b, -21, 8.72, "s", 0, 2.2); Shelves(b, -23.6, 0, 13.82, "n", 1.8, "cloth"); Table(b, -21.4, 12.2, 1.8, 0.8, 0.86); Rolls(b, -14.8, 13.8, "n", 0, 1.7);
            HungRug(b, -24.82, 1.9, 9.6, "e", 1.2, 1.8, OLIVE); HungRug(b, -15.2, 1.95, 8.72, "s", 1.5, 2.1, INDIGO); HungRug(b, -22.6, 1.95, 8.48, "n", 1.5, 2.1, WINE); HungRug(b, -19.9, 2.1, 8.72, "s", 1.1, 1.4, SAFFRON);
            Loom(b, -22.6, 5.6, "s", WINE); Loom(b, -19.6, 5.4, "s", TEAL); Shelves(b, -24.82, 0, 4.9, "e", 1.8, "cloth"); b.Prop("cardboard_box_01", -14.6, 0, 7.8, 12).Prop("wooden_crate_01", -15.6, 0, 8, 90); Sacks(b, -18, 8.48, "n", 2);
            foreach (var (x, z) in new[] { (-20.0, 11.2), (-16, 11.4), (-21, 6.4), (-16.4, 6) }) Lantern(b, x, U - L, z, 0.7, 24);
            // Em cima: quarto a noroeste, sala com divã.
            b.Wall(-18.6, 3.65, -18.6, 13.85, U, 3, "plaster", new SolidOpts { T = 0.18, Gaps = new[] { Hole(5.2, 6.8, 2.4) } });
            b.Block(-24.6, U, 10.6, -22.4, U + 0.42, 12.4, "wood", Tint(OAK)); b.Deco(V(-23.4, U + 0.5, 11.5), V(2.1, 0.16, 1.7), "canvas", Tint(CREAM)); b.Deco(V(-23, U + 0.6, 11.5), V(1.3, 0.05, 1.74), "canvas", Tint(WINE)); foreach (double z in new[] { 11.1, 11.9 }) b.Deco(V(-24.2, U + 0.64, z), V(0.36, 0.14, 0.6), "canvas"); b.Deco(V(-24.66, U + 0.6, 11.5), V(0.08, 1.2, 1.9), "woodDark");
            Shelves(b, -24.8, U, 5.2, "e", 1.6, "cloth"); Rug(b, -21, 8.4, 3, 2.2, INDIGO, U); b.Prop("drawer_cabinet", -21.4, U, 13.55, 180); Frame(b, -18.71, U + 1.7, 5.6, "w", 0.9, 1.2, TEAL); Table(b, -20.2, 5.2, 1.4, 0.7, 0.78, U);
            Divan(b, -16.4, 13.84, "n", 3, SAFFRON, U); Rug(b, -16.2, 11.8, 2.8, 2, WINE, U); Table(b, -16.4, 12.3, 1.1, 0.7, 0.42, U); Jar(b, -18.1, 4.2, 1, U); HungRug(b, -18.49, U + 1.65, 7.4, "e", 1.2, 1.7, SAFFRON); b.Prop("potted_plant_02", -14.6, U, 4.2, 0); LowCrates(b, -17.4, 4.7, U);
            Lantern(b, -21.6, U + 3, 8.6, 0.8, 24); Lantern(b, -16, U + 3, 9.4, 0.8, 24);
            // Fachada.
            Awning(b, -18, 2.95, 14.16, "s", 3, 1.3, WINE); Sign(b, -20.4, 3.1, 14.16, "s", WINE); HungRug(b, -13.5, 2.1, 14.18, "s", 1.0, 1.7, TEAL); HungRug(b, -21.8, U + 0.2, 3.32, "n", 1.4, 1.1, WINE); HungRug(b, -24.0, 2.0, 14.18, "s", 1.2, 1.9, INDIGO);
        }

        private static void LowCrates(LevelBuilder b, double x, double z, double y) => b.Prop("wooden_crate_01", x, y, z, 12).Prop("cardboard_box_01", x + 0.8, y, z - 0.1, 70);

        /// <summary>Casa de chá: arcada aberta para a fonte, porta para a rua norte.</summary>
        private static void TeaHouse(LevelBuilder b)
        {
            const double h = 3.3; Home(b, -25, -13.5, -12, -9, h, WHITE, "tilesFloor", new RoomGaps { S = new[] { Hole(1.2, 3.8, 2.8), Hole(5.2, 7.8, 2.8), Hole(9.2, 11.8, 2.8) }, N = new[] { Door(4.4, 6), Window(8.4, 10.8) }, E = new[] { Door(1.5, 2.7) } });
            foreach (double c in new[] { -22.5, -18.5, -14.5 }) Arch(b, true, c, -9, 2.6, 1.8, 2.8, 0.3, WHITE);
            Divan(b, -22.6, -13.34, "s", 3, TEAL); Table(b, -21.4, -11.7, 1.3, 0.7, 0.42); Divan(b, -24.84, -11, "e", 2.2, WINE); Rug(b, -21.6, -11.4, 3.2, 1.9, WINE, 0.012); b.Prop("cafe_table", -18.6, 0, -11, 10).Prop("cafe_chair", -18.6, 0, -11.9, 180).Prop("cafe_chair", -17.9, 0, -10.6, -60);
            b.Block(-15.4, 0, -11.6, -12.9, 1.02, -11, "tilesWhite", Tint(0x9fc0bc)); b.Deco(V(-14.15, 1.05, -11.3), V(2.7, 0.06, 0.76), "wood", Tint(OAK)); Shelves(b, -13.6, 0, -13.33, "s", 1.8, "copper"); foreach (double x in new[] { -15, -14.4, -13.5 }) { b.Cyl(V(x, 1.2, -11.3), 0.18, 0.24, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = COPPER }); b.Cyl(V(x, 1.35, -11.3), 0.08, 0.1, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0xc9a24a }); }
            Lantern(b, -22, h, -11.2, 0.8, 24); Lantern(b, -17.6, h, -11.2, 0.8, 24); Lantern(b, -14, h, -10.4, 0.7, 18); Frame(b, -18.6, 1.9, -13.33, "s", 0.8, 1, INDIGO); Sign(b, -18.6, 2.9, -13.67, "n", TEAL);
        }

        // ------------------------------------------------------------ leste: ponto B

        private static void Yard(LevelBuilder b)
        {
            b.Wall(25, -9, 25, 3.5, 0, 4, "brickPale", new SolidOpts { T = 0.45, Gaps = new[] { Hole(4, 7.4, 3.4) } }); b.Deco(V(25, 4.06, -2.75), V(0.62, 0.12, 12.4), "stone");
            b.Wall(12, -9, 12, 3.5, 0, 4, "brickPale", new SolidOpts { T = 0.45, Gaps = new[] { Hole(1, 3.8, 3.1), Hole(8.4, 11.2, 3.1) } }); foreach (var (c, w) in new[] { (-6.6, 2.8), (0.8, 2.8) }) Arch(b, false, c, 12, w, 2, 3.1, 0.45, "brickPale"); b.Deco(V(12, 4.06, -2.75), V(0.62, 0.12, 12.4), "stone");
            SiteSign(b, 'B', 11.74, 2.5, -2.8, "w", 1.2); SiteSign(b, 'B', 25.26, 2.5, -7.6, "e", 1.2);
            Canopy(b, 13.6, -8.2, 19.4, -3.4, 3.7, 0x8a5a3c, 4.6); b.Tube(16.5, 3.6, -5.8, true, 0xffe3bd, 22);
            Crates(b, 15.4, -5.8, true); Pallets(b, 18, -7.2, 5); Crates(b, 21.8, -3.6, true, 0, false); Crates(b, 16.6, 0.4, true); Barrow(b, 20.6, 1.6, true, 0xb0905a); Pallets(b, 23.6, 1.6, 6); Clutter.Load(b, 22.8, 0, -7.4, "s", 3); Sacks(b, 13.0, -1.8, "e", 3); LowWall(b, 18.4, -1.6, 20.6, -1.6, "brickPale");
            b.Prop("hand_truck", 13.2, 0, -8.2, 200).Prop("barrel_01", 24.2, 0, -8.2, 10).Prop("barrel_01", 23.5, 0, -8.5, 60).Prop("propane_tank", 24.3, 0, 0.2, 0).Prop("cement_bag", 19.6, 0, 3, 10).Prop("wooden_crate_01", 13.4, 0, 2.6, 8).Prop("cardboard_box_01", 14.2, 0, 2.9, 60).Prop("cardboard_box_01", 21.2, 0, -5.6, 20);
        }

        /// <summary>Padaria e oficina de cobre, com terraço por cima; a escada sobe do beco leste.</summary>
        private static void Bakery(LevelBuilder b)
        {
            const double x0 = 12, x1 = 25, z0 = 3.5, z1 = 14, h = U - L;
            b.Room(x0, z0, x1, z1, 0, h, OCHRE, new RoomGaps { S = new[] { Door(3, 4.6), Window(0.8, 2.4), Window(5, 6), Door(9.6, 11.1), Window(7.4, 9) }, N = new[] { Door(3.6, 5.2), Window(1, 2.8), Door(8, 9.6), Window(10.6, 12.2) }, W = new[] { Window(5.6, 8) } });
            b.Deco(V(15.3, 0.012, 8.75), V(6.3, 0.024, 10.2), "tilesWhite", Tint(0xe8dcc0)); b.Deco(V(21.7, 0.012, 8.75), V(6.3, 0.024, 10.2), "concreteWorn");
            b.Wall(18.5, 3.65, 18.5, 13.85, 0, h, "plaster", new SolidOpts { T = 0.18, Gaps = new[] { Hole(4.4, 6, 2.5) } });
            b.Block(x0, h, z0, x1, U, z1, "tilesFloor", Tint(0xc8906a)); b.Deco(V(18.5, U - 0.14, 8.75), V(13.5, 0.18, 11), "stone");
            // Padaria.
            Oven(b, 12.2, 9.4, "e", h); b.Block(16.6, 0, 10.4, 17.2, 1.0, 12.6, "tilesWhite"); b.Deco(V(16.9, 1.03, 11.5), V(0.76, 0.06, 2.3), "stone"); Shelves(b, 18.38, 0, 11.6, "w", 2.6, "bread"); Table(b, 15, 7.4, 1.8, 0.9, 0.86); for (int i = 0; i < 8; i++) b.Cyl(V(14.4 + i % 4 * 0.4, 0.92, 7.25 + i / 4 * 0.32), 0.24, 0.1, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = i % 3 == 0 ? 0xe8d8b4 : 0xc08a4a });
            Shelves(b, 18.38, 0, 5.4, "w", 2, "bread"); Sacks(b, 12.2, 6.2, "e", 2); Sacks(b, 13.4, 13.82, "n", 2); foreach (var (x, z) in new[] { (15.4, 11.4), (15.2, 6.4) }) Lantern(b, x, h, z, 0.7, 24);
            // Cobreiro.
            Shelves(b, 24.82, 0, 6, "w", 2.4, "copper"); Table(b, 22, 6.2, 2, 0.9, 0.84); Table(b, 24.3, 11.4, 0.9, 2.2, 0.84); foreach (var (x, z, d) in new[] { (21.4, 6.2, 0.36), (22.1, 6.1, 0.26), (22.7, 6.4, 0.42), (24.3, 10.8, 0.44), (24.2, 11.8, 0.32) }) b.Cyl(V(x, 0.84 + d * 0.3, z), d, d * 0.6, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = d > 0.35 ? COPPER : 0xc9a24a });
            for (int i = 0; i < 7; i++) { double d = 0.26 + i % 3 * 0.09; b.Deco(V(20 + i * 0.6, h - 0.2, 9.9), V(0.012, 0.4, 0.012), "metalFlat", Tint(0x2c2f30)); b.Cyl(V(20 + i * 0.6, h - 0.4 - d * 0.3, 9.9), d, d * 0.6, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = i % 2 == 0 ? COPPER : 0xc9a24a }); }
            b.Block(19.2, 0, 11.6, 20.2, 0.9, 12.6, "brick"); b.Deco(V(19.7, 0.93, 12.1), V(0.7, 0.06, 0.7), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false }); b.Deco(V(19.7, 2.5, 12.1), V(1.1, 0.5, 1.1), "metalFlat", Tint(0x3a3230)); b.Deco(V(19.7, 3.05, 12.1), V(0.4, 0.6, 0.4), "metalFlat", Tint(0x3a3230)); b.Light(V(19.7, 1.4, 12.1), 0xff7a30, 20, new LightOpts { Range = 5, Flicker = true });
            b.Prop("metal_tool_chest", 19, 0, 7, 90).Prop("barrel_03", 19.1, 0, 4.2, 0); Lantern(b, 22, h, 7.6, 0.8, 24); Lantern(b, 22.6, h, 12, 0.8, 22);
            // Terraço: guarda de alvenaria com seteiras, pérgula, varal e a escada do beco.
            foreach (double z in new[] { z0, z1 }) { b.Wall(x0 - 0.12, z, x1 + 0.12, z, U, 1.1, OCHRE, new SolidOpts { T = 0.24 }); b.Deco(V(18.5, U + 1.13, z), V(13.4, 0.07, 0.36), "stone"); }
            b.Wall(x0, z0 + 0.12, x0, z1 - 0.12, U, 1.1, OCHRE, new SolidOpts { T = 0.24 }); b.Deco(V(x0, U + 1.13, 8.75), V(0.36, 0.066, 10.1), "stone"); b.Wall(x1, z0 + 0.12, x1, z1 - 0.12, U, 1.1, OCHRE, new SolidOpts { T = 0.24, Gaps = new[] { Hole(0.6, 2.1, 1.1) } });
            b.Block(x1 + 0.12, U - 0.2, 4.1, 26.7, U, 5.8, "stone"); b.Block(26.4, 0, 4.1, 26.7, U - 0.2, 4.4, STONE); b.Stairs(25.95, 12, "-z", 1.4, 0, U, 6.2, "stone", new StairOpts { Rail = true }); b.Rail(26.66, 4.1, 26.66, 5.8, U, 0x4a3a2c); b.Rail(25.2, 4.13, 26.66, 4.13, U, 0x4a3a2c);
            foreach (var (x, z) in new[] { (14.0, 6.0), (18.6, 6.0), (14, 11), (18.6, 11) }) b.Block(x - 0.08, U, z - 0.08, x + 0.08, U + 2.5, z + 0.08, "woodDark"); foreach (double z in new[] { 6.0, 11 }) b.Deco(V(16.3, U + 2.56, z), V(5.4, 0.14, 0.12), "woodDark"); for (int i = 0; i < 12; i++) b.Deco(V(13.9 + i * 0.44, U + 2.67, 8.5), V(0.08, 0.08, 6), "wood", Tint(OAK));
            Rug(b, 16.3, 8.6, 3, 2.2, WINE, U); Table(b, 16.3, 8.6, 1.2, 0.8, 0.42, U); Divan(b, 12.14, 8.6, "e", 3, INDIGO, U); Crates(b, 21.6, 9.6, true, U); Crates(b, 20.4, 5, false, U); Planter(b, 22.6, 13.1, 3, 1, U); b.Prop("potted_plant_02", 13, U, 13.2, 20).Prop("potted_plant_02", 13, U, 4.4, 80).Prop("aircon_rusted", 24.7, U + 0.3, 9, -90); Laundry(b, 19.2, 24.6, 11.4, U + 1.9); foreach (double x in new[] { 19.2, 24.6 }) b.Deco(V(x, U + 0.98, 11.4), V(0.06, 1.96, 0.06), "metalFlat", Tint(0x55595a));
            Bulbs(b, 14, 11, 18.6, 6, U + 2.4, 0.3);
            // Fachada.
            Awning(b, 15.8, 2.95, 14.16, "s", 2.6, 1.3, SAFFRON); Awning(b, 22.3, 2.95, 14.16, "s", 2.4, 1.2, TEAL); Sign(b, 13.4, 3.1, 14.16, "s", SAFFRON); Sign(b, 24.2, 3.1, 14.16, "s", COPPER, COPPER);
        }

        /// <summary>Depósito de especiarias, entre a rua norte e o pátio de carga.</summary>
        private static void SpiceStore(LevelBuilder b)
        {
            const double h = 3.3; Home(b, 12, -13.5, 25, -9, h, "brickPale", "concreteWorn", new RoomGaps { S = new[] { Door(2, 3.6), Hole(8, 10.2, 2.6), Window(4.6, 6.4) }, N = new[] { Hole(5, 7, 2.6), Door(10.8, 12), Window(1, 3) } });
            foreach (var (x, k) in new[] { (13.4, "spice"), (21, "spice") }) Shelves(b, x, 0, -13.33, "s", x < 20 ? 2 : 2.2, k); Sacks(b, 13.6, -9.17, "n", 1); Sacks(b, 17, -9.17, "n", 3); Crates(b, 15.8, -12.4, false); Table(b, 21, -11, 1.8, 0.8, 0.84); Sacks(b, 24.8, -11.2, "w", 4); Jar(b, 12.7, -11.6, 1.1); Jar(b, 12.7, -10.9, 0.9, 0, OLIVE);
            foreach (var (x, c) in new[] { (20.5, 0xc4481c), (21, 0xd89a1c), (21.5, 0x5f6a2a) }) b.Cyl(V(x, 0.9, -11), 0.32, 0.12, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = c }); b.Prop("wooden_crate_01", 23.4, 0, -12.9, 0).Prop("cardboard_box_01", 18.8, 0, -13, 15);
            Lantern(b, 15, h, -11.2, 0.7, 24); Lantern(b, 21, h, -11.2, 0.7, 24); Awning(b, 18, 2.95, -13.66, "n", 2.8, 1.2, OLIVE); Sign(b, 20.2, 3, -13.66, "n", OLIVE);
        }

        // ------------------------------------------------------------ casas do sul e do norte

        private static void Barber(LevelBuilder b)
        {
            const double h = 3.2; Home(b, -15, 18.5, -6.5, 24, h, WHITE, "tilesFloor", new RoomGaps { N = new[] { Door(1.4, 3) }, S = new[] { Door(3.4, 4.9), Window(0.8, 2.6) } }, 3, OCHRE); foreach (double x in new[] { -9.8, -7.8 }) Shutters(b, x, 1.65, 18.34, "n", GREEN, false);
            foreach (double z in new[] { 20.4, 22.2 })
            {
                var l = new LocalBuilder(b, -7.2, 0, z, "w"); l.Cyl(0, 0.2, 0.6, 0.5, 0.06, "h", "metalFlat", 0xb8bab4); l.Cyl(0, 0.34, 0.6, 0.12, 0.4, "h", "metalFlat", 0xb8bab4); l.Box(0, 0.58, 0.6, 0.56, 0.14, 0.56, "canvas", WINE); l.Box(0, 0.98, 0.9, 0.52, 0.7, 0.12, "canvas", WINE); foreach (int k in new[] { -1, 1 }) l.Box(k * 0.31, 0.78, 0.6, 0.07, 0.06, 0.5, "metalFlat", 0xb8bab4); l.Solid(0, 0.6, 0.66, 1.3, 0.74);
                b.Deco(V(-6.68, 1.65, z), V(0.04, 1.0, 0.9), "wood", Tint(OAK)); b.Deco(V(-6.71, 1.65, z), V(0.03, 0.88, 0.78), "ice", Tint(0xa8b8bc));
            }
            b.Block(-7.02, 0.8, 19.6, -6.66, 0.88, 23, "tilesWhite"); b.Block(-6.98, 0, 19.7, -6.66, 0.8, 22.9, "woodDark"); for (int i = 0; i < 9; i++) b.Cyl(V(-6.82, 0.97, 19.8 + i * 0.36), 0.07, 0.17, "flat", new SolidOpts { Collider = SolidCollider.None, Tint = new[] { 0x3f7a86, 0xc84a3a, 0xe8e6de }[i % 3] });
            Divan(b, -14.84, 21.4, "e", 2.4, INDIGO); Rug(b, -12, 21.4, 2.6, 1.8, TEAL, 0.012); Shelves(b, -10.8, 0, 18.67, "s", 1.0, "medicine"); b.Prop("potted_plant_02", -14.3, 0, 23.3, 0).Prop("television_02", -14.5, 0, 19.2, 60); Frame(b, -13.6, 1.8, 23.83, "n", 0.8, 0.6, WINE); Lantern(b, -12.4, h, 21.2, 0.7, 24); b.Tube(-8.2, h - 0.03, 21.3, false, 0xfff0d8, 20);
            Awning(b, -12.8, 2.95, 18.34, "n", 2, 1.1, INDIGO); Sign(b, -11.3, 3, 18.34, "n", INDIGO); Sign(b, -9.6, 2.9, 24.16, "s", INDIGO);
        }

        private static void Clinic(LevelBuilder b)
        {
            const double h = 3.3; Home(b, 9, 18.5, 16, 29, h, WHITE, "tilesFloor", new RoomGaps { N = new[] { Door(4.4, 5.9), Window(1, 3.2) }, S = new[] { Door(1.6, 3.2), Window(4.4, 6) }, W = new[] { Door(7, 8.4) }, E = new[] { Window(2, 4), Window(6.6, 8.6) } }, 3, WHITE);
            b.Wall(9.15, 24, 15.85, 24, 0, h, "plasterClean", new SolidOpts { T = 0.16, Gaps = new[] { Hole(2.6, 4.2, 2.5) } });
            foreach (double z in new[] { 25.4, 27.6 }) { b.Block(13.9, 0.3, z - 0.42, 15.8, 0.62, z + 0.42, "flat", Tint(0xe8ecea)); foreach (double x in new[] { 14.0, 15.7 }) foreach (int k in new[] { -1, 1 }) b.Block(x - 0.04, 0, z + k * 0.36 - 0.04, x + 0.04, 0.8, z + k * 0.36 + 0.04, "metalFlat", Tint(0xb8bab4)); b.Deco(V(15.4, 0.68, z), V(0.5, 0.12, 0.62), "canvas"); b.Deco(V(14.5, 0.645, z), V(1.1, 0.05, 0.88), "canvas", Tint(0x8fb0ac)); }
            b.Deco(V(14.4, 1.3, 26.5), V(2.4, 1.9, 0.03), "canvas", Tint(0xbfd4d0)); b.Deco(V(14.4, 2.28, 26.5), V(2.5, 0.04, 0.04), "metalFlat", Tint(0xb8bab4)); Shelves(b, 9.17, 0, 21.8, "e", 2, "medicine"); Shelves(b, 15.2, 0, 24.1, "s", 1.0, "medicine", 1.6);
            b.Block(11.2, 0, 21, 13.4, 1.02, 21.6, "tilesWhite"); b.Deco(V(12.3, 1.05, 21.3), V(2.36, 0.05, 0.74), "wood", Tint(OAK)); b.Prop("cafe_chair", 12.3, 0, 22.4, 180).Prop("bench", 15.3, 0, 21, -90).Prop("potted_plant_02", 15.3, 0, 23.3, 0).Prop("medical_box", 11.8, 1.08, 21.3, 10); Frame(b, 9.17, 1.8, 19.6, "e", 0.7, 0.9, 0x3f7a86);
            foreach (var (z, f) in new[] { (18.33, "n"), (29.17, "s") }) { var l = new LocalBuilder(b, 11.2, 2.9, z, f); l.Box(0, 0, 0.03, 0.9, 0.9, 0.05, "flat", 0xe8ecea); l.Box(0, 0, 0.065, 0.62, 0.2, 0.03, "flat", 0x2f8a5a); l.Box(0, 0, 0.065, 0.2, 0.62, 0.03, "flat", 0x2f8a5a); }
            b.Tube(12.5, h - 0.03, 20.6, true, 0xe8f2ff, 24); b.Tube(12.5, h - 0.03, 26.4, true, 0xe8f2ff, 24);
        }

        private static void Radio(LevelBuilder b)
        {
            const double h = 3.2; Home(b, -15, -24, -6.5, -18.5, h, OCHRE, "woodFloor", new RoomGaps { S = new[] { Door(5.6, 7.1) }, N = new[] { Door(1.6, 3.1), Window(4.6, 7) } }, 3, ROSE); foreach (double x in new[] { -13.6, -11.4 }) Shutters(b, x, 1.65, -18.34, "s", BLUE, false);
            Table(b, -10, -21.6, 2.4, 0.9, 0.86); Table(b, -14.3, -21, 0.9, 3, 0.86); Shelves(b, -9.4, 0, -23.83, "s", 1.0, "medicine"); b.Prop("television_02", -14.3, 0.87, -21.9, 90).Prop("television_02", -14.3, 0.87, -20.9, 80).Prop("television_02", -9.4, 0.87, -21.6, 10).Prop("classic_laptop", -10.4, 0.87, -21.6, -10).Prop("steel_frame_shelves_01", -6.95, 0, -22, -90).Prop("cardboard_box_01", -7.2, 0, -23.4, 10).Prop("cafe_chair", -10, 0, -22.6, 0);
            for (int i = 0; i < 6; i++) { double x = -12.8 + i % 3 * 0.5; b.Deco(V(x, 1.6 + i / 3 * 0.42, -18.72), V(0.42, 0.3, 0.1), "wood", Tint(i % 2 == 0 ? 0x7a4a2c : 0x9a6a42)); b.Cyl(V(x - 0.08, 1.6 + i / 3 * 0.42, -18.78), 0.2, 0.02, "canvas", new SolidOpts { Collider = SolidCollider.None, Rx = Math.PI / 2, Tint = 0xc8b68e }); }
            Lantern(b, -10, h, -20.4, 0.7, 24); b.Tube(-13, h - 0.03, -21, false, 0xfff0d8, 20); Sign(b, -10.6, 3, -18.34, "s", BLUE); Awning(b, -8.6, 2.95, -18.34, "s", 2.2, 1.1, INDIGO);
        }

        private static void Guesthouse(LevelBuilder b)
        {
            const double h = 3.3; Home(b, 9, -29, 16, -18.5, h, ROSE, "tilesFloor", new RoomGaps { S = new[] { Door(1, 2.6), Window(4, 6) }, N = new[] { Door(4.4, 6), Window(1, 3) }, W = new[] { Door(1.6, 3) }, E = new[] { Window(2, 4), Window(6.6, 8.6) } }, 3, OCHRE);
            b.Wall(9.15, -24, 15.85, -24, 0, h, "plaster", new SolidOpts { T = 0.16, Gaps = new[] { Hole(3, 4.6, 2.5) } });
            b.Block(13.2, 0, -22.2, 13.9, 1.02, -19.8, "woodDark"); b.Deco(V(13.55, 1.05, -21), V(0.86, 0.06, 2.56), "wood", Tint(OAK)); Shelves(b, 15.82, 0, -21, "w", 1.6, "copper"); Divan(b, 9.17, -21.8, "e", 2.6, OLIVE); Rug(b, 11.4, -21.6, 2.2, 2.6, WINE, 0.012); b.Prop("cafe_table", 10.7, 0, -21.8, 0).Prop("potted_plant_02", 9.7, 0, -23.4, 0);
            Rug(b, 12.4, -26.5, 3, 2.2, INDIGO, 0.012); b.Prop("table_round", 12, 0, -26.4, 0).Prop("cafe_chair", 12, 0, -25.2, 180).Prop("cafe_chair", 13.3, 0, -26.4, -90); Divan(b, 15.83, -25.6, "w", 2.4, WINE); b.Prop("drawer_cabinet", 9.9, 0, -24.4, 180); Frame(b, 15.83, 1.9, -23.2, "w", 0.8, 1, TEAL);
            Lantern(b, 11.4, h, -21, 0.8, 24); Lantern(b, 12.4, h, -26.4, 0.8, 24); Sign(b, 12.4, 3, -18.34, "s", GREEN); Awning(b, 10.8, 2.95, -18.34, "s", 2.4, 1.1, OLIVE);
        }

        // ------------------------------------------------------------ largos, becos e o que pende sobre eles

        private static void Squares(LevelBuilder b)
        {
            foreach (int k in new[] { -1, 1 })
            {
                // Anteparos atrás das saídas; o centro fica para a equipe.
                Crates(b, -6.8, k * 24.9, true, 0, false); LowWall(b, 6.6, k * 28, 6.6, k * 30.6, STONE, 1.05); Barrow(b, -1.2, k * 25, true, k > 0 ? 0xb89a6a : 0x8a7a5a); Stand(b, 7.2, k * 25.6, k > 0 ? "s" : "n", k > 0 ? "fruit" : "clay", k > 0 ? OLIVE : INDIGO);
                // Biombo de alvenaria: sem ele se vê de um beco de fora ao outro, através do largo.
                b.Wall(11.4, Math.Min(k * 29.15, k * 31.2), 11.4, Math.Max(k * 29.15, k * 31.2), 0, 2.5, STONE, new SolidOpts { T = 0.4 }); b.Deco(V(11.4, 2.55, k * 30.17), V(0.56, 0.1, 2.2), "stone"); HungRug(b, 11.19, 1.4, k * 30.2, "w", 1.3, 1.6, k > 0 ? SAFFRON : TEAL);
                b.Prop("tree_a", k > 0 ? -7.0 : -7.2, 0, k > 0 ? k * 31.6 : k * 31.2, 40 * k - 90, 0.9).Prop("bench", -4, 0, k * 32.4, k > 0 ? 180 : 0).Prop("potted_plant_02", 1.6, 0, k * 24.7, 0); Lamp(b, 6.2, k * 32.2); Bulbs(b, -9, k * 28.6, 9, k * 28.6, 5.4, 0.9);
            }
            b.Prop("covered_car", -20.4, 0, 26.4, 88).Prop("covered_car", 21, 0, -31, 92);
        }

        private static void Alleys(LevelBuilder b)
        {
            // Beco dos Tecidos e Beco das Especiarias: bancas de parede alternadas quebram a linha.
            Stand(b, -11.2, 8.2, "e", "cloth", WINE, false); Rolls(b, -8.24, -1.4, "w"); Stand(b, -8.8, -5.2, "w", "cloth", TEAL, false); Crates(b, -11, -11.4, true, 0, false); Shelves(b, -11.72, 0, -2.6, "e", 1.4, "cloth"); Jar(b, -8.6, 2.6, 1.1); b.Prop("cardboard_box_01", -11.4, 0, 5.4, 10).Prop("plastic_crate_02", -8.7, 0, 9.4, 80);
            Stand(b, 11.2, 11.6, "w", "spice", SAFFRON, false); Sacks(b, 8.24, 3, "e", 3); Stand(b, 8.8, -0.2, "e", "copper", COPPER, false); Crates(b, 11, -11.2, true, 0, false); Sacks(b, 11.74, -3.4, "w", 3); Jar(b, 8.7, -7.4, 1.2); Jar(b, 8.7, -8.2, 0.9, 0, INDIGO); b.Prop("wooden_crate_01", 11.5, 0, 6.4, 85);
            // Rua sul e rua norte.
            Barrow(b, 8.6, 16.9, true, 0xc49a5a); Kiosk(b, 0.6, 16.4, "w", SAFFRON); Crates(b, -22, 15.4, true); Crates(b, 22.6, 17.4, true); Stand(b, -9.6, 17.6, "n", "fruit", SAFFRON, false); b.Prop("potted_plant_02", 24.4, 0, 14.8, 0).Prop("trash_can_rust", -17.4, 0, 18, 0).Prop("trashbag", -16.6, 0, 18.1, 30);
            Barrow(b, -9.4, -14.6, true, 0x9a8a5a); Kiosk(b, -1.4, -15.6, "e", TEAL); Crates(b, 22, -17.4, true); Crates(b, -21.6, -17.2, true); Stand(b, 7, -17.4, "s", "clay", TEAL, false); b.Prop("potted_plant_02", -24.4, 0, -14.2, 0).Prop("trashbag", 13.4, 0, -14.1, 80).Prop("trash_can_rust", 14.2, 0, -14.1, 180);
            // Beco oeste: casas que avançam sobre ele e escondem o fim.
            foreach (var (x0, x1, z, m, t) in new[] { (-30.0, -27.5, 8.0, OCHRE, "e"), (-30, -27.5, -11.5, WHITE, "e") }) { b.Block(x0, 0, z - 2, x1, 3.2, z + 2, m); b.Deco(V((x0 + x1) / 2, 3.26, z), V(x1 - x0 + 0.2, 0.12, 4.2), "stone"); Shutters(b, x1 + 0.01, 1.7, z, t, BLUE, false); }
            Crates(b, -26, -16.4, true, 0, false); Crates(b, -29, 1.4, true, 0, false); Crates(b, -26, 17, true, 0, false); Barrow(b, -28.8, 22.4, false, 0x8a7a5a); Barrow(b, -28.6, -22.6, false, 0xb0905a); Jar(b, -25.6, 11.6, 1.2); Jar(b, -29.5, -8.4, 1.1, 0, INDIGO); b.Prop("bench", -29.5, 0, -5, 90).Prop("trash_can_rust", -29.4, 0, 13.4, 90).Prop("potted_plant_02", -25.6, 0, -8, 0);
            // Beco leste: a escada do terraço, um puxado e carga.
            b.Block(26.7, 0, -14, 30, 3.2, -10.5, ROSE); b.Deco(V(28.35, 3.26, -12.25), V(3.5, 0.12, 3.7), "stone"); Shutters(b, 26.69, 1.7, -12.25, "w", GREEN, false); b.Block(27.6, 0, 16, 30, 3.2, 19.4, STONE); b.Deco(V(28.8, 3.26, 17.7), V(2.6, 0.12, 3.6), "stone");
            Crates(b, 29, 6, true, 0, false); Crates(b, 26.1, -18, true, 0, false); Crates(b, 26, 22.6, true, 0, false); Barrow(b, 28.8, -4, false, 0xc49a5a); Barrow(b, 28.8, -24, false, 0x9a8a5a); b.Prop("propane_tank", 29.5, 0, 12.4, 0).Prop("propane_tank", 29.5, 0, 12.9, 60).Prop("potted_plant_02", 25.7, 0, -8.6, 0).Prop("barrel_wood", 29.4, 0, 1, 0).Prop("barrel_wood", 29.4, 0, 0.1, 40); Jar(b, 25.7, 1.6, 1.2);
            // Faixas de saída das bases.
            Crates(b, -14, 27.2, false); Crates(b, 15.6, 31.6, true); Crates(b, -14.4, -27.2, true); Crates(b, 24.4, -30, true, 0, false); Crates(b, 25, 31.6, false); Crates(b, -26.6, -25.4, true);
        }

        /// <summary>Panos, varais, lâmpadas e fios: a sombra listrada dos becos.</summary>
        private static void Overhead(LevelBuilder b)
        {
            int i = 0; foreach (double z in new[] { -9.8, -7.2, -4.4, -1.2, 1.6, 4.4, 7.4 }) Sail(b, -11.8, -8.2, z - 1.1, z + 1.1, 4.2 + i % 3 * 0.35, Cloths[i++ % 6]); i = 3; foreach (double z in new[] { -10.4, -7, -3.2, 2.4, 5.4, 9.4 }) Sail(b, 8.2, 11.8, z - 1.1, z + 1.1, 4.1 + i % 3 * 0.4, Cloths[i++ % 6]);
            foreach (double z in new[] { 1.0, 13.0, -18.4 }) Laundry(b, -29.9, -25.2, z, 5.2); foreach (double z in new[] { -7.0, -19, 21.4 }) Laundry(b, 25.2, 29.9, z, 5);
            Bulbs(b, -8, 14.2, -6.4, 18.4, 4.4); Bulbs(b, 8, 14.2, 9, 18.4, 4.4); Bulbs(b, -7.6, -13, -6.6, -18.4, 4.4); Bulbs(b, 5, -13, 9, -18.4, 4.2); Bulbs(b, -24.8, -8.6, -12.2, 3.2, 4.3, 0.7); Bulbs(b, -24.8, 3.2, -12.2, -8.6, 4.4, 0.7); Bulbs(b, 12.2, 3.2, 24.8, -3, 4.2, 0.6);
            foreach (var (x, z) in new[] { (-29.4, 5.0), (29.4, 8.6), (-29.4, -15.2), (29.4, -8.6) }) Lamp(b, x, z);
            for (double z = -26; z < 28; z += 9) { b.Deco(V(-27.6, 7.4, z), V(4.8, 0.03, 0.03), "metalFlat", Tint(0x202224)); b.Deco(V(27.6, 6.6, z + 3), V(4.8, 0.03, 0.03), "metalFlat", Tint(0x202224)); }
        }

        private static void Items(LevelBuilder b)
        {
            foreach (var (x, y, z, face, kind) in new[] { (-20.0, 0.0, 13.85, "n", "fire_extinguisher"), (-9.5, 0.0, 23.85, "n", "extinguisher_old"), (15.85, 0.0, 19.5, "w", "extinguisher_co2"), (-5.0, 3.6, 13.3, "n", "fire_extinguisher"), (-11.0, 0.0, -23.85, "s", "extinguisher_old") }) Clutter.Extinguisher(b, x, y, z, face, kind);
            foreach (var (x, y, z) in new[] { (-20.0, 0.0, 10.4), (0, 0, -11), (21.4, U, 11.8), (-27.6, 0, -19), (27.6, 0, 24), (12.6, 0, -28) }) b.Pickup(PickupKind.Ammo, x, y, z);
            foreach (var (x, y, z) in new[] { (12.4, 0.0, 22.6), (-15.2, 0, -10.2), (22, 0, 8.4), (-20, U, 7), (27.6, 0, -15.6) }) b.Pickup(PickupKind.Health, x, y, z);
            foreach (var (x, y, z) in new[] { (-6.2, U, 1.6), (17.4, U, 12.4), (0.2, 0, 3.4) }) b.Pickup(PickupKind.Armor, x, y, z);
        }
    }
}
