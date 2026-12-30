using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Os bots se espalham: não andam em bando nem caem todos juntos sobre o mesmo adversário.</summary>
    public class HerdTests
    {
        public enum Play { Teams, Elimination, Conquest, Bomb }
        /// <summary>Herd: parte do tempo com dois ou mais do time a menos de 10 m. Near: distância média ao aliado mais próximo.
        /// Gang: de todo adversário perseguido, parte do tempo com três ou mais atrás dele. Cells: quadras de 6 m pisadas.</summary>
        private struct Sums { public double Herd, Near, Gang; public int Cells, Kills, Won0, Won1; }

        private static Simulation Open(Play play, int level, BotSkill skill, int seed)
        {
            LevelDef l = Levels.Get(level);
            switch (play)
            {
                case Play.Teams: { var c = new MatchConfig { Level = level, Skill = skill, PerTeam = 6, Minutes = 10 }; return new Simulation(MatchConfigRules.FreeLevel(l, skill, MatchConfigRules.TeamPlay(c)), new Loadout(), seed, c); }
                case Play.Conquest: { var c = new ConquestConfig { Level = level, Skill = skill, PerTeam = 10 }; return new Simulation(MatchConfigRules.FreeLevel(l, skill, MatchConfigRules.TeamPlay(c)), new Loadout(), seed, c); }
                case Play.Elimination: { var c = new EliminationConfig { Level = level, Skill = skill, PerTeam = 6, Watch = true }; return new Simulation(BombConfigRules.BombLevel(l, skill, MatchConfigRules.TeamPlay(c)), new Loadout(), seed, c); }
                default: { var c = new BombConfig { Level = level, Skill = skill, Watch = true }; return new Simulation(BombConfigRules.BombLevel(l, skill, MatchConfigRules.TeamPlay(c)), new Loadout(), seed, c); }
            }
        }

        private static Sums Watch(Play play, int level, BotSkill skill, int seed, double seconds)
        {
            var sim = Open(play, level, skill, seed); var input = new PlayerInput(); var o = new Sums(); int all = 0, chased = 0; var cells = new HashSet<(int, int, int)>(); var after = new Dictionary<int, int>(); float started = 0;
            for (int i = 0; i < seconds * 60 && sim.Status == SimStatus.Running; i++)
            {
                sim.Step(input);
                foreach (var ev in sim.Drain()) if (ev is Kill k) { o.Kills++; var by = k.By.HasValue ? sim.Enemies.FirstOrDefault(b => b.Id == k.By.Value) : null; if (by != null) { if (by.Team == 0) o.Won0++; else o.Won1++; } }
                if (sim.Bomb != null && sim.Bomb.Rules.Phase != Phase.Live && sim.Bomb.Rules.Phase != Phase.Planted) started = sim.Time;
                // Logo depois de nascer estão todos juntos: não conta.
                if (sim.Time - started < 12 || i % 30 != 0) continue;
                after.Clear();
                foreach (var e in sim.Enemies)
                {
                    if (!e.Alive) continue;
                    cells.Add((e.Team, (int)MathF.Floor(e.Pos.X / 6), (int)MathF.Floor(e.Pos.Z / 6)));
                    int by = 0; float d = 60;
                    foreach (var m in sim.Enemies) if (m != e && m.Alive && m.Team == e.Team && MathF.Abs(m.Pos.Y - e.Pos.Y) < 3) { float f = Vec3.Flat(m.Pos, e.Pos); if (f < 10) by++; d = MathF.Min(d, f); }
                    all++; o.Near += d; if (by >= 2) o.Herd++;
                    if (e.Target != null && e.Target.Alive && (e.State == AIState.Attack || e.State == AIState.Chase || e.State == AIState.Alert || e.State == AIState.Search)) { after.TryGetValue(e.Target.Id, out int n); after[e.Target.Id] = n + 1; }
                }
                chased += after.Count; o.Gang += after.Values.Count(n => n >= 3);
            }
            o.Herd /= Math.Max(1, all); o.Near /= Math.Max(1, all); o.Gang /= Math.Max(1, chased); o.Cells = cells.Count;
            return o;
        }

        // Medido em três partidas, antes de cada um escolher o próprio caminho: Eliminação 64% e 68%, Conquista 38% e 44%.
        [TestCase(Play.Elimination, BotSkill.Hard)] [TestCase(Play.Elimination, BotSkill.Extreme)] [TestCase(Play.Conquest, BotSkill.Hard)] [TestCase(Play.Conquest, BotSkill.Extreme)]
        public void NoDificilENoMuitoDificilNaoAndamEmBando(Play play, BotSkill skill)
        {
            var r = Enumerable.Range(3, 3).Select(s => Watch(play, 5, skill, s, 60)).ToList();
            string info = $"bando={r.Average(x => x.Herd):P0} mesmo alvo={r.Average(x => x.Gang):P0} abates={r.Sum(x => x.Kills)}";
            Assert.That(r.Average(x => x.Herd), Is.LessThan(0.32), info); Assert.That(r.Average(x => x.Gang), Is.LessThan(0.27), info);
            // Espalhados, mas ainda se encontram e lutam.
            Assert.That(r.Sum(x => x.Kills), Is.GreaterThan(10), info);
        }

        [Test, Explicit]
        public void MedeOBando([Values] Play play, [Values(BotSkill.Normal, BotSkill.Hard, BotSkill.Extreme)] BotSkill skill)
        {
            int level = int.Parse(Environment.GetEnvironmentVariable("HERD_LEVEL") ?? "1");
            if (play == Play.Conquest && !ConquestRules.Fits(Levels.Get(level)) || play == Play.Bomb && !BombConfigRules.BombLevels.Contains(level)) Assert.Ignore();
            var r = Enumerable.Range(3, 3).Select(s => Watch(play, level, skill, s, 120)).ToList();
            TestContext.Progress.WriteLine($"MEDE {level} {play} {skill} bando={r.Average(x => x.Herd):P0} mesmoalvo={r.Average(x => x.Gang):P0} perto={r.Average(x => x.Near):F1} quadras={r.Average(x => x.Cells):F0} abates={r.Average(x => x.Kills):F0} ({r.Sum(x => x.Won0)}x{r.Sum(x => x.Won1)})");
        }
    }
}
