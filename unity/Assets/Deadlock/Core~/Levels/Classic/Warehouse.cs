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
    public static class ClassicWarehouse
    {
        /// <summary>Fase 1: galpão com luz de fim de tarde entrando pelas claraboias.</summary>
        public static LevelDef Warehouse()
        {
            Reseed(11d);
            var b = new LevelBuilder();
            b.Floor(-22d, -30d, 22d, 30d, "concreteFloor");
            // Casca: alvenaria embaixo, chapa ondulada em cima.
            var win = new[] { 3d, 12d, 21d, 30d, 39d, 48d }.Select((a) => (new Gap { A = a, B = a + 6d, Y0 = 2.2, Y1 = 4.6 })).ToArray();
            b.Wall(-22d, -30d, -22d, 30d, 0d, 3.2, "brick", new SolidOpts { T = 0.4 });
            b.Wall(-22d, -30d, -22d, 30d, 3.2, 6d, "corrugated", new SolidOpts { T = 0.25, Gaps = win });
            foreach (var g in win)
            {
                double z = -30d + (g.A + g.B) / 2d;
                foreach (var k in new[] { -2d, 0d, 2d }) b.Deco(V(-22d, 6.6, z + k), V(0.08, 2.4, 0.08), "metalFlat", new SolidOpts { Tint = 0x2c302f });
                b.Deco(V(-22d, 6.6, z), V(0.08, 0.08, 6d), "metalFlat", new SolidOpts { Tint = 0x2c302f });
            }
            b.Wall(22d, -30d, 22d, 30d, 0d, 3.2, "brick", new SolidOpts { T = 0.4, Gaps = new[] { new Gap { A = 26d, B = 30d, Y1 = 3.2 }, new Gap { A = 38d, B = 42d, Y1 = 3.2 } } });
            b.Wall(22d, -30d, 22d, 30d, 3.2, 6d, "corrugated", new SolidOpts { T = 0.25 });
            foreach (var z in new[] { -2d, 10d }) { b.Block(21.75, 3.2, z - 2.2, 22d, 3.7, z + 2.2, "paintedSteel", new SolidOpts { Tint = 0xc79a22, Collider = SolidCollider.None }); }
            b.Wall(-22d, 30d, 22d, 30d, 0d, 3.2, "brick", new SolidOpts { T = 0.4, Gaps = new[] { new Gap { A = 25d, B = 29d, Y1 = 3d, Shutter = "closed" }, new Gap { A = 5d, B = 6.8, Y1 = 2.4 } } });
            b.Wall(-22d, 30d, 22d, 30d, 3.2, 6d, "corrugated", new SolidOpts { T = 0.25 });
            b.Wall(-22d, -30d, 22d, -30d, 0d, 3.6, "brick", new SolidOpts { T = 0.4, Gaps = new[] { new Gap { A = 4d, B = 8d, Y1 = 3.4 } } });
            b.Wall(-22d, -30d, 22d, -30d, 3.6, 5.6, "corrugated", new SolidOpts { T = 0.25 });
            // Telhado com duas faixas de claraboia.
            foreach (var (x0, x1) in new[] { (-22.3, -12d), (-9d, 7d), (10d, 22.3) }) b.Block(x0, 9.05, -30.3, x1, 9.25, 30.3, "corrugated", new SolidOpts { Collider = SolidCollider.None });
            foreach (var x in new[] { -12d, 7d }) for (double z = -30d; z < 30d; z += 6d) b.Block(x, 9.05, z, x + 3d, 9.25, z + 2.2, "corrugated", new SolidOpts { Collider = SolidCollider.None });
            for (double z = -27d; z <= 27d; z += 6d) Truss(b, -21.8, 21.8, 7.9, z);
            foreach (var x in new[] { -10.5, 10.5 }) foreach (var z in new[] { -15d, -3d, 9d }) { HColumn(b, x, z, 8d, w: 0.34); }
            b.Prop("overhead_crane", 1d, 4.3, 14d, 0d, 1.0);
            // Doca de entrada, separada do galpão por parede com duas passagens.
            b.Wall(-22d, 21d, 22d, 21d, 0d, 5d, "brickPainted", new SolidOpts { T = 0.35, Gaps = new[] { new Gap { A = 7d, B = 9.4, Y1 = 2.5 }, new Gap { A = 25d, B = 31d, Y1 = 3.8, Shutter = "open" } } });
            b.Deco(V(6d, 3.9, 21d), V(6.4, 0.3, 0.5), "paintedSteel", new SolidOpts { Tint = 0xd0a020 });
            b.Prop("hand_truck", -5d, 0d, 28.6, 200d);
            Pallet(b, -2d, 0d, 28d);
            b.Crate(-2d, 0.14, 28d, 1d);
            b.Crate(-16d, 0d, 27d, 1.3, 0.2);
            b.Crate(-17.6, 0d, 26.6, 1.1, -0.1);
            b.Prop("barrel_01", 14d, 0d, 28.5, 30d).Prop("barrel_01", 14.8, 0d, 28.8, 120d).Prop("barrel_03", 14.4, 0d, 27.9, 60d);
            Forklift(b, 11d, 24.2, false);
            b.Prop("utility_box_01", -20.9, 0d, 24d, 90d).Prop("metal_tool_chest", 19d, 0d, 29.2, 180d, 1.3);
            // Corredores de estantes no centro.
            foreach (var x in new[] { -6.5, -1.8, 3d }) { Rack(b, x, 3d, 14d); Rack(b, x, -14d, -3d); }
            // Lado oeste: contêiner atravessável, cobertura para flanquear.
            b.Container(-16.2, 0d, 9d, 0x9c4a2f, new ContainerOpts { AlongZ = true, Open = true });
            b.Container(-16.2, 2.6, 9.3, 0x35586b, new ContainerOpts { AlongZ = true });
            b.Container(-18.6, 0d, -3.5, 0x4c6b4a, new ContainerOpts { AlongZ = true });
            b.Crate(-14d, 0d, -1d, 1.3, 0.12).Crate(-14.1, 0d, -2.5, 1.2, -0.05).Crate(-14d, 1.3, -1.6, 1d, 0.3);
            Sandbags(b, -13d, 1.8, 3d, true);
            b.Prop("barrel_03", -12.6, 0d, 16.5, 10d).Prop("barrel_03", -13.3, 0d, 16.2, 80d).Prop("trashbag", -20.6, 0d, 18.6, 20d);
            // Lado leste: docas de carga.
            Pallet(b, 15d, 0d, 9.5);
            b.Crate(15d, 0.14, 9.5, 1.05);
            b.Crate(16.3, 0d, 7.6, 1.3, 0.25);
            b.Crate(14.6, 0d, 6.6, 1.1, -0.2);
            b.Crate(15.2, 1.2, 7.1, 0.9, 0.5);
            Pallet(b, 18d, 0d, 1d);
            for (double i = 0d; i < 6d; i++) b.Prop("cement_bag", 17.8 + (i % 2d) * 0.5, 0.14 + Math.Floor(i / 2d) * 0.17, 1d, 90d + Rnd(-5d, 5d));
            b.Prop("concrete_road_barrier_02", 13.4, 0d, -1.4, 90d).Prop("concrete_road_barrier_02", 13.4, 0d, 0.3, 88d);
            Forklift(b, 17d, -7.5, true, 0x9a3b22);
            b.Prop("wooden_military_crate", 12.6, 0d, 13.4, 20d).Prop("ammo_crate", 12.7, 0d, 14.4, 80d);
            b.Prop("propane_tank", 20.9, 0d, 15d, 0d).Prop("propane_tank", 20.9, 0d, 15.5, 60d).Prop("small_lpg_tank", 20.4, 0d, 15.3, 20d);
            // Mezanino do escritório (nordeste) e passarela até a escada noroeste.
            b.Block(9d, 3.3, -30d, 21.9, 3.5, -17d, "grate");
            b.Block(-21.9, 3.3, -29.8, 9d, 3.5, -27.2, "grate");
            foreach (var (x, z) in new[] { (9.2, -17.2), (15d, -17.2), (21.5, -17.2), (9.2, -23d) }) b.Box(V(x, 1.65, z), V(0.22, 3.3, 0.22), "paintedSteel", new SolidOpts { Tint = 0x5a6360 });
            foreach (var x in new[] { -15d, -8d, -1d, 5d }) b.Box(V(x, 1.65, -27.4), V(0.18, 3.3, 0.18), "paintedSteel", new SolidOpts { Tint = 0x5a6360 });
            b.Deco(V(15.4, 3.22, -17d), V(12.9, 0.3, 0.12), "paintedSteel", new SolidOpts { Tint = 0xc8641e });
            b.Stairs(12.5, -10.9, "-z", 1.7, 0d, 3.5, 6.1, "grate", new StairOpts { Rail = true });
            b.Stairs(-17d, -21d, "-z", 1.7, 0d, 3.5, 6.2, "grate", new StairOpts { Rail = true });
            b.Rail(9d, -17d, 11.6, -17d, 3.5);
            b.Rail(13.4, -17d, 21.8, -17d, 3.5);
            b.Rail(9d, -27.2, 9d, -17d, 3.5);
            b.Rail(-16.1, -27.2, 9d, -27.2, 3.5);
            b.Rail(-21.8, -27.2, -17.9, -27.2, 3.5);
            // Sala envidraçada no mezanino.
            b.Wall(15d, -30d, 15d, -23d, 3.5, 2.8, "plasterBlue", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 3.2, B = 4.6, Y1 = 2.2 } } });
            b.Wall(15d, -23d, 22d, -23d, 3.5, 2.8, "plasterBlue", new SolidOpts { T = 0.15, Gaps = new[] { new Gap { A = 1d, B = 5.6, Y0 = 1d, Y1 = 2.2 } } });
            b.Block(14.9, 6.3, -30d, 21.9, 6.4, -22.9, "plasterClean", new SolidOpts { Collider = SolidCollider.None });
            b.Prop("metal_office_desk", 18.5, 3.5, -26.5, 0d).Prop("drawer_cabinet", 20.9, 3.5, -29.3, 0d).Prop("classic_laptop", 18.2, 4.29, -26.5, 10d);
            b.Prop("television_02", 19.2, 4.29, -26.4, -20d).Prop("steel_frame_shelves_01", 16.2, 3.5, -29.4, 0d);
            b.Tube(18.5, 6.28, -26.5, true, 0xffe3bd, 30d);
            // Depósito sob o mezanino.
            b.Wall(9d, -23.5, 22d, -23.5, 0d, 3.3, "plaster", new SolidOpts { T = 0.2, Gaps = new[] { new Gap { A = 1.2, B = 3d, Y1 = 2.4 }, new Gap { A = 9d, B = 10.8, Y1 = 2.4, Ajar = true } } });
            b.Prop("steel_frame_shelves_03", 14.6, 0d, -29.3, 0d).Prop("worn_metal_rack", 17d, 0d, -29.4, 0d).Prop("barrel_01", 20.8, 0d, -28.8, 0d).Prop("trash_can", 20.7, 0d, -24.4, 180d);
            b.Crate(12.4, 0d, -28.6, 1.1, 0.1).Crate(18.8, 0d, -28.4, 1.2, -0.2);
            b.Tube(14d, 3.26, -26.5, true, 0xffd9a0, 16d);
            b.Tube(18d, 3.26, -20d, true, 0xdcecff, 16d);
            // Pátio norte até a saída.
            b.Container(-4d, 0d, -20.4, 0x7d7f55, new ContainerOpts());
            b.Crate(1.4, 0d, -20.2, 1.3, 0.1);
            b.Crate(1.3, 1.3, -20.2, 1d, 0.4);
            b.Prop("concrete_road_barrier_02", -11.5, 0d, -20d, 4d).Prop("concrete_road_barrier_02", -13.3, 0d, -20.1, -3d);
            Sandbags(b, 6d, -18.6, 3d, true);
            b.Prop("portable_generator", 7.2, 0d, -25.6, 40d);
            b.Prop("trash_can_rust", -20.9, 0d, -19d, 90d).Prop("old_tyre", -12.3, 0d, -24.6, 0d).Prop("wetfloorsign_01", -9.4, 0d, -23d, 30d);
            // Lá fora, atrás do portão de saída.
            b.Floor(-26d, -42d, -10d, -30d, "asphalt");
            b.Wall(-26d, -42d, -10d, -42d, 0d, 4d, "concreteDark");
            b.Wall(-26d, -42d, -26d, -30d, 0d, 4d, "concreteDark");
            b.Wall(-10d, -42d, -10d, -30d, 0d, 4d, "concreteDark");
            b.Deco(V(-16d, 3.55, -29.7), V(4.6, 0.3, 0.3), "paintedSteel", new SolidOpts { Tint = 0xc79a22 });
            b.Prop("covered_car", -21.5, 0d, -37d, 20d);
            foreach (var (x, z) in new[] { (-16d, 2d), (-4d, 0d), (0.5, 9d), (16d, 4d), (-4d, -17d), (16d, 14d) }) b.HangingLamp(x, 7.9, z, 0xffd2a0, 900d);
            b.HangingLamp(-8d, 7.9, 25.5, 0xffd2a0, 700d, new LightOpts { Realtime = true });
            b.HangingLamp(8d, 7.9, 25.5, 0xffd2a0, 700d);
            foreach (var (z, x) in new[] { (-20d, -10.5), (-8d, -10.5), (4d, -10.5), (16d, -10.5), (-14d, 8.5), (4d, 8.5) }) b.Shaft(V(x, 9d, z), V(0.52, -0.8, -0.18), 11d, 1.7, 2.3, 0xffd9a0, 0.075);
            b.Enemy(EnemyKind.Scout, "start", -4d, 0d, 17d, 180d, new[] { (-10d, 17d), (4d, 17d) });
            b.Enemy(EnemyKind.Scout, "start", 8d, 0d, 2d, 180d, new[] { (8d, 14d), (8d, 0d) });
            b.Enemy(EnemyKind.Scout, "start", -9.5, 0d, 0d, 180d, new[] { (-9.5, 6d), (-9.5, -9d) });
            b.Enemy(EnemyKind.Scout, "start", 8d, 0d, -8d, 90d, new[] { (8d, -4d), (-8d, -15.5) });
            b.Enemy(EnemyKind.Heavy, "start", 0d, 0d, -17d, 180d, new[] { (-9d, -17d), (7d, -15d) });
            b.Enemy(EnemyKind.Marksman, "start", 11d, 3.5, -18.5, 180d);
            b.Enemy(EnemyKind.Scout, "w2", -16d, 0d, -25d, 180d, null, true).Enemy(EnemyKind.Scout, "w2", -12d, 0d, -25d, 180d, null, true);
            b.Enemy(EnemyKind.Scout, "w2", 13d, 3.5, -21d, 180d, null, true).Enemy(EnemyKind.Heavy, "w2", 11d, 0d, -21d, 180d, null, true);
            b.Pickup(PickupKind.Ammo, 18.4, 3.5, -28d).Pickup(PickupKind.Armor, 13.3, 0d, -27d).Pickup(PickupKind.Health, -16.2, 0.1, 9d).Pickup(PickupKind.Ammo, 19d, 0d, -1.5);
            TruckYard(b);
            SortingHall(b);
            WarehouseDetails(b);
            WarehouseClutter(b);
            return b.Build(new LevelDef { Index = 0,
                Id = "warehouse",
                Name = "Galpão 12",
                Place = "Distrito industrial · 17h40",
                Briefing = "O Consórcio Hélix usa este galpão para despachar carga sem registro. Atravesse o pátio de carretas, tome o galpão, pegue o manifesto na triagem e saia pelo portão norte antes que o comboio volte.",
                BoundsMin = V(-35d, -2d, -43d), BoundsMax = V(59d, 10d, 79d),
                Env = new LevelEnv { Hdri = "empty_warehouse_01",
                Sky = "kloppenheim_07_puresky",
                SkyRotation = 0f,
                SkyIntensity = 1f,
                EnvIntensity = 2.6f,
                HasSun = true, SunDir = V(0.52, -0.8, -0.18), SunColor = 0xffd6a0, SunIntensity = (float)7d,
                FogColor = 0x3a3127, FogNear = (float)18d, FogFar = (float)95d,
                Background = 0x2a241c,
                Exposure = 1.15f,
                Fill = 0.34f,
                Particles = "dust",
                Reverb = 1.7f,
                Ambience = "warehouse" },
                Objectives = new List<ObjectiveDef> { new ObjectiveDef { Type = ObjectiveType.Eliminate, Label = "Limpe o pátio de carretas", Groups = new List<string> { "yard" }, Spawn = new List<string> { "yard" }, Reward = 120 },
                    new ObjectiveDef { Type = ObjectiveType.Eliminate, Label = "Neutralize a guarda do galpão", Groups = new List<string> { "start" }, Reward = 150 },
                    new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Pegue o manifesto na triagem", Terminals = new List<string> { "manifesto" }, Spawn = new List<string> { "annex" }, Reward = 180 },
                    new ObjectiveDef { Type = ObjectiveType.Eliminate, Label = "Contenha os reforços", Groups = new List<string> { "w2" }, Spawn = new List<string> { "w2" }, Reward = 200 },
                    new ObjectiveDef { Type = ObjectiveType.Reach, Label = "Saia pelo portão norte", Zone = new Zone { P = V(-16d, 0d, -36d), R = 2.6f }, Reward = 100 } },
                Terminals = new List<TerminalDef> { new TerminalDef { Id = "manifesto", Label = "Manifesto de carga", P = V(57.4, 3.5, -27.4), Yaw = (float)(-Math.PI / 2d), HoldSeconds = 2.5f } },
                Gates = new List<GateDef> { new GateDef { P = V(-16d, 1.7, -30d), S = V(4d, 3.4, 0.16), Mat = "shutter", Tint = 0xffffff, OpensOn = 3 },
                    new GateDef { P = V(22d, 1.6, -2d), S = V(0.16, 3.2, 4d), Mat = "shutter", Tint = 0xffffff, OpensOn = 1 },
                    new GateDef { P = V(22d, 1.6, 10d), S = V(0.16, 3.2, 4d), Mat = "shutter", Tint = 0xffffff, OpensOn = 1 } },
                StartP = V(0d, 0d, 75.4), StartYaw = (float)(0d),
                Exit = new Zone { P = V(-16d, 0d, -36d), R = 2.6f },
                Reward = 400,
                Difficulty = new Difficulty { Reaction = 1.35f, Accuracy = 0.75f, Health = 0.9f } });
        }
    }
}
