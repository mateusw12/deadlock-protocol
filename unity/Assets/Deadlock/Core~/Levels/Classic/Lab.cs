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
    public static class ClassicLab
    {
        /// <summary>Fase 4: complexo de pesquisa, branco e frio, com o núcleo no átrio central.</summary>
        public static LevelDef Lab()
        {
            Reseed(53d);
            var b = new LevelBuilder();
            double H = 3.6;
            var W = "labWall";
            b.Floor(-32d, -30d, 32d, 28d, "labFloor");
            // Casca externa.
            b.Room(-32d, -30d, 32d, 28d, 0d, H, "concrete", new RoomGaps { S = new[] { new Gap { A = 30d, B = 34d, Y1 = 2.8 } }, E = new[] { new Gap { A = 17.6, B = 19.6, Y1 = 2.5 }, new Gap { A = 43d, B = 45d, Y1 = 2.5 } } }, new SolidOpts { T = 0.4 });
            // Teto baixo com vão do átrio (x -9..9, z -9..11).
            b.Block(-32.2, H, 11d, 32.2, H + 0.25, 28.2, W);
            b.Block(-32.2, H, -30.2, 32.2, H + 0.25, -9d, W);
            b.Block(-32.2, H, -9d, -9d, H + 0.25, 11d, W);
            b.Block(9d, H, -9d, 32.2, H + 0.25, 11d, W);
            b.Room(-9d, -9d, 9d, 11d, H + 0.25, 4d, "labSteel", new RoomGaps());
            b.Block(-9.2, 7.85, -9.2, 9.2, 8.1, 11.2, "concreteDark");
            // Eclusa e recepção sul.
            b.Wall(-7d, 17d, -7d, 28d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { new Gap { A = 3d, B = 5d, Y1 = 2.4 } } });
            b.Wall(7d, 17d, 7d, 28d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { new Gap { A = 3d, B = 5d, Y1 = 2.4 } } });
            b.Wall(-7d, 17d, 7d, 17d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { new Gap { A = 5.5, B = 8.5, Y1 = 2.6 } } });
            b.Box(V(0d, 0.55, 20.6), V(4.4, 1.1, 0.8), "flat", new SolidOpts { Tint = 0xdfe6e8 });
            b.Deco(V(0d, 1.13, 20.6), V(4.6, 0.06, 1d), "flat", new SolidOpts { Tint = 0x2c3438 });
            b.Deco(V(0d, 0.5, 21.02), V(4.2, 0.05, 0.02), "glowCyan", new SolidOpts { Unlit = true, CastShadow = false });
            b.Prop("classic_laptop", -1d, 1.16, 20.6, 180d);
            // Corredor sul (z 11..17) e alas.
            Gap door(double a, double w = 1.8) => (new Gap { A = a, B = a + w, Y1 = 2.4 });
            b.Wall(-32d, 17d, -7d, 17d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(5d), door(17d) } });
            b.Wall(7d, 17d, 32d, 17d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(4d), door(17d) } });
            b.Wall(-32d, 11d, -9d, 11d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(4.5), new Gap { A = 9d, B = 15d, Y0 = 1d, Y1 = 2.4 }, door(17.5) } });
            b.Wall(9d, 11d, 32d, 11d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(3.5), new Gap { A = 8d, B = 14d, Y0 = 1d, Y1 = 2.4 }, door(17d) } });
            b.Wall(-9d, 11d, 9d, 11d, 0d, H, "labSteel", new SolidOpts { T = 0.3, Gaps = new[] { new Gap { A = 7.5, B = 10.5, Y1 = 2.8 } } });
            // Sala de segurança (sudoeste) e vestiário/depósito (sudeste).
            b.Wall(-20d, 17d, -20d, 28d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(7d) } });
            b.Wall(20d, 17d, 20d, 28d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(7d) } });
            Workstation(b, -28d, 26.6, 180d);
            Workstation(b, -24.5, 26.6, 180d);
            for (double i = 0d; i < 3d; i++) ServerRack(b, -31.2, 19d + i * 0.75, "e");
            for (double i = 0d; i < 6d; i++) b.Deco(V(-29.6 + i * 1.05, 2.3, 27.74), V(0.95, 0.58, 0.04), i % 3d == 1d ? "glowCyan" : "flat", new SolidOpts { Unlit = true, Tint = i % 3d == 1d ? 0x87b4c4 : 0x11181b, CastShadow = false });
            b.Prop("drawer_cabinet", -17d, 0d, 27.4, 180d).Prop("metal_office_desk", -12d, 0d, 26d, 180d).Prop("classic_laptop", -12d, 0.79, 26d, 160d).Prop("steel_frame_shelves_01", -9.6, 0d, 27.4, 180d).Prop("trash_can", -8d, 0d, 18d, 200d);
            for (double i = 0d; i < 4d; i++) b.Prop("steel_frame_shelves_01", 23d + i * 1.3, 0d, 27.4, 180d);
            b.Crate(29.5, 0d, 25d, 1.1, 0.2).Crate(29.6, 0d, 23.6, 1d, -0.1).Prop("industrial_storage_cart", 22.4, 0d, 21d, 80d).Prop("ammo_crate", 30.8, 0d, 19d, 90d);
            b.Prop("barrel_03", 9d, 0d, 27d, 0d).Prop("barrel_03", 9.8, 0d, 26.9, 50d).Prop("small_lpg_tank", 11d, 0d, 27.3, 0d).Prop("industrial_storage_cart", 15d, 0d, 26.6, 0d).Prop("worn_metal_rack", 18.8, 0d, 27.3, 180d);
            // Ala oeste: laboratórios úmidos.
            b.Wall(-9d, -9d, -9d, 11d, 0d, H, "labSteel", new SolidOpts { T = 0.3, Gaps = new[] { new Gap { A = 8.6, B = 11.2, Y1 = 2.6 } } });
            b.Wall(-32d, 1d, -13d, 1d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(3d), new Gap { A = 7.5, B = 14.5, Y0 = 1d, Y1 = 2.4 } } });
            b.Wall(-13d, -9d, -13d, 11d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(4d), new Gap { A = 7d, B = 9.4, Y0 = 1d, Y1 = 2.4 }, new Gap { A = 12.4, B = 14.4, Y1 = 2.4 } } });
            LabBench(b, -25d, 6.4, 6d);
            LabBench(b, -18d, 6.4, 3.4);
            LabBench(b, -24d, -3.8, 6d);
            LabBench(b, -17.2, -4d, 3d, false);
            foreach (var (x, z, r) in new[] { (-26.5, 6.4, 0d), (-18.5, 6.4, 30d), (-25d, -3.8, 180d) }) b.Prop("industrial_microscope", x, 0.94, z, r);
            b.Prop("classic_laptop", -23.6, 0.94, 6.4, 170d).Prop("medical_box", -17.4, 0.94, 6.3, 20d).Prop("classic_laptop", -22.4, 0.94, -3.8, 0d).Prop("medical_box", -17.2, 0.94, -4.6, 90d);
            for (double i = 0d; i < 4d; i++)
            {
                double z = -7.6 + i * 1.9;
                b.Cyl(V(-30.6, 1.35, z), 1.1, 2.2, "glass", new SolidOpts { Collider = SolidCollider.World, Unlit = true, CastShadow = false });
                b.Cyl(V(-30.6, 0.13, z), 1.3, 0.26, "metalFlat", new SolidOpts { Tint = 0x5d676b, Collider = SolidCollider.None });
                b.Cyl(V(-30.6, 2.58, z), 1.3, 0.3, "metalFlat", new SolidOpts { Tint = 0x5d676b, Collider = SolidCollider.None });
                b.Cyl(V(-30.6, 1.3, z), 0.4, 1.7, "glowCyan", new SolidOpts { Collider = SolidCollider.None, Unlit = true, CastShadow = false, Tint = 0x3f9fb8 });
            }
            b.Light(V(-29.4, 1.6, -4.5), 0x5fd8ff, 16d);
            // Ala leste: servidores ao norte, escritórios ao sul.
            b.Wall(9d, -9d, 9d, 11d, 0d, H, "labSteel", new SolidOpts { T = 0.3, Gaps = new[] { new Gap { A = 8.6, B = 11.2, Y1 = 2.6 } } });
            b.Wall(13d, 1d, 32d, 1d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(13d) } });
            b.Wall(13d, -9d, 13d, 11d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(4d), new Gap { A = 12.4, B = 14.4, Y1 = 2.4 }, new Gap { A = 15.2, B = 19d, Y0 = 1d, Y1 = 2.4 } } });
            foreach (var z in new[] { -6.6, -3.6, -0.7 }) for (double i = 0d; i < 9d; i++) if (z != -0.7 || i > 2d) ServerRack(b, 18.2 + i * 0.74, z, z == -3.6 ? "n" : "s");
            for (double i = 0d; i < 6d; i++) ServerRack(b, 31.3, -7.6 + i * 0.74, "w");
            Workstation(b, 17d, 8.6, 0d);
            Workstation(b, 21.4, 8.6, 0d);
            Workstation(b, 17d, 4d, 180d);
            Workstation(b, 21.4, 4d, 180d);
            Workstation(b, 28d, 9.4, 0d);
            b.Prop("drawer_cabinet", 31.5, 0d, 5d, -90d).Prop("drawer_cabinet", 31.5, 0d, 3.8, -90d);
            foreach (var x in new[] { 19.2, 25d }) b.Box(V(x, 0.75, 6.3), V(0.08, 1.5, 4.4), "cladding", new SolidOpts { Tint = 0xa9b8be });
            // Núcleo no átrio.
            b.Cyl(V(0d, 0.3, 1d), 5.2, 0.6, "paintedSteel", new SolidOpts { Tint = 0x6d7a80 });
            b.Cyl(V(0d, 1.2, 1d), 3.4, 1.4, "metalFlat", new SolidOpts { Tint = 0x3c464b });
            b.Cyl(V(0d, 4d, 1d), 1.5, 4.4, "glowCyan", new SolidOpts { Unlit = true, CastShadow = false, Collider = SolidCollider.World, Tint = 0x4fb4d8 });
            for (double i = 0d; i < 6d; i++)
            {
                double a = (i / 6d) * Math.PI * 2d;
                b.Deco(V(Math.Sin(a) * 1.35, 4d, 1d + Math.Cos(a) * 1.35), V(0.16, 4.6, 0.3), "metalFlat", new SolidOpts { Ry = a, Tint = 0x2f383c });
            }
            foreach (var y in new[] { 2.1, 3.4, 4.8, 6.2 }) b.Cyl(V(0d, y, 1d), 3d, 0.18, "metalFlat", new SolidOpts { Tint = 0x4a565b, Collider = SolidCollider.None });
            b.Cyl(V(0d, 7.1, 1d), 3.6, 1.6, "paintedSteel", new SolidOpts { Tint = 0x6d7a80, Collider = SolidCollider.None });
            foreach (var s in new[] { -1d, 1d }) { b.Pipe(V(s * 1.6, 6.9, 1d), V(s * 8.9, 6.9, 1d), 0.6, 0x8b989d); b.Pipe(V(s * 1.2, 6.2, 1d), V(s * 8.9, 6.2, 1d), 0.24, 0xc8641e); }
            foreach (var (x, z) in new[] { (-6d, -5.6), (6d, -5.6), (-6d, 7.6), (6d, 7.6) })
            {
                b.Box(V(x, 0.65, z), V(1.8, 1.3, 1.1), "paintedSteel", new SolidOpts { Tint = 0x8d9aa0 });
                b.Deco(V(x, 1.34, z), V(1.6, 0.08, 0.9), "rubber");
                b.Deco(V(x, 0.9, z + (z > 0d ? 0.56 : -0.56)), V(1.2, 0.06, 0.02), "glowAmber", new SolidOpts { Unlit = true, CastShadow = false });
            }
            b.Box(V(-4.6, 0.6, 1d), V(0.5, 1.2, 2.2), "paintedSteel", new SolidOpts { Tint = 0x8d9aa0 });
            b.Box(V(4.6, 0.6, 1d), V(0.5, 1.2, 2.2), "paintedSteel", new SolidOpts { Tint = 0x8d9aa0 });
            // Faixas do piso.
            foreach (var s in new[] { -1d, 1d })
            {
                b.Deco(V(s * 4.4, 0.006, 14d), V(0.12, 0.012, 5.8), "flat", new SolidOpts { Tint = 0xc8641e });
                b.Deco(V(s * 2.9, 0.006, -7d), V(0.12, 0.012, 3.6), "flat", new SolidOpts { Tint = 0xc8641e });
            }
            // Corredor norte e hangar de carga.
            b.Wall(-32d, -9d, -9d, -9d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(5d), door(20d) } });
            b.Wall(9d, -9d, 32d, -9d, 0d, H, W, new SolidOpts { T = 0.2, Gaps = new[] { door(1.2), door(16d) } });
            b.Wall(-9d, -9d, 9d, -9d, 0d, H, "labSteel", new SolidOpts { T = 0.3, Gaps = new[] { new Gap { A = 7.5, B = 10.5, Y1 = 2.8 } } });
            b.Wall(-32d, -14d, 32d, -14d, 0d, H, "concrete", new SolidOpts { T = 0.25, Gaps = new[] { door(10d, 2d), new Gap { A = 30d, B = 34d, Y1 = 2.8 }, door(51d, 2d) } });
            b.Wall(-14d, -30d, -14d, -14d, 0d, H, "concrete", new SolidOpts { T = 0.25, Gaps = new[] { door(4d, 2d) } });
            b.Wall(14d, -30d, 14d, -14d, 0d, H, "concrete", new SolidOpts { T = 0.25, Gaps = new[] { door(4d, 2d) } });
            b.Crate(-8d, 0d, -18d, 1.3, 0.1).Crate(-8d, 1.3, -18d, 1d, 0.4).Crate(-9.6, 0d, -19d, 1.2, -0.2).Crate(8.4, 0d, -19.4, 1.3, 0.2).Crate(9.8, 0d, -18.2, 1.2, 0.1);
            b.Prop("concrete_road_barrier_02", -2.2, 0d, -20d, 0d).Prop("concrete_road_barrier_02", 2.6, 0d, -22.6, 5d);
            b.Prop("barrel_01", -12.8, 0d, -28.6, 0d).Prop("barrel_01", -12d, 0d, -28.9, 60d).Prop("barrel_03", -12.5, 0d, -27.8, 60d).Prop("wooden_military_crate", 12d, 0d, -28.4, 10d).Prop("ammo_crate", 12d, 0.47, -28.4, 5d).Prop("portable_generator", 11.6, 0d, -16d, 200d);
            for (double i = 0d; i < 5d; i++) b.Prop("steel_frame_shelves_03", -30.6, 0d, -28d + i * 2.6, 90d);
            b.Crate(-22d, 0d, -22d, 1.3, 0.2).Crate(-20.4, 0d, -21.6, 1.2, 0d);
            b.Prop("industrial_storage_cart", -17.4, 0d, -26.4, 20d);
            for (double i = 0d; i < 4d; i++)
            {
                b.Cyl(V(20d + i * 3d, 1.3, -27.6), 1.8, 2.6, "paintedSteel", new SolidOpts { Tint = 0xb9c4c8 });
                b.Deco(V(20d + i * 3d, 2.75, -27.6), V(0.3, 0.4, 0.3), "metalFlat", new SolidOpts { Tint = 0xc8641e });
            }
            b.Prop("utility_box_02", 31.4, 0d, -20d, -90d).Prop("utility_box_01", 31.4, 0d, -21.4, -90d);
            b.Crate(21d, 0d, -19.6, 1.2, 0.3);
            b.Block(-3d, 0d, -29.95, 3d, 3d, -29.6, "shutter", new SolidOpts { Collider = SolidCollider.None });
            b.Deco(V(0d, 3.1, -29.6), V(6.4, 0.25, 0.3), "paintedSteel", new SolidOpts { Tint = 0xd0a020 });
            // Dutos e sinalização.
            foreach (var z in new[] { 16.6, -9.6 }) b.Pipe(V(-31.6, 3.3, z), V(31.6, 3.3, z), 0.3, 0xaab4b8);
            foreach (var x in new[] { -31.4, 31.4 }) b.Prop("security_camera_01", x * 0.985, 2.9, 14d, x > 0d ? -120d : 120d);
            foreach (var (x, z) in new[] { (-6.8, 23d), (6.8, 18.4), (-20d, 14d), (20d, 14d) }) b.Deco(V(x, 3.3, z), V(0.3, 0.14, 0.3), "glowRed", new SolidOpts { Unlit = true, CastShadow = false });
            int cool = 0xe4f1ff;
            foreach (var x in new[] { -27d, -20d, -13d, -4d, 4d, 13d, 20d, 27d }) b.Tube(x, H, 14d, true, cool, 24d, 1.8, new LightOpts { Flicker = Rnd() < 0.15 });
            foreach (var x in new[] { -27d, -18d, -10d, 0d, 10d, 18d, 27d }) b.Tube(x, H, -11.5, true, x % 4d == 2d ? 0xff3420 : cool, 22d);
            foreach (var (x, z) in new[] { (-3.5, 23d), (3.5, 23d), (-26d, 23d), (-14d, 22d), (14d, 22d), (26d, 22d), (-27d, 6d), (-18d, 6d), (-27d, -4d), (-18d, -4d), (17d, 6d), (23d, 6d), (29d, 6d) }) b.Tube(x, H, z, true, cool, 28d);
            foreach (var (x, z) in new[] { (18d, -5d), (26d, -5d) }) b.Tube(x, H, z, true, 0x7fc8ff, 24d);
            foreach (var (x, z) in new[] { (-8d, -18d), (8d, -18d), (-6d, -26d), (6d, -26d), (-23d, -22d), (23d, -22d) }) b.Tube(x, H, z, false, 0xffe2b8, 34d);
            foreach (var (x, z) in new[] { (-6d, -6d), (6d, -6d), (-6d, 8d), (6d, 8d) }) b.Tube(x, 7.8, z, false, cool, 46d);
            foreach (var y in new[] { 2.8, 5d }) foreach (var (dx, dz) in new[] { (1.6, 0d), (-1.6, 0d), (0d, 1.6), (0d, -1.6) }) b.Light(V(dx, y, 1d + dz), 0x4fc4f0, 22d);
            b.Light(V(0d, 6.5, -5d), 0x9fe0ff, 40d, new LightOpts { Spot = true, Dir = V(0d, -1d, 0.1), Angle = 62d, Range = 12d, Realtime = true });
            b.Enemy(EnemyKind.Scout, "start", -8.5, 0d, 14d, 90d, new[] { (-10d, 14d), (10d, 14d) }).Enemy(EnemyKind.Scout, "start", -26d, 0d, 14d, 180d, new[] { (-28d, 14d), (-14d, 14d) }).Enemy(EnemyKind.Scout, "start", 25d, 0d, 14d, 180d, new[] { (28d, 14d), (14d, 14d) }).Enemy(EnemyKind.Heavy, "start", -24d, 0d, 21d, 0d, new[] { (-28d, 22d), (-22d, 20d) });
            b.Enemy(EnemyKind.Scout, "start", -22d, 0d, 3d, 180d, new[] { (-28d, 3.4), (-15d, 3.4) }).Enemy(EnemyKind.Scout, "start", 23.2, 0d, 3d, 180d, new[] { (23d, 2.4), (15d, 6.4) }).Enemy(EnemyKind.Scout, "start", 11d, 0d, -4d, 180d, new[] { (11d, 8d), (11d, -7d) }).Enemy(EnemyKind.Marksman, "start", -11d, 0d, -7.4, 180d);
            b.Enemy(EnemyKind.Heavy, "core", -7d, 0d, -7d, 180d).Enemy(EnemyKind.Scout, "core", 6d, 0d, 4d, 90d).Enemy(EnemyKind.Scout, "core", -6d, 0d, 5d, -90d).Enemy(EnemyKind.Scout, "core", 0d, 0d, -6d, 180d, new[] { (-6d, -7.6), (6d, -7.6) });
            b.Enemy(EnemyKind.Scout, "w1", -22d, 0d, -11.5, 180d, null, true).Enemy(EnemyKind.Scout, "w1", 22d, 0d, -11.5, 180d, null, true).Enemy(EnemyKind.Scout, "w1", 0d, 0d, -16.5, 180d, null, true);
            b.Enemy(EnemyKind.Heavy, "w2", 1.4, 0d, -17.4, 180d, null, true).Enemy(EnemyKind.Scout, "w2", -28d, 0d, 14d, 180d, null, true).Enemy(EnemyKind.Scout, "w2", 28d, 0d, 14d, 180d, null, true);
            b.Enemy(EnemyKind.Heavy, "w3", -5d, 0d, -24d, 180d, null, true).Enemy(EnemyKind.Marksman, "w3", 6d, 0d, -26d, 180d, null, true).Enemy(EnemyKind.Scout, "w3", 11d, 0d, -23d, 180d, null, true);
            b.Pickup(PickupKind.Ammo, -30.5, 0d, 25d).Pickup(PickupKind.Armor, 30.5, 0d, 26.8).Pickup(PickupKind.Health, -29.6, 0d, 9.6).Pickup(PickupKind.Ammo, 29.4, 0d, -8d).Pickup(PickupKind.Ammo, -5d, 0d, 9.8).Pickup(PickupKind.Health, 5d, 0d, 9.8).Pickup(PickupKind.Armor, -29d, 0d, -8d);
            Garage(b);
            ContainmentWing(b);
            LabDetails(b);
            LabClutter(b);
            return b.Build(new LevelDef { Index = 3,
                Id = "lab",
                Name = "Complexo Ícaro",
                Place = "Subsolo da Hélix · 03h30",
                Briefing = "É aqui que a carga vira arma. Entre pela garagem, passe pela sala de segurança, desligue a quarentena na ala leste e copie os dados do núcleo.",
                BoundsMin = V(-33d, -2d, -31d), BoundsMax = V(69d, 9d, 67d),
                Env = new LevelEnv { Hdri = "machine_shop_02",
                Sky = null,
                SkyRotation = 0f,
                SkyIntensity = 0f,
                EnvIntensity = 0.35f,
                HasSun = false,
                FogColor = 0x182126, FogNear = (float)16d, FogFar = (float)90d,
                Background = 0x0a1013,
                Exposure = 1.05f,
                Fill = 0.36f,
                Particles = "none",
                Reverb = 0.9f,
                Ambience = "lab" },
                Objectives = new List<ObjectiveDef> { new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Libere o acesso na sala de segurança", Terminals = new List<string> { "acesso" }, Spawn = new List<string> {  }, Reward = 250 },
                    new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Desligue a quarentena na ala leste", Terminals = new List<string> { "quarentena" }, Spawn = new List<string> { "quar" }, Reward = 280 },
                    new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Conecte-se ao núcleo", Terminals = new List<string> { "nucleo" }, Spawn = new List<string> { "core" }, Reward = 300 },
                    new ObjectiveDef { Type = ObjectiveType.Defend, Label = "Proteja a cópia dos dados", Seconds = 55f, Zone = new Zone { P = V(0d, 0d, 1d), R = 13f }, Waves = new List<WaveDef> { new WaveDef { At = 1f, Group = "w1" }, new WaveDef { At = 18f, Group = "w2" }, new WaveDef { At = 36f, Group = "w3" } }, Reward = 400 },
                    new ObjectiveDef { Type = ObjectiveType.Reach, Label = "Saia pela doca de carga", Zone = new Zone { P = V(0d, 0d, -27.2), R = 2.6f }, Reward = 100 } },
                Terminals = new List<TerminalDef> { new TerminalDef { Id = "acesso", Label = "Controle de acesso", P = V(-22d, 0d, 27.4), Yaw = 0f, HoldSeconds = 2.5f },
                    new TerminalDef { Id = "quarentena", Label = "Controle de quarentena", P = V(50d, 0d, -28.4), Yaw = 0f, HoldSeconds = 3f },
                    new TerminalDef { Id = "nucleo", Label = "Núcleo", P = V(0d, 0d, 5.4), Yaw = (float)(Math.PI), HoldSeconds = 3.5f } },
                Gates = new List<GateDef> { new GateDef { P = V(0d, 1.4, 11d), S = V(3d, 2.8, 0.2), Mat = "paintedSteel", Tint = 0xd0783a, OpensOn = 1 },
                    new GateDef { P = V(-9d, 1.3, 0.9), S = V(0.2, 2.6, 2.6), Mat = "paintedSteel", Tint = 0xd0783a, OpensOn = 1 },
                    new GateDef { P = V(9d, 1.3, 0.9), S = V(0.2, 2.6, 2.6), Mat = "paintedSteel", Tint = 0xd0783a, OpensOn = 1 },
                    new GateDef { P = V(0d, 1.4, -9d), S = V(3d, 2.8, 0.2), Mat = "paintedSteel", Tint = 0xd0783a, OpensOn = 1 } },
                StartP = V(25d, 0d, 60.4), StartYaw = (float)(0.6),
                Exit = new Zone { P = V(0d, 0d, -27.2), R = 2.6f },
                Reward = 850,
                Difficulty = new Difficulty { Reaction = 0.88f, Accuracy = 1.1f, Health = 1.1f } });
        }
    }
}
