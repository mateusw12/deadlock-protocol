using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Opções da Partida Livre: tamanho dos times, limites do mata-mata e rodadas do modo bomba.</summary>
    public class MatchOptionsTests
    {
        private static Simulation Teams5(MatchConfig c, int seed = 3) =>
            new Simulation(MatchConfigRules.FreeLevel(Levels.Get(c.Level), BotSkill.Normal), new Loadout { Primary = WeaponId.Smg }, seed, c);
        private static Simulation Bomb(BombConfig c, int seed = 3) => new Simulation(BombConfigRules.BombLevel(Levels.Get(c.Level), BotSkill.Normal), new Loadout(), seed, c);
        private static int[] Count(IEnumerable<Member> members) => new[] { members.Count(m => m.Team == 0), members.Count(m => m.Team == 1) };

        // ------------------------------------------------ limites do mata-mata
        [Test] public void LimiteDeAbatesFechaOPlacarNaHora()
        {
            var b = new Scoreboard(2, 100, limit: 2);
            b.Kill(2, 0); Assert.That(b.Over, Is.False);
            b.Kill(3, 1);
            Assert.That((b.Over, b.Winner), Is.EqualTo((true, (int?)1)));
            b.Kill(0, 2); b.Kill(0, 3);
            Assert.That(b.Score, Is.EqualTo(new[] { 0, 2 }));
        }
        [Test] public void SemLimiteDeTempoOPlacarNaoAcabaSozinho()
        {
            var b = new Scoreboard(1, 0, limit: 25);
            Assert.That(new[] { b.Timed, b.Tick(10_000), b.Over }, Is.EqualTo(new[] { false, false, false }));
        }
        [Test] public void EmpateQuandoOTempoAcabaAntesDoLimite()
        {
            var b = new Scoreboard(1, 1, limit: 5);
            b.Kill(0, 1); b.Kill(1, 0); b.Tick(1);
            Assert.That((b.Over, b.Winner), Is.EqualTo((true, (int?)null)));
        }
        [Test] public void APartidaEncerraNoAbateDoLimite()
        {
            var sim = Teams5(new MatchConfig { PerTeam = 3, Minutes = 0, KillLimit = 2 });
            var board = ((TeamMatch)sim.Match).Board; var input = new PlayerInput(); var events = new List<SimEvent>();
            for (int i = 0; i < (TeamMatchRules.Shielded + 0.1) * 60; i++) sim.Step(input);
            sim.Drain();
            foreach (var foe in sim.Enemies.Where(e => e.Team == 1).Take(2).ToList()) sim.HurtEnemy(foe.Id, 9999, false, foe.Pos, Vec3.Zero);
            sim.Step(input); events.AddRange(sim.Drain());
            Assert.That((sim.Status, board.Score[0], board.Winner), Is.EqualTo((SimStatus.Over, 2, (int?)0)));
            Assert.That(events.OfType<MatchOver>().Single().Winner, Is.EqualTo(0));
            Assert.That(events.OfType<LastMinute>(), Is.Empty);
        }
        [Test] public void OsDoisLimitesDesligadosNaoSaoAceitos()
        {
            Assert.That(MatchConfigRules.ParseMatch("{\"minutes\":0,\"killLimit\":0}", 5).Minutes, Is.EqualTo(5));
            var sim = Teams5(new MatchConfig { Minutes = 0, KillLimit = 0 });
            var match = (TeamMatch)sim.Match;
            Assert.That((match.Config.Minutes, match.Board.Timed, match.Board.Left), Is.EqualTo((5, true, 300f)));
        }

        // ------------------------------------------------ times de tamanhos diferentes
        [TestCase(1, 1)] [TestCase(3, 5)] [TestCase(8, 2)]
        public void MataMataComTimesDiferentes(int mine, int theirs)
        {
            var sim = Teams5(new MatchConfig { PerTeam = mine, Rivals = theirs });
            Assert.That(Count(((TeamMatch)sim.Match).Board.Members), Is.EqualTo(new[] { mine, theirs }));
            Assert.That(new[] { sim.Enemies.Count(e => e.Team == 0), sim.Enemies.Count(e => e.Team == 1) }, Is.EqualTo(new[] { mine - 1, theirs }));
        }
        [TestCase(1, 1)] [TestCase(3, 5)] [TestCase(8, 2)]
        public void BombaComTimesDiferentes(int mine, int theirs)
        {
            var sim = Bomb(new BombConfig { PerTeam = mine, Rivals = theirs });
            var rules = sim.Bomb.Rules;
            Assert.That((rules.TeamSize(0), rules.TeamSize(1), rules.Alive(0), rules.Alive(1)), Is.EqualTo((mine, theirs, mine, theirs)));
            Assert.That((sim.Enemies.Count, sim.Bomb.Tally.Marks.Length), Is.EqualTo((mine + theirs - 1, mine + theirs)));
            Assert.That(sim.Bomb.Tally.Ranking(1), Has.Count.EqualTo(theirs));
            for (int id = 0; id < rules.Members.Count; id++) Assert.That(TallyRules.NameOf(id, rules, null), Is.Not.Empty);
        }

        // ------------------------------------------------ opções do modo bomba
        private static void Win(BombMatch m, int team)
        {
            if (m.Phase == Phase.Buy) m.Update(m.Left);
            foreach (var f in m.Members) if (f.Team != team) m.Kill(null, f.Id, Vec3.Zero);
            m.Update(0);
            m.Update(BombRules.EndTime);
        }
        [TestCase(4)] [TestCase(7)] [TestCase(10)] [TestCase(13)]
        public void VitoriasParaFecharTrocaDeLadoEDecisiva(int wins)
        {
            var m = new BombMatch(new Rng(1), Side.Attack, new BombConfig { WinRounds = wins });
            int half = wins - 1;
            for (int i = 0; i < half; i++) Win(m, i % 2);
            var swap = m.Drain().OfType<BombSides>().Single();
            Assert.That((m.Round, swap.Decisive, m.SideOf(0)), Is.EqualTo((half + 1, false, Side.Defense)));
            for (int i = half; i < half * 2; i++) Win(m, i % 2);
            Assert.That((m.Round, m.Score[0], m.Score[1], m.Winner), Is.EqualTo((half * 2 + 1, half, half, (int?)null)));
            Assert.That(m.Drain().OfType<BombSides>().Last().Decisive, Is.True);
            Win(m, 1);
            Assert.That((m.Winner, m.Score[1], m.Phase), Is.EqualTo(((int?)1, wins, Phase.Over)));
        }
        [TestCase(75)] [TestCase(105)] [TestCase(150)]
        public void TempoDeRodada(int seconds)
        {
            var m = new BombMatch(new Rng(1), Side.Attack, new BombConfig { RoundTime = seconds });
            m.Update(BombRules.BuyTime);
            Assert.That((m.Phase, m.Left), Is.EqualTo((Phase.Live, (float)seconds)));
        }
        [TestCase(800)] [TestCase(2400)] [TestCase(9000)]
        public void DinheiroInicialValeNoComecoENaTrocaDeLado(int money)
        {
            var m = new BombMatch(new Rng(1), Side.Attack, new BombConfig { StartMoney = money, WinRounds = 4 });
            Assert.That(m.Members.Select(f => m.Money(f.Id)), Is.All.EqualTo(money));
            for (int i = 0; i < 3; i++) Win(m, 0);
            Assert.That(m.Members.Select(f => m.Money(f.Id)), Is.All.EqualTo(money));
        }

        // ------------------------------------------------ guardar e ler
        [Test] public void PadroesIguaisAosDeAntes()
        {
            var t = new MatchConfig(); var b = new BombConfig();
            Assert.That((t.PerTeam, t.SizeOf(1), t.Minutes, t.KillLimit), Is.EqualTo((5, 5, 5, 0)));
            Assert.That((b.PerTeam, b.SizeOf(1), b.WinRounds, b.RoundTime, b.StartMoney), Is.EqualTo((5, 5, 7, 105, 800)));
        }
        [Test] public void OpcoesVoltamIguais()
        {
            var t = new MatchConfig { PerTeam = 3, Rivals = 8, Minutes = 0, KillLimit = 75 };
            Assert.That(MatchConfigRules.WriteMatch(MatchConfigRules.ParseMatch(MatchConfigRules.WriteMatch(t), 5)), Is.EqualTo(MatchConfigRules.WriteMatch(t)));
            var b = new BombConfig { PerTeam = 1, Rivals = 4, WinRounds = 13, RoundTime = 150, StartMoney = 9000 };
            var back = BombConfigRules.ParseBomb(BombConfigRules.WriteBomb(b));
            Assert.That((back.PerTeam, back.Rivals, back.WinRounds, back.RoundTime, back.StartMoney), Is.EqualTo((1, 4, 13, 150, 9000)));
        }
        [TestCase("{\"perTeam\":99,\"rivals\":0,\"minutes\":7,\"killLimit\":30,\"winRounds\":5,\"roundTime\":100,\"startMoney\":1}")]
        [TestCase("{\"perTeam\":-1,\"rivals\":2.5,\"minutes\":\"10\",\"killLimit\":-25,\"winRounds\":\"7\",\"roundTime\":null,\"startMoney\":1e99}")]
        public void ValorInvalidoVoltaAoPadrao(string raw)
        {
            Assert.That(MatchConfigRules.WriteMatch(MatchConfigRules.ParseMatch(raw, 5)), Is.EqualTo(MatchConfigRules.WriteMatch(new MatchConfig())));
            Assert.That(BombConfigRules.WriteBomb(BombConfigRules.ParseBomb(raw)), Is.EqualTo(BombConfigRules.WriteBomb(new BombConfig())));
        }

        // ------------------------------------------------ séries só de bots
        [TestCase(1, 1)] [TestCase(3, 5)] [TestCase(8, 8)]
        public void MataMataSoDeBotsTermina(int mine, int theirs)
        {
            var sim = Teams5(new MatchConfig { PerTeam = mine, Rivals = theirs, Minutes = 3, KillLimit = 25 }, 11);
            var input = new PlayerInput(); int kills = 0;
            for (int i = 0; i < 181 * 60 && sim.Status == SimStatus.Running; i++) { sim.Step(input); kills += sim.Drain().OfType<Kill>().Count(); }
            var board = ((TeamMatch)sim.Match).Board;
            Assert.That(sim.Status, Is.EqualTo(SimStatus.Over));
            Assert.That(kills, Is.GreaterThan(0));
            Assert.That(sim.Time >= 179.9f || board.Score.Max() == 25, Is.True, $"t={sim.Time} {board.Score[0]}x{board.Score[1]}");
        }
        [TestCase(0, 1, 1)] [TestCase(0, 3, 5)] [TestCase(0, 8, 8)] [TestCase(2, 8, 8)] [TestCase(2, 10, 10)] [TestCase(7, 16, 16)]
        public void BombaSoDeBotsTermina(int level, int mine, int theirs)
        {
            var sim = Bomb(new BombConfig { Level = level, PerTeam = mine, Rivals = theirs, Watch = true, WinRounds = 4, RoundTime = 75 }, 11);
            var input = new PlayerInput(); BombMatchEnd end = null;
            // No pior caso: 7 rodadas de compra, rodada, bomba armada e pausa.
            for (int i = 0; i < 7 * (15 + 75 + 40 + 5 + 1) * 60 && sim.Status == SimStatus.Running; i++) { sim.Step(input); end = sim.Drain().OfType<BombMatchEnd>().FirstOrDefault() ?? end; }
            Assert.That(sim.Status, Is.EqualTo(SimStatus.Over));
            Assert.That(end.Score.Max(), Is.EqualTo(4));
        }
    }
}
