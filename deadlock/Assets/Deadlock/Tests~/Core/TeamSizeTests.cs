using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Os maiores times cabem nos mapas: base, nascimento e nomes.</summary>
    public class TeamSizeTests
    {
        [Test]
        public void BasesDoModoBombaComportamOMaiorTime([ValueSource(typeof(BombConfigRules), nameof(BombConfigRules.BombLevels))] int index)
        {
            LevelDef l = Levels.Get(index); var nav = new NavGrid(new ManagedPhysics(l), l); int most = MatchConfigRules.TeamLimit(l);
            foreach (Side side in new[] { Side.Attack, Side.Defense })
                for (int seed = 1; seed <= 20; seed++)
                    Assert.That(ArenaRules.BaseSpots(nav, new Rng(seed), ArenaRules.Get(l.Id).Bases[side], most), Has.Count.EqualTo(most), $"{l.Id} {side}");
        }

        [Test]
        public void ConquistaCheiaNasceSeparadaEJoga([Values("village", "ruins")] string id)
        {
            int most = ConquestRules.MaxTeam;
            var sim = new Simulation(MatchConfigRules.FreeLevel(Levels.All().First(l => l.Id == id), BotSkill.Normal), new Loadout(), 3, new ConquestConfig { PerTeam = most, Points = 1000, Minutes = 0 });
            Assert.That(sim.Enemies, Has.Count.EqualTo(most * 2 - 1));
            for (int i = 0; i < sim.Enemies.Count; i++) for (int k = i + 1; k < sim.Enemies.Count; k++)
                Assert.That(Vec3.Flat(sim.Enemies[i].Pos, sim.Enemies[k].Pos), Is.GreaterThan(0.9f), $"{i} e {k}");
            var input = new PlayerInput();
            for (int i = 0; i < 60 * 40; i++) { sim.Step(input); sim.Drain(); }
            Assert.That(sim.Match.War.Held(0) + sim.Match.War.Held(1), Is.GreaterThan(0));
        }

        [Test]
        public void NomesNaoSeRepetemNoMaiorTime()
        {
            foreach (SquadDef s in Squads.All) { Assert.That(s.Names, Is.Unique); Assert.That(s.Names, Has.Count.GreaterThanOrEqualTo(ConquestRules.MaxTeam)); }
            Assert.That(Squads.All[0].Names.Intersect(Squads.All[1].Names), Is.Empty);
        }
    }
}
