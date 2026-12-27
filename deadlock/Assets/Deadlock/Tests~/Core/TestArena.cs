using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/helpers/arena.ts
    /// <summary>Piso vazio de 40 × 40 m, com o jogador na origem olhando para -Z.</summary>
    public sealed class TestArena
    {
        public readonly Simulation Sim;
        public readonly PlayerInput Input = new PlayerInput();
        public readonly List<SimEvent> Events = new List<SimEvent>();
        /// <summary>Roda depois de cada passo: para mover à mão um inimigo congelado.</summary>
        public Action AfterStep;

        public static EnemySpawn Foe(float x, float z, float yaw = 0, EnemyKind kind = EnemyKind.Scout, params Vec3[] patrol)
            => new EnemySpawn { Kind = kind, P = new Vec3(x, 0, z), Yaw = yaw, Patrol = patrol.ToList() };

        public TestArena(EnemySpawn[] spawns = null, Action<Loadout> loadout = null, Action<LevelBuilder> build = null, float health = 1, bool lights = false)
        {
            spawns ??= new EnemySpawn[0];
            var b = new LevelBuilder();
            b.Floor(-20, -20, 20, 20, "concrete");
            build?.Invoke(b);
            var level = Levels.Get(0).Clone();
            b.Build(level);
            level.Solids = b.Solids; level.Props = b.Props; level.Fixtures = b.Fixtures;
            if (!lights) level.Lights = new List<LevelLight>(); level.Shafts = new List<LightShaft>(); level.Pickups = new List<PickupDef>();
            level.BoundsMin = new Vec3(-20, -2, -20); level.BoundsMax = new Vec3(20, 6, 20);
            level.StartP = Vec3.Zero; level.StartYaw = 0;
            level.Difficulty = new Difficulty { Reaction = 1, Accuracy = 1, Health = health };
            var kit = new Loadout();
            loadout?.Invoke(kit);
            Sim = new Simulation(level, kit, 7);
            // Cada um fica exatamente onde o teste pediu.
            foreach (var s in spawns)
            {
                var e = Sim.AddEnemy(s);
                e.Pos = Sim.Nav.Point(Sim.Nav.Nearest(s.P, 2.5f));
                e.Home = e.Pos;
            }
            Sim.Drain();
        }

        /// <summary>Avança o tempo com a entrada atual, ou até a condição valer.</summary>
        public bool Run(double seconds, Func<bool> until = null)
        {
            int n = (int)Math.Floor(seconds * 60 + 0.5);
            for (int i = 0; i < n; i++)
            {
                Sim.Step(Input);
                Events.AddRange(Sim.Drain());
                AfterStep?.Invoke();
                if (until != null && until()) return true;
            }
            return false;
        }
        public List<T> Of<T>() where T : SimEvent => Events.OfType<T>().ToList();
        /// <summary>Troca para a faca e espera o saque.</summary>
        public TestArena Draw() { Input.Slot = SlotPick.Melee; Run(0.6); Events.Clear(); return this; }
        /// <summary>Põe o jogador a `d` metros do inimigo 0, de frente para ele; `yaw` 0 deixa o inimigo de costas.</summary>
        public TestArena Face(float d, float yaw)
        {
            var e = Sim.Enemies[0];
            Sim.Player.Pos = new Vec3(e.Pos.X, Sim.Player.Pos.Y, e.Pos.Z + d);
            e.Yaw = yaw;
            return this;
        }
        public void Slash() { Input.Fire = true; Run(SimulationRules.FixedDt); Input.Fire = false; Run(0.15); }
        public void Stab() { Input.Aim = true; Run(SimulationRules.FixedDt); Input.Aim = false; Run(0.25); }

        /// <summary>toBeCloseTo do vitest.</summary>
        public static void Near(double actual, double expected, int digits = 2) => Assert.That(actual, Is.EqualTo(expected).Within(0.5 * Math.Pow(10, -digits)));
    }
}
