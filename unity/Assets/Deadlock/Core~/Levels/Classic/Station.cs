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
    public static class ClassicStation
    {
        /// <summary>Fase 2: estação subterrânea, luz falhando, dois quadros de energia.</summary>
        public static LevelDef Station()
        {
            Reseed(23d);
            var b = new LevelBuilder();
            double H = 6.4;
            // Plataformas (y=0) e vala dos trilhos (y=-1.1).
            b.Block(-42d, -1.4, 5d, 42d, 0d, 14d, "tilesFloor");
            b.Block(-42d, -1.4, -14d, 42d, 0d, -5d, "tilesFloor");
            b.Floor(-42d, -5d, 62d, 5d, "gravel", -1.1);
            foreach (var z in new[] { 4.75, -4.75 }) b.Deco(V(0d, 0.01, z), V(84d, 0.02, 0.4), "flat", new SolidOpts { Tint = 0xd8b23a });
            foreach (var z in new[] { 3.3, 1.7, -1.7, -3.3 }) b.Deco(V(10d, -0.98, z), V(104d, 0.14, 0.08), "rust", new SolidOpts { Tint = 0xffffff });
            for (double x = -41d; x < 61d; x += 1.5) foreach (var z in new[] { 2.5, -2.5 }) b.Deco(V(x, -1.07, z), V(0.26, 0.12, 2.4), "wood", new SolidOpts { Unlit = false });
            // Paredes: azulejo com faixa verde.
            var sGaps = new[] { new Gap { A = 62d, B = 64d, Y1 = 2.4 }, new Gap { A = 74d, B = 76d, Y1 = 2.4 } };
            b.Wall(-42d, 14d, 42d, 14d, 0d, 1.2, "tilesGreen", new SolidOpts { Gaps = sGaps.Select((g) => (new Gap { A = g.A, B = g.B, Y1 = 1.2 })).ToArray() });
            b.Wall(-42d, 14d, 42d, 14d, 1.2, H - 1.2, "tilesOld", new SolidOpts { Gaps = sGaps.Select((g) => (new Gap { A = g.A, B = g.B, Y1 = 1.2 })).ToArray() });
            b.Wall(-42d, -14d, 42d, -14d, 0d, 1.2, "tilesGreen");
            b.Wall(-42d, -14d, 42d, -14d, 1.2, H - 1.2, "tilesOld");
            foreach (var s in new[] { -1d, 1d }) b.Wall(42d, s * 5d, 42d, s * 14d, 0d, H, "tilesOld");
            // Teto em caixão.
            b.Block(-42d, H, -14.2, 42.2, H + 0.3, 14.2, "concreteDark");
            for (double x = -36d; x <= 36d; x += 12d) b.Deco(V(x, H - 0.35, 0d), V(0.7, 0.7, 28d), "concreteDark");
            for (double x = -36d; x <= 36d; x += 6d) foreach (var z in new[] { 7.4, -7.4 }) { b.Box(V(x, H / 2d, z), V(0.7, H, 0.7), "tilesOld"); b.Deco(V(x, 0.6, z), V(0.78, 1.2, 0.78), "tilesGreen"); b.Deco(V(x, H - 0.5, z), V(1.1, 0.5, 1.1), "concreteDark"); }
            // Túnel leste e saída.
            b.Wall(42d, 5d, 62d, 5d, -1.1, H + 1.1, "concreteDark");
            b.Wall(42d, -5d, 62d, -5d, -1.1, H + 1.1, "concreteDark");
            b.Block(42d, 4.2, -5d, 62.2, 4.5, 5d, "concreteDark");
            b.Block(41.9, 4.2, -5d, 42.3, H, 5d, "concreteDark");
            b.Wall(-42d, -5d, -42d, 5d, -1.1, 1.1, "concreteDark");
            // Vagões: o do sul é atravessável de ponta a ponta.
            Wagon(b, -22d, 0d, 2.6, 16d, 0x9c3a24, true, true);
            Wagon(b, -4.6, 0d, 2.6, 16d, 0x9c3a24, true, true);
            Wagon(b, 20d, 0d, -2.6, 16d, 0x2f5f63, true, true);
            b.Block(-13.95, -0.06, 2.1, -12.65, 0d, 3.1, "grate");
            // Passarelas de tábuas para cruzar a vala.
            foreach (var (x, w) in new[] { (-33.5, 2d), (8.5, 2.4), (34d, 2.2) }) { b.Block(x - w / 2d, -0.08, -5d, x + w / 2d, 0d, 5d, "wood"); }
            foreach (var z in new[] { 2.6, -2.6 }) { double s = z > 0d ? 1d : -1d; foreach (var x in new[] { -22d, -4.6 }) if (s < 0d) b.Block(x - 0.7, -0.08, 0d, x + 0.7, 0d, 1.3, "wood"); }
            b.Block(19.3, -0.08, -1.3, 20.7, 0d, 5d, "wood");
            b.Block(19.3, -0.08, -5d, 20.7, 0d, -3.9, "wood");
            b.Block(-22.7, -0.08, -5d, -21.3, 0d, 1.3, "wood");
            b.Block(-22.7, -0.08, 3.9, -21.3, 0d, 5d, "wood");
            b.Block(-5.3, -0.08, 3.9, -3.9, 0d, 5d, "wood");
            // Escadas para a vala.
            b.Stairs(29.5, 3.9, "-x", 1.6, -1.1, 0d, 2d, "concrete", new StairOpts { Solid = true });
            b.Stairs(38d, -1.2, "-z", 1.6, -1.1, 0d, 3.8, "concrete", new StairOpts { Solid = true });
            b.Stairs(-37.5, 1.2, "+z", 1.6, -1.1, 0d, 3.8, "concrete", new StairOpts { Solid = true });
            b.Block(25.7, -1.1, 3.1, 27.5, 0d, 5d, "concrete");
            // Saguão oeste (y=3.6) com duas escadas largas.
            b.Block(-66d, 3.3, -14d, -52d, 3.6, 14d, "tilesFloor");
            b.Block(-52d, -1.4, -14d, -42d, 0d, 14d, "tilesFloor");
            b.Wall(-66d, -14d, -66d, 14d, 3.6, 4.6, "tilesOld", new SolidOpts { Gaps = new[] { new Gap { A = 2.6, B = 6d, Y1 = 3d }, new Gap { A = 11.4, B = 16.6, Y1 = 3d } } });
            b.Wall(-66d, 14d, -42d, 14d, 0d, 8.2, "tilesOld");
            b.Wall(-66d, -14d, -42d, -14d, 0d, 8.2, "tilesOld");
            b.Wall(-52d, -14d, -52d, 14d, 0d, 3.3, "tilesOld");
            b.Block(-66.2, 8.2, -14.2, -41.8, 8.5, 14.2, "concreteDark");
            b.Wall(-42d, -14d, -42d, 14d, H, 1.8, "concreteDark");
            b.Wall(-42d, -5d, -42d, 5d, 0d, H, "tilesGreen");
            b.Stairs(-45.2, 9.5, "-x", 4d, 0d, 3.6, 6.8, "concrete", new StairOpts { Solid = true, Rail = true });
            b.Stairs(-45.2, -9.5, "-x", 4d, 0d, 3.6, 6.8, "concrete", new StairOpts { Solid = true, Rail = true });
            b.Rail(-52d, -7.5, -52d, 7.5, 3.6);
            b.Rail(-52d, 11.5, -52d, 13.8, 3.6);
            b.Rail(-52d, -13.8, -52d, -11.5, 3.6);
            foreach (var z in new[] { -4.5, -1.5, 1.5, 4.5 })
            {
                b.Box(V(-57d, 4.15, z), V(1.5, 1.1, 0.35), "metalFlat", new SolidOpts { Tint = 0x9ba3a3 });
                b.Deco(V(-57d, 4.72, z), V(1.5, 0.06, 0.4), "flat", new SolidOpts { Tint = 0xd8b23a });
            }
            b.Box(V(-63.8, 5d, 8.5), V(2.4, 2.8, 6d), "paintedSteel", new SolidOpts { Tint = 0x2f5f63 });
            b.Deco(V(-62.55, 5.2, 8.5), V(0.05, 1.1, 4.6), "windowDark", new SolidOpts { Unlit = true });
            b.Prop("trash_can", -60d, 3.6, 13.3, 180d).Prop("television_02", -63.4, 3.6, 4.4, 100d);
            b.Shaft(V(-65d, 8d, -9d), V(0.7, -0.7, 0d), 8d, 1.4, 3d, 0xa9c4ff, 0.07);
            // Salas de manutenção ao sul (quadro B).
            b.Block(16d, -0.3, 14d, 40d, 0d, 23d, "concreteWorn");
            b.Wall(16d, 23d, 40d, 23d, 0d, 3.4, "concrete");
            b.Wall(16d, 14d, 16d, 23d, 0d, 3.4, "concrete");
            b.Wall(40d, 14d, 40d, 23d, 0d, 3.4, "concrete");
            b.Wall(28d, 14.2, 28d, 23d, 0d, 3.4, "plaster", new SolidOpts { T = 0.2, Gaps = new[] { new Gap { A = 5.5, B = 7d, Y1 = 2.3 } } });
            b.Block(16d, 3.4, 14d, 40.2, 3.6, 23.2, "concreteDark");
            b.Prop("worn_metal_rack", 17d, 0d, 22.3, 180d).Prop("steel_frame_shelves_03", 20d, 0d, 22.4, 180d).Prop("metal_tool_chest", 23d, 0d, 22.4, 180d, 1.4).Prop("industrial_storage_cart", 25.4, 0d, 18d, 90d);
            b.Prop("utility_box_02", 38d, 0d, 22.5, 180d).Prop("utility_box_01", 36.6, 0d, 22.5, 180d).Prop("portable_generator", 30d, 0d, 22d, 160d).Prop("barrel_01", 29.3, 0d, 15d, 0d).Prop("barrel_01", 30d, 0d, 15.1, 70d);
            foreach (var y in new[] { 2.6, 2.95 }) b.Pipe(V(16d, y, 22.7), V(40d, y, 22.7), 0.18, y > 2.8 ? 0x9a3b22 : 0x6f7a78);
            for (double i = 0d; i < 4d; i++) b.Pipe(V(33d + i * 0.35, 0d, 22.75), V(33d + i * 0.35, 3.4, 22.75), 0.12, 0x6f7a78);
            // Cobertura das plataformas.
            void bench(double x, double z)
            {
                b.Box(V(x, 0.45, z), V(2.2, 0.08, 0.5), "wood");
                b.Deco(V(x, 0.8, z + 0.24), V(2.2, 0.5, 0.06), "wood");
                foreach (var k in new[] { -0.9, 0.9 }) b.Box(V(x + k, 0.22, z), V(0.08, 0.44, 0.45), "metalFlat", new SolidOpts { Tint = 0x3a3d3f });
            }
            foreach (var (x, z) in new[] { (-28d, 12.6), (-16d, 12.6), (2d, 12.6), (-28d, -12.4), (-8d, -12.4), (14d, -12.4) }) bench(x, z);
            void kiosk(double x, double z)
            {
                b.Box(V(x, 1.3, z), V(3d, 2.6, 2.4), "paintedSteel", new SolidOpts { Tint = 0x2f5f63 });
                b.Deco(V(x, 2.75, z), V(3.4, 0.3, 2.8), "paintedSteel", new SolidOpts { Tint = 0xb9b6a8 });
            }
            kiosk(-10d, 10.4);
            b.Prop("shutter_window_graffiti", -10d, 0.5, 11.72, 0d);
            kiosk(3d, -9.8);
            b.Prop("shutter_window", 3d, 0.5, -11.1, 180d);
            foreach (var (x, z, r) in new[] { (-25d, 8.8, 90d), (11d, 8.8, 85d), (24d, -8.6, 95d), (-18d, -8.5, 88d) }) b.Prop("concrete_road_barrier_02", x, 0d, z, r).Prop("concrete_road_barrier_02", x, 0d, z + 1.7 * (z > 0d ? 1d : -1d), r + 4d);
            Sandbags(b, 33d, 9.5, 3d, false);
            Sandbags(b, 35d, -9d, 3.1, false);
            b.Crate(-31d, 0d, 9.6, 1.2, 0.2).Crate(-1d, 0d, -8.8, 1.2, -0.1).Crate(30d, 0d, -11.8, 1.2, 0.1).Crate(28.7, 0d, -12d, 1.1, 0.4);
            b.Prop("trash_can_rust", -20d, 0d, 13.3, 180d).Prop("trash_can", 6.4, 0d, -13.2, 0d).Prop("trashbag", 6.9, 0d, -12.6, 0d).Prop("trashbag", -21.2, 0d, 13d, 90d).Prop("barrel_03", 39.6, 0d, 12.8, 0d).Prop("barrel_01", 40.4, 0d, 12.4, 40d);
            b.Prop("wetfloorsign_01", 17d, 0d, 9.5, 20d).Prop("ammo_crate", 37.4, 0d, -12.9, 10d).Prop("ammo_crate", 37.3, 0.3, -12.9, 0d).Prop("wooden_military_crate", 38.7, 0d, -12.9, 5d);
            foreach (var s in new[] { -1d, 1d }) { b.Pipe(V(-42d, 5.5, s * 13.6), V(42d, 5.5, s * 13.6), 0.3, 0x6f7a78); b.Pipe(V(-42d, 5.1, s * 13.7), V(42d, 5.1, s * 13.7), 0.14, 0x9a3b22); }
            foreach (var x in new[] { -24d, 0d, 24d })
                foreach (var s in new[] { -1d, 1d })
                {
                    b.Deco(V(x, 3.5, s * 13.8), V(3.4, 0.7, 0.08), "paintedSteel", new SolidOpts { Tint = 0x1f3d40 });
                    b.Deco(V(x, 3.5, s * 13.74), V(2.8, 0.08, 0.03), "flat", new SolidOpts { Tint = 0xe8e2cc, Unlit = true });
                }
            // Luzes: poucas funcionando.
            for (double x = -30d; x <= 36d; x += 12d)
                foreach (var s in new[] { -1d, 1d })
                {
                    var dead = Rnd() < 0.2;
                    if (dead) b.Deco(V(x, H - 0.05, s * 10d), V(1.9, 0.08, 0.26), "flat", new SolidOpts { Tint = 0x80857f, Unlit = true });
                    else b.Tube(x, H, s * 10d, true, 0xd6e8dc, 130d, 1.8, new LightOpts { Flicker = Rnd() < 0.3 });
                }
            b.Tube(-59d, 8.2, -6d, false, 0xcfe0ff, 60d);
            b.Tube(-59d, 8.2, 6d, false, 0xcfe0ff, 60d, 1.8, new LightOpts { Flicker = true });
            b.Tube(-46d, 8.2, 0d, false, 0xcfe0ff, 44d);
            b.Tube(22d, 3.4, 18.5, true, 0xffe0b0, 26d);
            b.Tube(34d, 3.4, 18.5, true, 0xffe0b0, 26d);
            foreach (var x in new[] { -26d, -18d, -8d, -1d }) b.Tube(x, 2.5, 2.6, true, 0xffd9a0, 9d, 1.0);
            foreach (var x in new[] { 16d, 24d }) b.Tube(x, 2.5, -2.6, true, 0xbfe0ff, 9d, 1.0, new LightOpts { Flicker = x > 20d });
            b.Tube(50d, 4.2, 0d, false, 0xff3420, 30d);
            b.Tube(59d, 4.2, 0d, false, 0xdcecff, 40d);
            b.Light(V(12d, 5d, 0d), 0x9fc2ff, 30d, new LightOpts { Spot = true, Angle = 60d, Range = 14d, Realtime = true });
            b.Enemy(EnemyKind.Scout, "start", -34d, 0d, 11d, 90d, new[] { (-38d, 11d), (-20d, 10.8) }).Enemy(EnemyKind.Scout, "start", -34d, 0d, -11d, 90d, new[] { (-38d, -11d), (-24d, -10d) });
            b.Enemy(EnemyKind.Scout, "start", -4d, 0d, 9d, 90d, new[] { (-14d, 9d), (0d, 9.4) }).Enemy(EnemyKind.Heavy, "start", 14d, 0d, 11d, 90d, new[] { (14d, 11d), (27d, 10d) });
            b.Enemy(EnemyKind.Scout, "start", 8d, 0d, -11d, 90d, new[] { (0d, -12d), (20d, -10.6) }).Enemy(EnemyKind.Marksman, "start", 39d, 0d, -9.5, 90d).Enemy(EnemyKind.Scout, "start", 22d, 0d, 18d, 0d, new[] { (20d, 17d), (26d, 20.5) });
            b.Enemy(EnemyKind.Scout, "a", 39d, 0d, 8d, 90d, null, true).Enemy(EnemyKind.Scout, "a", 39d, 0d, 10d, 90d, null, true).Enemy(EnemyKind.Scout, "a", -46d, 0d, -11.5, -90d, null, true);
            b.Enemy(EnemyKind.Heavy, "b", -40d, 0d, -11d, -90d, null, true).Enemy(EnemyKind.Scout, "b", -40d, 0d, 11d, -90d, null, true).Enemy(EnemyKind.Marksman, "b", 48d, -1.1, -2d, 90d, null, true).Enemy(EnemyKind.Scout, "b", 47d, -1.1, 2d, 90d, null, true);
            b.Pickup(PickupKind.Ammo, 24.5, 0d, 21.4).Pickup(PickupKind.Armor, 34.5, 0d, 21.8).Pickup(PickupKind.Health, 20d, 0d, -2.6).Pickup(PickupKind.Ammo, -22d, 0d, 2.6).Pickup(PickupKind.Ammo, 39.8, 0d, -11.6);
            ShopArcade(b);
            TrainDepot(b);
            StationDetails(b);
            StationClutter(b);
            return b.Build(new LevelDef { Index = 1,
                Id = "station",
                Name = "Estação Lameiro",
                Place = "Linha 3, desativada · 23h15",
                Briefing = "A carga segue por baixo da cidade. Religue os dois quadros de energia para abrir a comporta do túnel, chegue à oficina de trens e destrave o portão dos fundos.",
                BoundsMin = V(-107d, -2.5, -23d), BoundsMax = V(133d, 9d, 24d),
                Env = new LevelEnv { Hdri = "qwantani_moonrise_puresky",
                Sky = null,
                SkyRotation = 0f,
                SkyIntensity = 0f,
                EnvIntensity = 0.4f,
                HasSun = false,
                FogColor = 0x0e1514, FogNear = (float)10d, FogFar = (float)85d,
                Background = 0x050807,
                Exposure = 1.3f,
                Fill = 0.3f,
                Particles = "dust",
                Reverb = 2.8f,
                Ambience = "station" },
                Objectives = new List<ObjectiveDef> { new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Religue os quadros de energia", Terminals = new List<string> { "quadroA", "quadroB" }, Reward = 300 },
                    new ObjectiveDef { Type = ObjectiveType.Eliminate, Label = "Quebre o cerco", Groups = new List<string> { "b" }, Spawn = new List<string> { "b" }, Reward = 200 },
                    new ObjectiveDef { Type = ObjectiveType.Activate, Label = "Destrave o portão da oficina", Terminals = new List<string> { "portao" }, Spawn = new List<string> { "depot" }, Reward = 250 },
                    new ObjectiveDef { Type = ObjectiveType.Reach, Label = "Saia pelos fundos da oficina", Zone = new Zone { P = V(128d, -1.1, 0d), R = 2.6f }, Spawn = new List<string> { "last" }, Reward = 100 } },
                Terminals = new List<TerminalDef> { new TerminalDef { Id = "quadroA", Label = "Quadro A", P = V(31d, 0d, -13.5), Yaw = (float)(Math.PI), HoldSeconds = 2.5f },
                    new TerminalDef { Id = "quadroB", Label = "Quadro B", P = V(34d, 0d, 22.3), Yaw = 0f, HoldSeconds = 2.5f },
                    new TerminalDef { Id = "portao", Label = "Comando do portão", P = V(66.5, 2.9, 19.6), Yaw = (float)(Math.PI / 2d), HoldSeconds = 3f } },
                Gates = new List<GateDef> { new GateDef { P = V(44d, 1.55, 0d), S = V(0.25, 5.3, 9.7), Mat = "paintedSteel", Tint = 0x6b6f66, OpensOn = 0 },
                    new GateDef { P = V(120d, 1.1, 0d), S = V(0.2, 4.4, 6d), Mat = "shutter", Tint = 0xffffff, OpensOn = 2 } },
                StartP = V(-101.6, 3.6, 2.4), StartYaw = (float)(-Math.PI / 2d),
                Exit = new Zone { P = V(128d, -1.1, 0d), R = 2.6f },
                Reward = 550,
                Difficulty = new Difficulty { Reaction = 1.15f, Accuracy = 0.9f, Health = 1f } });
        }
    }
}
