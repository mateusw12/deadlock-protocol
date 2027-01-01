using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Móveis fixos que reagem: máquina, computador, geladeira, banco e bebedouro.</summary>
    public class GadgetTests
    {
        private static TestArena With(Action<LevelBuilder> build) { var a = new TestArena(build: build); a.Run(0.05); a.Events.Clear(); return a; }
        private static TestArena Machine() => With(b => Clutter.Vending(b, 0, 0, -4, "s"));
        private static bool Aim(TestArena a, Vec3 from, Vec3 to, float power = 30) { Vec3 d = to - from; return a.Sim.Fixtures.Shot(from, d * (1 / d.Length), 30, G.PlayerShot, out _, power, default); }
        private static int Count(TestArena a, GadgetTurn t) { a.Run(0.02); return a.Of<GadgetHit>().Count(e => e.Turn == t); }

        [Test]
        public void TodaFichaTemModeloInteiroEQuebradoDoMesmoTamanho()
        {
            foreach (var (id, r) in Reaction.Every)
            {
                Assert.That(Props.Has(id), id); if (r.Broken == null) continue; Assert.That(Props.Has(r.Broken), r.Broken); Assert.That(Reaction.Get(r.Broken), Is.Null);
                Vec3 a = Props.Get(id).Size, b = Props.Get(r.Broken).Size; Assert.That(Vec3.Distance(a, b), Is.LessThan(0.02f), id);
            }
        }

        [Test]
        public void TiroNaMaquinaSoltaLataFalhaEQuebraUmaVezSo()
        {
            var a = Machine(); var g = a.Sim.Fixtures.Gadgets.Single(); var at = new Vec3(0.36f, 1, -3.5f);
            for (int i = 0; i < 5; i++) Aim(a, new Vec3(0.36f, 1.2f, 0), at);
            Assert.That(Count(a, GadgetTurn.Worn), Is.EqualTo(1)); Assert.That(Count(a, GadgetTurn.Can), Is.EqualTo(3)); Assert.That(g.Broken, Is.False);
            for (int i = 0; i < 20; i++) Aim(a, new Vec3(0.36f, 1.2f, 0), at);
            Assert.That(Count(a, GadgetTurn.Broke), Is.EqualTo(1)); Assert.That(g.Broken, Is.True); Assert.That(a.Of<GlassBreak>().Count, Is.EqualTo(1)); Assert.That(g.Cans, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void TiroOuGolpeNaFrenteDoVidroOEstilhacaENaChapaNao()
        {
            var a = Machine(); Aim(a, new Vec3(0.36f, 1.2f, 0), new Vec3(0.36f, 1, -3.5f)); a.Run(0.02); Assert.That(a.Of<GlassBreak>().Count, Is.Zero);
            for (int i = 0; i < 2; i++) Aim(a, new Vec3(0, 1.2f, 0), new Vec3(-0.1f, 1.2f, -3.6f)); a.Run(0.02); Assert.That(a.Of<GlassBreak>().Count, Is.EqualTo(1)); Assert.That(a.Sim.Fixtures.Gadgets[0].Broken, Is.False);
            a = Machine(); a.Sim.Fixtures.Stab(new Vec3(-0.1f, 1.2f, -3.61f), new Vec3(0, 0, -1), ColliderTag.Default, default); a.Run(0.02); Assert.That(a.Of<GlassBreak>().Count, Is.EqualTo(1));
        }

        [Test]
        public void PancadaSoltaUmaLataPorGolpeEAMaquinaEsvazia()
        {
            var a = Machine(); var g = a.Sim.Fixtures.Gadgets[0];
            a.Sim.Fixtures.Stab(new Vec3(0.36f, 1, -3.61f), new Vec3(0, 0, -1), ColliderTag.Default, default); Assert.That(Count(a, GadgetTurn.Can), Is.EqualTo(1));
            for (int i = 0; i < 40; i++) a.Sim.Fixtures.Stab(new Vec3(0.36f, 1, -3.61f), new Vec3(0, 0, -1), ColliderTag.Default, default);
            Assert.That(Count(a, GadgetTurn.Can), Is.EqualTo(g.Of.Cans)); Assert.That(g.Cans, Is.Zero);
        }

        [Test]
        public void NuncaHaMaisLatasSoltasQueOLimite()
        {
            var a = With(b => { for (int i = 0; i < 5; i++) Clutter.Vending(b, -8 + i * 4, 0, -4, "s"); });
            for (int k = 0; k < 5; k++) for (int i = 0; i < 15; i++) a.Sim.Fixtures.Stab(new Vec3(-8 + k * 4 + 0.36f, 1, -3.61f), new Vec3(0, 0, -1), ColliderTag.Default, default);
            a.Run(0.02); var cans = a.Of<GadgetHit>().Where(e => e.Turn == GadgetTurn.Can).ToList();
            Assert.That(cans.Count, Is.EqualTo(60)); Assert.That(cans.Select(e => e.Can).Distinct().Count(), Is.EqualTo(Reaction.MaxCans)); Assert.That(cans.Max(e => e.Can), Is.LessThan(Reaction.MaxCans));
            // Ninguém novo para o tiro ou para o corpo: lata é só desenho.
            Assert.That(a.Sim.Phys.Raycast(new Vec3(-8, 0.3f, 0), new Vec3(0, 0, -1), 10, G.World | G.Loose, out var h), Is.True); TestArena.Near(h.Dist, 3.61);
        }

        [Test]
        public void ExplosaoPertoQuebraLongeNaoEParedeProtege()
        {
            var near = Machine(); near.Sim.Fixtures.Blast(new Vec3(0, 0.1f, -2.8f), default); Assert.That(Count(near, GadgetTurn.Broke), Is.EqualTo(1)); Assert.That(Count(near, GadgetTurn.Can), Is.EqualTo(6));
            var far = Machine(); far.Sim.Fixtures.Blast(new Vec3(0, 0.1f, 1), default); Assert.That(Count(far, GadgetTurn.Broke), Is.Zero);
            var wall = With(b => { Clutter.Vending(b, 0, 0, -4, "s"); b.Box(new Vec3(0, 1.5f, -3), new Vec3(6, 3, 0.2f), "concrete"); }); wall.Sim.Fixtures.Blast(new Vec3(0, 0.1f, -2.6f), default); Assert.That(Count(wall, GadgetTurn.Broke), Is.Zero);
        }

        [Test]
        public void BancoAguentaTiroEEntortaComExplosao()
        {
            var a = With(b => Clutter.Seats(b, 0, 0, -4, "s")); var g = a.Sim.Fixtures.Gadgets[0];
            for (int i = 0; i < 40; i++) Aim(a, new Vec3(0, 1, 0), new Vec3(0, 0.4f, -4)); Assert.That(a.Of<GadgetHit>(), Is.Empty); Assert.That(g.Broken, Is.False);
            for (int i = 0; i < 6; i++) a.Sim.Fixtures.Blast(new Vec3(0, 0.1f, 1.5f), default); Assert.That(Count(a, GadgetTurn.Broke), Is.Zero);
            a.Sim.Fixtures.Blast(new Vec3(0.5f, 0.1f, -2.5f), default); Assert.That(Count(a, GadgetTurn.Broke), Is.EqualTo(1));
        }

        [Test]
        public void TelaQuebraComUmTiroEABalaSegue()
        {
            var a = With(b => { Kit.Workstation(b, 0, -4, 0); b.Box(new Vec3(0, 1.5f, -8), new Vec3(8, 3, 0.2f), "concrete"); });
            var screens = a.Sim.Fixtures.Gadgets.Where(g => a.Sim.Level.Models[g.Model].Id.StartsWith("pc_monitor")).ToList(); Assert.That(screens.Count, Is.EqualTo(2));
            var s = screens[0]; Vec3 to = new Vec3(s.P.X, s.P.Y + 0.3f, s.P.Z), from = new Vec3(to.X, to.Y, 0), d = new Vec3(0, 0, -1);
            Assert.That(a.Sim.Fixtures.Shot(from, d, 30, G.PlayerShot, out var hit, 30, default), Is.True); TestArena.Near(hit.Dist, 7.9);
            Assert.That(s.Broken, Is.True); Assert.That(screens[1].Broken, Is.False); Assert.That(Count(a, GadgetTurn.Broke), Is.EqualTo(1));
        }

        [Test]
        public void GeladeiraQuebradaDerrubaOQueTem()
        {
            foreach (var id in new[] { "fridge", "fridge_used", "fridge_steel" })
            {
                var a = With(b => b.Model(id, new Vec3(0, 0, -4), () => b.Box(new Vec3(0, 0.95f, -4), new Vec3(0.72f, 1.9f, 0.5f), "metalFlat")));
                for (int i = 0; i < 12; i++) Aim(a, new Vec3(0, 1, 0), new Vec3(0, 0.9f, -4)); Assert.That(Count(a, GadgetTurn.Broke), Is.EqualTo(1), id); Assert.That(Count(a, GadgetTurn.Can), Is.EqualTo(3), id);
            }
        }

        private static TestArena Fridge(Action<LevelBuilder> more = null) => With(b => { var l = new LocalBuilder(b, 0, 0, -4, "s"); l.Model("fridge", 0, 0, 0); l.Solid(0, 0, 0.72, 1.84, 0.64); more?.Invoke(b); });
        private static void Open(TestArena a) { var f = a.Sim.Fixtures; f.Use(new Vec3(0, 0, -2.8f), 0, true, 5); f.Use(new Vec3(0, 0, -2.8f), 0, false, 5); a.Run(1.2); }

        [Test]
        public void PortaDaGeladeiraAbreNoBotaoDerrubaUmaVezEFecha()
        {
            var a = Fridge(); var d = a.Sim.Fixtures.Gadgets[0].Door; Assert.That(a.Sim.Fixtures.Hint(new Vec3(0, 0, -2.8f), 0), Is.EqualTo(UseHint.OpenDoor)); Assert.That(a.Sim.Fixtures.Hint(new Vec3(0, 0, -1.5f), 0), Is.EqualTo(UseHint.None));
            Open(a); Assert.That(d.At, Is.EqualTo(1)); Assert.That(Count(a, GadgetTurn.Can), Is.EqualTo(3)); Open(a); Assert.That(d.At, Is.Zero); Open(a); Assert.That(Count(a, GadgetTurn.Can), Is.EqualTo(3));
        }

        [Test]
        public void PortaAbertaTampaAVisaoESeguraUmPoucoDoTiro()
        {
            // A folha aberta fica em x = -0,35, atravessada para quem olha de lado.
            var a = Fridge(); Vec3 from = new Vec3(-1.6f, 1, -3.4f), to = new Vec3(1.2f, 1, -3.4f); Assert.That(a.Sim.Phys.Clear(from, to, G.Sight), Is.True); Open(a); Assert.That(a.Sim.Phys.Clear(from, to, G.Sight), Is.False); Assert.That(a.Sim.Phys.Clear(to, from, G.Sight), Is.False);
            Assert.That(a.Sim.Fixtures.Shot(from, new Vec3(1, 0, 0), 2.8f, G.PlayerShot, out var hit, 30, default), Is.False); Assert.That(hit.Lost, Is.InRange(0.2f, 0.8f));
        }

        [Test]
        public void PortaAbertaNaoPrendeOJogadorECedeQuandoEleEncosta()
        {
            float Walk(bool open) { var a = Fridge(); if (open) Open(a); var p = a.Sim.Player; p.Pos = new Vec3(-1.4f, p.Pos.Y, -3.35f); p.Yaw = -MathF.PI / 2; a.Input.Yaw = p.Yaw; a.Input.Forward = 1; float worst = 9; var d = a.Sim.Fixtures.Gadgets[0].Door; a.AfterStep = () => { if (open) { float ang = Fixtures.Angle(d.Leaves[0].Def, d), ux = MathF.Cos(ang), uz = -MathF.Sin(ang), x = p.Pos.X - d.Leaves[0].Def.P.X, z = p.Pos.Z - d.Leaves[0].Def.P.Z, t = Mathx.Clamp(x * ux + z * uz, 0, d.Width); worst = MathF.Min(worst, Mathx.Hypot(x - ux * t, z - uz * t)); } }; a.Run(1); if (open) Assert.That(worst, Is.GreaterThan(0.12f), "câmera dentro da folha"); return p.Pos.X; }
            float free = Walk(false), past = Walk(true); Assert.That(free, Is.GreaterThan(0.8f)); TestArena.Near(past, free);
        }

        [Test]
        public void BotPassaPelaPortaAbertaSemPararNemMexerNela()
        {
            List<Vec3> Walk(bool open)
            {
                var a = new TestArena(new[] { TestArena.Foe(-3, -3.2f, 0, EnemyKind.Scout, new Vec3(3, 0, -3.2f), new Vec3(-3, 0, -3.2f)) }, build: b => { var l = new LocalBuilder(b, 0, 0, -4, "s"); l.Model("fridge", 0, 0, 0); l.Solid(0, 0, 0.72, 1.84, 0.64); b.Box(new Vec3(0, 1.5f, -1.6f), new Vec3(14, 3, 0.2f), "concrete"); });
                if (open) Open(a); else a.Run(1.2 + 2 / 60.0); var way = new List<Vec3>(); a.AfterStep = () => way.Add(a.Sim.Enemies[0].Pos); a.Run(14); if (!open) Assert.That(a.Sim.Fixtures.Gadgets[0].Door.Open, Is.False); return way;
            }
            var shut = Walk(false); var wide = Walk(true); float Far(List<Vec3> w) => w.Max(p => p.X) - w.Min(p => p.X);
            Assert.That(Far(shut), Is.GreaterThan(3)); Assert.That(Far(wide), Is.EqualTo(Far(shut)).Within(0.3f)); Assert.That(Vec3.Distance(shut[shut.Count - 1], wide[wide.Count - 1]), Is.LessThan(0.6f));
        }

        [Test]
        public void TiroForteSoltaATrancaEQuebradaFicaEntreaberta()
        {
            var a = Fridge(); var g = a.Sim.Fixtures.Gadgets[0]; Aim(a, new Vec3(0, 1, 0), new Vec3(0, 0.9f, -4)); a.Run(0.5); Assert.That(g.Door.Open, Is.False); Aim(a, new Vec3(0, 1, 0), new Vec3(0, 0.9f, -4), 90); a.Run(0.5); Assert.That(g.Door.Open, Is.True);
            a.Sim.Fixtures.Blast(new Vec3(0, 0.1f, -3), default); a.Run(0.5); Assert.That(g.Broken, Is.True); TestArena.Near(g.Door.At, g.Of.Ajar); Assert.That(a.Sim.Fixtures.Hint(new Vec3(0, 0, -2.8f), 0), Is.EqualTo(UseHint.None));
        }

        [Test]
        public void GalaoVazaAteOFuroESecaSoUmaVez()
        {
            var a = With(b => b.Model("cooler", new Vec3(0, 0, -4), () => b.Box(new Vec3(0, 0.7f, -4), new Vec3(0.34f, 1.4f, 0.34f), "flat"))); var g = a.Sim.Fixtures.Gadgets[0];
            Aim(a, new Vec3(0, 0.5f, 0), new Vec3(0, 0.5f, -4)); Assert.That(g.Leaking, Is.False);
            Aim(a, new Vec3(0, 1.22f, 0), new Vec3(0, 1.22f, -4)); Assert.That(g.Leaking, Is.True); a.Run(20); TestArena.Near(g.Level, 0.5); Assert.That(a.Of<GadgetHit>().Count(e => e.Turn == GadgetTurn.Dry), Is.EqualTo(1));
            Aim(a, new Vec3(0, 1.35f, 0), new Vec3(0, 1.35f, -4)); Assert.That(Count(a, GadgetTurn.Leak), Is.EqualTo(1));
            Aim(a, new Vec3(0, 1.08f, 0), new Vec3(0, 1.08f, -4)); a.Run(20); Assert.That(g.Level, Is.LessThan(0.1f)); Assert.That(a.Of<GadgetHit>().Count(e => e.Turn == GadgetTurn.Dry), Is.EqualTo(2));
        }

        [Test]
        public void PartidaNovaVoltaAoInicioEAColisaoNaoMuda()
        {
            var level = Levels.All().First(l => l.Id == "station"); var a = new Simulation(level, new Loadout(), 3); int n = a.Fixtures.Gadgets.Count; Assert.That(n, Is.GreaterThan(10));
            var rays = a.Fixtures.Gadgets.Select(g => (From: g.Out(new Vec3(0, 0.3f, g.Half.Z + 0.9f)), To: g.Out(new Vec3(0, 0.3f, 0)))).ToList();
            List<float> Hits(Simulation s) => rays.Select(r => { Vec3 d = r.To - r.From; return s.Phys.Raycast(r.From, d * (1 / d.Length), 5, G.World, out var h) ? h.Dist : -1; }).ToList();
            var before = Hits(a); foreach (var g in a.Fixtures.Gadgets.ToList()) a.Fixtures.Blast(g.Out(new Vec3(0, 0.4f, g.Half.Z + 0.5f)), default);
            Assert.That(a.Fixtures.Gadgets.All(g => g.Broken), Is.True); Assert.That(Hits(a), Is.EqualTo(before));
            var b = new Simulation(level, new Loadout(), 3); Assert.That(b.Fixtures.Gadgets.Count, Is.EqualTo(n)); Assert.That(b.Fixtures.Gadgets.Any(g => g.Broken || g.Worn || g.Left < g.Of.Health || g.Cans < g.Of.Cans || g.Level < 1), Is.False);
        }

        [Test]
        public void CopiaDaRedeRepeteSemDecidir()
        {
            var a = Machine(); var b = Machine(); b.Sim.Fixtures.Mirror = true;
            Aim(b, new Vec3(0.36f, 1.2f, 0), new Vec3(0.36f, 1, -3.5f), 900); b.Sim.Fixtures.Blast(new Vec3(0, 0.1f, -2.8f), default); Assert.That(Count(b, GadgetTurn.Broke), Is.Zero);
            a.Sim.Fixtures.Blast(new Vec3(0, 0.1f, -2.8f), default); a.Run(0.02); foreach (var e in a.Of<GadgetHit>()) { b.Sim.Fixtures.Apply(e); b.Sim.Fixtures.Apply(e); }
            Assert.That(Count(b, GadgetTurn.Broke), Is.EqualTo(1)); Assert.That(b.Sim.Fixtures.Gadgets[0].Broken, Is.True);
        }
    }
}
