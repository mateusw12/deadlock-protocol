using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>tests/bombTally.test.ts, menos a explosão na partida, que precisa da Simulation.</summary>
    public class TallyTests
    {
        private readonly struct Game
        {
            public readonly BombMatch M; public readonly Tally T;
            public Game(int seed) { M = new BombMatch(new Rng(seed), Side.Attack); T = new Tally(); Go(BombRules.BuyTime); }
            public void Go(float dt) { M.Update(dt); foreach (var e in M.Drain()) T.On(e, M); }
            public void Kill(int? by, int victim, bool head = false) { T.Kill(by, victim, head, M); M.Kill(by, victim, Vec3.Zero); }
        }

        [Test] public void ContaAbateQuedaCabecaEOPremio()
        {
            var g = new Game(3);
            foreach (int v in new[] { 5, 6, 7, 8 }) g.Kill(0, v, v == 5);
            g.Kill(9, 1);
            g.Kill(0, 9);
            g.Go(0.01f);
            Marks a = g.T.Marks[0], b = g.T.Marks[1];
            Assert.That((a.Kills, a.Deaths, a.Heads, a.Survived), Is.EqualTo((5, 0, 1, 1)));
            Assert.That((b.Deaths, b.Survived), Is.EqualTo((1, 0)));
            Assert.That(g.T.Gains(0), Is.EqualTo(new[] { new Gain(FeatKind.Kill, 5, 1500) }));
            Assert.That(g.T.Rounds, Is.EqualTo(new[] { new RoundLog(0, Side.Attack, EndReason.Elimination) }));
            Assert.That(g.M.Prizes, Is.EqualTo(new[] { 3000, 1400 }));
            Assert.That(g.M.Money(0), Is.EqualTo(800 + 1500 + 3000));
            Assert.That(g.T.Ranking(0)[0], Is.EqualTo(0));
        }
        [Test] public void AliadoTiraPontoEDinheiro()
        {
            var g = new Game(3);
            g.Kill(0, 1);
            Assert.That(g.T.Marks[0].Kills, Is.EqualTo(-1));
            Assert.That(g.T.Gains(0), Is.EqualTo(new[] { new Gain(FeatKind.Ally, 1, -300) }));
        }
        [Test] public void DepoisDoFimDaRodadaNaoPagaMasQuemCaiPerdeOQueLevava()
        {
            var g = new Game(3);
            foreach (int v in new[] { 5, 6, 7, 8, 9 }) g.Kill(0, v);
            g.Go(0.01f);
            int money = g.M.Money(1);
            g.Kill(1, 2);
            Assert.That((g.M.Money(1), g.M.Members[2].Items.Count, g.M.Members[2].Alive, g.T.Gains(1).Count), Is.EqualTo((money, 0, false, 0)));
        }
        [Test] public void PlantarEDesarmarFazemHeroiERendem()
        {
            var g = new Game(3);
            g.T.On(new BombPlanted { By = 1, Site = Site.A }, g.M);
            Assert.That((g.T.Hero, g.T.Marks[1].Plants), Is.EqualTo(((int?)1, 1)));
            g.T.On(new BombDefused { By = 6 }, g.M);
            Assert.That((g.T.Hero, g.T.Marks[6].Defuses, g.T.Gains(6).Single().Total), Is.EqualTo(((int?)6, 1, 300)));
            g.T.On(new BombRound(), g.M);
            Assert.That((g.T.Hero, g.T.Gains(1).Count), Is.EqualTo(((int?)null, 0)));
        }
        [Test] public void NomesMudamComOLadoEODoJogadorNao()
        {
            var g = new Game(3);
            Assert.That(new[] { TallyRules.NameOf(0, g.M, 0), TallyRules.NameOf(1, g.M, 0), TallyRules.NameOf(5, g.M, 0) }, Is.EqualTo(new[] { "Você", "Fagulha", "Moura" }));
        }
    }
}
