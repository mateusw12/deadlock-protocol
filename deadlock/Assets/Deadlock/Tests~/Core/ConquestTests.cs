using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class ConquestTests
    {
        /// <summary>Galpão 12 com três setores postos entre os dois cantos da malha.</summary>
        private static LevelDef Field()
        {
            var l = MatchConfigRules.FreeLevel(Levels.Get(0), BotSkill.Normal); var nav = new NavGrid(new ManagedPhysics(l), l); var pts = nav.Open.Select(n => nav.Point(n)).OrderBy(p => p.Z).ToList();
            l.Sectors = new List<SectorDef>();
            for (int i = 0; i < 5; i++)
            {
                Vec3 p = pts[(int)((pts.Count - 1) * (0.04f + 0.23f * i))];
                l.Sectors.Add(new SectorDef { Id = i == 0 ? "base-attack" : i == 4 ? "base-defense" : "s" + i, Name = "S" + i, P = p, Radius = 7, Spawns = pts.Where(q => Vec3.Flat(q, p) < 7).Where((q, k) => k % 9 == 0).Take(16).ToList() });
            }
            return l;
        }
        private static Simulation Open(int perTeam = 4, int points = 500, int minutes = 0, int seed = 5) => new Simulation(Field(), new Loadout(), seed, new ConquestConfig { PerTeam = perTeam, Points = points, Minutes = minutes });
        /// <summary>Ninguém anda nem atira: só o jogador conta.</summary>
        private static Simulation Still(out Conquest war) { var s = Open(); foreach (var e in s.Enemies) e.Frozen = true; war = s.Match.War; return s; }
        private static List<SimEvent> Run(Simulation s, double seconds, PlayerInput input = null)
        {
            var o = new List<SimEvent>(); input ??= new PlayerInput();
            for (int i = 0; i < seconds * 60 && s.Status == SimStatus.Running; i++) { s.Step(input); o.AddRange(s.Drain()); }
            return o;
        }
        private static void Put(Simulation s, Enemy e, Vec3 p) { e.Pos = p; e.Sync(); }

        [Test]
        public void UmaPessoaTomaSetorNeutroEm8Segundos()
        {
            var s = Still(out var war); s.Player.Pos = war.Sectors[1].Def.P;
            Run(s, 7.5); Assert.That(war.Sectors[1].Owner, Is.EqualTo(-1)); Assert.That(war.Sectors[1].Taking, Is.EqualTo(0));
            var ev = Run(s, 1).OfType<SectorChange>().Single();
            Assert.That((ev.Sector, ev.Owner, ev.By), Is.EqualTo((1, 0, 0))); Assert.That(war.Held(0), Is.EqualTo(1));
        }

        [Test]
        public void SetorAlheioFicaNeutroAntesETresPessoasDobramAVelocidade()
        {
            var s = Still(out var war); var c = war.Sectors[1]; c.Owner = 1; s.Player.Pos = c.Def.P;
            var mates = s.Enemies.Where(e => e.Team == 0).ToList(); foreach (var e in mates) Put(s, e, c.Def.P);
            var ev = Run(s, 8.3).OfType<SectorChange>().ToList();
            Assert.That(ev.Select(e => e.Owner), Is.EqualTo(new[] { -1, 0 }));
        }

        [Test]
        public void ComOsDoisTimesDentroACapturaPara()
        {
            var s = Still(out var war); var c = war.Sectors[1]; s.Player.Pos = c.Def.P; Run(s, 4); float was = c.Progress;
            var foe = s.Enemies.First(e => e.Team == 1); Put(s, foe, c.Def.P); Run(s, 3);
            Assert.That(c.Contested, Is.True); Assert.That(c.Progress, Is.EqualTo(was).Within(0.01)); Assert.That(was, Is.EqualTo(0.5).Within(0.02));
        }

        [Test]
        public void SetorRendeUmPontoACada5SegundosEEncerraNoLimite()
        {
            var s = Still(out var war); war.Sectors[0].Owner = war.Sectors[2].Owner = 1;
            Run(s, 20.1); Assert.That(s.Match.Board.Score, Is.EqualTo(new[] { 0, 8 }));
            s.Match.Board.Score[1] = 499; var end = Run(s, 6).OfType<MatchOver>().Single(); Assert.That(end.Winner, Is.EqualTo(1));
        }

        [Test]
        public void QuemCaiVoltaNoSetorEscolhidoEPelaBaseSeEleSePerdeu()
        {
            foreach (bool lost in new[] { false, true })
            {
                var s = Still(out var war); war.Sectors[1].Owner = 0; var by = s.Enemies.First(e => e.Team == 1);
                s.Player.Health = 0; s.Player.Fall(); ((TeamMatch)s.Match).Fell(s.Me, new Author(by, WeaponId.Smg), false);
                var input = new PlayerInput { Deploy = 2 }; Run(s, 5, input); Assert.That(s.Player.Alive, Is.False); if (lost) war.Sectors[1].Owner = -1; Run(s, 2.2, input);
                Assert.That(s.Player.Alive, Is.True); var at = lost ? s.Level.Sectors[0] : war.Sectors[1].Def; Assert.That(Vec3.Flat(s.Player.Pos, at.P), Is.LessThan(8));
            }
        }

        [Test]
        public void GuardadoVoltaIgualELixoViraPadrao()
        {
            var c = new ConquestConfig { Level = 1, PerTeam = 16, Rivals = 12, Minutes = 30, Points = 1000, Skill = BotSkill.Hard, Squad = SquadId.Rust };
            Assert.That(ConquestRules.Write(ConquestRules.Parse(ConquestRules.Write(c), 5)), Is.EqualTo(ConquestRules.Write(c)));
            Assert.That(ConquestRules.Write(ConquestRules.Parse("{\"perTeam\":99,\"points\":3,\"minutes\":-1}", 5)), Is.EqualTo(ConquestRules.Write(new ConquestConfig())));
        }

        [TestCase(5)] [TestCase(6)]
        public void BotsTomamSetoresEAPartidaAcaba(int seed)
        {
            var s = Open(6, 120, 0, seed); s.Player.Health = 0; s.Player.Fall(); ((TeamMatch)s.Match).Retire(0);
            var taken = new HashSet<(int, int)>(); int plays = 0;
            for (int i = 0; i < 60 * 900 && s.Status == SimStatus.Running; i++) { s.Step(new PlayerInput()); foreach (var c in s.Drain().OfType<SectorChange>()) { plays++; if (c.Owner >= 0) taken.Add((c.Owner, c.Sector)); } }
            string info = $"tempo={s.Time:0} placar={s.Match.Board.Score[0]}x{s.Match.Board.Score[1]} trocas={plays}"; TestContext.Progress.WriteLine(info);
            Assert.That(s.Status, Is.EqualTo(SimStatus.Over), info); Assert.That(taken.Select(t => t.Item1).Distinct().Count(), Is.EqualTo(2), info); Assert.That(plays, Is.GreaterThan(3), info);
        }
    }
}
