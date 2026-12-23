using System;
using System.Collections.Generic;
using System.Linq;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Noise;
using static Deadlock.Core.Kit;
using static Deadlock.Core.Details;
using static Deadlock.Core.Clutter;
using static Deadlock.Core.Zones;

namespace Deadlock.Core
{
    public static class ClassicCity
    {
        /// <summary>Fase 3: avenida sob céu nublado, cruzamento bloqueado, prédio com telhado de comunicação.</summary>
        public static LevelDef City()
        {
            Reseed(37d);
            var b = new LevelBuilder();
            // Ruas: avenida ao longo de Z (x -6..6) e travessa em X (z -6..4).
            b.Floor(-60d, -62d, 60d, 62d, "asphalt");
            void walk(double x0, double z0, double x1, double z1)
            {
                b.Block(x0, 0d, z0, x1, 0.14, z1, "pavers");
            }
            walk(-10d, 4d, -6d, 50d);
            walk(6d, 4d, 10d, 50d);
            walk(-10d, -50d, -6d, -6d);
            walk(6d, -50d, 10d, -6d);
            walk(-40d, 4d, -10d, 7d);
            walk(10d, 4d, 40d, 7d);
            walk(-40d, -9d, -10d, -6d);
            walk(10d, -9d, 40d, -6d);
            for (double z = -46d; z < 48d; z += 5d) if (Math.Abs(z + 1d) > 8d) b.Deco(V(0d, 0.012, z), V(0.16, 0.02, 2.2), "flat", new SolidOpts { Tint = 0xd9d4c4 });
            foreach (var z in new[] { 6.2, -8.2 }) for (double x = -5d; x <= 5d; x += 1.25) b.Deco(V(x, 0.012, z), V(0.6, 0.02, 2.4), "flat", new SolidOpts { Tint = 0xcfcabb });
            // Quarteirões.
            Building(b, -24d, 34d, -10d, 50d, 4d, new FacadeStyle { Mat = "plasterOchre", Trim = 0xe6dcc6, Shops = true }, "nse");
            Building(b, -22d, 20d, -10d, 31d, 3d, new FacadeStyle { Mat = "brick", Trim = 0xd8d2c4, Shops = false }, "nse");
            Building(b, -20d, 7d, -10d, 17d, 4d, new FacadeStyle { Mat = "plasterBlue", Trim = 0xe3e6e4, Shops = true }, "nsew");
            Building(b, 10d, 36d, 24d, 50d, 3d, new FacadeStyle { Mat = "plaster", Trim = 0xbfb8aa, Shops = true }, "nsw");
            Building(b, 10d, 22d, 22d, 33d, 5d, new FacadeStyle { Mat = "cladding", Trim = 0x8d8a84, Shops = true }, "nsw");
            Building(b, -24d, -24d, -10d, -9d, 3d, new FacadeStyle { Mat = "plasterRose", Trim = 0xe2d6c6, Shops = true }, "nse");
            Building(b, -26d, -50d, -10d, -28d, 5d, new FacadeStyle { Mat = "concrete", Trim = 0x9da2a0, Shops = true }, "nse");
            Building(b, 10d, -50d, 26d, -34d, 4d, new FacadeStyle { Mat = "brickPale", Trim = 0xd9d2c0, Shops = true }, "nsw");
            Building(b, -40d, 7d, -28d, 30d, 4d, new FacadeStyle { Mat = "concrete", Trim = 0x9da2a0, Shops = false }, "nse");
            Building(b, -40d, -30d, -30d, -9d, 4d, new FacadeStyle { Mat = "brickPale", Trim = 0xd9d2c0, Shops = false }, "nse");
            Building(b, 32d, -30d, 44d, -9d, 5d, new FacadeStyle { Mat = "plasterOchre", Trim = 0xe6dcc6, Shops = false }, "nsw");
            Building(b, 30d, 7d, 44d, 30d, 4d, new FacadeStyle { Mat = "brick", Trim = 0xd8d2c4, Shops = false }, "nsw");
            // Fechamentos.
            Building(b, -14d, -62d, 14d, -56d, 4d, new FacadeStyle { Mat = "plasterBlue", Trim = 0xe3e6e4, Shops = true }, "s");
            Building(b, -52d, -10d, -42d, 8d, 5d, new FacadeStyle { Mat = "plaster", Trim = 0xbfb8aa, Shops = true }, "e");
            Building(b, 46d, -10d, 56d, 8d, 4d, new FacadeStyle { Mat = "plasterRose", Trim = 0xe2d6c6, Shops = true }, "w");
            b.Wall(-42d, 30d, -24d, 30d, 0d, 3d, "brickPainted");
            b.Wall(-41d, -30d, -26d, -30d, 0d, 3d, "brickPainted");
            b.Wall(26d, -40d, 44d, -40d, 0d, 3d, "brickPainted");
            b.Wall(22d, 30d, 32d, 30d, 0d, 3d, "brickPainted", new SolidOpts { Gaps = new[] { new Gap { A = 2d, B = 5.4, Y1 = 2.7 } } });
            b.Wall(-26d, -56d, -14d, -56d, 0d, 3d, "concrete");
            b.Wall(14d, -56d, 28d, -56d, 0d, 3d, "concrete");
            b.Wall(-26d, -56d, -26d, -50d, 0d, 3d, "concrete");
            b.Wall(28d, -56d, 28d, -40d, 0d, 3d, "concrete");
            b.Wall(-24d, 50d, -12d, 50.2, 0d, 3d, "concrete");
            b.Wall(12d, 50d, 24d, 50.2, 0d, 3d, "concrete");
            b.Wall(-42d, 8d, -42d, 30d, 0d, 3d, "concrete");
            b.Wall(44d, -40d, 44d, -10d, 0d, 3d, "concrete");
            b.Wall(-41d, -30d, -41d, -10d, 0d, 3d, "concrete");
            b.Wall(-42d, -9.9, -40d, -9.9, 0d, 3d, "concrete");
            b.Wall(44d, -9.9, 46d, -9.9, 0d, 3d, "concrete");
            b.Wall(44d, 7.9, 46d, 7.9, 0d, 3d, "concrete");
            b.Wall(-44d, 30d, -42d, 30d, 0d, 3d, "brickPainted");
            b.Wall(-44d, 30d, -44d, 40d, 0d, 3d, "brickPainted");
            b.Wall(44d, 30d, 44d, 40d, 0d, 3d, "brickPainted");
            b.Wall(-24.3, 40d, -24.3, 50d, 0d, 4.4, "concreteDark", new SolidOpts { T = 0.9 });
            b.Wall(24.3, 40d, 24.3, 50d, 0d, 4.4, "concreteDark", new SolidOpts { T = 0.9 });
            b.Floor(10d, 33d, 24d, 36d, "concreteWorn", 0.02, 0.02);
            // Quintais dos fundos: garagens, entulho e varal.
            foreach (var s in new[] { -1d, 1d })
            {
                double x(double o) => s * o;
                b.Floor(s < 0d ? -44d : 24d, 30d, s < 0d ? -24d : 44d, 40d, "concreteWorn", 0.02, 0.02);
                b.Block(x(37.4), 0d, 36.4, x(43.8), 2.7, 39.9, "plaster", new SolidOpts { Tint = 0xd8cbb4 });
                b.Block(x(37.2), 2.7, 36.2, x(43.9), 2.86, 40d, "corrugated");
                foreach (var o in new[] { 39d, 42.2 }) b.Deco(V(x(o), 1.15, 36.38), V(2.6, 2.2, 0.06), "shutter");
                b.Crate(x(33.4), 0.02, 38.6, 1.2, 0.2).Crate(x(32d), 0.02, 38.8, 1.1, -0.1).Crate(x(33.2), 1.22, 38.7, 0.9, 0.5);
                b.Prop("industrial_pastic_container", x(30d), 0.02, 39.2, 0d, 1.7).Prop("trashbag", x(28.4), 0.02, 39d, 20d).Prop("old_tyre", x(35.6), 0.02, 37.4, 0d);
                b.Box(V(x(29d), 0.55, 33.4), V(3.2, 1.1, 0.5), "brickPainted");
                foreach (var o in new[] { 31d, 40d }) b.Cyl(V(x(o), 1.2, 32.4), 0.1, 2.4, "metalFlat", new SolidOpts { Tint = 0x7a7f80 });
                b.Deco(V(x(35.5), 2.3, 32.4), V(9d, 0.02, 0.02), "flat", new SolidOpts { Tint = 0x202224, Unlit = true, CastShadow = false });
                foreach (var (o, w, c) in new[] { (33d, 0.9, 0xb8c4cc), (34.6, 0.7, 0x9c3a24), (36.2, 1.1, 0xd8cfb8), (38d, 0.7, 0x2f5f63) }) b.Deco(V(x(o), 1.86, 32.4), V(w, 0.84, 0.03), "flat", new SolidOpts { Tint = c, Unlit = true });
            }
            // Edifício Relógio: entrável, dois andares e terraço (x 10..24, z -26..-9 fica recuado).
            double wx0 = 10d;
            double wx1 = 26d;
            double wz0 = -30d;
            double wz1 = -9d;
            b.Floor(wx0, wz0, wx1, wz1, "tilesFloor", 0.14, 0.14);
            var gapsW = new[] { new Gap { A = 3d, B = 6d, Y0 = 0.9, Y1 = 2.6 }, new Gap { A = 8d, B = 10d, Y1 = 2.6 }, new Gap { A = 12d, B = 15d, Y0 = 0.9, Y1 = 2.6 }, new Gap { A = 17d, B = 20d, Y0 = 0.9, Y1 = 2.6 } };
            b.Wall(wx0, wz0, wx0, wz1, 0.14, 3.6, "brickPale", new SolidOpts { Gaps = gapsW });
            b.Wall(wx0, wz1, wx1, wz1, 0.14, 3.6, "brickPale", new SolidOpts { Gaps = new[] { new Gap { A = 2d, B = 5d, Y0 = 0.9, Y1 = 2.6 }, new Gap { A = 7d, B = 9d, Y1 = 2.6 }, new Gap { A = 11d, B = 14d, Y0 = 0.9, Y1 = 2.6 } } });
            b.Wall(wx1, wz0, wx1, wz1, 0.14, 3.6, "brickPale", new SolidOpts { Gaps = new[] { new Gap { A = 9d, B = 11d, Y1 = 2.6 } } });
            b.Wall(wx0, wz0, wx1, wz0, 0.14, 3.6, "brickPale", new SolidOpts { Gaps = new[] { new Gap { A = 11d, B = 13d, Y1 = 2.6 } } });
            // Laje do 2º andar com vão da escada (x 21..25.8, z -20.5..-12).
            b.Block(wx0, 3.6, wz0, 21d, 3.85, wz1, "concreteWorn");
            b.Block(21d, 3.6, wz0, wx1, 3.85, -20.15, "concreteWorn");
            b.Block(21d, 3.6, -12.4, wx1, 3.85, wz1, "concreteWorn");
            var up = new[] { 2d, 6.5, 11d, 15.5 }.Select((a) => (new Gap { A = a, B = a + 2.6, Y0 = 0.9, Y1 = 2.5 })).ToArray();
            b.Wall(wx0, wz0, wx0, wz1, 3.85, 3.4, "brickPale", new SolidOpts { Gaps = up });
            b.Wall(wx0, wz1, wx1, wz1, 3.85, 3.4, "brickPale", new SolidOpts { Gaps = new[] { new Gap { A = 2d, B = 5d, Y0 = 0.9, Y1 = 2.5 }, new Gap { A = 8d, B = 11d, Y0 = 0.9, Y1 = 2.5 } } });
            b.Wall(wx1, wz0, wx1, wz1, 3.85, 3.4, "brickPale");
            b.Wall(wx0, wz0, wx1, wz0, 3.85, 3.4, "brickPale");
            b.Block(wx0 - 0.3, 7.25, wz0 - 0.3, wx1 + 0.3, 7.55, wz1 + 0.3, "concrete");
            b.Deco(V(18d, 7.9, -9.1), V(16.5, 0.7, 0.2), "concrete");
            b.Deco(V(9.9, 7.9, -19.5), V(0.2, 0.7, 21d), "concrete");
            b.Stairs(23.4, -12.6, "-z", 2d, 0.14, 3.85, 7.6, "concrete", new StairOpts { Rail = true });
            b.Rail(21d, -20.2, 21d, -12.4, 3.85);
            b.Rail(24.6, -12.4, 25.8, -12.4, 3.85);
            b.Rail(21d, -12.4, 22.2, -12.4, 3.85);
            b.Wall(10.2, -20d, 18.5, -20d, 0.14, 3.46, "plasterClean", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 4d, B = 5.6, Y1 = 2.3 } } });
            b.Wall(16.5, -29.8, 16.5, -21d, 3.85, 3.4, "plasterClean", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 5.5, B = 7d, Y1 = 2.3 } } });
            b.Box(V(14.5, 0.7, -13d), V(4d, 1.1, 0.7), "crateWood", new SolidOpts { Tint = 0x8f6a48 });
            b.Box(V(12.6, 0.7, -15.2), V(0.7, 1.1, 3.6), "crateWood", new SolidOpts { Tint = 0x8f6a48 });
            b.Prop("steel_frame_shelves_03", 20d, 0.14, -29.3, 0d).Prop("metal_office_desk", 13d, 0.14, -26d, 0d).Prop("drawer_cabinet", 11d, 0.14, -29.4, 0d).Prop("metal_office_desk", 19d, 3.85, -27d, 0d).Prop("classic_laptop", 19.2, 4.64, -27d, 0d);
            b.Prop("steel_frame_shelves_01", 24.8, 3.85, -29.4, 0d).Prop("worn_metal_rack", 12d, 3.85, -29.3, 0d).Crate(12d, 3.85, -12d, 1.1, 0.2).Crate(19d, 3.85, -16d, 1.1, 0.1).Crate(13.8, 3.85, -21d, 1d, 0.3);
            b.Tube(15d, 3.58, -14.5, true, 0xfff0d8, 30d);
            b.Tube(14d, 3.58, -25d, true, 0xfff0d8, 26d);
            b.Tube(15d, 7.24, -15d, true, 0xfff0d8, 30d);
            b.Tube(21d, 7.24, -25.5, true, 0xfff0d8, 26d);
            b.Tube(12.8, 7.24, -26d, true, 0xfff0d8, 20d);
            // Antena no telhado.
            b.Deco(V(14d, 10.4, -24d), V(0.14, 5.6, 0.14), "metalFlat", new SolidOpts { Tint = 0xb8b8b8 });
            foreach (var y in new[] { 9.4, 10.6, 11.8 }) b.Deco(V(14d, y, -24d), V(1.6, 0.05, 0.05), "metalFlat", new SolidOpts { Tint = 0xb8b8b8, Unlit = true });
            // Bloqueio no cruzamento e carros.
            foreach (var (x, z, r) in new[] { (-3.6, 9.5, 4d), (-1.9, 9.6, -3d), (3.2, 10.2, 8d), (-4.6, -11.5, 0d), (4.4, -12d, 10d), (2.7, -11.8, -4d) }) b.Prop("concrete_road_barrier_02", x, 0d, z, r);
            Sandbags(b, 0.6, 3.4, 3.7, true);
            Sandbags(b, -7.2, -3d, 3.1, false);
            Sandbags(b, 12.5, 1.6, 3.1, false);
            foreach (var (x, z, r) in new[] { (4.6, 40d, 178d), (-4.4, 31d, 4d), (4.4, 21.5, 183d), (-3.8, 14d, 24d), (1.6, -4d, 72d), (-16d, -2.6, 88d), (17d, -3d, 95d), (-4.4, -20d, 2d), (4.3, -30d, 181d), (-3.4, -39d, -30d), (-26d, 0.6, 92d), (27d, 1.2, 86d) }) b.Prop("covered_car", x, 0d, z, r, 1.03);
            // Ônibus atravessado como cobertura central.
            b.Box(V(-0.8, 1.75, -25.4), V(9.5, 2.7, 2.5), "paintedSteel", new SolidOpts { Ry = 0.32, Tint = 0x9a6a2a });
            b.Deco(V(-0.8, 2.25, -25.4), V(9.0, 0.95, 2.54), "windowDark", new SolidOpts { Ry = 0.32, Unlit = true });
            b.Deco(V(-0.8, 0.45, -25.4), V(8d, 0.8, 2.3), "rubber", new SolidOpts { Ry = 0.32 });
            // Mobiliário urbano.
            foreach (var z in new[] { 44d, 28d, 12d, -14d, -28d, -44d }) foreach (var s in new[] { -1d, 1d }) b.Prop("street_lamp_01", s * 6.7, 0.14, z + s * 2d, s > 0d ? 90d : -90d, 1.25);
            foreach (var (x, z) in new[] { (-8.4, 40d), (8.2, 30d), (-8.4, 24d), (-8.2, -16d), (-8.4, -36d), (8.6, -46d) }) BareTree(b, x, z, Rnd(5.5, 7.5), 0.14);
            b.Prop("hydrant", 6.9, 0.14, 16d, 90d).Prop("hydrant", -6.9, 0.14, -34d, -90d).Prop("trash_can", -9.3, 0.14, 21.4, 90d).Prop("trashbag", -9.3, 0.14, 22.3, 0d).Prop("trashbag", -9d, 0.14, 32.6, 50d).Prop("trash_can_rust", 9.4, 0.14, 37d, -90d);
            b.Prop("industrial_pastic_container", -9.4, 0.14, 32d, 90d, 1.7).Prop("industrial_pastic_container", 9.3, 0.14, 38.4, -90d, 1.7).Prop("utility_box_02", -9.6, 0.14, 5.4, 90d).Prop("utility_box_01", 9.5, 0.14, 12d, -90d);
            // Beco oeste (rota alternativa): x -28..-20, z -9..30.
            b.Floor(-28d, 7d, -10d, 34d, "concreteWorn", 0.03, 0.03);
            b.Prop("trash_can", -17.6, 0.03, 19.5, 0d).Prop("industrial_pastic_container", -27.3, 0.03, 12d, 90d, 1.8).Prop("industrial_pastic_container", -27.3, 0.03, 13.4, 90d, 1.8).Crate(-22d, 0.03, 32.6, 1.2, 0.3).Crate(-24.5, 0.03, 17.6, 1.2, 0.1).Crate(-24.3, 1.23, 17.6, 0.9, 0.4);
            b.Prop("modular_fire_escape", -27.2, 1.4, 22d, 90d, 0.95);
            b.Prop("barrel_01", -26.8, 0.03, 26d, 0d).Prop("old_tyre", -25.5, 0.03, 28.8, 0d).Prop("trashbag", -16.6, 0.03, 19.5, 30d);
            // Pátio leste atrás do prédio.
            b.Floor(26d, -34d, 32d, -9d, "concreteWorn", 0.03, 0.03);
            b.Crate(29.5, 0.03, -14d, 1.3, 0.2).Crate(28.4, 0.03, -23d, 1.2, 0.1).Prop("ammo_crate", 27.4, 0.03, -28d, 30d).Prop("wooden_military_crate", 30.6, 0.03, -29d, 80d);
            b.Prop("portable_generator", 27d, 0.03, -18.4, 80d);
            // Postes e fiação.
            foreach (var z in new[] { 46d, 22d, -11d, -32d }) { b.Cyl(V(-9.2, 4d, z + 0.6), 0.22, 8d, "wood", new SolidOpts { Tint = 0x9a8a78 }); b.Deco(V(-9.2, 7.4, z + 0.6), V(2d, 0.12, 0.12), "wood"); }
            foreach (var (z0, z1) in new[] { (46.6, 22.6), (22.6, -10.4), (-10.4, -31.4) }) foreach (var o in new[] { -0.9, 0.9 }) b.Deco(V(-9.2 + o, 7.45, (z0 + z1) / 2d), V(0.025, 0.025, Math.Abs(z0 - z1)), "flat", new SolidOpts { Tint = 0x151515, Unlit = true, CastShadow = false });
            // Largo norte, ponto de extração.
            b.Floor(-26d, -56d, 28d, -50d, "pavers", 0.05, 0.05);
            b.Box(V(0d, 0.35, -53.4), V(3d, 0.7, 1.6), "concrete");
            b.Prop("concrete_road_barrier_02", -8d, 0.05, -51.4, 20d).Prop("concrete_road_barrier_02", 9d, 0.05, -52d, -15d);
            b.Light(V(15d, 3.2, -14.5), 0xffe8c8, 40d, new LightOpts { Spot = true, Angle = 70d, Range = 9d, Realtime = true });
            b.Enemy(EnemyKind.Scout, "start", -2d, 0d, 26d, 180d, new[] { (-2d, 28d), (1.5, 17d) }).Enemy(EnemyKind.Scout, "start", 8d, 0.14, 14d, 180d, new[] { (8d, 20d), (8d, 8d) }).Enemy(EnemyKind.Heavy, "start", 0d, 0d, 0.5, 180d, new[] { (-5d, 0.5), (6d, 0d) });
            b.Enemy(EnemyKind.Scout, "start", -14d, 0d, 0d, 180d, new[] { (-22d, 1d), (-10d, 1d) }).Enemy(EnemyKind.Scout, "start", 20d, 0d, 0d, 180d, new[] { (13d, -1d), (24d, -1d) }).Enemy(EnemyKind.Marksman, "start", 11.3, 3.85, -11d, 160d).Enemy(EnemyKind.Scout, "start", 16d, 0.14, -17d, 90d, new[] { (12d, -18d), (19d, -14d) });
            b.Enemy(EnemyKind.Scout, "start", -24.5, 0.03, 13.8, 180d, new[] { (-24d, 9d), (-24d, 22d) }).Enemy(EnemyKind.Scout, "start", 0d, 0d, -17d, 180d, new[] { (-6d, -15d), (7d, -16d) });
            b.Enemy(EnemyKind.Scout, "w2", -2d, 0d, -45d, 180d, null, true).Enemy(EnemyKind.Scout, "w2", 3d, 0d, -46d, 180d, null, true).Enemy(EnemyKind.Heavy, "w2", 0d, 0d, -48d, 180d, null, true).Enemy(EnemyKind.Scout, "w2", 29d, 0.03, -31d, 180d, null, true).Enemy(EnemyKind.Scout, "w2", -38d, 0d, -1d, -90d, null, true);
            b.Enemy(EnemyKind.Scout, "w3", 40d, 0d, -1d, 90d, null, true).Enemy(EnemyKind.Scout, "w3", 40d, 0d, 1.5, 90d, null, true).Enemy(EnemyKind.Heavy, "w3", 2d, 0d, 12.6, 0d, null, true).Enemy(EnemyKind.Marksman, "w3", -2d, 0d, -47d, 180d, null, true);
            b.Pickup(PickupKind.Ammo, 24d, 0.14, -27.5).Pickup(PickupKind.Armor, 13.5, 3.85, -27.5).Pickup(PickupKind.Health, -23d, 0.03, 25d).Pickup(PickupKind.Ammo, -22d, 0d, -4.6).Pickup(PickupKind.Health, 23.6, 3.85, -28d).Pickup(PickupKind.Ammo, 7.9, 0.14, -41d);
            ClockSquare(b);
            BuildingLot(b);
            return b.Build(new LevelDef { Index = 2,
                Id = "city",
                Name = "Avenida do Relógio",
                Place = "Centro de Vila Aurora · 11h05",
                Briefing = "O bairro foi evacuado e a Hélix controla da praça ao cruzamento. Atravesse a praça, suba a avenida, tome o edifício de tijolos claros, acione o rádio no segundo andar e segure a posição até a extração confirmar.",
                BoundsMin = V(-53d, -2d, -57d), BoundsMax = V(57d, 20d, 108d),
                Env = new LevelEnv { Hdri = "kloofendal_48d_partly_cloudy_puresky",
                Sky = "kloofendal_48d_partly_cloudy_puresky",
                SkyRotation = 0f,
                SkyIntensity = 1f,
                EnvIntensity = 1f,
                HasSun = true, SunDir = V(-0.45, -0.72, -0.38), SunColor = 0xffefd8, SunIntensity = (float)5d,
                FogColor = 0xb4c1ca, FogNear = (float)40d, FogFar = (float)260d,
                Background = 0xb4c1ca,
                Exposure = 1.05f,
                Fill = 0.2f,
                Particles = "ash",
                Reverb = 1.1f,
                Ambience = "city" },
                Objectives = new List<ObjectiveDef> { new ObjectiveDef { Type = ObjectiveType.Eliminate, Label = "Tome a praça do relógio", Groups = new List<string> { "praca" }, Spawn = new List<string> { "praca" }, Reward = 200 },
                    new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Acione o rádio no segundo andar", Terminals = new List<string> { "radio" }, Reward = 250 },
                    new ObjectiveDef { Type = ObjectiveType.Defend, Label = "Segure o edifício", Seconds = 50f, Zone = new Zone { P = V(18d, 3.85, -19d), R = 16f }, Waves = new List<WaveDef> { new WaveDef { At = 1f, Group = "w2" }, new WaveDef { At = 24f, Group = "w3" } }, Reward = 350 },
                    new ObjectiveDef { Type = ObjectiveType.Reach, Label = "Vá para a extração no largo norte", Zone = new Zone { P = V(0d, 0.05, -51.6), R = 2.8f }, Reward = 100 } },
                Terminals = new List<TerminalDef> { new TerminalDef { Id = "radio", Label = "Rádio", P = V(21.5, 3.85, -29.2), Yaw = (float)(Math.PI), HoldSeconds = 3f } },
                Gates = new List<GateDef> {  },
                StartP = V(1.5, 0.1, 103.6), StartYaw = (float)(0d),
                Exit = new Zone { P = V(0d, 0.05, -51.6), R = 2.8f },
                Reward = 700,
                Difficulty = new Difficulty { Reaction = 1f, Accuracy = 1f, Health = 1f } });
        }
    }
}
