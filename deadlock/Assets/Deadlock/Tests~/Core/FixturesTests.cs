using System;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/fixtures.test.ts
    public class FixturesTests
    {
        private static readonly Vec3 Near = new Vec3(0.5f, 0, -2.2f);

        /// <summary>Parede em z = -3 atravessando a arena, com o vão pedido no meio.</summary>
        private static Action<LevelBuilder> Wall(params Gap[] gaps) => b => b.Wall(-20, -3, 20, -3, 0, 3, "concrete", new SolidOpts { Gaps = gaps });
        private static readonly Action<LevelBuilder> Door = Wall(new Gap { A = 19, B = 21, Y1 = 2.4 });
        private static readonly Action<LevelBuilder> Glass = Wall(new Gap { A = 2, B = 5 }, new Gap { A = 18, B = 22, Y0 = 1, Y1 = 2.4 });
        private static readonly ColliderTag Metal = new ColliderTag { Kind = HitKind.World, Surface = SurfaceKind.Metal, EnemyId = -1, Head = false, Pane = -1, Prop = -1 };

        private static void Press(TestArena a) { a.Input.Interact = true; a.Run(0.05); a.Input.Interact = false; }
        private static void Walk(TestArena a, double seconds) { a.Input.Forward = 1; a.Run(seconds); a.Input.Forward = 0; }
        private static float LeafYaw(BodyPose q) => 2 * MathF.Atan2(q.Qy, q.Qw);
        private static bool Sight(TestArena a, float x0, float y0, float z0, float x1, float y1, float z1) => a.Sim.Phys.Clear(new Vec3(x0, y0, z0), new Vec3(x1, y1, z1), G.Sight);
        private static void MoveTo(TestArena a, float? x, float z) => a.Sim.Player.Pos = new Vec3(x ?? a.Sim.Player.Pos.X, a.Sim.Player.Pos.Y, z);

        [Test]
        public void PortaFechadaBarraOCorpoEAVisaoAbertaDeixaPassar()
        {
            var a = new TestArena(build: Door); var p = a.Sim.Player;
            Assert.That(a.Sim.Fixtures.Doors.Count, Is.EqualTo(1));
            Walk(a, 1.5);
            Assert.That(p.Pos.Z, Is.GreaterThan(-3));
            Assert.That(Sight(a, 0.3f, 1.5f, 0, 0.3f, 1.5f, -6), Is.False);
            Assert.That(a.Sim.NearUse, Is.EqualTo("Abrir a porta"));
            Press(a); a.Run(1.2);
            Assert.That(Sight(a, 0, 1.5f, 0, 0, 1.5f, -6), Is.True);
            Walk(a, 1);
            Assert.That(p.Pos.Z, Is.LessThan(-4));
            Assert.That(a.Of<DoorMove>().Select(e => e.Open), Is.EqualTo(new[] { true }));
        }

        [Test]
        public void SegurarENaoFicaAbrindoEFechando()
        {
            var a = new TestArena(build: Door);
            Walk(a, 1); a.Input.Interact = true; a.Run(3);
            Assert.That(a.Of<DoorMove>().Count, Is.EqualTo(1));
        }

        [Test]
        public void AFolhaGiraParaLongeDeQuemAbre()
        {
            var a = new TestArena(build: Door);
            Walk(a, 1.5); Press(a); a.Run(1.5);
            foreach (var leaf in a.Sim.Fixtures.Doors[0].Leaves)
            {
                var q = a.Sim.Phys.GetPose(leaf.Body); float yaw = LeafYaw(q);
                Assert.That(q.Pos.Z - MathF.Sin(yaw) * 0.5f, Is.LessThan(-3.2f));
                Assert.That(MathF.Abs(q.Pos.X), Is.LessThan(1));
            }
        }

        [Test]
        public void FolhaAbertaNaoPrendeOJogadorEParaBala()
        {
            var a = new TestArena(build: Door); var p = a.Sim.Player; var d = a.Sim.Fixtures.Doors[0]; var leaf = d.Leaves[0].Body;
            Walk(a, 1.5); Press(a); a.Run(1.5);
            Assert.That((d.Open, d.Soft), Is.EqualTo((true, true)));
            var t = a.Sim.Phys.GetPose(leaf); float yaw = LeafYaw(t), x = t.Pos.X + MathF.Cos(yaw) * 0.45f, z = t.Pos.Z - MathF.Sin(yaw) * 0.45f;
            // De lado contra o meio da folha.
            Assert.That(Sight(a, x - 0.5f, 1.2f, z, x + 0.5f, 1.2f, z), Is.False);
            MoveTo(a, x - 0.7f, z);
            a.Input.Yaw = -MathF.PI / 2; Walk(a, 0.6);
            Assert.That(p.Pos.X, Is.GreaterThan(x + 0.4f));
            MoveTo(a, null, 3); d.Open = false; a.Run(2);
            Assert.That((d.At, d.Soft), Is.EqualTo((0f, false)));
        }

        [Test]
        public void PortaoDeEnrolarSobeENaoEsmagaQuemEstaEmbaixo()
        {
            var a = new TestArena(build: Wall(new Gap { A = 18, B = 22, Y1 = 3, Shutter = "closed" })); var d = a.Sim.Fixtures.Doors[0];
            Walk(a, 1.5); Assert.That(a.Sim.NearUse, Is.EqualTo("Levantar o portão"));
            Press(a); a.Run(3); Assert.That(d.At, Is.EqualTo(1));
            MoveTo(a, null, -2.2f); Press(a);
            MoveTo(a, null, -3); a.Run(4);
            Assert.That(d.Open, Is.True); Assert.That(a.Sim.Player.Alive, Is.True);
        }

        [Test]
        public void BotAbreAPortaSozinhoParaChegarAoJogador()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -9, 0) }, build: Door);
            a.Run(0.5); a.Input.Yaw = MathF.PI; a.Input.Fire = true; a.Run(0.1); a.Input.Fire = false;
            Assert.That(a.Run(10, () => a.Of<DoorMove>().Count > 0), Is.True);
            Assert.That(a.Run(8, () => a.Sim.Enemies[0].Pos.Z > -2.5f || a.Of<EnemyShot>().Count > 0), Is.True);
        }

        [Test]
        public void BotChegandoQuaseDeLadoAbrePassandoAoLadoNaoMexe()
        {
            var a = new TestArena(build: Door); var f = a.Sim.Fixtures;
            Assert.That(f.Waits(Near, 0.99f, -0.1f), Is.False); Assert.That(f.Doors[0].Open, Is.False);
            Assert.That(f.Waits(Near, 0.8f, -0.6f), Is.True); Assert.That(f.Doors[0].Open, Is.True);
            a.Run(1.2); Assert.That(f.Waits(Near, 0.8f, -0.6f), Is.False);
        }

        [Test]
        public void OTiroQuebraOVidroESegueAteQuemEstaAtras()
        {
            var a = new TestArena(new[] { TestArena.Foe(0.6f, -6, MathF.PI) }, build: Glass); var e = a.Sim.Enemies[0];
            var panes = a.Sim.Fixtures.Panes; Assert.That(panes.Count, Is.GreaterThan(1));
            MoveTo(a, e.Pos.X, 0); a.Run(0.4); MoveTo(a, e.Pos.X, 0);
            a.Input.Yaw = MathF.Atan2(-(e.Pos.X - a.Sim.Player.Pos.X), -(e.Pos.Z - 0));
            float before = e.Health + e.Armor;
            a.Input.Fire = true; a.Run(0.1); a.Input.Fire = false; a.Run(0.1);
            Assert.That(a.Of<GlassBreak>().Count, Is.EqualTo(1));
            Assert.That(panes.Count(p => p.Broken), Is.EqualTo(1));
            Assert.That(e.Health + e.Armor, Is.LessThan(before));
        }

        [Test]
        public void VidroNaoEscondeNinguemMasSeguraOCorpo()
        {
            var a = new TestArena(build: Glass);
            Assert.That(Sight(a, 0.6f, 1.6f, 0, 0.6f, 1.6f, -6), Is.True);
            Assert.That(a.Sim.Phys.Clear(new Vec3(0.6f, 1.6f, 0), new Vec3(0.6f, 1.6f, -6), G.Glass), Is.False);
        }

        [Test]
        public void ExplosaoPertoEstilhacaTodos()
        {
            var a = new TestArena(build: Glass); a.Sim.Fixtures.Blast(new Vec3(0, 1, -5), default);
            Assert.That(a.Sim.Fixtures.Panes.All(p => p.Broken), Is.True);
        }

        private static TestArena Rig() => new TestArena(build: b => Kit.Truck(b, 0, -8, true, true, 8.4));

        [Test]
        public void TiroNoPneuEsvaziaEOVeiculoAderna()
        {
            var a = Rig(); var trailer = a.Sim.Fixtures.Vehicles[0];
            foreach (var w in trailer.Tyres.Where(q => q.X < 0)) a.Sim.Fixtures.Stab(new Vec3(w.X - w.W / 2, w.R, -8 + w.Z), new Vec3(1, 0, 0), Metal, default);
            a.Run(0.05); Assert.That(a.Of<TyreBurst>().Count, Is.EqualTo(2));
            Assert.That(MathF.Abs(trailer.Roll), Is.LessThan(0.02f));
            a.Run(6);
            Assert.That(trailer.Roll, Is.GreaterThan(0.015f)); Assert.That(trailer.Roll, Is.LessThan(0.1f));
            Assert.That(trailer.Y, Is.LessThan(-0.01f)); Assert.That(trailer.Dirty, Is.False);
        }

        [Test]
        public void ComOMesmoLadoTodoMurchoCavaloEBauAdernamJuntos()
        {
            var a = Rig(); var vs = a.Sim.Fixtures.Vehicles;
            foreach (var v in vs) foreach (var t in v.Tyres.Where(q => q.X > 0)) a.Sim.Fixtures.Stab(new Vec3(v.P.X + t.X, t.R, v.P.Z + t.Z), new Vec3(-1, 0, 0), Metal, default);
            a.Run(8);
            foreach (var v in vs) { Assert.That(v.Roll, Is.LessThan(-0.03f)); Assert.That(v.Dirty, Is.False); }
            Assert.That(MathF.Abs(vs[0].Roll - vs[1].Roll), Is.LessThan(0.02f));
        }

        [Test]
        public void PneuDaFrenteDoCavaloNaoDerrubaOBauODeTrasAbaixa()
        {
            var a = Rig(); var trailer = a.Sim.Fixtures.Vehicles[0]; var cab = a.Sim.Fixtures.Vehicles[1];
            void Pop(bool front)
            {
                foreach (var t in cab.Tyres) if ((t.Z < 0) == front) a.Sim.Fixtures.Stab(new Vec3(cab.P.X + t.X, t.R, cab.P.Z + t.Z), new Vec3(0, 0, 1), Metal, default);
                a.Run(6);
            }
            Pop(true); Assert.That(MathF.Abs(trailer.Pitch), Is.LessThan(0.006f)); Assert.That(cab.Pitch, Is.LessThan(-0.01f));
            Pop(false); Assert.That(trailer.Pitch, Is.LessThan(-0.005f));
        }

        private static Action<LevelBuilder> Box(string id, double x = 0, double z = -4) => b => b.Prop(id, x, 0, z);
        private static void Shoot(TestArena a, int n)
        {
            a.Run(0.4); var p = a.Sim.Player; a.Input.Pitch = MathF.Atan2(0.3f - p.EyeY, 4);
            for (int i = 0; i < n; i++) { a.Input.Fire = true; a.Run(0.05); a.Input.Fire = false; a.Run(0.25); a.Input.Pitch = MathF.Atan2(0.3f - p.EyeY, 4); }
        }

        [Test]
        public void CaixaVoaComOTiroEVoltaADormir()
        {
            var a = new TestArena(build: Box("cardboard_box_01")); var o = a.Sim.Fixtures.LooseOf(0);
            a.Run(1); Assert.That(a.Sim.Phys.GetPose(o.Body).Sleeping, Is.True);
            Shoot(a, 1); a.Run(4);
            var pose = a.Sim.Phys.GetPose(o.Body);
            Assert.That(pose.Pos.Z, Is.LessThan(-4.15f)); Assert.That(pose.Pos.Y, Is.GreaterThan(0)); Assert.That(o.Moving, Is.False);
        }

        [Test]
        public void TamborVermelhoExplodeFereEDetonaOVizinho()
        {
            var a = new TestArena(new[] { TestArena.Foe(1.8f, -5) }, build: b => { Box("barrel_01")(b); Box("barrel_01", -1.6, -5)(b); });
            var e = a.Sim.Enemies[0]; float full = e.Health + e.Armor;
            Shoot(a, 3); a.Run(1);
            Assert.That(a.Of<GrenadeBurst>().Count, Is.EqualTo(2)); Assert.That(a.Of<PropGone>().Count, Is.EqualTo(2));
            Assert.That(e.Health + e.Armor, Is.LessThan(full));
            Assert.That(a.Sim.Fixtures.LooseOf(0), Is.Null); Assert.That(a.Sim.Fixtures.LooseOf(1), Is.Null);
        }

        [Test]
        public void AsFasesTemPortasEVidros()
        {
            for (int i = 0; i < 5; i++)
            {
                var f = Levels.Get(i).Fixtures;
                Assert.That(f.Doors.Count, Is.GreaterThan(0), $"portas {i}"); Assert.That(f.Panes.Count, Is.GreaterThan(0), $"vidros {i}");
            }
        }

        [Test]
        public void CaixaLeveSeDesfazComTirosETamborNao()
        {
            foreach (var (id, breaks) in new[] { ("cardboard_box_01", true), ("wooden_crate_01", true), ("old_tyre", false) })
            {
                var a = new TestArena(build: Box(id)); var f = a.Sim.Fixtures; int prop = f.Loose[0].Prop, shots = 0;
                while (shots < 12 && f.LooseOf(prop) != null) { shots++; var p = a.Sim.Phys.GetPose(f.LooseOf(prop).Body).Pos; f.Shot(p + new Vec3(0, 0, 2), new Vec3(0, 0, -1), 10, G.PlayerShot, out _, 30, default); a.Run(0.05); }
                Assert.That(f.LooseOf(prop) == null, Is.EqualTo(breaks), id);
                Assert.That(a.Of<PropBreak>().Count, Is.EqualTo(breaks ? 1 : 0), id);
                if (breaks) Assert.That(shots, Is.InRange(2, 5), id);
            }
        }

        [TestCase("cardboard_box_01", 1, 2)] [TestCase("wooden_crate_01", 3, 4)] [TestCase("wooden_military_crate", 4, 6)]
        public void FacaAbreACaixaEmPoucosGolpes(string id, int least, int most)
        {
            var a = new TestArena(build: Box(id)); var f = a.Sim.Fixtures; int prop = f.Loose[0].Prop, blows = 0; var tag = ColliderTag.Default; tag.Prop = prop;
            while (blows < 12 && f.LooseOf(prop) != null) { blows++; f.Stab(a.Sim.Phys.GetPose(f.LooseOf(prop).Body).Pos, new Vec3(0, 0, -1), tag, default); }
            a.Run(0.05);
            Assert.That(blows, Is.InRange(least, most)); Assert.That(a.Of<PropBreak>().Count, Is.EqualTo(1));
        }

        [Test]
        public void CaixaGastaAvisaUmaVezAntesDeQuebrar()
        {
            var a = new TestArena(build: Box("wooden_crate_01")); var f = a.Sim.Fixtures; var tag = ColliderTag.Default; tag.Prop = 0;
            for (int i = 0; i < 3; i++) f.Stab(a.Sim.Phys.GetPose(f.LooseOf(0).Body).Pos, new Vec3(0, 0, -1), tag, default);
            a.Run(0.05);
            Assert.That(a.Of<PropCrack>().Count, Is.EqualTo(1)); Assert.That(a.Of<PropBreak>(), Is.Empty); Assert.That(f.LooseOf(0).Worn, Is.True);
        }

        [Test]
        public void TiroNoObjetoSoltoDizQualObjeto()
        {
            var a = new TestArena(build: Box("wooden_crate_01")); a.Run(0.4); a.Events.Clear(); Shoot(a, 1);
            Assert.That(a.Of<Impact>().Any(e => e.Prop == 0), Is.True);
        }

        private static bool Aim(TestArena a, Vec3 from, Vec3 to) { Vec3 d = to - from; return a.Sim.Fixtures.Shot(from, d * (1 / d.Length), 30, G.PlayerShot, out _, 30, default); }

        [Test]
        public void TuboApagaComTiroEmQualquerPontaEUmaVezSo()
        {
            var a = new TestArena(build: b => b.Tube(0, 2.8, -4, true), lights: true); var f = a.Sim.Fixtures;
            Assert.That(f.Lamps.Count, Is.EqualTo(1)); Assert.That(f.Lamps[0].Glow.Count, Is.EqualTo(2)); Assert.That(f.Lamps[0].Lights, Is.EqualTo(new[] { 0 }));
            Aim(a, new Vec3(1.6f, 1.6f, 0), new Vec3(1.6f, 2.7f, -4)); a.Run(0.02); Assert.That(a.Of<LampHit>(), Is.Empty);
            Aim(a, new Vec3(0.8f, 1.6f, 0), new Vec3(0.8f, 2.7f, -4)); Aim(a, new Vec3(0, 1.6f, 0), new Vec3(0, 2.7f, -4)); a.Run(0.02);
            Assert.That(a.Of<LampHit>().Count, Is.EqualTo(1)); Assert.That(a.Of<LampHit>()[0].Broke, Is.True); Assert.That(f.Lamps[0].Broken, Is.True);
        }

        [Test]
        public void TiroNoFioSoBalancaENaLampadaApaga()
        {
            var a = new TestArena(build: b => b.HangingLamp(0, 4, -4), lights: true); var l = a.Sim.Fixtures.Lamps[0];
            Assert.That(l.Lights.Count, Is.EqualTo(2));
            Aim(a, new Vec3(0, 1.6f, 0), new Vec3(0, 3.6f, -4)); a.Run(0.02);
            Assert.That(a.Of<LampHit>().Count, Is.EqualTo(1)); Assert.That(l.Broken, Is.False);
            Aim(a, new Vec3(0, 1.6f, 0), l.P); a.Run(0.02);
            Assert.That(l.Broken, Is.True);
        }

        [Test]
        public void FogoELuzSemPecaNaoViramLuminaria()
        {
            var fire = new SolidOpts { Unlit = true, CastShadow = false };
            var a = new TestArena(build: b => { b.Deco(new Vec3(0, 0.9f, -4), new Vec3(0.4f, 0.1f, 0.4f), "glowAmber", fire); b.Light(new Vec3(0, 1.4f, -4), 0xff8830, 40, new LightOpts { Flicker = true }); b.Light(new Vec3(4, 3, -4), 0xffffff, 40); }, lights: true);
            Assert.That(a.Sim.Fixtures.Lamps, Is.Empty);
        }

        [Test]
        public void SalaApagadaEncurtaAVisaoSoOndeALuzAlcancava()
        {
            var a = new TestArena(build: b => { b.Tube(0, 2.8, -4, true); b.Tube(30, 2.8, -4, true); }, lights: true); var f = a.Sim.Fixtures; Vec3 near = new Vec3(0, 0, -4), far = new Vec3(30, 0, -4);
            Assert.That(f.Gloom(near, false), Is.EqualTo(1));
            Aim(a, new Vec3(0, 1.6f, 0), new Vec3(0, 2.7f, -4));
            Assert.That(f.Gloom(near, false), Is.LessThan(0.6f)); Assert.That(f.Gloom(near, true), Is.GreaterThan(f.Gloom(near, false))); Assert.That(f.Gloom(far, false), Is.EqualTo(1));
        }

        [Test]
        public void TodaFaseComLuzDentroTemLuminariaQueQuebra()
        {
            foreach (var l in Levels.All())
            {
                var f = new Simulation(l, new Loadout(), 1).Fixtures; int lit = f.Lamps.Sum(x => x.Lights.Count);
                TestContext.Progress.WriteLine($"{l.Id}: {f.Lamps.Count} luminárias, {lit} de {l.Lights.Count} luzes");
                foreach (var x in f.Lamps) Assert.That(x.R, Is.LessThan(0.5f), l.Id);
            }
        }

        private static float Through(string mat, double thick, int walls = 1)
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -8) }, build: b => { for (int i = 0; i < walls; i++) b.Block(-2, 0, -4 - i - thick, 2, 3, -4 - i, mat); });
            var e = a.Sim.Enemies[0]; a.Run(0.05);
            bool got = a.Sim.Fixtures.Shot(new Vec3(e.Pos.X, 1.1f, 0), new Vec3(0, 0, -1), 30, G.PlayerShot, out var hit, 30, default);
            Assert.That(got, Is.True);
            bool passed = hit.Tag.Kind == HitKind.Enemy;
            Assert.That(a.Sim.Fixtures.Thin(new Vec3(e.Pos.X, 1.1f, 0), new Vec3(e.Pos.X, 1.1f, e.Pos.Z), 30), Is.EqualTo(passed), "Thin");
            return passed ? 1 - hit.Lost : 0;
        }

        [Test]
        public void MadeiraEChapaFinaDeixamABalaPassarComMenosDano()
        {
            float thin = Through("wood", 0.05), thick = Through("wood", 0.2);
            Assert.That(thin, Is.InRange(0.6f, 0.75f)); Assert.That(thick, Is.InRange(0.3f, 0.5f)); Assert.That(Through("sheet", 0.05), Is.InRange(0.4f, 0.75f));
            Assert.That(Through("wood", 0.05, 2), Is.EqualTo(thin * thin).Within(0.08f));
        }

        [Test]
        public void ParedeGrossaTijoloETresTabuasParamABala()
        {
            Assert.That(Through("wood", 0.4), Is.Zero); Assert.That(Through("sheet", 0.25), Is.Zero); Assert.That(Through("brick", 0.05), Is.Zero); Assert.That(Through("wood", 0.05, 3), Is.Zero);
        }

        [Test]
        public void CaixaDePapelaoNaoProtegeEMarcaEntradaESaida()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -8) }, build: b => b.Prop("cardboard_box_01", 0, 0, -4)); a.Run(0.4);
            var e = a.Sim.Enemies[0]; var at = a.Sim.Phys.GetPose(a.Sim.Fixtures.LooseOf(0).Body).Pos; a.Events.Clear();
            a.Sim.Fixtures.Shot(new Vec3(at.X, at.Y, 0), new Vec3(0, 0, -1), 30, G.PlayerShot, out var hit, 30, default); a.Run(0.02);
            Assert.That(hit.Lost, Is.EqualTo(0.15f).Within(1e-4f)); Assert.That(hit.Dist, Is.GreaterThan(6));
            Assert.That(a.Of<Impact>().Count, Is.EqualTo(2));
        }

        [Test]
        public void ExplosaoDesfazOQueEstaPerto()
        {
            var a = new TestArena(build: b => { b.Prop("cardboard_box_01", 0, 0, -4); b.Prop("cardboard_box_01", 14, 0, -4); });
            a.Sim.Fixtures.Blast(new Vec3(0.5f, 0.2f, -4), default); a.Run(0.1);
            Assert.That(a.Of<PropBreak>().Select(e => e.Prop), Is.EqualTo(new[] { 0 }));
            Assert.That(a.Sim.Fixtures.LooseOf(1), Is.Not.Null);
        }

        [Test]
        public void VasoDeCopaLargaPertoDaParedeNasceSolto()
        {
            // A copa entra 40 cm na parede; o vaso, que é o que colide, não encosta.
            var a = new TestArena(build: b => { b.Wall(-20, -3, 20, -3, 0, 3, "concrete"); b.Prop("potted_palm", 0, 0, -2.45); b.Prop("potted_pachira", 4, 0, -2.45); });
            a.Run(0.5);
            foreach (int k in new[] { 0, 1 }) { Assert.That(a.Sim.Fixtures.LooseOf(k), Is.Not.Null); Assert.That(a.Sim.Phys.GetPose(a.Sim.Fixtures.LooseOf(k).Body).Pos.Z, Is.EqualTo(-2.45f).Within(0.02f)); }
        }
    }
}
