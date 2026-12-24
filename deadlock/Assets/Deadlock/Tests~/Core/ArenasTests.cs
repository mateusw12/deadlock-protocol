using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/arenas.test.ts
    public class ArenasTests
    {
        private static readonly Side[] Sides = { Side.Attack, Side.Defense };
        private static readonly Site[] Sites = { Site.A, Site.B };
        /// <summary>Mesmo ritmo usado em tests/arenas.test.ts, em m/s.</summary>
        private const float Pace = 3.4f;
        public static IEnumerable<string> Ids => ArenaRules.Arenas.Keys;

        private static readonly Dictionary<string, (IPhysicsWorld, NavGrid)> Built = new Dictionary<string, (IPhysicsWorld, NavGrid)>();
        private static (IPhysicsWorld Phys, NavGrid Nav) World(string id)
        {
            if (Built.TryGetValue(id, out var w)) return w;
            LevelDef level = MatchConfigRules.FreeLevel(Levels.All().First(l => l.Id == id), BotSkill.Normal);
            var phys = new ManagedPhysics(level);
            return Built[id] = (phys, new NavGrid(phys, level));
        }
        private static float Length(List<Vec3> path) { float n = 0; for (int i = 1; i < path.Count; i++) n += Vec3.Flat(path[i], path[i - 1]); return n; }

        [Test] public void TodoCenarioMarcadoExiste()
        {
            Assert.That(ArenaRules.Arenas, Is.Not.Empty);
            foreach (string id in Ids) Assert.That(Levels.All().Select(l => l.Id), Does.Contain(id));
        }

        [TestCaseSource(nameof(Ids))] public void CadaBaseComportaOTimeInteiro(string id)
        {
            Arena arena = ArenaRules.Get(id); NavGrid nav = World(id).Nav;
            foreach (Side side in Sides) for (int seed = 1; seed <= 40; seed++)
            {
                List<Vec3> spots = ArenaRules.BaseSpots(nav, new Rng(seed), arena.Bases[side], BombRules.PerTeam);
                Assert.That(spots, Has.Count.EqualTo(BombRules.PerTeam));
                Assert.That(spots.All(p => ArenaRules.Inside(arena.Bases[side], p)), Is.True);
                for (int i = 0; i < spots.Count; i++) for (int k = i + 1; k < spots.Count; k++) Assert.That(Vec3.Flat(spots[i], spots[k]), Is.GreaterThanOrEqualTo(1.4f));
            }
        }

        /// <summary>Em 8x8, um sorteio ruim em cada vinte não cabia na base e derrubava a partida.</summary>
        [TestCaseSource(nameof(Ids))] public void CadaBaseComportaOitoEmQualquerSorteio(string id)
        {
            Arena arena = ArenaRules.Get(id); NavGrid nav = World(id).Nav;
            foreach (Side side in Sides) for (int seed = 1; seed <= 300; seed++) Assert.That(ArenaRules.BaseSpots(nav, new Rng(seed), arena.Bases[side], 8), Has.Count.EqualTo(8));
        }

        [TestCaseSource(nameof(Ids))] public void PontosTemChaoLivreEFicamLonge(string id)
        {
            Arena arena = ArenaRules.Get(id); NavGrid nav = World(id).Nav;
            foreach (Site s in Sites) Assert.That(ArenaRules.FloorOf(nav, arena.Sites[s]).Count * NavRules.Cell * NavRules.Cell, Is.GreaterThan(20));
            Assert.That(Length(nav.FindPath(ArenaRules.Middle(nav, arena.Sites.A), ArenaRules.Middle(nav, arena.Sites.B))), Is.GreaterThan(35));
        }

        [TestCaseSource(nameof(Ids))] public void QuemNasceNoAtaqueNaoEVistoDaBaseRivalNemDosPontos(string id)
        {
            Arena arena = ArenaRules.Get(id); (IPhysicsWorld phys, NavGrid nav) = World(id);
            var eyes = ArenaRules.FloorOf(nav, arena.Bases.Attack).Where((_, i) => i % 3 == 0).Select(p => new Watcher(p, p.Y + 1.6f)).ToList();
            foreach (Area area in new[] { arena.Bases.Defense, arena.Sites.A, arena.Sites.B })
                Assert.That(ArenaRules.FloorOf(nav, area).Where((p, i) => i % 3 == 0 && SpawnsRules.Exposed(phys, p, eyes)), Is.Empty);
        }

        [TestCaseSource(nameof(Ids))] public void OsDoisTimesChegamEmTempoParecidoComADefesaUmPoucoAntes(string id)
        {
            Arena arena = ArenaRules.Get(id); NavGrid nav = World(id).Nav;
            float Time(Side side, Site site)
            {
                Vec3 to = ArenaRules.Middle(nav, arena.Sites[site]);
                var paths = ArenaRules.BaseSpots(nav, new Rng(7), arena.Bases[side], BombRules.PerTeam).Select(p => nav.FindPath(p, to)).ToList();
                Assert.That(paths.All(p => p.Count > 1), Is.True);
                return paths.Sum(Length) / BombRules.PerTeam / Pace;
            }
            float[] lead = Sites.Select(s => { float attack = Time(Side.Attack, s), defense = Time(Side.Defense, s); Assert.That(attack, Is.LessThan(20)); return attack - defense; }).ToArray();
            TestContext.Out.WriteLine($"{id}: vantagem da defesa {lead[0]:0.00} s em A, {lead[1]:0.00} s em B");
            foreach (float l in lead) Assert.That(l, Is.GreaterThan(1).And.LessThan(4));
            // Nenhum dos pontos é bem mais fácil de defender que o outro.
            Assert.That(MathF.Abs(lead[0] - lead[1]), Is.LessThan(1));
        }

        [TestCaseSource(nameof(Ids))] public void HaDoisCaminhosSeparadosDeCadaBaseParaCadaPonto(string id)
        {
            Arena arena = ArenaRules.Get(id); NavGrid nav = World(id).Nav;
            foreach (Side side in Sides) foreach (Site site in Sites)
            {
                Area home = arena.Bases[side], goal = arena.Sites[site];
                (List<Vec3> first, List<Vec3> second) = ArenaRules.Routes(nav, home, goal);
                Area[] ends = { ArenaRules.Grow(home, 5), ArenaRules.Grow(goal, 5) };
                List<Vec3> Mid(List<Vec3> path) => path.Where(p => !ends.Any(e => ArenaRules.Inside(e, p))).ToList();
                Assert.That(second.Count, Is.GreaterThan(1), $"{side} {site}");
                Assert.That(Mid(second).Where(p => Mid(first).Any(q => Vec3.Flat(p, q) < 1.5f && MathF.Abs(p.Y - q.Y) < 1)), Is.Empty, $"{side} {site}");
                Assert.That(Length(second) / Length(first), Is.LessThan(1.4f), $"{side} {site}");
            }
        }

        [TestCaseSource(nameof(Ids))] public void SoValePlantarDentroDoPontoENoAndarDele(string id)
        {
            Arena arena = ArenaRules.Get(id); NavGrid nav = World(id).Nav;
            foreach (Site s in Sites)
            {
                Vec3 p = ArenaRules.Middle(nav, arena.Sites[s]);
                Assert.That(ArenaRules.SiteAt(arena, p), Is.EqualTo(s));
                Assert.That(ArenaRules.SiteAt(arena, new Vec3(p.X, p.Y + 3, p.Z)), Is.EqualTo(Site.None));
                Assert.That(ArenaRules.SiteAt(arena, new Vec3(arena.Sites[s].X1 + 0.1f, p.Y, p.Z)), Is.EqualTo(Site.None));
            }
            foreach (Side side in Sides) Assert.That(ArenaRules.SiteAt(arena, ArenaRules.Middle(nav, arena.Bases[side])), Is.EqualTo(Site.None));
        }

        [Test] public void AEscolhaDeMapaOfereceOsCenariosMarcados()
        {
            Assert.That(BombConfigRules.BombLevels.Select(i => Levels.Get(i).Id), Is.EquivalentTo(Ids));
            foreach (int level in BombConfigRules.BombLevels) Assert.That(BombConfigRules.ParseBomb($"{{\"level\":{level}}}").Level, Is.EqualTo(level));
            foreach (string bad in new[] { "1", "99", "\"2\"", "null" }) Assert.That(BombConfigRules.ParseBomb($"{{\"level\":{bad}}}").Level, Is.EqualTo(BombConfigRules.BombLevels[0]));
        }
    }
}
