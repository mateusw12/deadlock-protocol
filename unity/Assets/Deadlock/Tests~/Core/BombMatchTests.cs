using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/bombMatch.test.ts
    public class BombMatchTests
    {
        private static readonly Vec3 At = new Vec3(1, 0, 2);
        private const double Step = 1.0 / 60;
        private const float Buy = BombRules.BuyTime, Live = BombRules.LiveTime, Fuse = BombRules.FuseTime, End = BombRules.EndTime, Plant = BombRules.PlantTime, Defuse = BombRules.DefuseTime;

        /// <summary>Um passo grande ou passos de 1/60.</summary>
        public enum Pace { Leap, Steps }
        private static void Go(BombMatch m, double seconds, Pace pace)
        {
            if (pace == Pace.Leap) { m.Update(seconds); return; }
            for (int i = 0; i < Math.Round(seconds / Step); i++) m.Update(Step);
        }

        private static int Other(int team) => team == 0 ? 1 : 0;
        private static BombMatch Start(Side side = Side.Attack, int seed = 1) => new BombMatch(new Rng(seed), side);
        /// <summary>Já com a rodada valendo e sem eventos antigos.</summary>
        private static BombMatch Playing(Side side = Side.Attack, int seed = 1) { var m = Start(side, seed); m.Update(Buy); m.Drain(); return m; }
        private static int TeamOf(BombMatch m, Side side) => side == Side.Attack ? m.Attacker : Other(m.Attacker);
        private static int[] Ids(BombMatch m, Side side) => m.Members.Where(f => f.Team == TeamOf(m, side)).Select(f => f.Id).ToArray();
        private static int Carrier(BombMatch m) { Assert.That(m.Bomb.State, Is.EqualTo(BombState.Carried), "ninguém carrega a bomba"); return m.Bomb.By; }
        private static void Wipe(BombMatch m, Side side) { foreach (int id in Ids(m, side)) m.Kill(null, id, At); }
        private static BombMatch Planted(Side side = Side.Attack) { var m = Playing(side); m.Plant(Carrier(m), Site.A, At); m.Update(Plant); return m; }
        private static T[] Only<T>(IEnumerable<SimEvent> list) where T : SimEvent => list.OfType<T>().ToArray();
        /// <summary>Fim da rodada que acabou de sair.</summary>
        private static (int, Side, EndReason)? Result(BombMatch m) { var e = Only<BombRoundEnd>(m.Drain()).LastOrDefault(); return e == null ? ((int, Side, EndReason)?)null : (e.Winner, e.Side, e.Reason); }
        /// <summary>Joga a rodada atual até a compra seguinte (ou o fim), com vitória do time pedido.</summary>
        private static void Win(BombMatch m, int team)
        {
            if (m.Phase == Phase.Buy) m.Update(m.Left);
            Wipe(m, m.SideOf(Other(team)));
            m.Update(0);
            m.Update(End);
        }
        private static void State(BombMatch m, Phase phase, float left, int round) => Assert.That((m.Phase, m.Left, m.Round), Is.EqualTo((phase, left, round)));
        private static void IsAt(Bomb b, BombState state, Site site) => Assert.That((b.State, b.Site, b.At), Is.EqualTo((state, site, At)));

        // ---- fases

        [Test] public void CompraRodadaPausaENovaCompra()
        {
            var m = Start();
            State(m, Phase.Buy, 15, 1);
            Assert.That((m.SideOf(0), m.SideOf(1)), Is.EqualTo((Side.Attack, Side.Defense)));
            m.Update(Buy); State(m, Phase.Live, 105, 1);
            m.Update(Live); State(m, Phase.Ended, 5, 1);
            m.Update(End); State(m, Phase.Buy, 15, 2);
        }
        [Test] public void OLadoInicialEEscolhidoEQuemAtacaEAFerrugem()
        {
            var m = Start(Side.Defense);
            Assert.That((m.SideOf(0), m.Attacker), Is.EqualTo((Side.Defense, 1)));
            Assert.That(m.Squads, Is.EqualTo(new[] { SquadId.Police, SquadId.Rust }));
            Assert.That(Ids(m, Side.Attack), Does.Contain(Carrier(m)));
        }
        [Test] public void DtGrandeGastaASobraNasFasesSeguintesSemPularNenhuma()
        {
            var m = Start();
            m.Update(Buy + Live + End + 4);
            Assert.That(Only<BombPhase>(m.Drain()).Select(e => e.Phase), Is.EqualTo(new[] { Phase.Buy, Phase.Live, Phase.Ended, Phase.Buy }));
            Assert.That((m.Phase, m.Round), Is.EqualTo((Phase.Buy, 2)));
            Assert.That(m.Left, Is.EqualTo(Buy - 4).Within(1e-6));
        }
        [Test] public void DtNegativoOuInvalidoNaoMexeNoRelogio()
        {
            var m = Start();
            m.Update(-3); m.Update(double.NaN);
            State(m, Phase.Buy, Buy, 1);
        }

        // ---- fim da rodada

        [Test] public void AtaqueEliminaADefesaAntesDePlantar()
        {
            var m = Playing(); Wipe(m, Side.Defense); m.Update(0);
            Assert.That(Result(m), Is.EqualTo((0, Side.Attack, EndReason.Elimination)));
            Assert.That(m.Score, Is.EqualTo(new[] { 1, 0 }));
        }
        [Test] public void AtaqueEliminaADefesaDepoisDePlantar()
        {
            var m = Planted(); Wipe(m, Side.Defense); m.Update(0);
            Assert.That(Result(m), Is.EqualTo((0, Side.Attack, EndReason.Elimination)));
        }
        [Test] public void BombaExplode()
        {
            var m = Planted(); m.Update(Fuse);
            var events = m.Drain();
            var boom = Only<BombExploded>(events).Single();
            Assert.That((boom.Site, boom.At), Is.EqualTo((Site.A, At)));
            var end = Only<BombRoundEnd>(events)[0];
            Assert.That((end.Winner, end.Side, end.Reason), Is.EqualTo((0, Side.Attack, EndReason.Explosion)));
        }
        [Test] public void DefesaDesarma()
        {
            var m = Planted(); int d = Ids(m, Side.Defense)[0];
            Assert.That(m.Defuse(d, 1), Is.True);
            m.Update(Defuse);
            var events = m.Drain();
            Assert.That(Only<BombDefused>(events).Single().By, Is.EqualTo(d));
            var end = Only<BombRoundEnd>(events)[0];
            Assert.That((end.Winner, end.Side, end.Reason), Is.EqualTo((1, Side.Defense, EndReason.Defuse)));
        }
        [Test] public void DefesaEliminaOAtaqueAntesDePlantar()
        {
            var m = Playing(); Wipe(m, Side.Attack); m.Update(0);
            Assert.That(Result(m), Is.EqualTo((1, Side.Defense, EndReason.Elimination)));
        }
        [Test] public void TempoAcabaSemBombaPlantada()
        {
            var m = Playing(); m.Update(Live - 0.1);
            Assert.That(m.Phase, Is.EqualTo(Phase.Live));
            m.Update(0.1);
            Assert.That(Result(m), Is.EqualTo((1, Side.Defense, EndReason.Time)));
        }
        [Test] public void DepoisDePlantadaEliminarOAtaqueNaoEncerra()
        {
            BombMatch m = Planted(), n = Planted();
            foreach (var x in new[] { m, n }) { Wipe(x, Side.Attack); x.Update(1); Assert.That(x.Phase, Is.EqualTo(Phase.Planted)); }
            m.Update(Fuse);
            Assert.That(Result(m), Is.EqualTo((0, Side.Attack, EndReason.Explosion)));
            n.Defuse(Ids(n, Side.Defense)[0], 0); n.Update(Defuse);
            Assert.That(Result(n), Is.EqualTo((1, Side.Defense, EndReason.Defuse)));
        }
        [TestCase(Side.Attack, Side.Defense)] [TestCase(Side.Defense, Side.Attack)]
        public void EliminacaoDupla(Side first, Side second)
        {
            var m = Playing(); Wipe(m, first); Wipe(m, second); m.Update(0);
            Assert.That(Result(m), Is.EqualTo((1, Side.Defense, EndReason.Elimination)));
            var p = Planted(); Wipe(p, first); Wipe(p, second); p.Update(Fuse - 1);
            Assert.That(p.Phase, Is.EqualTo(Phase.Planted));
            p.Update(1);
            Assert.That(Result(p), Is.EqualTo((0, Side.Attack, EndReason.Explosion)));
        }

        // ---- mortes

        [Test] public void NaCompraOuRepetidasSaoIgnoradasENaPausaNaoRendemPremio()
        {
            var m = Start(); int a = Ids(m, Side.Attack)[0], d = Ids(m, Side.Defense)[0];
            m.Kill(a, d, At);
            Assert.That((m.Members[d].Alive, m.Money(a)), Is.EqualTo((true, 800)));
            m.Update(Buy);
            m.Kill(a, d, At); m.Kill(a, d, At);
            Assert.That((m.Members[d].Alive, m.Money(a)), Is.EqualTo((false, 1100)));
            m.Update(Live);
            int before = m.Money(a);
            m.Kill(a, Ids(m, Side.Defense)[1], At);
            // Cair na pausa não rende nada a ninguém, mas a pessoa sai de campo.
            Assert.That((m.Alive(1), m.Money(a)), Is.EqualTo((3, before)));
        }
        [Test] public void QuemMorreSoVoltaNaRodadaSeguinte()
        {
            var m = Playing(); int d = Ids(m, Side.Defense)[0];
            m.Kill(null, d, At);
            m.Update(Live);
            Assert.That(m.Members[d].Alive, Is.False);
            m.Update(End);
            Assert.That(m.Members.All(f => f.Alive), Is.True);
        }

        // ---- bomba

        [Test] public void CaiOndeOPortadorMorreuESoAtacanteVivoEPertoRecolhe()
        {
            var m = Playing(); int c = Carrier(m); int[] rest = Ids(m, Side.Attack).Where(id => id != c).ToArray(); int mate = rest[0], dead = rest[1];
            m.Kill(null, dead, At);
            Assert.That(m.Bomb.State, Is.EqualTo(BombState.Carried));
            m.Kill(null, c, At);
            IsAt(m.Bomb, BombState.Dropped, Site.None);
            Assert.That(new[] { m.Pickup(Ids(m, Side.Defense)[0], 0), m.Pickup(dead, 0), m.Pickup(c, 0), m.Pickup(mate, BombRules.PickupRange + 0.1f), m.Pickup(mate, float.NaN) }, Is.All.False);
            Assert.That((m.Pickup(mate, BombRules.PickupRange), m.Pickup(mate, 0)), Is.EqualTo((true, false)));
            Assert.That(Carrier(m), Is.EqualTo(mate));
            var events = m.Drain();
            Assert.That(events, Has.Count.EqualTo(2));
            var drop = (BombDropped)events[0];
            Assert.That((drop.By, drop.At, ((BombPicked)events[1]).By), Is.EqualTo((c, At, mate)));
            Assert.That(m.Plant(mate, Site.B, At), Is.True);
        }
        [Test] public void PlantarExigePortadorVivoRodadaValendoPontoEEstarParado()
        {
            var m = Start(); int c = Carrier(m), mate = Ids(m, Side.Attack).First(id => id != c);
            Assert.That(m.Plant(c, Site.A, At), Is.False);
            m.Update(Buy);
            Assert.That(new[] { m.Plant(mate, Site.A, At), m.Plant(c, Site.None, At), m.Plant(c, Site.A, At, false) }, Is.All.False);
            Assert.That(m.Action, Is.Null);
            Assert.That(m.Plant(c, Site.B, At), Is.True);
            m.Update(1.5);
            Assert.That(m.Plant(mate, Site.A, At), Is.False);
            Assert.That((m.Action.Value.Kind, m.Action.Value.By), Is.EqualTo((ActKind.Plant, c)));
            Assert.That(m.Action.Value.Progress, Is.EqualTo(0.5).Within(1e-6));
            m.Update(1.5);
            State(m, Phase.Planted, Fuse, 1);
            Assert.That(m.Action, Is.Null);
            IsAt(m.Bomb, BombState.Planted, Site.B);
            Assert.That(m.Plant(c, Site.B, At), Is.False);
        }
        [Test] public void SoltarMoverSairDoPontoOuMorrerZeraOPlantar()
        {
            var stops = new Action<BombMatch, int>[] { (m, c) => m.Release(c), (m, c) => m.Plant(c, Site.A, At, false), (m, c) => m.Plant(c, Site.None, At), (m, c) => m.Kill(null, c, At) };
            foreach (var stop in stops)
            {
                var m = Playing(); int c = Carrier(m);
                m.Plant(c, Site.A, At); m.Update(2.9); stop(m, c);
                Assert.That(m.Action, Is.Null);
                m.Update(1);
                Assert.That(m.Phase, Is.EqualTo(Phase.Live));
            }
            var q = Playing(); int k = Carrier(q);
            q.Plant(k, Site.A, At); q.Update(2.9); q.Release(k); q.Plant(k, Site.A, At);
            Assert.That(q.Action.Value.Progress, Is.EqualTo(0));
            q.Update(2.9);
            Assert.That(q.Phase, Is.EqualTo(Phase.Live));
            q.Update(0.1);
            Assert.That(q.Phase, Is.EqualTo(Phase.Planted));
        }
        [Test] public void InsistirACadaQuadroNaoReinicia()
        {
            var m = Playing(); int c = Carrier(m), d = Ids(m, Side.Defense)[0];
            for (int i = 0; i < 180; i++) { m.Plant(c, Site.A, At); m.Update(Step); }
            Assert.That(m.Phase, Is.EqualTo(Phase.Planted));
            for (int i = 0; i < Defuse * 60; i++) { m.Defuse(d, 1); m.Update(Step); }
            Assert.That(Result(m), Is.EqualTo((1, Side.Defense, EndReason.Defuse)));
        }
        [Test] public void DesarmarExigeDefensorVivoEPertoUmPorVez()
        {
            var early = Playing();
            Assert.That(early.Defuse(Ids(early, Side.Defense)[0], 0), Is.False);
            var m = Planted(); int a = Ids(m, Side.Attack)[0]; int[] def = Ids(m, Side.Defense); int d = def[0], e = def[1], dead = def[2];
            m.Kill(null, dead, At);
            Assert.That(new[] { m.Defuse(a, 0), m.Defuse(dead, 0), m.Defuse(d, BombRules.DefuseRange + 0.1f), m.Defuse(d, 0, false) }, Is.All.False);
            Assert.That((m.Defuse(d, 0), m.Defuse(e, 0)), Is.EqualTo((true, false)));
            m.Update(Defuse / 2);
            m.Release(e);
            Assert.That(m.Action.Value.By, Is.EqualTo(d));
            Assert.That(m.Action.Value.Progress, Is.EqualTo(0.5).Within(1e-6));
        }
        [TestCase(true, 7)] [TestCase(false, 15)]
        public void ComKitLeva7SemKit15ESoADefesaCompraKit(bool kit, int seconds)
        {
            var m = Start(); int d = Ids(m, Side.Defense)[0];
            Assert.That(m.Buy(Ids(m, Side.Attack)[0], BombRules.Kit, BombRules.KitPrice), Is.False);
            if (kit) Assert.That((m.Buy(d, BombRules.Kit, BombRules.KitPrice), m.Money(d)), Is.EqualTo((true, BombRules.StartMoney - BombRules.KitPrice)));
            m.Update(Buy); m.Plant(Carrier(m), Site.A, At); m.Update(Plant); m.Drain();
            double t = 0;
            while (m.Phase == Phase.Planted) { m.Defuse(d, 0); m.Update(Step); t += Step; if (t < 1.02 && t > 0.98) Assert.That(m.Action.Value.Progress, Is.EqualTo(t / seconds).Within(0.05)); }
            Assert.That(Result(m), Is.EqualTo((1, Side.Defense, EndReason.Defuse)));
            Assert.That(Math.Round(t), Is.EqualTo(seconds));
        }
        [Test] public void SoltarMoverAfastarOuMorrerZeraODesarmarEOutroPodeComecar()
        {
            var stops = new Action<BombMatch, int>[] { (m, d) => m.Release(d), (m, d) => m.Defuse(d, 0, false), (m, d) => m.Defuse(d, 9), (m, d) => m.Kill(null, d, At) };
            foreach (var stop in stops)
            {
                var m = Planted(); int d = Ids(m, Side.Defense)[0], e = Ids(m, Side.Defense)[1];
                m.Defuse(d, 0); m.Update(Defuse - 0.1); stop(m, d);
                Assert.That(m.Action, Is.Null);
                Assert.That(m.Defuse(e, 0), Is.True);
                m.Update(Defuse - 0.1);
                Assert.That(m.Phase, Is.EqualTo(Phase.Planted));
                m.Update(0.1);
                Assert.That(Result(m), Is.EqualTo((1, Side.Defense, EndReason.Defuse)));
            }
        }

        // ---- limite do tempo

        [Test] public void PlantarQueTerminaJuntoComARodadaVale([Values] Pace pace)
        {
            var m = Playing(); Go(m, Live - Plant, pace);
            m.Plant(Carrier(m), Site.A, At); Go(m, Plant, pace);
            Assert.That(m.Phase, Is.EqualTo(Phase.Planted));
            Assert.That(m.Left, Is.EqualTo(Fuse).Within(1e-5));
        }
        [Test] public void PlantarQuePassariaDoTempoNaoVale([Values] Pace pace)
        {
            var m = Playing(); Go(m, Live - Plant + Step, pace);
            m.Plant(Carrier(m), Site.A, At); Go(m, Plant, pace);
            Assert.That(Result(m), Is.EqualTo((1, Side.Defense, EndReason.Time)));
        }
        [Test] public void DesarmarQueTerminaJuntoComAExplosaoVale([Values] Pace pace)
        {
            var m = Planted(); Go(m, Fuse - Defuse, pace);
            m.Defuse(Ids(m, Side.Defense)[0], 0); Go(m, Defuse, pace);
            Assert.That(Result(m), Is.EqualTo((1, Side.Defense, EndReason.Defuse)));
        }
        [Test] public void DesarmarQuePassariaDaExplosaoNaoVale([Values] Pace pace)
        {
            var m = Planted(); Go(m, Fuse - Defuse + Step, pace);
            m.Defuse(Ids(m, Side.Defense)[0], 0); Go(m, Defuse, pace);
            Assert.That(Result(m), Is.EqualTo((0, Side.Attack, EndReason.Explosion)));
        }
        [Test] public void UmUnicoPassoPlantaNoLimiteExplodeESegue()
        {
            var m = Playing(); m.Update(Live - Plant);
            m.Plant(Carrier(m), Site.A, At);
            m.Update(Plant + Fuse + End + 1);
            Assert.That(Only<BombPhase>(m.Drain()).Select(e => e.Phase), Is.EqualTo(new[] { Phase.Planted, Phase.Ended, Phase.Buy }));
            Assert.That(m.Left, Is.EqualTo(Buy - 1).Within(1e-6));
        }

        // ---- dinheiro (os testes da Wallet sozinha estão em MatchSetupTests)

        [Test] public void AbateDeAdversarioDeAliadoEQuedaSozinho()
        {
            var m = Playing(); int[] a = Ids(m, Side.Attack), d = Ids(m, Side.Defense);
            m.Kill(a[0], d[0], At); m.Kill(d[1], d[1], At); m.Kill(d[1], a[1], At);
            Assert.That((m.Money(a[0]), m.Money(d[0]), m.Money(d[1])), Is.EqualTo((1100, 800, 1100)));
            m.Kill(a[0], a[2], At);
            Assert.That(m.Money(a[0]), Is.EqualTo(800));
        }
        [Test] public void VitoriaDerrotaPlantarEDesarmar()
        {
            var m = Planted(); int c = Only<BombPlanted>(m.Drain()).Single().By, d = Ids(m, Side.Defense)[0], e = Ids(m, Side.Defense)[1];
            m.Kill(null, e, At);
            m.Defuse(d, 0); m.Update(Defuse);
            Assert.That((m.Money(d), m.Money(e)), Is.EqualTo((800 + 300 + 3000, 3800)));
            Assert.That(m.Money(c), Is.EqualTo(800 + 300 + 1400));
            Assert.That(m.Money(Ids(m, Side.Attack).First(id => id != c)), Is.EqualTo(2200));
        }
        [Test] public void GastaSoNaCompraESoComSaldo()
        {
            var m = Start();
            Assert.That(new[] { m.Buy(0, "smg", 801), m.Buy(0, "smg", -1), m.Buy(99, "smg", 0) }, Is.All.False);
            Assert.That((m.Buy(0, "smg", 500), m.Money(0)), Is.EqualTo((true, 300)));
            Assert.That(m.Members[0].Items, Is.EqualTo(new[] { "smg" }));
            m.Update(Buy);
            Assert.That((m.Buy(0, "frag", 100), m.Money(0)), Is.EqualTo((false, 300)));
            Assert.That(m.Members[0].Items, Is.EqualTo(new[] { "smg" }));
        }
        [Test] public void QuemSobreviveMantemEQuemMorrePerde()
        {
            var m = Start();
            m.Buy(0, "smg", 100); m.Buy(0, "frag", 100); m.Buy(1, "smg", 100);
            m.Update(Buy); m.Kill(null, 1, At); m.Update(Live + End);
            Assert.That(m.Phase, Is.EqualTo(Phase.Buy));
            Assert.That(m.Members[0].Items, Is.EqualTo(new[] { "smg", "frag" }));
            Assert.That(m.Members[1].Items, Is.Empty);
        }

        // ---- partida

        [Test] public void TrocaDeLadoDepoisDaSextaComTudoDoZero()
        {
            var m = Start();
            for (int i = 0; i < 5; i++) Win(m, 0);
            Assert.That((m.Round, m.SideOf(0)), Is.EqualTo((6, Side.Attack)));
            m.Buy(0, "smg", 500); m.Drain();
            Win(m, 0);
            var side = Only<BombSides>(m.Drain()).Single();
            Assert.That((side.Attacker, side.Decisive), Is.EqualTo((1, false)));
            Assert.That((m.Round, m.SideOf(0)), Is.EqualTo((7, Side.Defense)));
            Assert.That(m.Score, Is.EqualTo(new[] { 6, 0 }));
            Assert.That(m.Members[0].Items, Is.Empty);
            Assert.That(m.Members.All(f => m.Money(f.Id) == 800), Is.True);
            Assert.That(Ids(m, Side.Attack), Does.Contain(Carrier(m)));
            Win(m, 1); Win(m, 0);
            Assert.That(m.Money(9), Is.EqualTo(800 + 3000 + 1400));
        }
        [Test] public void AcabaNaSetimaVitoriaENaoAceitaMaisNada()
        {
            var m = Start(Side.Defense);
            for (int i = 0; i < 6; i++) Win(m, 1);
            m.Update(Buy); Wipe(m, m.SideOf(0)); m.Update(0);
            Assert.That((m.Phase, m.Winner), Is.EqualTo((Phase.Ended, (int?)1)));
            m.Drain(); m.Update(1000);
            State(m, Phase.Over, 0, 7);
            Assert.That(m.Score, Is.EqualTo(new[] { 0, 7 }));
            var events = m.Drain();
            Assert.That(events, Has.Count.EqualTo(2));
            Assert.That((((BombPhase)events[0]).Phase, ((BombPhase)events[0]).Round, ((BombMatchEnd)events[1]).Winner), Is.EqualTo((Phase.Over, 7, 1)));
            Assert.That(((BombMatchEnd)events[1]).Score, Is.EqualTo(new[] { 0, 7 }));
            m.Kill(0, 5, At);
            Assert.That(new[] { m.Buy(0, "smg", 0), m.Pickup(0, 0), m.Plant(0, Site.A, At), m.Members[0].Alive }, Is.All.False);
            Assert.That(m.Drain(), Is.Empty);
            Assert.That(m.Members[5].Alive, Is.True);
        }
        [Test] public void SeisASeisLevaADecisivaComLadoSorteado()
        {
            var drawn = new HashSet<int>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var m = Start(Side.Attack, seed);
                for (int i = 0; i < 12; i++) Win(m, i % 2);
                Assert.That(m.Score, Is.EqualTo(new[] { 6, 6 }));
                Assert.That((m.Round, m.Phase, m.Winner), Is.EqualTo((13, Phase.Buy, (int?)null)));
                var side = Only<BombSides>(m.Drain()).Last();
                Assert.That((side.Attacker, side.Decisive), Is.EqualTo((m.Attacker, true)));
                Assert.That(m.Members.All(f => m.Money(f.Id) == 800), Is.True);
                drawn.Add(m.Attacker);
                Win(m, 1);
                Assert.That(m.Score, Is.EqualTo(new[] { 6, 7 }));
                Assert.That((m.Phase, m.Winner), Is.EqualTo((Phase.Over, (int?)1)));
            }
            Assert.That(drawn, Has.Count.EqualTo(2));
        }
        [Test] public void SemNinguemAgirUmPassoEnormeVaiAteOFim()
        {
            var m = Start(); m.Update(1e5);
            var events = m.Drain();
            Assert.That((m.Phase, m.Round, Only<BombRoundEnd>(events).Length, Only<BombMatchEnd>(events).Length), Is.EqualTo((Phase.Over, 13, 13, 1)));
        }

        // ---- repetição

        private static string Text(SimEvent e)
        {
            switch (e)
            {
                case BombPhase x: return $"fase {x.Phase} {x.Round}";
                case BombRound x: return $"rodada {x.Round} {x.Attacker} {x.Carrier}";
                case BombSides x: return $"lados {x.Attacker} {x.Decisive}";
                case BombDropped x: return $"caiu {x.By} {x.At}";
                case BombPicked x: return $"recolhida {x.By}";
                case BombPlanted x: return $"plantada {x.By} {x.Site} {x.At}";
                case BombDefused x: return $"desarmada {x.By}";
                case BombExploded x: return $"explodiu {x.Site} {x.At}";
                case BombRoundEnd x: return $"fim {x.Round} {x.Winner} {x.Side} {x.Reason}";
                case BombMatchEnd x: return $"partida {x.Winner} {x.Score[0]} {x.Score[1]}";
                default: return e.GetType().Name;
            }
        }
        /// <summary>Partida inteira com roteiro próprio, sorteado à parte e em instantes múltiplos de 1/60.</summary>
        private static List<string> Play(int seed, Pace pace)
        {
            var m = Start(Side.Attack, seed); var script = new Rng(77); var log = new List<string>();
            void Note() { log.AddRange(m.Drain().Select(Text)); log.Add(string.Join(";", m.Members.Select(f => $"{m.Money(f.Id)},{f.Alive},{f.Items.Count}"))); }
            bool Over() => m.Phase == Phase.Over;
            while (!Over())
            {
                m.Buy(script.Int(0, 9), "smg", 300);
                Go(m, Buy + script.Int(0, 600) * Step, pace);
                m.Kill(Ids(m, Side.Attack)[0], Ids(m, Side.Defense)[script.Int(0, 4)], At);
                int c = Carrier(m);
                if (script.Next() < 0.3) { m.Kill(Ids(m, Side.Defense)[0], c, At); m.Pickup(Ids(m, Side.Attack).First(id => id != c), 1); }
                if (script.Next() < 0.7) m.Plant(Carrier(m), script.Pick(new[] { Site.A, Site.B }), At);
                Go(m, script.Int(120, 600) * Step, pace);
                m.Defuse(m.Members.First(f => f.Alive && m.SideOf(f.Team) == Side.Defense).Id, 1);
                Go(m, script.Int(300, 480) * Step, pace);
                Note();
                // Para no começo da compra seguinte, para o roteiro continuar alinhado.
                int round = m.Round;
                while (m.Round == round && !Over()) Go(m, Step * Math.Max(1, Math.Round(m.Left / Step)), pace);
                Note();
            }
            return log;
        }
        [Test] public void MesmaSementeDaAMesmaPartidaEOutraMuda()
        {
            Assert.That(Play(5, Pace.Leap), Is.EqualTo(Play(5, Pace.Leap)));
            Assert.That(Play(5, Pace.Leap), Is.Not.EqualTo(Play(6, Pace.Leap)));
        }
        [Test] public void PassosPequenosEGrandesDaoOMesmoResultado([Values(1, 2, 3, 4)] int seed) => Assert.That(Play(seed, Pace.Steps), Is.EqualTo(Play(seed, Pace.Leap)));
        [Test] public void PartidaParadaDaOsMesmosEventosEmPassosPequenosEEmUmSo()
        {
            BombMatch a = Start(), b = Start(); double total = 13 * (Buy + Live + End);
            Go(a, total - 1, Pace.Steps); Go(b, total - 1, Pace.Leap);
            Assert.That(a.Left, Is.EqualTo(b.Left).Within(1e-5));
            Go(a, 1, Pace.Steps); Go(b, 1, Pace.Leap);
            Assert.That(a.Phase, Is.EqualTo(Phase.Over));
            Assert.That(a.Drain().Select(Text), Is.EqualTo(b.Drain().Select(Text)));
        }
    }
}
