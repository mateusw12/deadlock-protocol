using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class SquadPlayTests
    {
        [Test]
        public void TaticaDeEquipeSoNoMuitoDificilOuNosModosDeObjetivoDoDificil()
        {
            bool On(ModeConfig c, BotSkill s) { c.Skill = s; return MatchConfigRules.TeamPlay(c); }
            Assert.That(new ModeConfig[] { new MatchConfig(), new BombConfig(), new EliminationConfig(), new ConquestConfig() }.All(c => On(c, BotSkill.Extreme)));
            Assert.That(On(new EliminationConfig(), BotSkill.Hard) && On(new ConquestConfig(), BotSkill.Hard));
            Assert.That(On(new MatchConfig(), BotSkill.Hard) || On(new BombConfig(), BotSkill.Hard) || On(new EliminationConfig(), BotSkill.Normal) || On(new FreeForAllConfig(), BotSkill.Extreme), Is.False);
        }

        [Test]
        public void OTimeTemJeitosDiferentesEGrandeRepeteArmaMasNaoJeito()
        {
            var team = Enumerable.Range(0, 16).Select(i => RosterRules.ProfileOf(i, SquadId.Police)).ToList();
            Assert.That(team.Take(8).Select(d => d.Temper).Distinct().Count(), Is.EqualTo(5));
            for (int i = 0; i < 8; i++) Assert.That(team[i + 8].Temper, Is.Not.EqualTo(team[i].Temper));
            var k = MatchConfigRules.FreeLevel(Levels.Get(1), BotSkill.Hard).Difficulty.Doctrine;
            var own = Enum.GetValues(typeof(Temper)).Cast<Temper>().Select(t => DoctrineRules.Own(k, t)).ToList();
            Assert.That(own.Select(d => (d.Caution, d.Suppress)).Distinct().Count(), Is.EqualTo(5));
            Assert.That(own.Any(d => d.Team || d.Regroup), Is.False);
        }

        /// <summary>Distância média do destino ao adversário, por jeito.</summary>
        [Test]
        public void CadaJeitoEscolheODestinoDele()
        {
            var l = MatchConfigRules.FreeLevel(Levels.Get(1), BotSkill.Normal);
            var sim = new Simulation(l, new Loadout(), 4, new MatchConfig { Level = 1, PerTeam = 6 });
            var squads = (SquadPlay)typeof(TeamMatch).GetField("_squads", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sim.Match);
            var e = sim.Enemies.First(b => b.Team == 1); var mates = sim.Enemies.Where(b => b.Team == 1 && b != e).ToList(); var foes = sim.Enemies.Where(b => b.Team == 0).ToList();
            (float foe, float mate) Mean(Temper t)
            {
                e.Def.Temper = t; var o = new List<(float, float)>();
                for (int i = 0; i < 300; i++) { var g = squads.Goal(e); if (g != null) o.Add((Math.Min(Vec3.Flat(g.Value, sim.Player.Pos), foes.Min(f => Vec3.Flat(g.Value, f.Pos))), mates.Min(m => Vec3.Flat(g.Value, m.Pos)))); }
                return (o.Average(p => p.Item1), o.Average(p => p.Item2));
            }
            var hunter = Mean(Temper.Hunter); var guard = Mean(Temper.Guard); var buddy = Mean(Temper.Buddy);
            Assert.That(hunter.foe, Is.LessThan(guard.foe), $"{hunter} {guard} {buddy}");
            Assert.That(buddy.mate, Is.LessThan(hunter.mate), $"{hunter} {guard} {buddy}");
        }

        [Test]
        public void NaEliminacaoMuitoDificilCercamEmAlas()
        {
            var c = new EliminationConfig { Level = 1, Skill = BotSkill.Extreme, Watch = true, PerTeam = 5 };
            var sim = new Simulation(BombConfigRules.BombLevel(Levels.Get(1), c.Skill, MatchConfigRules.TeamPlay(c)), new Loadout(), 6, c);
            var squads = (SquadPlay)typeof(BombPlay).GetField("_squads", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sim.Bomb);
            int wings = 0, rounds = 0; var input = new PlayerInput();
            for (int i = 0; i < 60 * 200 && sim.Status == SimStatus.Running; i++)
            {
                sim.Step(input); rounds += sim.Drain().OfType<BombRoundEnd>().Count();
                if (squads.Wings(0) == 2 || squads.Wings(1) == 2) wings++;
                if (sim.Bomb.Rules.Phase == Phase.Buy) Assert.That(squads.Wings(0) + squads.Wings(1), Is.EqualTo(0));
            }
            Assert.That(rounds, Is.GreaterThan(0));
            Assert.That(wings, Is.GreaterThan(0));
        }
    }
}
