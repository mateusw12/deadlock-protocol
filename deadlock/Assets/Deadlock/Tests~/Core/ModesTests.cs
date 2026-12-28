using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Eliminação e Cada um por si.</summary>
    public class ModesTests
    {
        private static Simulation Play(ModeConfig c, int seed = 5) => new Simulation(BombConfigRules.BombLevel(Levels.Get(c.Level), BotSkill.Normal), new Loadout { Primary = WeaponId.Smg }, seed, c);

        // ------------------------------------------------ Eliminação: regra
        private static BombMatch Rounds(int wins = 7) => new BombMatch(new Rng(1), Side.Attack, new EliminationConfig { WinRounds = wins });
        private static void Live(BombMatch m) { if (m.Phase == Phase.Buy) m.Update(m.Left); }
        private static void Drop(BombMatch m, int team, int count) { foreach (var f in m.Members.Where(f => f.Team == team && f.Alive).Take(count).ToList()) m.Kill(null, f.Id, Vec3.Zero); }
        private static BombRoundEnd End(BombMatch m, double seconds)
        {
            m.Drain(); m.Update(seconds);
            var e = m.Drain().OfType<BombRoundEnd>().Single();
            m.Update(BombRules.EndTime);
            return e;
        }
        private static void Win(BombMatch m, int team) { Live(m); Drop(m, 1 - team, 99); End(m, 0); }
        private static void Draw(BombMatch m) { Live(m); End(m, m.Left); }

        [Test] public void SemBombaNinguemCarregaNemPlanta()
        {
            var m = Rounds(); Live(m);
            Assert.That((m.HasBomb, m.Bomb.By, m.Bomb.State), Is.EqualTo((false, -1, BombState.Carried)));
            Assert.That(m.Members.Any(f => m.Plant(f.Id, Site.A, Vec3.Zero)), Is.False);
        }
        [TestCase(0)] [TestCase(1)]
        public void VenceARodadaQuemEliminaOOutroTime(int team)
        {
            var m = Rounds(); Live(m); Drop(m, 1 - team, 99);
            var e = End(m, 0);
            Assert.That((e.Winner, e.Reason, m.Score[team], m.Score[1 - team]), Is.EqualTo((team, EndReason.Elimination, 1, 0)));
        }
        [Test] public void NoFimDoTempoVenceQuemTemMaisVivos()
        {
            var m = Rounds(); Live(m); Drop(m, 0, 2);
            var e = End(m, m.Left);
            Assert.That((e.Winner, e.Reason, e.Side), Is.EqualTo((1, EndReason.Time, m.SideOf(1))));
        }
        [Test] public void EmpateNoTempoOuNaQuedaDupaNaoPontuaEPagaIgual()
        {
            var m = Rounds(); Live(m); Drop(m, 0, 1); Drop(m, 1, 1);
            var e = End(m, m.Left);
            Assert.That((e.Winner, m.Score[0], m.Score[1]), Is.EqualTo((-1, 0, 0)));
            Assert.That(m.Members.Select(f => m.Money(f.Id)), Is.All.EqualTo(BombRules.StartMoney + BombRules.LossPrize));
            Live(m); Drop(m, 0, 99); Drop(m, 1, 99);
            Assert.That(End(m, 0).Winner, Is.EqualTo(-1));
        }
        [Test] public void SoEmpatesAcabaEmpatadaNoLimiteDeRodadas()
        {
            var m = Rounds(4);
            for (int i = 0; i < 6; i++) Draw(m);
            Assert.That((m.Round, m.Phase, m.Winner), Is.EqualTo((7, Phase.Buy, (int?)null)));
            Live(m); m.Drain(); m.Update(m.Left); m.Update(BombRules.EndTime);
            var end = m.Drain().OfType<BombMatchEnd>().Single();
            Assert.That((m.Phase, end.Winner, m.Winner), Is.EqualTo((Phase.Over, -1, (int?)null)));
        }
        [Test] public void NoLimiteDeRodadasLevaQuemTemMais()
        {
            var m = Rounds(4); Win(m, 1);
            for (int i = 0; i < 6; i++) Draw(m);
            Assert.That((m.Phase, m.Winner), Is.EqualTo((Phase.Over, (int?)1)));
        }
        [Test] public void TrocaDeLadoEDinheiroComoNaBomba()
        {
            var m = Rounds(4);
            for (int i = 0; i < 3; i++) Win(m, 0);
            Assert.That((m.Round, m.SideOf(0)), Is.EqualTo((4, Side.Defense)));
            Assert.That(m.Members.Select(f => m.Money(f.Id)), Is.All.EqualTo(BombRules.StartMoney));
            Win(m, 0);
            Assert.That((m.Winner, m.Phase), Is.EqualTo(((int?)0, Phase.Over)));
        }

        // ------------------------------------------------ Eliminação: na simulação
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void RodaEmQualquerCenarioSemKitEParadoNaCompra(int level)
        {
            var sim = Play(new EliminationConfig { Level = level, PerTeam = 3, Rivals = 2 });
            Assert.That((sim.Enemies.Count, sim.Bomb.Rules.HasBomb), Is.EqualTo((4, false)));
            Assert.That(sim.Bomb.Offers.Select(o => o.Id), Does.Not.Contain(BombRules.Kit));
            Assert.That(sim.Bomb.Purchase(BombRules.Kit), Is.False);
            var from = sim.Enemies.Select(e => e.Pos).ToList(); var input = new PlayerInput();
            for (int i = 0; i < 10 * 60; i++) sim.Step(input);
            Assert.That(sim.Enemies.Select((e, i) => Vec3.Flat(e.Pos, from[i])), Is.All.LessThan(1));
        }
        [Test] public void QuemCaiSoVoltaNaRodadaSeguinte()
        {
            var sim = Play(new EliminationConfig { PerTeam = 3 }); var input = new PlayerInput(); var rules = sim.Bomb.Rules;
            while (rules.Phase == Phase.Buy) sim.Step(input);
            var foe = sim.Enemies.First(e => e.Team == 1);
            sim.HurtEnemy(foe.Id, 9999, false, foe.Pos, Vec3.Zero);
            for (int i = 0; i < 8 * 60 && rules.Phase == Phase.Live; i++) sim.Step(input);
            if (rules.Phase == Phase.Live) Assert.That(rules.Alive(1), Is.LessThanOrEqualTo(2));
            Assert.That(foe.Alive, Is.False);
        }
        [TestCase(0, 1, 1)] [TestCase(1, 3, 5)] [TestCase(3, 8, 8)]
        public void EliminacaoSoDeBotsTermina(int level, int mine, int theirs)
        {
            var sim = Play(new EliminationConfig { Level = level, PerTeam = mine, Rivals = theirs, Watch = true, WinRounds = 4, RoundTime = 75 }, 11);
            var input = new PlayerInput(); BombMatchEnd end = null; int rounds = 0, kills = 0;
            for (int i = 0; i < 7 * (15 + 75 + 5 + 1) * 60 && sim.Status == SimStatus.Running; i++)
            {
                sim.Step(input);
                foreach (var ev in sim.Drain()) { if (ev is BombMatchEnd m) end = m; if (ev is BombRoundEnd) rounds++; if (ev is Kill) kills++; }
            }
            TestContext.Progress.WriteLine($"rounds={rounds} kills={kills} score={sim.Bomb.Rules.Score[0]}x{sim.Bomb.Rules.Score[1]}");
            Assert.That(sim.Status, Is.EqualTo(SimStatus.Over));
            Assert.That((end != null, rounds <= 7, kills > 0), Is.EqualTo((true, true, true)));
        }

        // ------------------------------------------------ opções guardadas
        [Test] public void OpcoesDaEliminacaoVoltamIguais()
        {
            var c = new EliminationConfig { Level = 3, Skill = BotSkill.Hard, Side = Side.Defense, FriendlyFire = true, PerTeam = 2, Rivals = 7, WinRounds = 13, RoundTime = 150, StartMoney = 9000 };
            string W(EliminationConfig x) => EliminationConfigRules.Write(x);
            Assert.That(W(EliminationConfigRules.Parse(W(c), 5)), Is.EqualTo(W(c)));
            foreach (string bad in new[] { null, "", "{", "7", "{\"level\":9,\"winRounds\":5,\"roundTime\":1,\"startMoney\":-1,\"perTeam\":99}" }) Assert.That(W(EliminationConfigRules.Parse(bad, 5)), Is.EqualTo(W(new EliminationConfig())), bad);
            var d = new EliminationConfig();
            Assert.That((d.WinRounds, d.RoundTime, d.StartMoney, d.PerTeam), Is.EqualTo((7, 105, 800, 5)));
        }
        [Test] public void OpcoesDoCadaUmPorSiVoltamIguais()
        {
            var c = new FreeForAllConfig { Level = 2, Players = 16, Minutes = 0, KillLimit = 50, Skill = BotSkill.Easy };
            string W(FreeForAllConfig x) => FreeForAllConfigRules.Write(x);
            Assert.That(W(FreeForAllConfigRules.Parse(W(c), 5)), Is.EqualTo(W(c)));
            foreach (string bad in new[] { null, "", "{", "[]", "{\"players\":1,\"minutes\":3,\"killLimit\":25,\"level\":9}", "{\"players\":17}" }) Assert.That(W(FreeForAllConfigRules.Parse(bad, 5)), Is.EqualTo(W(new FreeForAllConfig())), bad);
            Assert.That(FreeForAllConfigRules.Parse("{\"minutes\":0,\"killLimit\":0}", 5).Minutes, Is.EqualTo(10));
            var d = new FreeForAllConfig();
            Assert.That((d.Players, d.Minutes, d.KillLimit), Is.EqualTo((8, 10, 30)));
        }

        // ------------------------------------------------ Cada um por si
        [Test] public void PlacarIndividualLimiteEEmpateNoTopo()
        {
            var b = Scoreboard.FreeForAll(16, 60, 2);
            Assert.That((b.Members.Select(m => m.Team).Distinct().Count(), b.Members.Select(m => m.Name).Distinct().Count()), Is.EqualTo((16, 16)));
            Assert.That(b.Winner, Is.Null);
            b.Kill(3, 0); b.Kill(5, 1);
            Assert.That((b.Winner, b.Over), Is.EqualTo(((int?)null, false)));
            b.Kill(null, 3); b.Kill(5, 5);
            Assert.That(b.Score[5], Is.EqualTo(1));
            b.Kill(5, 2);
            Assert.That((b.Winner, b.Over, b.Ranking()[0].Id), Is.EqualTo(((int?)5, true, 5)));
        }
        [Test] public void EmpateNoTopoQuandoOTempoAcabaEEmpate()
        {
            var b = Scoreboard.FreeForAll(3, 1, 0); b.Kill(0, 2); b.Kill(1, 2); b.Tick(1);
            Assert.That((b.Over, b.Winner), Is.EqualTo((true, (int?)null)));
        }
        [TestCase(2)] [TestCase(8)] [TestCase(16)]
        public void NinguemEAliadoDeNinguem(int players)
        {
            var sim = Play(new FreeForAllConfig { Players = players, FriendlyFire = false });
            var board = sim.Match.Board;
            Assert.That(sim.Enemies.Count, Is.EqualTo(players - 1));
            Assert.That(sim.Enemies.Select(e => e.Team).Append(sim.Me.Team).Distinct().Count(), Is.EqualTo(players));
            Assert.That(sim.Match.Config.FriendlyFire, Is.True);
            Assert.That(board.Members.Select(m => board.SideOf(m)), Has.All.Not.Null);
            var input = new PlayerInput();
            for (int i = 0; i < (TeamMatchRules.Shielded + 0.1) * 60; i++) sim.Step(input);
            sim.Match.Config.FriendlyFire = false;
            var victim = sim.Enemies.FirstOrDefault(e => e.Alive);
            var by = sim.Enemies.LastOrDefault(e => e.Alive && e != victim);
            if (by == null) return;
            float was = victim.Health + victim.Armor;
            victim.Safe = false;
            sim.HurtEnemy(victim.Id, 10, false, victim.Pos, Vec3.Zero, false, new Author(by, by.Def.Weapon));
            Assert.That(victim.Health + victim.Armor, Is.LessThan(was));
        }
        [TestCase(2)] [TestCase(8)] [TestCase(16)]
        public void CadaUmPorSiSoDeBotsTerminaERenasceLonge(int players)
        {
            var sim = Play(new FreeForAllConfig { Level = 1, Players = players, Minutes = 5, KillLimit = 10 }, 11);
            var board = sim.Match.Board; var input = new PlayerInput(); sim.Drain();
            int kills = 0, born = 0, seen = 0, near = 0; MatchOver over = null;
            for (int i = 0; i < 301 * 60 && sim.Status == SimStatus.Running; i++)
            {
                sim.Step(input);
                foreach (var ev in sim.Drain())
                {
                    if (ev is Kill) kills++;
                    if (ev is MatchOver o) over = o;
                    if (!(ev is EnemySpawned s)) continue;
                    var me = sim.Enemies[s.Id];
                    var foes = sim.Enemies.Where(e => e.Alive && e != me).Select(e => new Watcher(e)).ToList();
                    if (sim.Player.Alive) foes.Add(new Watcher(sim.Me));
                    born++;
                    if (SpawnsRules.Exposed(sim.Phys, me.Pos, foes)) seen++;
                    if (foes.Count > 0 && sim.Enemies.Where(e => e.Alive && e != me).Any(e => Vec3.Flat(e.Pos, me.Pos) < 6)) near++;
                }
            }
            string info = $"t={sim.Time} kills={kills} born={born} seen={seen} near={near} top={board.Score.Max()}";
            TestContext.Progress.WriteLine(info);
            Assert.That(sim.Status, Is.EqualTo(SimStatus.Over), info);
            Assert.That(over, Is.Not.Null, info);
            Assert.That(over.Winner, Is.EqualTo(board.Winner), info);
            Assert.That(board.Score.Max() == 10 || sim.Time >= 299.9f, Is.True, info);
            Assert.That(seen, Is.LessThanOrEqualTo(born / 10), info);
            Assert.That(near, Is.LessThanOrEqualTo(born / 20), info);
        }
    }
}
