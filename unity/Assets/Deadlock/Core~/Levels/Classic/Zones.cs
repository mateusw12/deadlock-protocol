using System;
using System.Collections.Generic;
using System.Linq;
using static Deadlock.Core.Dsl;
using static Deadlock.Core.Noise;
using static Deadlock.Core.Kit;
using static Deadlock.Core.Details;
using static Deadlock.Core.Clutter;

namespace Deadlock.Core
{
    public static class Zones
    {
        /// <summary>Áreas que ampliam cada fase. São chamadas depois do miolo para não mudar o sorteio dele.</summary>
        // Galpão 12: pátio de carretas ao sul (x -34..34, z 30..78).
        public static void TruckYard(LevelBuilder b)
        {
            b.Floor(-34d, 30.2, 34d, 78d, "asphalt");
            Fence(b, -34d, 30d, -34d, 78d);
            Fence(b, 34d, 30d, 34d, 78d);
            Fence(b, -34d, 78d, -4d, 78d);
            Fence(b, 4d, 78d, 34d, 78d);
            Fence(b, -34d, 30d, -22d, 30d);
            Fence(b, 22d, 30d, 34d, 30d);
            b.Block(-4d, 0d, 77.9, 4d, 3.4, 78.1, "shutter");
            b.Deco(V(0d, 3.55, 78d), V(8.6, 0.35, 0.5), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
            foreach (var x in new[] { -16d, -6d, 4.6, 16d }) b.Deco(V(x, 0.008, 39.5), V(0.14, 0.014, 9d), "flat", new SolidOpts { Tint = 0xd9c98a });
            // Marquise da doca.
            b.Block(-12d, 4.1, 30.2, 18d, 4.35, 35.2, "corrugated");
            foreach (var x in new[] { -11.6, -4d, 9.6, 17.6 }) b.Box(V(x, 2.05, 34.9), V(0.24, 4.1, 0.24), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
            // Carretas: duas de ré na doca, outras espalhadas formando corredores.
            Truck(b, 13.4, 43d, true, false);
            Truck(b, -9d, 44.5, true, false);
            Truck(b, 2d, 60.5, false);
            Truck(b, -20.5, 57d, true);
            Truck(b, 23d, 62d, true, false, 8.4);
            b.Container(-29.8, 0d, 38d, 0x4c6b4a, new ContainerOpts { AlongZ = true });
            b.Container(-29.8, 2.6, 38d, 0x9c4a2f, new ContainerOpts { AlongZ = true });
            b.Container(-29.8, 0d, 45d, 0x35586b, new ContainerOpts { AlongZ = true, Open = true });
            b.Container(-24.8, 0d, 36d, 0xb08032, new ContainerOpts());
            b.Container(29.6, 0d, 40d, 0x9c4a2f, new ContainerOpts { AlongZ = true });
            b.Container(29.6, 0d, 46.8, 0x7d7f55, new ContainerOpts { AlongZ = true });
            b.Container(29.6, 2.6, 43d, 0x35586b, new ContainerOpts { AlongZ = true });
            // Guarita.
            Guardhouse(b, 8d, 69d, 13d, 74d);
            b.Prop("metal_office_desk", 11.6, 0.13, 71.6, -90d).Prop("television_02", 11.6, 0.92, 71.2, -90d).Prop("drawer_cabinet", 9.2, 0.13, 73.6, 180d);
            b.Tube(10.5, 2.82, 71.5, true, 0xffe3bd, 20d);
            // Cobertura.
            foreach (var (x, z, r) in new[] { (-3d, 52d, 4d), (-1.2, 52.2, -3d), (6.4, 48d, 90d), (-14d, 66d, 12d), (18d, 53.6, 0d), (19.8, 53.4, 6d), (-3.4, 70.5, 2d), (3.6, 70.3, -4d) }) b.Prop("concrete_road_barrier_02", x, 0d, z, r);
            Sandbags(b, -15d, 40.6, 3.1, true);
            Sandbags(b, 5d, 40d, 3.1, true);
            Forklift(b, 1d, 45.6, true);
            Pallet(b, -4.4, 0d, 38d);
            b.Crate(-4.4, 0.14, 38d, 1.1, 0.1).Crate(19.6, 0d, 37d, 1.3, 0.1).Crate(20.9, 0d, 37.3, 1.2, -0.2).Crate(20.2, 1.3, 37.1, 1d, 0.4).Crate(-15.6, 0d, 51d, 1.3, 0.3).Crate(8d, 0d, 55.4, 1.2, 0.1);
            b.Prop("covered_car", 28.8, 0d, 70d, 8d).Prop("covered_car", 25.4, 0d, 70.4, -3d).Prop("covered_car", -28d, 0d, 70d, 95d);
            b.Prop("barrel_01", -25d, 0d, 49d, 0d).Prop("barrel_03", -25.6, 0d, 49.7, 40d).Prop("barrel_01", 22d, 0d, 48.4, 0d).Prop("old_tyre", 16.4, 0d, 56.8, 0d).Prop("old_tyre", 16.4, 0.17, 56.8, 40d).Prop("trash_can_rust", -21d, 0d, 31.2, 0d).Prop("trashbag", -20d, 0d, 31.3, 30d).Prop("utility_box_02", 24.4, 0d, 31d, 0d).Prop("portable_generator", 20.6, 0d, 44d, 30d);
            Mast(b, -17d, 47d, 8.5);
            Mast(b, 9.4, 64.4, 8.5);
            Mast(b, 25.6, 52d, 8.5);
            b.Enemy(EnemyKind.Scout, "yard", -13d, 0d, 48d, 180d, new[] { (-13d, 41.6), (-12.6, 62d) }).Enemy(EnemyKind.Scout, "yard", 8.6, 0d, 44d, 180d, new[] { (8.6, 38d), (8.8, 54d) }).Enemy(EnemyKind.Scout, "yard", -1d, 0d, 36.6, 180d, new[] { (-10d, 37d), (8d, 37d) });
            b.Enemy(EnemyKind.Scout, "yard", 19d, 0d, 58d, 180d, new[] { (19d, 50d), (18.6, 67d) }).Enemy(EnemyKind.Scout, "yard", -25d, 0d, 62d, 180d, new[] { (-25d, 53d), (-26d, 66d) });
            b.Pickup(PickupKind.Ammo, -29.8, 0.1, 45d).Pickup(PickupKind.Health, 10.4, 0.13, 70.4).Pickup(PickupKind.Ammo, 26.6, 0d, 33.4);
        }

        /// <summary>Galpão 12: setor de triagem a leste (x 22..58, z -30..14).</summary>
        public static void SortingHall(LevelBuilder b)
        {
            b.Floor(22d, -30d, 58d, 14d, "concreteFloor");
            foreach (var (x0, z0, x1, z1) in new[] { (22d, -30d, 58d, -30d), (22d, 14d, 58d, 14d), (58d, -30d, 58d, 14d) })
            {
                b.Wall(x0, z0, x1, z1, 0d, 2.8, "brick", new SolidOpts { T = 0.4 });
                b.Wall(x0, z0, x1, z1, 2.8, 4.6, "corrugated", new SolidOpts { T = 0.25, Gaps = z1 == 14d && z0 == 14d ? new[] { new Gap { A = 6d, B = 14d, Y0 = 1.4, Y1 = 3.4 }, new Gap { A = 20d, B = 28d, Y0 = 1.4, Y1 = 3.4 } } : null });
            }
            b.Block(22.3, 7.4, -30.3, 58.3, 7.6, 14.3, "corrugated", new SolidOpts { Collider = SolidCollider.None });
            for (double z = -26d; z <= 12d; z += 7.6) b.Deco(V(40d, 7.1, z), V(35.6, 0.4, 0.2), "paintedSteel", new SolidOpts { Tint = 0x4b5453 });
            foreach (var x in new[] { 31d, 40d, 49d }) foreach (var z in new[] { -20d, -7d, 6d }) HColumn(b, x, z, 7.3);
            // Esteiras com carga.
            void belt(double x, double z0, double z1)
            {
                Conveyor(b, x, z0, z1);
                for (double z = z0 + 1d; z < z1 - 0.6; z += Rnd(0.9, 2d)) b.Prop(Rnd() < 0.75 ? "cardboard_box_01" : "plastic_crate_02", x + Rnd(-0.15, 0.15), 0.9, z, Rnd(-25d, 25d), Rnd(1d, 1.35));
            }
            belt(35.5, -22d, -3d);
            belt(35.5, 1d, 11d);
            belt(44.6, -24d, -9d);
            belt(44.6, -4d, 10d);
            Rack(b, 53.4, -4d, 8d);
            Rack(b, 27.4, -26d, -9d);
            // Gaiolas de carga controlada.
            for (double i = 0d; i < 4d; i++) { b.Prop("chainlink", 50.4 + i * 1.9, 0d, -9d, 0d); b.Prop("chainlink", 49.4, 0d, -13d - i * 1.9, 90d); }
            b.Prop("wooden_military_crate", 52d, 0d, -10.4, 10d).Prop("wooden_military_crate", 52d, 0.47, -10.4, 4d).Prop("ammo_crate", 53.4, 0d, -10.6, 80d).Prop("industrial_storage_cart", 31.8, 0d, -14d, 80d).Prop("industrial_storage_cart", 40.6, 0d, 9.6, 10d).Prop("hand_truck", 47.6, 0d, 3d, 40d);
            // Escritório elevado com o terminal.
            b.Block(48d, 3.3, -30d, 57.9, 3.5, -16d, "grate");
            foreach (var (x, z) in new[] { (48.2, -16.2), (53d, -16.2), (57.6, -16.2), (48.2, -23d) }) b.Box(V(x, 1.65, z), V(0.22, 3.3, 0.22), "paintedSteel", new SolidOpts { Tint = 0x5a6360 });
            b.Stairs(46.9, -9.8, "-z", 1.6, 0d, 3.5, 6.2, "grate", new StairOpts { Rail = true });
            b.Block(46.1, 3.3, -18.4, 48d, 3.5, -16d, "grate");
            b.Rail(46.1, -18.4, 48d, -18.4, 3.5);
            b.Rail(46.1, -18.4, 46.1, -16d, 3.5);
            b.Rail(48d, -30d, 48d, -18.4, 3.5);
            b.Rail(48d, -16d, 57.8, -16d, 3.5);
            b.Wall(52d, -30d, 52d, -20d, 3.5, 2.7, "plasterBlue", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 6.6, B = 8.2, Y1 = 2.2 } } });
            b.Wall(52d, -20d, 58d, -20d, 3.5, 2.7, "plasterBlue", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 0.8, B = 5d, Y0 = 1d, Y1 = 2.2 } } });
            b.Block(51.9, 6.2, -30d, 57.9, 6.3, -19.9, "plasterClean", new SolidOpts { Collider = SolidCollider.None });
            b.Prop("metal_office_desk", 55.8, 3.5, -23d, -90d).Prop("classic_laptop", 55.8, 4.29, -23.3, -80d).Prop("steel_frame_shelves_01", 53d, 3.5, -29.5, 0d).Prop("drawer_cabinet", 54.6, 3.5, -29.5, 0d);
            b.Tube(55d, 6.18, -25d, false, 0xffe3bd, 30d);
            b.Crate(24.6, 0d, 11.6, 1.3, 0.1).Crate(26d, 0d, 11.8, 1.2, 0.3).Crate(41d, 0d, -14.6, 1.2, 0.2).Crate(31.6, 0d, 2.4, 1.3, 0.1).Crate(50d, 0d, -5d, 1.2, 0.3);
            b.Prop("concrete_road_barrier_02", 30d, 0d, -3.4, 90d).Prop("barrel_03", 56.6, 0d, 12.4, 0d).Prop("barrel_01", 55.8, 0d, 12.8, 40d).Prop("trash_can", 23d, 0d, -29d, 0d);
            Forklift(b, 29d, 9.4, false, 0x9a3b22);
            foreach (var (x, z) in new[] { (27d, 0d), (40d, -2d), (40d, -18d), (52d, 2d), (31d, -20d), (40d, 10d) }) b.HangingLamp(x, 7.3, z, 0xffd8ac, 1000d);
            b.Enemy(EnemyKind.Scout, "annex", 40d, 0d, 4d, 90d, new[] { (40d, 10d), (40d, -8d) }).Enemy(EnemyKind.Scout, "annex", 31.4, 0d, -10d, 90d, new[] { (31.4, -26d), (31.6, -7d) }).Enemy(EnemyKind.Heavy, "annex", 41d, 0d, -20d, 90d, new[] { (40d, -27d), (40d, -11d) }).Enemy(EnemyKind.Scout, "annex", 50.6, 0d, 9d, 90d, new[] { (50.6, 11d), (50.4, -3d) }).Enemy(EnemyKind.Marksman, "annex", 50d, 3.5, -17.2, 90d);
            b.Pickup(PickupKind.Ammo, 56.4, 0d, -11d).Pickup(PickupKind.Armor, 24d, 0d, -20d).Pickup(PickupKind.Health, 50.4, 3.5, -28.6);
        }

        /// <summary>Estação Lameiro: galeria de lojas entre a rua e as catracas (x -106..-66, y 3.6).</summary>
        public static void ShopArcade(LevelBuilder b)
        {
            double y = 3.6;
            b.Block(-106d, 3.3, -14d, -66d, y, 14d, "tilesFloor");
            b.Block(-106.2, 8.2, -14.2, -65.8, 8.5, 14.2, "concreteDark");
            b.Wall(-106d, -14d, -106d, 14d, y, 4.6, "tilesOld");
            b.Wall(-106d, 14d, -66d, 14d, y, 4.6, "tilesOld");
            b.Wall(-106d, -14d, -66d, -14d, y, 4.6, "tilesOld");
            // Escada da rua, soterrada.
            b.Stairs(-103.4, 0d, "-x", 6d, y, 5.2, 2.6, "concrete", new StairOpts { Solid = true });
            b.Block(-105.9, 5.2, -3.4, -104.2, 8.2, 3.4, "shutter");
            b.Prop("concrete_road_barrier_02", -102.6, y, -4.2, 90d).Prop("trashbag", -103.8, y, 4.4, 0d);
            for (double x = -98d; x < -68d; x += 8d) foreach (var z in new[] { -4.6, 4.6 }) { b.Box(V(x, 5.9, z), V(0.7, 4.6, 0.7), "tilesOld"); b.Deco(V(x, y + 0.6, z), V(0.78, 1.2, 0.78), "tilesGreen"); }
            foreach (var s in new[] { -1d, 1d })
            {
                double z = s * 7.4;
                var gaps = new[] { 0d, 1d, 2d, 3d }.SelectMany((i) => new[] { new Gap { A = i * 10d + 1.2, B = i * 10d + 5.4, Y0 = 0.9, Y1 = 2.7 }, new Gap { A = i * 10d + 6.6, B = i * 10d + 8.4, Y1 = 2.5 } }).ToArray();
                b.Wall(-106d, z, -66d, z, y, 4.6, "tilesGreen", new SolidOpts { T = 0.25, Gaps = gaps });
                foreach (var x in new[] { -96d, -86d, -76d }) b.Wall(x, JsMath.Min(z, s * 14d), x, JsMath.Max(z, s * 14d), y, 4.6, "plaster", new SolidOpts { T = 0.2, Gaps = new[] { s > 0d ? new Gap { A = 4d, B = 5.6, Y1 = 2.3 } : new Gap { A = 1d, B = 2.6, Y1 = 2.3 } } });
                for (double i = 0d; i < 4d; i++)
                {
                    b.Deco(V(-102.7 + i * 10d, y + 3.2, z - s * 0.2), V(4.4, 0.8, 0.12), "paintedSteel", new SolidOpts { Tint = new[] { 0x7a4a22, 0x1f3d40, 0x6a2c22, 0x4c5a34 }[(int)((i + (s > 0d ? 0d : 2d)) % 4d)] });
                    b.Box(V(-102.7 + i * 10d, y + 0.55, s * 10d), V(3.2, 1.1, 0.7), "crateWood", new SolidOpts { Tint = 0xa9855e });
                }
                for (double i = 0d; i < 4d; i++)
                {
                    b.Prop("steel_frame_shelves_01", -104d + i * 10d, y, s * 13.6, s > 0d ? 180d : 0d).Prop("steel_frame_shelves_03", -100.4 + i * 10d, y, s * 13.5, s > 0d ? 180d : 0d);
                    if (Rnd() < 0.7) b.Prop("cardboard_box_01", -98d + i * 10d, y, s * 12.6, Rnd(0d, 90d), 1.3);
                }
            }
            b.Prop("television_02", -92.4, y + 1.1, -10d, 180d).Prop("television_02", -91.8, y + 1.1, -10d, 160d).Prop("trash_can", -84d, y, 6.6, 180d).Prop("wetfloorsign_01", -79d, y, 1d, 20d).Prop("concrete_road_barrier_02", -88d, y, 1.4, 88d).Prop("concrete_road_barrier_02", -88d, y, -0.4, 92d).Prop("concrete_road_barrier_02", -74d, y, -2.4, 90d).Prop("hand_truck", -70d, y, 5.8, 30d);
            b.Box(V(-93d, y + 0.45, 0d), V(3d, 0.9, 1d), "concrete");
            b.Box(V(-80d, y + 1.2, 0d), V(2.6, 2.4, 2.2), "paintedSteel", new SolidOpts { Tint = 0x2f5f63 });
            b.Deco(V(-80d, y + 2.55, 0d), V(3d, 0.3, 2.6), "paintedSteel", new SolidOpts { Tint = 0xb9b6a8 });
            foreach (var (x, f) in new[] { (-101d, false), (-90d, true), (-79d, false), (-69d, false) }) b.Tube(x, 8.2, 0d, true, 0xdbe6ff, 120d, 1.8, new LightOpts { Flicker = f });
            foreach (var (x, z) in new[] { (-91d, -11d), (-71d, -11d), (-101d, 11d), (-81d, 11d) }) b.Tube(x, 8.2, z, true, 0xffe0b0, 80d);
            b.Enemy(EnemyKind.Scout, "start", -84d, y, -3d, 90d, new[] { (-90d, -3d), (-77d, -3d) }).Enemy(EnemyKind.Scout, "start", -73d, y, 3d, 90d, new[] { (-85d, 3d), (-70d, 2.4) }).Enemy(EnemyKind.Scout, "start", -78.6, y, 11.8, 90d, new[] { (-84d, 12d), (-78d, 11.8) });
            b.Pickup(PickupKind.Ammo, -104.6, y, -11.6).Pickup(PickupKind.Armor, -78d, y, -12d);
        }

        /// <summary>Estação Lameiro: oficina de trens no fim do túnel (x 62..120, z -22..22, y -1.1).</summary>
        public static void TrainDepot(LevelBuilder b)
        {
            double y = -1.1;
            double H = 9d;
            b.Block(62d, y - 0.3, -22d, 120d, y, 22d, "concreteWorn");
            b.Wall(62d, -22d, 62d, 22d, y, H, "concrete", new SolidOpts { T = 0.4, Gaps = new[] { new Gap { A = 17d, B = 27d, Y1 = 5.3 } } });
            b.Wall(120d, -22d, 120d, 22d, y, H, "concrete", new SolidOpts { T = 0.4, Gaps = new[] { new Gap { A = 19d, B = 25d, Y1 = 4.4 } } });
            b.Wall(62d, -22d, 120d, -22d, y, H, "concrete", new SolidOpts { T = 0.4 });
            b.Wall(62d, 22d, 120d, 22d, y, H, "concrete", new SolidOpts { T = 0.4 });
            b.Block(61.8, y + H, -22.2, 120.2, y + H + 0.3, 22.2, "concreteDark");
            for (double x = 68d; x < 120d; x += 8d) b.Deco(V(x, y + H - 0.4, 0d), V(0.4, 0.8, 44d), "paintedSteel", new SolidOpts { Tint = 0x4b5453 });
            foreach (var z in new[] { 3.3, 1.7, -1.7, -3.3, 12.8, 11.2, -11.2, -12.8 }) b.Deco(V(91d, y + 0.06, z), V(58d, 0.12, 0.08), "rust");
            foreach (var x in new[] { 76d, 92d, 108d }) foreach (var z in new[] { 7.2, -7.2 }) { b.Box(V(x, y + H / 2d, z), V(0.6, H, 0.6), "concrete"); b.Deco(V(x, y + 0.7, z), V(0.68, 1.4, 0.68), "paintedSteel", new SolidOpts { Tint = 0xd0a020 }); }
            // Trens em manutenção: um atravessável por passarelas, outro como parede de cobertura.
            Wagon(b, 82d, 0d, 2.5, 16d, 0x9c3a24, false, false);
            Wagon(b, 99.5, 0d, -12d, 16d, 0x2f5f63, true, true);
            Wagon(b, 100d, 0d, 12d, 16d, 0x9c3a24, false, false);
            Wagon(b, 78d, 0d, -12d, 14d, 0x6d6f58, false, false);
            b.Stairs(107.7 + 2.4, -12d, "-x", 1.1, y, 0d, 2.3, "grate", new StairOpts { Solid = true });
            b.Stairs(89.2, -12d, "+x", 1.1, y, 0d, 2.2, "grate", new StairOpts { Solid = true });
            // Mezanino de ferramentas ao sul e passarela transversal.
            double m = 2.9;
            b.Block(66d, m - 0.2, 17.6, 116d, m, 21.8, "grate");
            for (double x = 68d; x <= 116d; x += 8d) b.Box(V(x, (y + m) / 2d - 0.1, 17.8), V(0.2, m - y - 0.2, 0.2), "paintedSteel", new SolidOpts { Tint = 0x5a6360 });
            b.Block(89d, m - 0.2, -21.8, 91.2, m, 17.6, "grate");
            b.Rail(89d, -19.4, 89d, 17.6, m);
            b.Rail(91.2, -21.7, 91.2, 17.6, m);
            b.Rail(66d, 17.6, 89d, 17.6, m);
            b.Rail(91.2, 17.6, 113.8, 17.6, m);
            b.Rail(66d, 17.6, 66d, 21.7, m);
            b.Rail(116d, 17.6, 116d, 21.7, m);
            b.Stairs(114.9, 10.9, "+z", 1.7, y, m, 6.7, "grate", new StairOpts { Rail = true });
            b.Stairs(82.2, -20.6, "+x", 1.7, y, m, 6.8, "grate", new StairOpts { Rail = true });
            // Sala de comando do portão, sobre o mezanino.
            b.Wall(70d, 17.7, 70d, 21.8, m, 2.6, "plaster", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 1.2, B = 2.6, Y1 = 2.2 } } });
            b.Prop("metal_office_desk", 67.6, m, 21d, 180d).Prop("utility_box_02", 74d, m, 21.5, 180d).Prop("drawer_cabinet", 76d, m, 21.4, 180d).Prop("metal_tool_chest", 96d, m, 21.4, 180d, 1.4).Prop("worn_metal_rack", 99d, m, 21.4, 180d).Prop("steel_frame_shelves_03", 103d, m, 21.4, 180d);
            foreach (var (x, z, r) in new[] { (71d, 8d, 90d), (71d, 9.8, 86d), (94d, 4.6, 0d), (112d, -4d, 90d), (112d, -2.2, 94d), (104d, 5.6, 10d), (72d, -4.6, 88d) }) b.Prop("concrete_road_barrier_02", x, y, z, r);
            b.Crate(86d, y, 8d, 1.3, 0.2).Crate(87.4, y, 8.2, 1.1, 0d).Crate(66d, y, -17d, 1.3, 0.1).Crate(116d, y, -17.4, 1.3, 0.3).Crate(114.5, y, -17d, 1.1, 0d).Crate(94d, y, -5.4, 1.2, 0.1).Crate(106d, y, -18.6, 1.2, 0.3);
            b.Prop("barrel_01", 64d, y, 19d, 0d).Prop("barrel_01", 64.8, y, 19.4, 50d).Prop("barrel_03", 64.2, y, 20.2, 10d).Prop("portable_generator", 85d, y, -8d, 30d).Prop("industrial_storage_cart", 97d, y, 6.6, 0d).Prop("industrial_storage_cart", 74d, y, 14.6, 90d).Prop("old_tyre", 118d, y, 14d, 0d).Prop("trash_can_rust", 118.6, y, -9d, -90d).Prop("propane_tank", 70d, y, -20.8, 0d).Prop("propane_tank", 70.5, y, -20.6, 0d).Prop("ammo_crate", 118.8, y, 18d, 90d);
            b.Block(119.5, y, -3d, 120d, 3.3, 3d, "shutter", new SolidOpts { Collider = SolidCollider.None, Visible = false });
            foreach (var (x, z) in new[] { (70d, 0d), (84d, -6.6), (98d, 0d), (112d, 0d), (84d, 15.4), (106d, 15.4), (106d, -17d), (70d, -14d) }) b.HangingLamp(x, y + H - 0.4, z, Rnd() < 0.5 ? 0xffdcb4 : 0xdfeaff, 900d);
            foreach (var x in new[] { 72d, 86d, 100d, 112d }) b.Tube(x, 2.6, 19.8, true, 0xcfe6d8, 40d);
            // Pátio de saída.
            b.Block(120d, y - 0.3, -6d, 132d, y, 6d, "gravel");
            b.Wall(120d, -6d, 132d, -6d, y, 6d, "concreteDark");
            b.Wall(120d, 6d, 132d, 6d, y, 6d, "concreteDark");
            b.Wall(132d, -6d, 132d, 6d, y, 6d, "concreteDark");
            b.Block(120d, y + 6d, -6.2, 132.2, y + 6.3, 6.2, "concreteDark");
            b.Tube(127d, y + 6d, 0d, false, 0xdcecff, 50d);
            b.Enemy(EnemyKind.Scout, "depot", 75d, y, 6d, 90d, new[] { (66d, 6d), (90d, 6d) }).Enemy(EnemyKind.Scout, "depot", 96d, y, -4d, 90d, new[] { (75d, -7d), (110d, -6d) }).Enemy(EnemyKind.Heavy, "depot", 108d, y, 5d, 90d, new[] { (92d, 6.4), (113d, 4d) }).Enemy(EnemyKind.Marksman, "depot", 90d, m, 6d, 90d).Enemy(EnemyKind.Scout, "depot", 88d, y, -19d, 90d, new[] { (72d, -18d), (80d, -17d) }).Enemy(EnemyKind.Scout, "depot", 104d, m, 19.6, 90d, new[] { (94d, 19.6), (112d, 19.6) });
            b.Enemy(EnemyKind.Scout, "last", 117d, y, -13d, 90d, null, true).Enemy(EnemyKind.Scout, "last", 117d, y, 9d, 90d, null, true).Enemy(EnemyKind.Heavy, "last", 116d, y, 0d, 90d, null, true);
            b.Pickup(PickupKind.Health, 64d, y, -20d).Pickup(PickupKind.Ammo, 118d, y, 20d).Pickup(PickupKind.Ammo, 100d, 0d, -12d).Pickup(PickupKind.Armor, 80d, m, 20.4);
        }

        /// <summary>Embasamento, portas, cornijas, sineira e telhado da torre.</summary>
        private static void ClockTower(LevelBuilder b)
        {
            void at(double y, double w, double h, string mat = "concrete", int tint = 0xffffff)
            {
                b.Deco(V(0d, y, 80d), V(w, h, w), mat, new SolidOpts { Tint = tint });
            }
            at(1.0, 4.3, 0.34);
            at(4.3, 4.2, 0.18);
            at(4.5, 4.5, 0.24);
            at(4.7, 4.2, 0.16);
            at(10.5, 4.1, 0.16);
            at(10.68, 4.4, 0.24);
            at(14.8, 4.2, 0.2);
            at(15.02, 4.7, 0.28);
            at(15.24, 4.4, 0.18);
            foreach (var (dx, dz) in new[] { (0d, 1d), (0d, -1d), (1d, 0d), (-1d, 0d) })
            {
                Vec3 p(double u, double y, double o) => V(dx * o + ((dz) != 0 ? u : 0d), y, 80d + dz * o + ((dx) != 0 ? u : 0d));
                Vec3 q(double w, double h, double t) => ((dz) != 0 ? V(w, h, t) : V(t, h, w));
                // Porta em arco nas faces norte e sul; nichos nas outras.
                var door = dz != 0d;
                b.Deco(p(0d, 2.25, 1.97), q(1.5, 2.7, 0.1), "concrete", new SolidOpts { Tint = 0xd2cdc0 });
                b.Deco(p(0d, 2.05, 2.0), q(1.1, 2.3, 0.1), door ? "wood" : "concreteDark", new SolidOpts { Tint = door ? 0x6a4a34 : 0x9a968c });
                b.Deco(p(0d, 3.72, 1.99), q(0.34, 0.4, 0.16), "concrete", new SolidOpts { Tint = 0xd2cdc0 });
                if (door)
                {
                    b.Deco(p(0d, 2.05, 2.06), q(0.03, 2.3, 0.02), "flat", new SolidOpts { Tint = 0x15120f, Unlit = true });
                    foreach (var k in new[] { -0.28, 0.28 }) foreach (var y in new[] { 1.45, 2.55 }) b.Deco(p(k, y, 2.06), q(0.36, 0.8, 0.03), "wood", new SolidOpts { Tint = 0x7c5840, Unlit = true });
                    b.Deco(p(0.1, 2.0, 2.08), q(0.04, 0.16, 0.05), "metalFlat", new SolidOpts { Tint = 0xb0904a, Unlit = true });
                }
                // Janelas estreitas no fuste.
                foreach (var y in new[] { 6.3, 8.7 })
                {
                    b.Deco(p(0d, y, 1.8), q(0.9, 1.6, 0.12), "concrete", new SolidOpts { Tint = 0xd2cdc0 });
                    b.Deco(p(0d, y, 1.84), q(0.6, 1.3, 0.1), "windowDark", new SolidOpts { Unlit = true });
                    b.Deco(p(0d, y, 1.89), q(0.04, 1.3, 0.03), "flat", new SolidOpts { Tint = 0xd8d2c4, Unlit = true });
                    b.Deco(p(0d, y - 0.86, 1.88), q(1.1, 0.12, 0.26), "concrete", new SolidOpts { Tint = 0xd2cdc0 });
                }
                for (double i = 0d; i < 9d; i++) b.Deco(p(-1.96 + i * 0.49, 14.62, 1.98), q(0.2, 0.2, 0.24), "concrete", new SolidOpts { Tint = 0xd2cdc0, Unlit = true });
                // Venezianas da sineira.
                b.Deco(p(0d, 16.6, 1.44), q(1.7, 1.9, 0.08), "concreteDark", new SolidOpts { Tint = 0x5a5852 });
                for (double i = 0d; i < 8d; i++) b.Deco(p(0d, 15.8 + i * 0.22, 1.5), q(1.6, 0.05, 0.14), "wood", new SolidOpts { Tint = 0x6f5e4c, Unlit = true });
            }
            at(16.5, 2.9, 2.4, "stone");
            foreach (var sx in new[] { -1d, 1d }) foreach (var sz in new[] { -1d, 1d }) b.Deco(V(sx * 1.4, 16.5, 80d + sz * 1.4), V(0.36, 2.4, 0.36), "concrete");
            at(17.8, 3.4, 0.24);
            for (double i = 0d; i < 10d; i++) b.Deco(V(0d, 18.05 + i * 0.26, 80d), V(3.2 - i * 0.3, 0.27, 3.2 - i * 0.3), "paintedSteel", new SolidOpts { Tint = 0x4a6a60 });
            b.Cyl(V(0d, 21.3, 80d), 0.1, 1.6, "metalFlat", new SolidOpts { Tint = 0x2c2f31, Collider = SolidCollider.None });
            b.Cyl(V(0d, 20.8, 80d), 0.34, 0.3, "metalFlat", new SolidOpts { Tint = 0xb0904a, Collider = SolidCollider.None });
        }

        /// <summary>Praça: faixas de pedra no piso, café, ornamentos e pedras.</summary>
        private static void SquareDetails(LevelBuilder b)
        {
            int T = 0xb9ab94;
            int D = 0x8d8a82;
            foreach (var x in new[] { -20d, -11d, 11d, 20d }) b.Deco(V(x, 0.103, 82d), V(0.6, 0.012, 47.6), "concreteWorn", new SolidOpts { Tint = T, CastShadow = false });
            foreach (var z in new[] { 64.4, 70.2, 89.8, 95.6 }) b.Deco(V(-1d, 0.106, z), V(62d, 0.012, 0.6), "concreteWorn", new SolidOpts { Tint = T, CastShadow = false });
            b.Cyl(V(0d, 0.105, 80d), 16.4, 0.016, "concreteWorn", new SolidOpts { Collider = SolidCollider.None, Tint = D, CastShadow = false });
            b.Cyl(V(0d, 0.11, 80d), 15.2, 0.018, "pavers", new SolidOpts { Collider = SolidCollider.None, Tint = 0xc9b8a4, CastShadow = false });
            b.Cyl(V(0d, 0.115, 80d), 11.6, 0.02, "concreteWorn", new SolidOpts { Collider = SolidCollider.None, Tint = T, CastShadow = false });
            // Canaletas e tampas.
            foreach (var x in new[] { -31.6, 22d })
            {
                b.Deco(V(x, 0.103, 82d), V(0.36, 0.012, 46d), "concreteDark", new SolidOpts { CastShadow = false });
                for (double i = 0d; i < 22d; i++) b.Deco(V(x, 0.11, 60d + i * 2.05), V(0.24, 0.01, 1.7), "metalFlat", new SolidOpts { Tint = 0x3a3f41, Unlit = true, CastShadow = false });
            }
            foreach (var (x, z) in new[] { (-4.6, 66.4), (17.4, 92.8), (-17.6, 98d), (6.6, 59.4), (-29.4, 69.6), (2d, 53d) }) b.Prop("manhole", x, z < 58d ? -0.06 : 0.04, z, x * 9d);
            // Café na calçada da arcada.
            foreach (var (x, z) in new[] { (-29.4, 88.6), (-29.2, 92.4), (-26.2, 90.2), (-29.2, 97d), (-26.4, 98.6) })
            {
                b.Prop("cafe_table", x, 0.1, z, x * 20d);
                foreach (var a in new[] { 20d, 150d, 265d }) { double r = ((a + z * 11d) * Math.PI) / 180d; b.Prop("cafe_chair", x + Math.Sin(r) * 0.72, 0.1, z + Math.Cos(r) * 0.72, a + z * 11d + 180d); }
                b.Cyl(V(x, 1.45, z), 0.05, 2.7, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Tint = 0x8a8d8c, Unlit = true });
                int c = z > 91d && z < 96d ? 0x2f5f63 : 0xa8432c;
                for (double i = 0d; i < 8d; i++)
                {
                    double a = (i * Math.PI) / 4d;
                    b.Deco(V(x + Math.Sin(a) * 0.62, 2.56, z + Math.Cos(a) * 0.62), V(1.02, 0.02, 1.3), "flat", new SolidOpts { Ry = a, Rx = 0.32, Tint = (i % 2d) != 0 ? 0xe2dac6 : c, Unlit = true });
                }
            }
            // Vasos, jardineiras e trepadeiras de floreira.
            for (double z = 61.2; z < 103d; z += 8.8) b.Prop("potted_plant_02", -32.2, 0.1, z, z * 40d, 1.15);
            foreach (var (x, z, r) in new[] { (-5.4, 75.4, 0d), (5.4, 75.4, 0d), (-5.4, 84.6, 0d), (5.4, 84.6, 0d), (22.6, 63d, 90d), (22.6, 85.6, 90d), (22.6, 94d, 90d) })
            {
                b.Prop("planter_box_02", x, 0.1, z, r, 1.15);
                foreach (var k in new[] { -0.34, 0.34 }) b.Prop(x < 0d ? "flowers_gazania" : x > 20d ? "flowers_violet" : "flowers_yellow", x + ((r) != 0 ? 0d : k), 0.48, z + ((r) != 0 ? k : 0d), k * 300d + x * 20d, 0.72);
            }
            // Jardim de pedras em volta das árvores do lado oeste.
            foreach (var (x, z) in new[] { (-26d, 66d), (-26d, 94d) })
            {
                double S = z > 80d ? -1d : 1d;
                b.Prop("boulder_b", x + 1.9, 0.02, z - 1.2 * S, z * 7d, 0.62);
                b.Prop("rock_a", x + 2.4, 0.02, z + 0.6 * S, 40d, 0.38);
                b.Prop("boulder_c", x + 1.2, 0.08, z + 1.7 * S, 110d, 0.9);
                b.Prop("rock_c", x - 1.6, 0.04, z + 1.2 * S, 200d, 0.3);
                for (double i = 0d; i < 6d; i++) { double a = i * 1.05 + z; b.Prop("grass_tuft", x + 1.6 + Math.Sin(a) * 0.9, 0.1, z + Math.Cos(a) * 1.4, i * 61d, 0.8); }
            }
            // Escombros junto às barricadas.
            foreach (var (x, z, k) in new[] { (-6.6, 58.6, 0.34), (7.4, 58.3, 0.28), (-19.4, 88.6, 0.3), (21.6, 75.8, 0.26), (-4.8, 61.4, 0.2) }) { b.Prop("rock_b", x, 0.06, z, x * 30d, k); b.Prop("boulder_c", x + 0.8, 0.08, z + 0.35, x * 50d, k * 1.4); b.Prop("rock_c", x - 0.6, 0.06, z + 0.5, z * 30d, k * 0.6); }
        }

        /// <summary>Avenida do Relógio: praça da torre ao sul (x -38..38, z 50..106).</summary>
        public static void ClockSquare(LevelBuilder b)
        {
            b.Floor(-60d, 62d, 60d, 122d, "asphalt");
            b.Block(-38d, 0d, 58d, 38d, 0.1, 106d, "pavers");
            Building(b, -44d, 40d, -24.6, 53.6, 3d, new FacadeStyle { Mat = "brickPale", Trim = 0xd9d2c0, Shops = true }, "s");
            Building(b, 24.6, 40d, 44d, 53.6, 4d, new FacadeStyle { Mat = "plasterRose", Trim = 0xe2d6c6, Shops = true }, "s");
            Building(b, -54d, 53.6, -38d, 78d, 4d, new FacadeStyle { Mat = "plasterOchre", Trim = 0xe0d8c6, Shops = false }, "e");
            Building(b, -54d, 78d, -38d, 108d, 5d, new FacadeStyle { Mat = "plasterBlue", Trim = 0xe3e6e4, Shops = false }, "e");
            Building(b, 38d, 53.6, 54d, 80d, 5d, new FacadeStyle { Mat = "brick", Trim = 0xd8d2c4, Shops = false }, "w");
            Building(b, 38d, 80d, 54d, 108d, 4d, new FacadeStyle { Mat = "plasterOchre", Trim = 0xe6dcc6, Shops = false }, "w");
            Building(b, -38d, 106.4, -9d, 120d, 4d, new FacadeStyle { Mat = "concrete", Trim = 0x9da2a0, Shops = true }, "n");
            Building(b, -9d, 106.4, 13d, 122d, 6d, new FacadeStyle { Mat = "brickPale", Trim = 0xd9d2c0, Shops = true }, "n");
            Building(b, 13d, 106.4, 38d, 120d, 4d, new FacadeStyle { Mat = "plasterRose", Trim = 0xe2d6c6, Shops = true }, "n");
            // Torre do relógio.
            foreach (var (s, h) in new[] { (9d, 0.28), (7.4, 0.56), (5.8, 0.84) }) b.Box(V(0d, h / 2d + 0.1, 80d), V(s, h, s), "concrete");
            b.Box(V(0d, 7.9, 80d), V(3.6, 14d, 3.6), "brickPale");
            foreach (var sx in new[] { -1d, 1d }) foreach (var sz in new[] { -1d, 1d }) b.Deco(V(sx * 1.75, 7.9, 80d + sz * 1.75), V(0.5, 14.1, 0.5), "stone");
            b.Box(V(0d, 2.55, 80d), V(3.9, 3.4, 3.9), "stone");
            ClockTower(b);
            foreach (var (dx, dz) in new[] { (0d, 1d), (0d, -1d), (1d, 0d), (-1d, 0d) })
            {
                Vec3 at(double o) => V(dx * o, 12.7, 80d + dz * o);
                b.Cyl(at(1.84), 3.1, 0.14, "metalFlat", new SolidOpts { Collider = SolidCollider.None, Rx = (dz) != 0 ? Math.PI / 2d : 0d, Rz = (dx) != 0 ? Math.PI / 2d : 0d, Tint = 0x4a4238 });
                b.Cyl(at(1.88), 2.76, 0.14, "flat", new SolidOpts { Collider = SolidCollider.None, Rx = (dz) != 0 ? Math.PI / 2d : 0d, Rz = (dx) != 0 ? Math.PI / 2d : 0d, Tint = 0xe8e4d4 });
                void mark(double a, double rad, double len, double t, double o = 1.955)
                {
                    double u = Math.Sin(a) * rad;
                    double w = Math.Cos(a) * rad;
                    double sgn = dz != 0 ? dz : -dx;
                    b.Deco(V(dx * o + ((dz) != 0 ? u * sgn : 0d), 12.7 + w, 80d + dz * o + ((dx) != 0 ? u * sgn : 0d)), (dz) != 0 ? V(t, len, 0.02) : V(0.02, len, t), "flat", new SolidOpts { Tint = 0x1c1f20, Unlit = true, CastShadow = false }.With(((dz) != 0 ? new SolidOpts { Rz = -a * sgn } : new SolidOpts { Rx = a * sgn })));
                }
                for (double i = 0d; i < 12d; i++) mark((i * Math.PI) / 6d, 1.14, (i % 3d) != 0 ? 0.2 : 0.32, (i % 3d) != 0 ? 0.05 : 0.09);
                mark(Math.PI / 2d, 0.32, 0.7, 0.1, 1.965);
                mark(0.02, 0.45, 1.02, 0.07, 1.975);
            }
            // Arcada oeste: caminho coberto.
            b.Block(-37.9, 4.2, 58d, -32.6, 4.6, 104d, "concrete");
            for (double z = 59d; z <= 103d; z += 4.4)
            {
                b.Box(V(-33d, 2.15, z), V(0.7, 4.1, 0.7), "stone");
                b.Deco(V(-33d, 0.35, z), V(0.9, 0.5, 0.9), "concrete");
                b.Deco(V(-33d, 3.86, z), V(0.86, 0.16, 0.86), "concrete");
                b.Deco(V(-33d, 4.06, z), V(1.0, 0.24, 1.0), "concrete");
            }
            b.Deco(V(-32.7, 4.9, 81d), V(0.2, 0.7, 46d), "concrete");
            foreach (var z in new[] { 64d, 77d, 90d, 100d }) b.Light(V(-35.4, 3.9, z), 0xffe2b8, 40d, new LightOpts { Spot = true, Angle = 70d, Range = 8d });
            // Mercado coberto a leste.
            b.Block(23d, 4.6, 63d, 37.9, 4.8, 95d, "corrugated");
            for (double z = 64d; z <= 94d; z += 6d) foreach (var x in new[] { 23.4, 30.4 }) b.Box(V(x, 2.35, z), V(0.3, 4.5, 0.3), "paintedSteel", new SolidOpts { Tint = 0x35504c });
            var T = new[] { 0x9c3a24, 0x2f5f63, 0xb08032, 0x47684a };
            for (double i = 0d; i < 5d; i++) { Stall(b, 27d, 66d + i * 6d, true, T[(int)(i % 4d)], 0.1); Stall(b, 34.4, 67.4 + i * 6d, true, T[(int)((i + 2d) % 4d)], 0.1); }
            foreach (var z in new[] { 70d, 80d, 90d }) b.Light(V(30.4, 4.3, z), 0xffe2b8, 90d, new LightOpts { Spot = true, Angle = 72d, Range = 10d });
            // Jardins, bancos e barricadas.
            foreach (var (x, z, w, d) in new[] { (-14d, 68d, 9d, 2.4), (14d, 68d, 9d, 2.4), (-14d, 92d, 9d, 2.4), (14d, 92d, 9d, 2.4), (-22d, 80d, 2.4, 9d), (16.5, 80d, 2.4, 7d) }) Planter(b, x, z, w, d, 0.1);
            foreach (var (x, z) in new[] { (-14d, 72.6), (14d, 73d), (-14d, 87d), (13.6, 87d), (-26d, 66d), (-26d, 94d) }) BareTree(b, x, z, Rnd(6d, 8d), 0.1);
            foreach (var (x, z, r) in new[] { (-8d, 72d, 0d), (8d, 72d, 0d), (-8d, 88.4, 180d), (8d, 88.4, 180d), (-19.4, 78d, 90d), (-19.4, 82d, 90d), (-28.6, 86d, -90d), (-28.6, 73d, -90d) }) b.Prop("bench", x, 0.1, z, r);
            Sandbags(b, -3d, 62d, 3.7, true);
            Sandbags(b, 4.4, 63d, 3.1, true);
            Sandbags(b, -18d, 86.6, 3.1, false);
            Sandbags(b, 20.6, 74d, 3.1, false);
            foreach (var (x, z, r) in new[] { (-7.4, 57d, 5d), (-5.6, 56.8, -4d), (6d, 56.4, 8d), (9.4, 97.4, 0d), (-9.6, 97d, 5d) }) b.Prop("concrete_road_barrier_02", x, z < 58d ? 0d : 0.1, z, r);
            foreach (var (x, z, r) in new[] { (-20d, 56d, 86d), (19d, 56d, 94d), (-24d, 101d, 80d), (25d, 101d, 98d) }) b.Prop("covered_car", x, z < 58d ? 0d : 0.1, z, r, 1.03);
            b.Box(V(20.4, 1.75, 98.6), V(2.5, 2.7, 6d), "paintedSteel", new SolidOpts { Tint = 0x5c6d5a, Ry = 0.5 });
            b.Deco(V(20.4, 0.55, 98.6), V(2.3, 0.9, 4.8), "rubber", new SolidOpts { Ry = 0.5 });
            foreach (var (x, z) in new[] { (-9d, 62d), (9.6, 62d), (-28.6, 80d), (21.6, 90d), (-9d, 99d), (9d, 101d) }) b.Prop("street_lamp_01", x, 0.1, z, x > 0d ? 90d : -90d, 1.25);
            b.Box(V(-20d, 1.4, 62.4), V(3d, 2.6, 2.4), "paintedSteel", new SolidOpts { Tint = 0x2f5f63 });
            b.Deco(V(-20d, 2.85, 62.4), V(3.5, 0.3, 2.9), "paintedSteel", new SolidOpts { Tint = 0xb9b6a8 });
            b.Prop("shutter_window", -20d, 0.6, 63.75, 0d);
            b.Prop("trash_can", -30.8, 0.1, 71d, 90d).Prop("trashbag", -30.8, 0.1, 72d, 0d).Prop("hydrant", 11d, 0.1, 60d, 0d).Prop("utility_box_02", -36.8, 0.1, 84d, 90d).Prop("industrial_pastic_container", 36.8, 0.1, 97d, -90d, 1.8).Prop("ammo_crate", -36d, 0.1, 60d, 10d).Prop("trashbag", 31d, 0.1, 96.6, 0d);
            b.Enemy(EnemyKind.Scout, "praca", -5d, 0.1, 70d, 180d, new[] { (-7d, 66d), (6d, 66d) }).Enemy(EnemyKind.Scout, "praca", -30d, 0.1, 74d, 180d, new[] { (-35d, 62d), (-35d, 88d) }).Enemy(EnemyKind.Scout, "praca", 30.6, 0.1, 74d, 180d, new[] { (30.6, 65d), (30.6, 88d) }).Enemy(EnemyKind.Heavy, "praca", 9d, 0.1, 76d, 180d, new[] { (9d, 70d), (9d, 85d) }).Enemy(EnemyKind.Scout, "praca", -11d, 0.1, 80d, 180d, new[] { (-11d, 74d), (-10d, 86d) });
            SquareDetails(b);
            b.Pickup(PickupKind.Ammo, -35.6, 0.1, 101d).Pickup(PickupKind.Health, 35.6, 0.1, 64.6).Pickup(PickupKind.Ammo, 17d, 0d, 54.6);
        }

        /// <summary>Avenida do Relógio: canteiro de obra a leste do cruzamento (x 11..30, z 7..22). Não sorteia.</summary>
        public static void BuildingLot(LevelBuilder b)
        {
            b.Floor(11d, 7.2, 29.9, 21.9, "gravel", 0.03, 0.03);
            // Tapume com sapatas; o vão central e a ponta sul dão passagem.
            void panels(double x0, double z0, double x1, double z1)
            {
                b.Wall(x0, z0, x1, z1, 0d, 2.3, "corrugatedTint", new SolidOpts { T = 0.08, Tint = 0x7fc4b4 });
                var ax = x1 - x0 > z1 - z0;
                double len = ax ? x1 - x0 : z1 - z0;
                double n = JsMath.Round(len / 2.2);
                b.Deco(V((x0 + x1) / 2d, 2.34, (z0 + z1) / 2d), ax ? V(len, 0.1, 0.14) : V(0.14, 0.1, len), "paintedSteel", new SolidOpts { Tint = 0xd8752a });
                for (double i = 0d; i <= n; i++)
                {
                    double o = (i / n) * len;
                    double x = ax ? x0 + o : x0;
                    double z = ax ? z0 : z0 + o;
                    b.Deco(V(x, 1.16, z), V(0.1, 2.3, 0.1), "wood", new SolidOpts { Tint = 0xc8b490 });
                    b.Deco(V(x, 0.12, z), ax ? V(0.34, 0.24, 0.7) : V(0.7, 0.24, 0.34), "concrete");
                }
            }
            panels(11d, 7.4, 11d, 12.4);
            panels(11d, 15.6, 11d, 19.4);
            panels(11.1, 7.4, 14.6, 7.4);
            // Barracão da obra e andaime na empena.
            b.Container(14.6, 0.03, 20.5, 0xb5652a);
            b.Deco(V(14.6, 1.6, 19.27), V(1.5, 0.7, 0.05), "windowDark", new SolidOpts { Unlit = true });
            b.Deco(V(14.6, 1.6, 19.29), V(1.66, 0.06, 0.06), "flat", new SolidOpts { Tint = 0xdcdad0 });
            Scaffold(b, 20.4, 0.03, 21.1, 2d, "s");
            Scaffold(b, 28.9, 0.03, 13d, 4d, "w");
            // Cobertura dentro do canteiro: blocos, tubos de concreto, bobina e material.
            foreach (var (x, z, r) in new[] { (18.6, 7.3, 0d), (20.8, 7.4, 4d), (25.4, 9.6, 90d) }) b.Prop("concrete_road_barrier_02", x, 0.03, z, r);
            foreach (var (x, y) in new[] { (14.2, 0.53), (15.24, 0.53), (14.72, 1.43) })
            {
                b.Cyl(V(x, y, 10.6), 1d, 2.4, "concrete", new SolidOpts { Rx = Math.PI / 2d, Collider = SolidCollider.None });
                foreach (var k in new[] { -1.205, 1.205 }) b.Cyl(V(x, y, 10.6 + k), 0.74, 0.02, "flat", new SolidOpts { Rx = Math.PI / 2d, Collider = SolidCollider.None, Tint = 0x1c1f20 });
            }
            b.Clip(13.7, 0d, 9.4, 15.74, 1.05, 11.8, SolidCollider.World);
            b.Clip(14.3, 1.05, 9.4, 15.14, 1.93, 11.8, SolidCollider.World);
            Spool(b, 24.2, 16.2, 1.5, true, 0x2b3134, 0.03);
            Pallets(b, 18.6, 16.6, 6d, 0.03);
            foreach (var (x, z, n) in new[] { (21.2, 12.4, 3d), (25.6, 13.4, 4d) })
            {
                Pallets(b, x, z, 1d, 0.03);
                for (double i = 0d; i < n; i++) foreach (var k in new[] { -0.28, 0.28 }) b.Prop("cement_bag", x + k, 0.2 + i * 0.17, z, 90d + (i % 2d) * 8d, 1.15);
                b.Clip(x - 0.6, 0.03, z - 0.5, x + 0.6, 0.2 + n * 0.17, z + 0.5, SolidCollider.World);
            }
            b.Container(27.9, 0.03, 19.4, 0x4f6a78, new ContainerOpts { AlongZ = true });
            foreach (var (x, z) in new[] { (11.6, 12.2), (11.6, 15.8), (16.4, 7.5), (23d, 7.7) }) Cone(b, x, z, 0.03);
            b.Prop("barrel_03", 17.9, 0.03, 20.9, 0d).Prop("barrel_01", 18.5, 0.03, 21.3, 40d).Prop("portable_generator", 23d, 0.03, 20.8, 10d).Prop("hand_truck", 11.7, 0.03, 18.6, 80d);
            // Viela e quintal que levam ao canteiro pelo sul.
            b.Prop("trashbag", 13.4, 0.02, 33.5, 20d).Prop("trashbag", 14.1, 0.02, 33.4, 70d).Prop("aircon", 18d, 2.9, 33.2, 0d).Prop("barrel_01", 20.8, 0.02, 35.5, 0d).Prop("old_tyre", 23.4, 0.02, 33.6, 0d);
        }

        /// <summary>Complexo Ícaro: garagem subterrânea ao sul (x -32..32, z 28..66).</summary>
        public static void Garage(LevelBuilder b)
        {
            double H = 4.2;
            b.Floor(-32d, 28.2, 32d, 66d, "concreteWorn");
            b.Block(-32.2, H, 28.2, 32.2, H + 0.3, 66.2, "concreteDark");
            b.Wall(-32d, 28.2, -32d, 66d, 0d, H, "concrete", new SolidOpts { T = 0.4 });
            b.Wall(32d, 28.2, 32d, 66d, 0d, H, "concrete", new SolidOpts { T = 0.4 });
            b.Wall(-32d, 66d, 32d, 66d, 0d, H, "concrete", new SolidOpts { T = 0.4 });
            b.Wall(-32d, 28.1, -2.2, 28.1, 3.4, H - 3.4, "concrete");
            b.Wall(2.2, 28.1, 32d, 28.1, 3.4, H - 3.4, "concrete");
            b.Block(-2.2, 3.4, 28d, 2.2, H, 28.3, "concrete");
            foreach (var x in new[] { -24d, -12d, 0d, 12d, 24d })
                foreach (var z in new[] { 36d, 46d, 56d })
                {
                    if (x == 0d && z == 36d) continue;
                    b.Box(V(x, H / 2d, z), V(0.8, H, 0.8), "concrete");
                    b.Deco(V(x, 0.7, z), V(0.86, 1.4, 0.86), "paintedSteel", new SolidOpts { Tint = 0xd0a020 });
                }
            for (double x = -30d; x <= 30d; x += 3d) foreach (var z in new[] { 33.4, 62.6 }) if (Math.Abs(x) > 5d) b.Deco(V(x, 0.006, z), V(0.1, 0.012, 5d), "flat", new SolidOpts { Tint = 0xd9d4c4 });
            foreach (var (x, z, r) in new[] { (-28.4, 33d, 2d), (-22.6, 33d, -3d), (-16.6, 33.2, 181d), (13.6, 33d, 1d), (22.6, 33.2, 178d), (-25.5, 62.4, 0d), (-13.4, 62.6, 182d), (10.6, 62.4, 0d), (16.6, 62.6, 3d), (-4d, 50d, 82d), (18d, 47d, 95d) }) b.Prop("covered_car", x, 0d, z, r);
            Truck(b, -20d, 48.4, false, true, 8.4);
            Truck(b, 27.6, 48d, true, false, 8.4);
            // Rampa bloqueada e guarita.
            b.Block(20d, 0d, 65.4, 30d, 3.4, 65.8, "shutter", new SolidOpts { Collider = SolidCollider.None });
            b.Deco(V(25d, 3.6, 65.6), V(10.4, 0.4, 0.4), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
            b.Box(V(5.4, 0.55, 42d), V(3.2, 1.1, 2.4), "paintedSteel", new SolidOpts { Tint = 0x8d9aa0 });
            b.Deco(V(5.4, 1.75, 42d), V(3.1, 1.3, 2.3), "glass", new SolidOpts { Unlit = true, CastShadow = false });
            b.Deco(V(5.4, 2.5, 42d), V(3.6, 0.2, 2.8), "paintedSteel", new SolidOpts { Tint = 0x6d7a80 });
            b.Deco(V(0d, 1.05, 41d), V(6d, 0.1, 0.1), "flat", new SolidOpts { Tint = 0xd84a2a });
            b.Box(V(3.2, 0.55, 41d), V(0.3, 1.1, 0.3), "paintedSteel", new SolidOpts { Tint = 0xd0a020 });
            foreach (var (x, z, r) in new[] { (-3d, 37.4, 4d), (3d, 37.2, -5d), (8d, 52d, 90d), (-9d, 41d, 0d), (-28d, 56d, 0d) }) b.Prop("concrete_road_barrier_02", x, 0d, z, r);
            b.Crate(-30d, 0d, 41d, 1.3, 0.1).Crate(-30.2, 0d, 42.6, 1.2, 0.2).Crate(8.6, 0d, 58.6, 1.2, 0.3).Crate(29.8, 0d, 38.6, 1.3, 0.2).Crate(12d, 0d, 41d, 1.2, 0.2);
            b.Prop("barrel_03", 30.6, 0d, 56d, 0d).Prop("barrel_01", 30.8, 0d, 56.9, 0d).Prop("utility_box_02", -31.4, 0d, 52d, 90d).Prop("utility_box_01", -31.4, 0d, 53.4, 90d).Prop("portable_generator", -6.6, 0d, 58d, 40d).Prop("wetfloorsign_01", -1.4, 0d, 45d, 0d).Prop("trash_can", 6d, 0d, 29.2, 0d).Prop("ammo_crate", -30.6, 0d, 30d, 0d);
            foreach (var z in new[] { 31d, 44d, 59d }) b.Pipe(V(-31.6, 3.8, z), V(31.6, 3.8, z), 0.36, z == 44d ? 0xc8641e : 0x8b989d);
            foreach (var x in new[] { -26d, -13d, 13d, 26d }) foreach (var z in new[] { 41d, 51d, 61d }) b.Tube(x, H, z, true, Rnd() < 0.25 ? 0xffdcb4 : 0xe4f1ff, 80d, 1.8, new LightOpts { Flicker = Rnd() < 0.18 });
            foreach (var z in new[] { 32d, 47d, 60d }) b.Tube(0d, H, z, false, 0xe4f1ff, 80d);
            foreach (var x in new[] { -3d, 3d }) b.Deco(V(x, 3d, 28.42), V(0.4, 0.16, 0.1), "glowRed", new SolidOpts { Unlit = true, CastShadow = false });
            b.Enemy(EnemyKind.Scout, "start", -8d, 0d, 44d, 180d, new[] { (-10d, 38.6), (-9d, 58d) }).Enemy(EnemyKind.Scout, "start", 12d, 0d, 38d, 180d, new[] { (2d, 40d), (24d, 38.4) }).Enemy(EnemyKind.Heavy, "start", 1d, 0d, 33d, 180d, new[] { (-6d, 33d), (8d, 33d) }).Enemy(EnemyKind.Scout, "start", -27d, 0d, 45d, 180d, new[] { (-28d, 38d), (-27d, 44d) });
            b.Pickup(PickupKind.Ammo, -30.4, 0d, 60d).Pickup(PickupKind.Armor, 30.4, 0d, 30.4).Pickup(PickupKind.Health, -10d, 0d, 30d);
        }

        /// <summary>Complexo Ícaro: estufa e ala de contenção a leste (x 32..68, z -30..28).</summary>
        public static void ContainmentWing(LevelBuilder b)
        {
            double H = 4.4;
            var W = "labWall";
            b.Floor(32.2, -30d, 68d, 28d, "labFloor");
            b.Block(32.2, H, -30.2, 68.2, H + 0.25, 28.2, W);
            b.Wall(32d, -30d, 32d, 28d, 3.6, H - 3.6, "concrete", new SolidOpts { T = 0.4 });
            b.Wall(68d, -30d, 68d, 28d, 0d, H, "concrete", new SolidOpts { T = 0.4 });
            b.Wall(32d, -30d, 68d, -30d, 0d, H, "concrete", new SolidOpts { T = 0.4 });
            b.Wall(32d, 28d, 68d, 28d, 0d, H, "concrete", new SolidOpts { T = 0.4 });
            // Estufa: canteiros sob luz de cultivo.
            b.Wall(32.2, 7d, 68d, 7d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { new Gap { A = 3d, B = 5d, Y1 = 2.6 }, new Gap { A = 9d, B = 17d, Y0 = 1d, Y1 = 2.6 }, new Gap { A = 20d, B = 28d, Y0 = 1d, Y1 = 2.6 }, new Gap { A = 31d, B = 33d, Y1 = 2.6 } } });
            for (double i = 0d; i < 4d; i++)
            {
                double x = 39d + i * 7.4;
                b.Box(V(x, 0.4, 18d), V(1.5, 0.8, 13d), "metalFlat", new SolidOpts { Tint = 0x9fb0b6 });
                b.Deco(V(x, 0.82, 18d), V(1.3, 0.06, 12.8), "grass", new SolidOpts { Tint = 0x9a7a5a });
                for (double k = 0d; k < 7d; k++) b.Prop((k % 2d) != 0 ? "bush_c" : "bush_a", x + Rnd(-0.1, 0.1), 0.8, 12.6 + k * 1.8, Rnd(0d, 360d), Rnd(0.5, 0.72));
                b.Deco(V(x, 3d, 18d), V(0.5, 0.08, 12d), "flat", new SolidOpts { Tint = 0x2c3438 });
                b.Deco(V(x, 2.95, 18d), V(0.3, 0.04, 11.8), "glowWhite", new SolidOpts { Unlit = true, CastShadow = false, Tint = 0xf0c4ff });
                foreach (var z in new[] { 13.6, 18d, 22.4 }) b.Light(V(x, 2.8, z), 0xe8b4ff, 20d);
                foreach (var z in new[] { 12.2, 23.8 }) b.Deco(V(x, 3.7, z), V(0.04, 1.4, 0.04), "metalFlat", new SolidOpts { Tint = 0x55595a, Unlit = true });
            }
            for (double i = 0d; i < 3d; i++)
            {
                b.Cyl(V(65.8, 1.4, 12d + i * 5d), 2d, 2.8, "paintedSteel", new SolidOpts { Tint = 0xb9c4c8 });
                b.Pipe(V(65.8, 3.2, 12d + i * 5d), V(40d, 3.9, 12d + i * 5d), 0.12, 0x5f8f6a);
            }
            LabBench(b, 50d, 9d, 5d);
            b.Prop("industrial_microscope", 49d, 0.94, 9d, 0d).Prop("medical_box", 51d, 0.94, 9d, 20d).Prop("trash_can", 33.4, 0d, 27d, 90d).Prop("industrial_storage_cart", 35.4, 0d, 22d, 90d);
            // Celas de contenção: três de cada lado do corredor central.
            b.Wall(32.2, -7d, 68d, -7d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { new Gap { A = 1.4, B = 3.4, Y1 = 2.6 }, new Gap { A = 16d, B = 20d, Y1 = 2.8 }, new Gap { A = 30d, B = 32d, Y1 = 2.6 } } });
            foreach (var s in new[] { -1d, 1d })
            {
                double x0 = s < 0d ? 38.6 : 55.6;
                double x1 = s < 0d ? 44.6 : 61.6;
                double front = s < 0d ? x1 : x0;
                for (double i = 0d; i < 4d; i++) b.Wall(x0, -9.4 - i * 6d, x1, -9.4 - i * 6d, 0d, H, "labSteel", new SolidOpts { T = 0.24, Gaps = i == 0d || i == 3d ? null : new[] { new Gap { A = 2.2, B = 3.8, Y1 = 2.3 } } });
                b.Wall(s < 0d ? x0 : x1, -27.4, s < 0d ? x0 : x1, -9.4, 0d, H, "labSteel", new SolidOpts { T = 0.24, Gaps = new[] { new Gap { A = 14d, B = 15.8, Y1 = 2.3 } } });
                for (double i = 0d; i < 3d; i++)
                {
                    double z = -12.4 - i * 6d;
                    b.Wall(front, z - 3d, front, z + 3d, 0d, H, "labSteel", new SolidOpts { T = 0.24, Gaps = new[] { new Gap { A = 0.4, B = 3.4, Y0 = 0.8, Y1 = 2.8, Bare = true }, new Gap { A = 4d, B = 5.6, Y1 = 2.4 } } });
                    b.Deco(V(front, 1.8, z - 1.1), V(0.05, 2d, 3d), "glass", new SolidOpts { Unlit = true, CastShadow = false });
                    b.Deco(V(front - s * 0.16, 3.2, z), V(0.06, 0.12, 2.4), i == 1d ? "glowRed" : "glowCyan", new SolidOpts { Unlit = true, CastShadow = false });
                    double cx = (x0 + x1) / 2d + s * 1.4;
                    b.Cyl(V(cx, 0.15, z - 1.4), 1.7, 0.3, "metalFlat", new SolidOpts { Tint = 0x5d676b });
                    b.Cyl(V(cx, 1.6, z - 1.4), 1.4, 2.6, "glass", new SolidOpts { Collider = SolidCollider.World, Unlit = true, CastShadow = false });
                    b.Cyl(V(cx, 1.6, z - 1.4), 0.5, 2.2, i == 1d ? "glowRed" : "glowCyan", new SolidOpts { Collider = SolidCollider.None, Unlit = true, CastShadow = false, Tint = i == 1d ? 0xa03020 : 0x3f9fb8 });
                    b.Cyl(V(cx, 3d, z - 1.4), 1.7, 0.3, "metalFlat", new SolidOpts { Tint = 0x5d676b, Collider = SolidCollider.None });
                    b.Light(V((x0 + x1) / 2d, 3.6, z), i == 1d ? 0xff5a3c : 0x9fe0ff, 20d);
                }
            }
            foreach (var z in new[] { -13d, -21d })
            {
                b.Box(V(50d, 0.65, z), V(1.8, 1.3, 1.1), "paintedSteel", new SolidOpts { Tint = 0x8d9aa0 });
                b.Deco(V(50d, 0.9, z + 0.56), V(1.2, 0.06, 0.02), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false });
            }
            for (double i = 0d; i < 5d; i++) ServerRack(b, 47d + i * 0.74, -29.3, "s");
            LabBench(b, 34.4, -20d, 6d, false);
            b.Prop("drawer_cabinet", 67.4, 0d, -12d, -90d).Prop("steel_frame_shelves_01", 67.5, 0d, -16d, -90d).Prop("steel_frame_shelves_01", 67.5, 0d, -18d, -90d).Prop("medical_box", 34.4, 0.94, -21d, 90d).Prop("classic_laptop", 34.4, 0.94, -18.6, 90d).Prop("ammo_crate", 66.8, 0d, -28.6, 0d);
            // Corredor entre as duas alas.
            b.Crate(43d, 0d, 0d, 1.2, 0.2).Crate(57d, 0d, 1.6, 1.3, 0.1);
            b.Prop("concrete_road_barrier_02", 50d, 0d, 0.4, 90d).Prop("industrial_storage_cart", 61d, 0d, -4.6, 10d).Prop("utility_box_02", 67.4, 0d, 2d, -90d).Prop("barrel_03", 66.9, 0d, 5.6, 0d);
            foreach (var x in new[] { 37d, 44d, 51d, 58d, 65d }) b.Tube(x, H, 0d, true, 0xe4f1ff, 32d);
            foreach (var z in new[] { -11d, -17d, -23d }) b.Tube(50d, H, z, false, 0xe4f1ff, 34d);
            foreach (var x in new[] { 35d, 65d }) foreach (var z in new[] { -13d, -25d }) b.Tube(x, H, z, false, 0xe4f1ff, 26d);
            b.Enemy(EnemyKind.Scout, "quar", 47d, 0d, 0d, 90d, new[] { (36d, 3d), (62d, 0d) }).Enemy(EnemyKind.Scout, "quar", 42.6, 0d, 20d, 90d, new[] { (42.6, 10.4), (42.6, 26d) }).Enemy(EnemyKind.Heavy, "quar", 50d, 0d, -10d, 180d, new[] { (50d, -9d), (50d, -25d) }).Enemy(EnemyKind.Scout, "quar", 63.6, 0d, -16d, 90d, new[] { (64d, -9d), (64d, -27d) }).Enemy(EnemyKind.Scout, "quar", 57.4, 0d, 20d, 90d, new[] { (57.4, 10.4), (57.4, 26d) }).Enemy(EnemyKind.Marksman, "quar", 53d, 0d, -26d, 180d);
            b.Pickup(PickupKind.Ammo, 66.6, 0d, 26d).Pickup(PickupKind.Health, 42d, 0d, -25.6).Pickup(PickupKind.Armor, 58.4, 0d, -14.4).Pickup(PickupKind.Ammo, 34d, 0d, -28.8);
        }

        /// <summary>Cais Morto: portaria, tanques de combustível e administração ao sul (x -28..44, z 42..98).</summary>
        public static void PortGate(LevelBuilder b)
        {
            b.Block(-28d, -4d, 42d, 44d, 0d, 98d, "asphaltWet");
            b.Block(-29d, -4d, 42d, -28d, 0.02, 98d, "concrete");
            b.Deco(V(-27.4, 0.012, 70d), V(0.3, 0.02, 56d), "flat", new SolidOpts { Tint = 0xd8b23a });
            b.Clip(-29.1, 0d, 42d, -28.7, 1.4, 98d);
            Fence(b, 44d, 42d, 44d, 98d);
            Fence(b, -28d, 98d, 44d, 98d);
            for (double z = 48d; z < 98d; z += 8d)
            {
                b.Cyl(V(-28.4, 0.3, z), 0.4, 0.6, "metalFlat", new SolidOpts { Tint = 0x2b2f30 });
                b.Cyl(V(-28.4, 0.62, z), 0.6, 0.12, "metalFlat", new SolidOpts { Tint = 0x2b2f30, Collider = SolidCollider.None });
            }
            // Pórtico da portaria com cabines.
            b.Block(14d, 5.2, 78d, 40d, 5.7, 88d, "paintedSteel", new SolidOpts { Tint = 0xb9bdb6 });
            b.Deco(V(27d, 5.45, 77.95), V(26.2, 0.6, 0.1), "paintedSteel", new SolidOpts { Tint = 0x9c3f2c });
            b.Deco(V(27d, 5.45, 88.05), V(26.2, 0.6, 0.1), "paintedSteel", new SolidOpts { Tint = 0x9c3f2c });
            foreach (var x in new[] { 15d, 23d, 31d, 39d }) foreach (var z in new[] { 79.4, 86.6 }) b.Box(V(x, 2.6, z), V(0.4, 5.2, 0.4), "paintedSteel", new SolidOpts { Tint = 0x5a6360 });
            foreach (var x in new[] { 19d, 27d, 35d })
            {
                b.Box(V(x, 0.12, 83d), V(2.2, 0.24, 8d), "concrete");
                b.Box(V(x, 0.8, 83d), V(1.6, 1.15, 2.6), "paintedSteel", new SolidOpts { Tint = 0x2f5676 });
                b.Deco(V(x, 1.95, 83d), V(1.5, 1.15, 2.5), "glass", new SolidOpts { Unlit = true, CastShadow = false });
                b.Deco(V(x, 2.6, 83d), V(1.9, 0.16, 3d), "paintedSteel", new SolidOpts { Tint = 0xd8d8d0 });
                b.Deco(V(x - 3.6, 1.05, 80d), V(4.6, 0.1, 0.1), "flat", new SolidOpts { Tint = 0xd84a2a });
                b.Light(V(x - 4d, 5d, 83d), 0xffe2b8, 50d, new LightOpts { Spot = true, Angle = 70d, Range = 10d });
            }
            Truck(b, 23.1, 68.4, true);
            Truck(b, 14d, 60d, true);
            Truck(b, 5.6, 86d, false, false);
            // Tanques com bacia de contenção.
            foreach (var (x, z) in new[] { (-20d, 56d), (-9d, 56d), (-20d, 67d), (-9d, 67d) })
            {
                b.Cyl(V(x, 3.4, z), 7.4, 6.8, "paintedSteel", new SolidOpts { Tint = 0xc4c6bd });
                b.Cyl(V(x, 6.95, z), 7.7, 0.3, "metalFlat", new SolidOpts { Tint = 0x8a8f8c, Collider = SolidCollider.None });
                b.Cyl(V(x, 1.4, z), 7.46, 0.4, "paintedSteel", new SolidOpts { Tint = 0x9c3f2c, Collider = SolidCollider.None });
            }
            b.Wall(-26d, 50.4, -3d, 50.4, 0d, 0.9, "concrete", new SolidOpts { Gaps = new[] { new Gap { A = 9.6, B = 13d } } });
            b.Wall(-26d, 72.6, -3d, 72.6, 0d, 0.9, "concrete", new SolidOpts { Gaps = new[] { new Gap { A = 9.6, B = 13d } } });
            b.Wall(-3d, 50.4, -3d, 72.6, 0d, 0.9, "concrete", new SolidOpts { Gaps = new[] { new Gap { A = 9d, B = 13d } } });
            b.Wall(-26d, 50.4, -26d, 72.6, 0d, 0.9, "concrete", new SolidOpts { Gaps = new[] { new Gap { A = 9d, B = 13d } } });
            b.Pipe(V(-20d, 0.5, 61.5), V(-9d, 0.5, 61.5), 0.3, 0xb08032);
            b.Pipe(V(-3d, 4.6, 61.5), V(16d, 4.6, 61.5), 0.36, 0xb08032);
            b.Pipe(V(-3d, 5.1, 61.5), V(16d, 5.1, 61.5), 0.24, 0x8a8f8c);
            foreach (var x in new[] { -2.6, 5d, 9.6 }) b.Box(V(x, 2.3, 61.5), V(0.24, 4.6, 0.24), "paintedSteel", new SolidOpts { Tint = 0x5a6360 });
            // Administração: entrável.
            b.Floor(30d, 46d, 43.6, 62d, "tilesFloor", 0.04, 0.04);
            b.Room(30d, 46d, 43.6, 62d, 0.04, 3.4, "plaster", new RoomGaps { W = new[] { new Gap { A = 1.4, B = 4.4, Y0 = 1d, Y1 = 2.4 }, new Gap { A = 7d, B = 8.8, Y1 = 2.4 }, new Gap { A = 11d, B = 14.4, Y0 = 1d, Y1 = 2.4 } }, N = new[] { new Gap { A = 6d, B = 7.8, Y1 = 2.4 } }, S = new[] { new Gap { A = 2d, B = 6d, Y0 = 1d, Y1 = 2.4 }, new Gap { A = 8d, B = 9.8, Y1 = 2.4 } } }, new SolidOpts { T = 0.25 });
            b.Block(29.6, 3.44, 45.6, 43.9, 3.7, 62.4, "concrete");
            b.Wall(30.2, 53d, 43.5, 53d, 0.04, 3.4, "plasterClean", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 3d, B = 4.6, Y1 = 2.3 }, new Gap { A = 8d, B = 11d, Y0 = 1d, Y1 = 2.2 } } });
            b.Prop("metal_office_desk", 35d, 0.04, 49d, 0d).Prop("classic_laptop", 35d, 0.83, 49d, 0d).Prop("metal_office_desk", 40.6, 0.04, 58d, 90d).Prop("drawer_cabinet", 42.9, 0.04, 49d, -90d).Prop("steel_frame_shelves_01", 42.9, 0.04, 55d, -90d).Prop("television_02", 40.6, 0.83, 58.4, 90d).Prop("trash_can", 31d, 0.04, 61d, 90d);
            b.Tube(37d, 3.42, 49.6, true, 0xffe6c4, 28d);
            b.Tube(37d, 3.42, 57.6, true, 0xffe6c4, 28d);
            // Cobertura.
            b.Container(-1d, 0d, 80d, 0x9c3f2c, new ContainerOpts());
            b.Container(-1d, 2.6, 80d, 0x2f6b6b, new ContainerOpts());
            b.Container(-12d, 0d, 82d, 0x2f5676, new ContainerOpts { Open = true });
            b.Container(-20d, 0d, 86d, 0xb08032, new ContainerOpts { AlongZ = true });
            b.Container(5d, 0d, 50d, 0x47684a, new ContainerOpts { AlongZ = true });
            b.Container(8d, 0d, 71d, 0x868b88, new ContainerOpts());
            foreach (var (x, z, r) in new[] { (30d, 74d, 0d), (32d, 74.2, 5d), (17d, 74d, 4d), (10d, 79d, 90d), (-6d, 90d, 0d), (-8d, 90.3, 4d), (24d, 48d, 92d), (24d, 50d, 88d), (0d, 66d, 90d) }) b.Prop("concrete_road_barrier_02", x, 0d, z, r);
            Sandbags(b, 24.6, 58.6, 3.1, true);
            Sandbags(b, 9d, 46.4, 3.1, true);
            Sandbags(b, -16d, 77d, 3.1, true);
            b.Crate(40d, 0d, 66d, 1.3, 0.2).Crate(41.3, 0d, 66.4, 1.1, 0d).Crate(18.4, 0d, 52d, 1.3, 0.3).Crate(-24d, 0d, 78d, 1.3, 0.1).Crate(11.4, 0d, 92d, 1.3, 0.2).Crate(2d, 0d, 74.6, 1.2, 0.2);
            b.Prop("covered_car", 36d, 0d, 70d, 90d).Prop("covered_car", 40.4, 0d, 76d, 5d).Prop("barrel_01", -1.6, 0d, 53d, 0d).Prop("barrel_03", -1.4, 0d, 54d, 0d).Prop("barrel_01", 28.6, 0d, 47.4, 0d).Prop("old_tyre", 12d, 0d, 54.6, 0d).Prop("utility_box_01", 29.4, 0d, 60.6, -90d).Prop("trashbag", 43d, 0d, 64d, 0d).Prop("small_lpg_tank", -24.6, 0d, 49d, 0d);
            Mast(b, 10d, 76d, 9d);
            Mast(b, -14.5, 74.8, 9d);
            Mast(b, 27d, 64d, 9d);
            Mast(b, 1d, 47d, 9d);
            Mast(b, 38d, 93d, 9d);
            b.Enemy(EnemyKind.Scout, "portaria", 17.6, 0d, 72d, 180d, new[] { (10d, 73.4), (28d, 75.4) }).Enemy(EnemyKind.Scout, "portaria", -6d, 0d, 85d, -90d, new[] { (-16d, 90d), (2d, 90d) }).Enemy(EnemyKind.Heavy, "portaria", 18.4, 0d, 56d, 180d, new[] { (18.4, 65d), (18.8, 47d) }).Enemy(EnemyKind.Scout, "portaria", -14.4, 0d, 61.6, 180d, new[] { (-14.5, 53d), (-14.5, 70d) }).Enemy(EnemyKind.Scout, "portaria", 36d, 0.04, 56d, 90d, new[] { (33d, 60d), (38d, 55d) }).Enemy(EnemyKind.Marksman, "portaria", 1.4, 0d, 57d, 180d);
            b.Pickup(PickupKind.Ammo, -12d, 0.1, 82d).Pickup(PickupKind.Health, 42d, 0.04, 60.6).Pickup(PickupKind.Armor, -23.6, 0d, 61.6).Pickup(PickupKind.Ammo, 32d, 0.04, 47.4);
        }

        /// <summary>Cais Morto: prancha de embarque e convés do navio (y 3.35).</summary>
        public static void ShipDeck(LevelBuilder b)
        {
            double y = 3.35;
            b.Clip(-52d, 3.15, -34d, -31d, y, 36d, SolidCollider.World);
            b.Block(-31d, -0.3, 17d, -28.9, 0d, 19.6, "grate");
            b.Rail(-31d, 19.6, -29d, 19.6, 0d);
            b.Stairs(-30d, 17d, "-z", 1.5, 0d, y, 6.6, "grate", new StairOpts { Rail = true });
            b.Block(-31d, y - 0.2, 7.6, -29.1, y, 10.4, "grate");
            b.Rail(-31d, 7.6, -29.1, 7.6, y);
            b.Rail(-29.1, 7.6, -29.1, 10.4, y);
            b.Rail(-31.2, -33.8, -31.2, 7.6, y, 0xb9b6a8);
            b.Rail(-31.2, 10.4, -31.2, 35.8, y, 0xb9b6a8);
            b.Rail(-51.7, -33.8, -51.7, 35.8, y, 0xb9b6a8);
            b.Rail(-51.7, -33.8, -31.2, -33.8, y, 0xb9b6a8);
            b.Rail(-51.7, 35.8, -31.2, 35.8, y, 0xb9b6a8);
            b.Box(V(-45d, y + 0.6, 14.4), V(2.4, 1.2, 1.6), "paintedSteel", new SolidOpts { Tint = 0x8f3324 });
            b.Box(V(-37.4, y + 0.6, 16.4), V(1.6, 1.2, 2.4), "paintedSteel", new SolidOpts { Tint = 0x8f3324 });
            b.Cyl(V(-49.4, y + 0.55, 12.4), 1.4, 1.1, "metalFlat", new SolidOpts { Tint = 0x3a3e40 });
            foreach (var (x, z) in new[] { (-34d, -30d), (-48d, -31d) })
            {
                b.Cyl(V(x, y + 0.5, z), 1.2, 1d, "metalFlat", new SolidOpts { Tint = 0x3a3e40 });
                b.Box(V(x, y + 0.4, z + 1.6), V(1.6, 0.8, 0.8), "paintedSteel", new SolidOpts { Tint = 0x8f3324 });
            }
            b.Crate(-33.4, y, 0d, 1.2, 0.1).Crate(-33.6, y, -14d, 1.2, 0.3);
            b.Prop("lifebuoy", -41.5, y + 1.4, 19.8, 180d).Prop("barrel_01", -34d, y, 18.8, 0d).Prop("ammo_crate", -47d, y, 19d, 0d);
            foreach (var x in new[] { -47d, -36d })
            {
                b.Deco(V(x, y + 4.3, 19.9), V(1d, 0.2, 0.3), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false });
                b.Light(V(x, y + 4d, 19.2), 0xffcf94, 120d, new LightOpts { Spot = true, Dir = V(0d, -1d, -0.35), Angle = 66d, Range = 16d });
            }
            b.Enemy(EnemyKind.Scout, "navio", -41.4, y, 13d, 180d, new[] { (-49d, 16d), (-34d, 13d) }).Enemy(EnemyKind.Scout, "navio", -33.4, y, -6d, 180d, new[] { (-33.4, -24d), (-33.4, 4d) }).Enemy(EnemyKind.Heavy, "navio", -42d, y, 17d, 180d).Enemy(EnemyKind.Scout, "navio", -50d, y, 0d, 180d, new[] { (-50d, -28d), (-50d, 9d) }).Enemy(EnemyKind.Marksman, "navio", -41.4, y, -31.4, 0d);
            b.Pickup(PickupKind.Health, -50d, y, 18.6).Pickup(PickupKind.Ammo, -34d, y, 15d);
        }
    }
}
