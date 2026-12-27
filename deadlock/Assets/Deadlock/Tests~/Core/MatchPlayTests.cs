using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/matchPlay.test.ts: partidas inteiras só com bots lutando; o jogador fica parado.
    public class MatchPlayTests
    {
        [TestCase(0, 5)] [TestCase(1, 8)] [TestCase(2, 5)] [TestCase(3, 3)] [TestCase(4, 5)]
        public void APartidaVaiAteOFimENinguemFicaPreso(int level, int perTeam)
        {
            var sim = new Simulation(MatchConfigRules.FreeLevel(Levels.Get(level), BotSkill.Normal), new Loadout { Primary = WeaponId.Smg }, 21 + level,
                new MatchConfig { Level = level, PerTeam = perTeam, Minutes = 3, Skill = BotSkill.Normal, Squad = level % 2 != 0 ? SquadId.Rust : SquadId.Police, FriendlyFire = false });
            var match = (TeamMatch)sim.Match;
            var input = new PlayerInput();
            var rest = new Dictionary<int, (float x, float z, float t)>();
            var dead = new Dictionary<int, float>();
            var astray = new HashSet<int>();
            float still = 0; int off = 0, kills = 0, botKills = 0, late = 0, alone = 0;
            for (int i = 0; sim.Status == SimStatus.Running; i++)
            {
                sim.Step(input);
                foreach (var ev in sim.Drain())
                {
                    if (!(ev is Kill e)) continue;
                    kills++;
                    if (e.By.HasValue && e.By != 0 && e.Victim != 0) botKills++;
                    if (match.Board.Members[e.Victim].Team == (e.By.HasValue ? match.Board.Members[e.By.Value].Team : -1)) alone++;
                    dead[e.Victim] = sim.Time;
                }
                if (i % 30 != 0) continue;
                var up = new HashSet<int>();
                foreach (var e in sim.Enemies)
                {
                    if (!e.Alive) continue;
                    up.Add(match.MemberOf(e.Id).Id);
                    // Subindo um degrau a altura atrasa um instante, e quem pula janela está no peitoril de propósito; fora da área por duas leituras seguidas é erro.
                    if (e.Climbing || sim.Nav.Nearest(e.Pos.X, e.Pos.Y, e.Pos.Z, 0.5f, 0.7f) >= 0) astray.Remove(e.Id); else if (astray.Contains(e.Id)) off++; else astray.Add(e.Id);
                    // Trocar tiros parado é escolha; preso é não sair do lugar sem adversário à vista.
                    if (!rest.TryGetValue(e.Id, out var r) || e.SeesTarget || Mathx.Hypot(r.x - e.Pos.X, r.z - e.Pos.Z) > 1) rest[e.Id] = (e.Pos.X, e.Pos.Z, sim.Time);
                    else still = MathF.Max(still, sim.Time - r.t);
                }
                foreach (var d in dead) if (d.Key != 0 && !up.Contains(d.Key) && sim.Time - d.Value > 5) late++;
            }
            var score = match.Board.Score.ToArray();
            string info = $"time={sim.Time} score={score[0]}x{score[1]} kills={kills} botKills={botKills} still={still}";
            TestContext.Progress.WriteLine(info);
            Assert.That(Math.Abs(sim.Time - 180), Is.LessThan(SimulationRules.FixedDt * 2), info);
            Assert.That(score[0] + score[1], Is.EqualTo(kills));
            Assert.That((off, late, alone), Is.EqualTo((0, 0, 0)), info);
            Assert.That(still, Is.LessThan(14), info);
            Assert.That(botKills, Is.GreaterThan(perTeam * 2), info);
            Assert.That(score.Min(), Is.GreaterThan(0), info);
        }

        [Test]
        public void ComFogoAmigoQuaseNuncaDerrubamAlguemDoProprioTime()
        {
            var sim = new Simulation(MatchConfigRules.FreeLevel(Levels.Get(1), BotSkill.Normal), new Loadout { Primary = WeaponId.Smg }, 5,
                new MatchConfig { Level = 1, PerTeam = 8, Minutes = 3, FriendlyFire = true });
            var input = new PlayerInput(); var board = ((TeamMatch)sim.Match).Board;
            int kills = 0, own = 0, wrong = 0;
            while (sim.Status == SimStatus.Running)
            {
                sim.Step(input);
                foreach (var ev in sim.Drain()) if (ev is Kill e) { kills++; if (e.By.HasValue && board.Members[e.By.Value].Team == board.Members[e.Victim].Team) own++; }
                foreach (var e in sim.Enemies) if (e.Target != null && e.Target.Team == e.Team) wrong++;
            }
            var score = board.Score.ToArray();
            string info = $"kills={kills} own={own} score={score[0]}x{score[1]}";
            Assert.That(wrong, Is.EqualTo(0));
            Assert.That(kills, Is.GreaterThan(16), info);
            Assert.That(own / (double)kills, Is.LessThan(0.08), info);
            Assert.That(score[0] + score[1], Is.EqualTo(kills - 2 * own), info);
        }
    }
}
