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
    public static class ClassicPort
    {
        private const int RED = 0x9c3f2c;
        private const int BLUE = 0x2f5676;
        private const int GREEN = 0x47684a;
        private const int OCHRE = 0xb08032;
        private const int GREY = 0x868b88;
        private const int TEAL = 0x2f6b6b;
        /// <summary>Fase 5: porto ao pôr do sol, labirinto de contêineres, guindaste e navio atracado.</summary>
        public static LevelDef Port()
        {
            Reseed(71d);
            var b = new LevelBuilder();
            b.Block(-28d, -4d, -42d, 44d, 0d, 42d, "asphaltWet");
            b.Block(-29d, -4d, -42d, -28d, 0.02, 42d, "concrete");
            b.Deco(V(-27.4, 0.012, 0d), V(0.3, 0.02, 84d), "flat", new SolidOpts { Tint = 0xd8b23a });
            b.Clip(-29.1, 0d, -33.4, -28.7, 1.4, 17.1);
            b.Clip(-29.1, 0d, 19.5, -28.7, 1.4, 42d);
            b.Clip(-29.1, 0d, -42d, -28.7, 1.4, -36.6);
            for (double z = -40d; z <= 40d; z += 8d)
                if (Math.Abs(z + 35d) > 3d)
                {
                    b.Cyl(V(-28.4, 0.3, z), 0.4, 0.6, "metalFlat", new SolidOpts { Tint = 0x2b2f30 });
                    b.Cyl(V(-28.4, 0.62, z), 0.6, 0.12, "metalFlat", new SolidOpts { Tint = 0x2b2f30, Collider = SolidCollider.None });
                }
            // Muros do terminal.
            b.Wall(-28d, 42d, 44d, 42d, 0d, 3d, "concrete", new SolidOpts { Gaps = new[] { new Gap { A = 9d, B = 15d }, new Gap { A = 48d, B = 55d } } });
            b.Wall(-28d, -42d, 44d, -42d, 0d, 3d, "concrete");
            b.Wall(44d, -42d, 44d, 42d, 0d, 3d, "concrete");
            for (double x = -26d; x < 44d; x += 1.9) foreach (var z in new[] { 41.9, -41.9 }) if (z < 0d || !(x > -21d && x < -12d || x > 18d && x < 27.5)) b.Prop("chainlink", x + 0.9, 3d, z, 0d);
            // Pilhas de contêineres: corredores em X e Z, com dois atravessáveis.
            void c(double x, double z, double t, bool alongZ, double lv = 0d, bool open = false)
            {
                b.Container(x, lv * 2.6, z, (int)t, new ContainerOpts { AlongZ = alongZ, Open = open });
            }
            c(-18d, 25d, RED, true);
            c(-18d, 25d, BLUE, true, 1d);
            c(-18d, 18.6, GREEN, true);
            c(-10.5, 27.5, OCHRE, false);
            c(-10.5, 27.5, GREY, false, 1d);
            c(-10.5, 21d, BLUE, false, 0d, true);
            c(-10.5, 21d, TEAL, false, 1d);
            c(-2.5, 24d, RED, true);
            c(-2.5, 24d, GREEN, true, 1d);
            c(-2.5, 17.6, GREY, true);
            c(4d, 28.6, TEAL, false);
            c(6d, 20.6, OCHRE, false);
            c(6d, 20.6, RED, false, 1d);
            c(-20d, 7d, TEAL, false);
            c(-20d, 7d, RED, false, 1d);
            c(-11d, 9.5, GREY, true);
            c(-11d, 3d, GREEN, true, 0d, true);
            c(-11d, 3d, OCHRE, true, 1d);
            c(-3.4, 8.4, BLUE, false);
            c(-3.4, 8.4, RED, false, 1d);
            c(-3.4, 1d, OCHRE, false);
            c(5d, 9.4, GREEN, true);
            c(5d, 3d, RED, true);
            c(5d, 3d, GREY, true, 1d);
            c(12.4, 12d, BLUE, true);
            c(12.4, 12d, TEAL, true, 1d);
            c(-19d, -9d, OCHRE, true);
            c(-12d, -8d, RED, false);
            c(-12d, -8d, BLUE, false, 1d);
            c(-12d, -14.6, GREEN, false);
            c(-3.6, -10d, TEAL, true, 0d, true);
            c(-3.6, -10d, GREY, true, 1d);
            c(3d, -7d, GREY, false);
            c(3d, -13.6, RED, false);
            c(3d, -13.6, GREEN, false, 1d);
            c(11.6, -9d, OCHRE, true);
            c(-19d, -22d, BLUE, false);
            c(-10d, -22.6, GREY, true);
            c(-10d, -22.6, RED, true, 1d);
            c(-2d, -21.6, OCHRE, false);
            c(-2d, -21.6, TEAL, false, 1d);
            c(6.6, -22d, BLUE, true, 0d, true);
            c(6.6, -22d, GREEN, true, 1d);
            c(-4d, -30.4, RED, false);
            c(4.6, -31d, GREY, false);
            c(-15d, -30.8, GREEN, false);
            c(12.8, -29d, TEAL, true);
            // Plataforma sobre contêineres (rota alta) com escadas.
            b.Container(16.6, 0d, 27d, BLUE, new ContainerOpts { AlongZ = true });
            b.Stairs(16.6, 17.6, "+z", 1.4, 0d, 2.6, 6.3, "grate", new StairOpts { Rail = true });
            b.Rail(15.45, 24.1, 15.45, 30d, 2.6);
            b.Rail(17.8, 24.1, 17.8, 30d, 2.6);
            b.Rail(15.45, 30d, 17.8, 30d, 2.6);
            // Armazém leste: aberto nas duas pontas (x 21..43, z -16..14).
            b.Floor(21d, -16d, 43d, 14d, "concreteFloor", 0.02, 0.02);
            b.Wall(21d, -16d, 21d, 14d, 0d, 6.5, "sheet", new SolidOpts { Tint = 0x5f7476, Gaps = new[] { new Gap { A = 5d, B = 10d, Y1 = 4d }, new Gap { A = 19d, B = 21d, Y1 = 2.5 } } });
            b.Wall(43d, -16d, 43d, 14d, 0d, 6.5, "sheet", new SolidOpts { Tint = 0x5f7476, Gaps = new[] { new Gap { A = 3d, B = 27d, Y0 = 4.2, Y1 = 5.4 } } });
            b.Wall(21d, 14d, 43d, 14d, 0d, 6.5, "sheet", new SolidOpts { Tint = 0x5f7476, Gaps = new[] { new Gap { A = 8d, B = 13d, Y1 = 4d } } });
            b.Wall(21d, -16d, 43d, -16d, 0d, 6.5, "sheet", new SolidOpts { Tint = 0x5f7476, Gaps = new[] { new Gap { A = 9d, B = 14d, Y1 = 4d } } });
            b.Block(20.6, 6.5, -16.4, 43.4, 6.7, 14.4, "corrugated");
            foreach (var z in new[] { -10d, -4d, 2d, 8d }) b.Deco(V(32d, 6.25, z), V(22d, 0.4, 0.2), "paintedSteel", new SolidOpts { Tint = 0x4b5453 });
            Rack(b, 27d, -9d, -1d);
            Rack(b, 32.4, -11d, -3d);
            Rack(b, 32.4, 1d, 9d);
            Rack(b, 38d, -9d, 2d);
            Forklift(b, 27.5, 6d, true);
            Pallet(b, 36d, 0.02, 10d);
            b.Crate(36d, 0.16, 10d, 1.1, 0.1);
            b.Crate(24d, 0.02, 11.4, 1.3, 0.2).Crate(40.6, 0.02, 11.8, 1.3, 0d).Crate(40.6, 1.32, 11.8, 1d, 0.4).Crate(23d, 0.02, -13.6, 1.3, 0.1);
            b.Wall(36d, -16d, 36d, -11d, 0d, 3.2, "plaster", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 2d, B = 3.6, Y1 = 2.3 } } });
            b.Wall(36d, -11d, 43d, -11d, 0d, 3.2, "plaster", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 1.5, B = 5d, Y0 = 1d, Y1 = 2.2 } } });
            b.Block(35.9, 3.2, -16d, 43d, 3.35, -10.9, "crateWood");
            b.Prop("metal_office_desk", 40d, 0.02, -14.6, 0d).Prop("classic_laptop", 40.2, 0.81, -14.6, 0d).Prop("drawer_cabinet", 42.6, 0.02, -12.4, -90d);
            foreach (var (x, z) in new[] { (27d, 11d), (38d, 6d), (30d, -6d), (35d, -2d) }) b.HangingLamp(x, 6.2, z, 0xffd2a0, 750d);
            b.Tube(39.5, 3.18, -13.5, true, 0xffe6c4, 40d);
            // Guindaste pórtico sobre o cais.
            int Y = 0xb98a1e;
            foreach (var z in new[] { -7d, 7d })
            {
                foreach (var x in new[] { -26d, -15.4 })
                {
                    b.Box(V(x, 7d, z), V(0.9, 14d, 0.9), "paintedSteel", new SolidOpts { Tint = Y });
                    b.Box(V(x, 0.5, z), V(1.5, 1d, 2.6), "paintedSteel", new SolidOpts { Tint = 0x3a3f41 });
                }
                b.Deco(V(-20.7, 13.6, z), V(12d, 1d, 0.8), "paintedSteel", new SolidOpts { Tint = Y });
                b.Deco(V(-20.7, 6.6, z), V(13d, 0.35, 0.35), "paintedSteel", new SolidOpts { Tint = Y, Rz = 0.75 });
            }
            foreach (var x in new[] { -26d, -15.4 }) b.Deco(V(x, 13.6, 0d), V(0.8, 1d, 14d), "paintedSteel", new SolidOpts { Tint = Y });
            foreach (var z in new[] { -1.3, 1.3 }) b.Deco(V(-29d, 14.6, z), V(40d, 0.9, 0.5), "paintedSteel", new SolidOpts { Tint = Y });
            for (double i = 0d; i < 13d; i++) b.Deco(V(-47.5 + i * 3.1, 14.6, 0d), V(0.25, 0.4, 2.6), "paintedSteel", new SolidOpts { Tint = Y });
            b.Deco(V(-33d, 13.6, 0d), V(2.6, 1.4, 2.4), "paintedSteel", new SolidOpts { Tint = 0xd8d8d0 });
            foreach (var dx in new[] { -1d, 1d }) b.Deco(V(-33d + dx, 10.4, 0d), V(0.05, 5.4, 0.05), "flat", new SolidOpts { Tint = 0x111111, Unlit = true });
            b.Container(-33d, 5.2, 0d, RED, new ContainerOpts());
            // Navio atracado.
            int hull = 0x3a2a2a;
            b.Block(-52d, -3.4, -34d, -31d, 2.6, 36d, "paintedSteel", new SolidOpts { Tint = hull });
            b.Deco(V(-41.5, 2.95, 1d), V(21.4, 0.5, 70.6), "paintedSteel", new SolidOpts { Tint = 0x8f3324 });
            b.Deco(V(-41.5, 3.1, 1d), V(20.4, 0.5, 69.6), "paintedSteel", new SolidOpts { Tint = 0x40504c });
            for (double i = 0d; i < 6d; i++) for (double j = 0d; j < 3d; j++) for (double k = 0d; k < 1d + ((i * 7d + j * 5d) % 3d); k++) b.Container(-46d + j * 4.6, 3.35 + k * 2.6, -26d + i * 6.6, new[] { RED, BLUE, GREEN, OCHRE, GREY, TEAL }[(int)((i + j * 2d + k * 3d) % 6d)], new ContainerOpts { AlongZ = true });
            b.Block(-50d, 3.3, 20d, -33d, 13d, 32d, "plasterClean");
            foreach (var y in new[] { 6d, 8.6, 11.4 }) b.Deco(V(-32.95, y, 26d), V(0.1, 0.9, 10d), "windowDark", new SolidOpts { Unlit = true });
            b.Block(-49d, 13d, 22d, -36d, 15d, 30d, "plasterClean");
            b.Cyl(V(-43d, 17d, 27d), 3d, 4.4, "paintedSteel", new SolidOpts { Tint = 0x8f3324 });
            // Píer de extração (noroeste) e lancha.
            b.Block(-31d, -0.3, -36.6, -28.9, 0d, -33.4, "wood");
            b.Block(-38d, -0.3, -38d, -31d, 0d, -34.6, "wood");
            foreach (var x in new[] { -37.6, -34d, -31.4 }) foreach (var z in new[] { -37.8, -34.8 }) b.Cyl(V(x, -1.2, z), 0.3, 3.4, "wood");
            b.Clip(-38d, 0d, -34.7, -31d, 1.2, -34.5);
            b.Clip(-38d, 0d, -38.1, -28.8, 1.2, -37.9);
            b.Clip(-38.1, 0d, -38d, -37.9, 1.2, -34.6);
            b.Clip(-31.1, 0d, -34.6, -30.9, 1.2, -33.3);
            b.Clip(-31d, 0d, -33.5, -28.8, 1.2, -33.3);
            b.Clip(-31.1, 0d, -38d, -30.9, 1.2, -36.5);
            b.Clip(-31d, 0d, -36.8, -28.8, 1.2, -36.6);
            b.Deco(V(-35d, -2.4, -40.4), V(6.4, 1.2, 2.3), "flat", new SolidOpts { Tint = 0xdfe3e0 });
            b.Deco(V(-35d, -1.75, -40.4), V(6.6, 0.14, 2.5), "paintedSteel", new SolidOpts { Tint = 0x2f5676 });
            b.Deco(V(-34.4, -1.1, -40.4), V(2.2, 1.2, 1.8), "windowDark", new SolidOpts { Unlit = true });
            b.Prop("lifebuoy", -28.6, 0.6, -32.6, 90d);
            // Cobertura solta.
            foreach (var (x, z, r) in new[] { (-23.4, 30d, 0d), (-22d, 30.3, 5d), (0.8, 14d, 90d), (16d, 4d, 90d), (16d, 5.7, 86d), (-24d, -3.4, 0d), (-7.4, -27d, 90d), (16.8, -18d, 10d), (18.4, -18.2, -4d), (-24.4, -26.5, 6d) }) b.Prop("concrete_road_barrier_02", x, 0d, z, r);
            Sandbags(b, -24.3, 14d, 3.1, true);
            Sandbags(b, 17.4, -7.4, 3.1, false);
            Sandbags(b, -21.6, -34d, 3.1, false);
            Forklift(b, 11.8, -2.4, false, 0x9a3b22);
            b.Prop("covered_car", 24d, 0d, 32d, 70d).Prop("covered_car", 32d, 0d, -28d, 15d).Prop("covered_car", 36d, 0d, 33d, 100d);
            b.Crate(-6.2, 0d, 14d, 1.3, 0.2).Crate(0.6, 0d, 3.6, 1.2, 0.1).Crate(17.4, 0d, 16d, 1.3, 0.3).Crate(-15.4, 0d, -4.4, 1.2, 0.2).Crate(24d, 0d, -24d, 1.3, 0.1).Crate(25.4, 0d, -23.6, 1.2, 0.3).Crate(24.6, 1.3, -23.9, 1d, 0.1).Crate(30d, 0d, 22d, 1.3, 0.1).Crate(38d, 0d, -36d, 1.3, 0.2);
            b.Prop("barrel_01", 19.6, 0d, 9d, 0d).Prop("barrel_01", 19.8, 0d, 9.8, 50d).Prop("barrel_03", 19.2, 0d, 10.2, 0d).Prop("barrel_03", -23.6, 0d, 20d, 0d).Prop("barrel_01", -24.2, 0d, 20.4, 90d).Prop("old_tyre", -26d, 0d, 24d, 0d).Prop("old_tyre", -26d, 0.16, 24.05, 30d).Prop("trashbag", 19.8, 0d, -14d, 0d).Prop("utility_box_02", 20.5, 0d, 12.8, -90d).Prop("ammo_crate", -7.6, 0d, 24.4, 0d).Prop("portable_generator", -14.4, 0d, 14d, 20d);
            // Refletores altos.
            foreach (var (x, z) in new[] { (-6.8, 33.6), (16d, -2d), (-15.2, -18.6), (19d, -34d), (28d, 26d) })
            {
                b.Cyl(V(x, 4.5, z), 0.22, 9d, "metalFlat", new SolidOpts { Tint = 0x6a6f70 });
                b.Deco(V(x, 9d, z), V(1.6, 0.4, 0.4), "metalFlat", new SolidOpts { Tint = 0x3a3f41 });
                b.Deco(V(x, 8.78, z), V(1.4, 0.06, 0.3), "glowWarm", new SolidOpts { Unlit = true, CastShadow = false });
                b.Light(V(x, 8.6, z), 0xffc27a, 420d, new LightOpts { Spot = true, Angle = 66d, Range = 26d });
            }
            b.Light(V(31d, 5.6, -6d), 0xffcf94, 60d, new LightOpts { Spot = true, Angle = 64d, Range = 12d, Realtime = true });
            b.Enemy(EnemyKind.Scout, "start", -6.6, 0d, 31d, 180d, new[] { (-14d, 31.5), (0d, 32d) }).Enemy(EnemyKind.Scout, "start", -14.6, 0d, 14d, 180d, new[] { (-22d, 13d), (-6d, 13.4) }).Enemy(EnemyKind.Scout, "start", 9d, 0d, 16d, 180d, new[] { (9d, 25d), (9d, 7d) }).Enemy(EnemyKind.Marksman, "start", 16.6, 2.6, 28d, 90d).Enemy(EnemyKind.Heavy, "start", 1d, 0d, 5d, 180d, new[] { (-7.6, 5d), (1.4, 12d) });
            b.Enemy(EnemyKind.Scout, "start", -23.5, 0d, 0d, 180d, new[] { (-23.5, 11d), (-23.5, -14d) }).Enemy(EnemyKind.Scout, "start", 25d, 0.02, 2d, 90d, new[] { (24d, 9d), (24d, -11d) }).Enemy(EnemyKind.Heavy, "start", 35d, 0.02, 0d, 90d, new[] { (35d, 7d), (35d, -9d) }).Enemy(EnemyKind.Scout, "start", 8d, 0d, -16.8, 180d, new[] { (17d, -15d), (-7d, -17.6) });
            b.Enemy(EnemyKind.Scout, "w2", -24d, 0d, -20d, 180d, null, true).Enemy(EnemyKind.Scout, "w2", 18d, 0d, -26d, 180d, null, true).Enemy(EnemyKind.Scout, "w2", 34d, 0d, -22d, 180d, null, true).Enemy(EnemyKind.Heavy, "w2", -7d, 0d, -27.8, 180d, null, true).Enemy(EnemyKind.Scout, "w2", 24d, 0d, 22d, 90d, null, true).Enemy(EnemyKind.Scout, "w2", -22d, 0d, 34d, -90d, null, true);
            b.Enemy(EnemyKind.Heavy, "boss", -24.5, 0d, -30d, 180d, null, true).Enemy(EnemyKind.Heavy, "boss", -12d, 0d, -35d, 180d, null, true).Enemy(EnemyKind.Marksman, "boss", 0d, 0d, -37d, 180d, null, true).Enemy(EnemyKind.Scout, "boss", -20d, 0d, -37.5, 180d, null, true).Enemy(EnemyKind.Scout, "boss", 8d, 0d, -36.5, 180d, null, true);
            b.Pickup(PickupKind.Ammo, -10.5, 0.1, 21d).Pickup(PickupKind.Health, 16.6, 2.6, 25d).Pickup(PickupKind.Armor, 41d, 0.02, -12d).Pickup(PickupKind.Ammo, 34.6, 0.02, 5d).Pickup(PickupKind.Ammo, -3.6, 0.1, -10d).Pickup(PickupKind.Health, 6.6, 0.1, -22d).Pickup(PickupKind.Ammo, -16d, 0d, -26.6);
            PortGate(b);
            ShipDeck(b);
            PortDetails(b);
            return b.Build(new LevelDef { Index = 4,
                Id = "port",
                Name = "Cais Morto",
                Place = "Terminal 5 · 18h55",
                Briefing = "O navio parte ao anoitecer. Passe pela portaria, tome o armazém, sabote o guindaste, suba a bordo para parar as máquinas e derrube a elite que protege o píer. Depois disso, a linha acaba.",
                BoundsMin = V(-53d, -4.5, -43d), BoundsMax = V(45d, 19d, 99d),
                Env = new LevelEnv { Hdri = "kloppenheim_02_puresky",
                Sky = "kloppenheim_02_puresky",
                SkyRotation = 0f,
                SkyIntensity = 1f,
                EnvIntensity = 1.5f,
                HasSun = true, SunDir = V(0.78, -0.42, 0.46), SunColor = 0xffc48e, SunIntensity = (float)4.6,
                FogColor = 0x8d949c, FogNear = (float)35d, FogFar = (float)230d,
                Background = 0x8d949c,
                Exposure = 0.95f,
                Fill = 0.25f,
                Particles = "none",
                Reverb = 1.4f,
                Ambience = "port" },
                Objectives = new List<ObjectiveDef> { new ObjectiveDef { Type = ObjectiveType.Eliminate, Label = "Tome a portaria do terminal", Groups = new List<string> { "portaria" }, Spawn = new List<string> { "portaria" }, Reward = 250 },
                    new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Desligue o quadro do armazém", Terminals = new List<string> { "quadro" }, Reward = 250 },
                    new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Sabote o guindaste", Terminals = new List<string> { "guindaste" }, Spawn = new List<string> { "w2" }, Reward = 300 },
                    new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Pare as máquinas do navio", Terminals = new List<string> { "navio" }, Spawn = new List<string> { "navio" }, Reward = 350 },
                    new ObjectiveDef { Type = ObjectiveType.Eliminate, Label = "Derrube o destacamento de elite", Groups = new List<string> { "boss" }, Spawn = new List<string> { "boss" }, Reward = 500 },
                    new ObjectiveDef { Type = ObjectiveType.Reach, Label = "Embarque na lancha do píer", Zone = new Zone { P = V(-35d, 0d, -36.3), R = 2.4f }, Reward = 100 } },
                Terminals = new List<TerminalDef> { new TerminalDef { Id = "quadro", Label = "Quadro geral", P = V(37.6, 0.02, -15.4), Yaw = (float)(Math.PI), HoldSeconds = 3f },
                    new TerminalDef { Id = "guindaste", Label = "Controle do guindaste", P = V(-25.2, 0d, 4.4), Yaw = (float)(-Math.PI / 2d), HoldSeconds = 3.5f },
                    new TerminalDef { Id = "navio", Label = "Casa de máquinas", P = V(-41.5, 3.35, 19.5), Yaw = 0f, HoldSeconds = 3.5f } },
                Gates = new List<GateDef> {  },
                StartP = V(40d, 0d, 95d), StartYaw = (float)(0.5),
                Exit = new Zone { P = V(-35d, 0d, -36.3), R = 2.4f },
                Reward = 1200,
                Difficulty = new Difficulty { Reaction = 0.78f, Accuracy = 1.2f, Health = 1.2f } });
        }
    }
}
