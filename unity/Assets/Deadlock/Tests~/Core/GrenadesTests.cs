using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class GrenadesTests
    {
        private const float Dt = 1f / 60;
        private static Vec3 At(float x, float y, float z) => new Vec3(x, y, z);
        private static Thrower Hero(float yaw = 0, float pitch = 0, Vec3 vel = default) => new Thrower(Vec3.Zero, 1.64f, yaw, pitch, vel);

        /// <summary>Piso de 40 × 40 m com o que o teste construir em cima.</summary>
        private sealed class Field
        {
            public readonly ManagedPhysics Phys; public readonly GrenadeSystem Sys; public readonly List<SimEvent> Log = new List<SimEvent>();
            public Field(Action<LevelBuilder> build = null, bool floor = true)
            {
                var b = new LevelBuilder();
                if (floor) b.Floor(-20, -20, 20, 20, "concrete");
                build?.Invoke(b);
                var level = new LevelDef { Solids = b.Solids, BoundsMin = At(-20, -2, -20), BoundsMax = At(20, 8, 20) };
                Phys = new ManagedPhysics(level);
                Sys = new GrenadeSystem(Phys, level);
                Phys.Step(Dt);
            }
            public Field Run(float seconds, Action each = null)
            {
                for (int i = 0; i < (int)MathF.Round(seconds / Dt); i++) { Log.AddRange(Sys.Update(Dt)); each?.Invoke(); }
                return this;
            }
            public LiveGrenade Toss(GrenadeId id, Vec3 p, Vec3 v) => Sys.Throw(id, p, p, v);
            public List<GrenadeBounce> Bounces => Log.OfType<GrenadeBounce>().ToList();
            public List<GrenadeBurst> Bursts => Log.OfType<GrenadeBurst>().ToList();
        }

        // ------------------------------------------------ voo e quique
        [Test] public void LongoVaiBemMaisLongeQueOCurtoNaDirecaoDaMira()
        {
            Vec3 Far(ThrowKind how, float yaw = 0)
            {
                var r = new Field(); var s = GrenadesRules.Launch(Hero(yaw), how);
                var g = r.Sys.Throw(GrenadeId.Smoke, At(0, 1.64f, 0), s.P, s.V);
                r.Run(0.2f);
                for (int i = 0; i < 200 && r.Bounces.Count == 0; i++) r.Run(Dt);
                return g.Pos;
            }
            Vec3 lng = Far(ThrowKind.Long), shrt = Far(ThrowKind.Short);
            Assert.That(-lng.Z, Is.GreaterThan(9));
            Assert.That(-shrt.Z, Is.InRange(2, 6));
            Assert.That(Far(ThrowKind.Long, Mathx.Pi / 2).X, Is.LessThan(-9));
        }
        [Test] public void LevaParteDaVelocidadeDeQuemCorre()
        {
            float d = GrenadesRules.Launch(Hero(), ThrowKind.Long).V.Z - GrenadesRules.Launch(Hero(vel: At(0, 0, -6)), ThrowKind.Long).V.Z;
            Assert.That(d, Is.InRange(2, 6));
        }
        [Test] public void QuicaNoPisoPerdeForcaEPara()
        {
            var r = new Field(); var g = r.Toss(GrenadeId.Smoke, At(0, 2, 0), At(3, 0, 0));
            r.Run(3.5f);
            var speeds = r.Bounces.Select(e => e.Speed).ToArray();
            Assert.That(speeds.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(speeds, Is.Ordered.Descending);
            Assert.That(g.Resting, Is.True);
            Assert.That(g.Pos.Y, Is.EqualTo(GrenadesRules.GrenadeR).Within(0.05f));
            Assert.That(r.Bounces[0].Surface, Is.EqualTo(SurfaceKind.Concrete));
        }
        [Test] public void VoltaDaParede()
        {
            var r = new Field(b => b.Clip(5, 0, -5, 5.2, 4, 5, SolidCollider.World)); var g = r.Toss(GrenadeId.Frag, At(0, 1.5f, 0), At(16, 2, 0));
            r.Run(0.6f);
            Assert.That(g.Vel.X, Is.LessThan(0));
            Assert.That(g.Pos.X, Is.LessThan(5));
        }
        [Test] public void NaoAtravessaChapaDeDoisCentimetros([Values(17, 60, 240, 900)] float speed, [Values(0, 0.6f)] float tilt)
        {
            var r = new Field(b => b.Clip(3, 0, -20, 3.02, 8, 20, SolidCollider.World)); var g = r.Toss(GrenadeId.Smoke, At(0, 1.5f, 0), At(speed, 0, speed * tilt));
            r.Run(1, () => Assert.That(g.Pos.X, Is.LessThan(3)));
        }
        [Test] public void EncostadoNaParedeAGranadaSaiDoLadoDeCa()
        {
            var r = new Field(b => b.Clip(-5, 0, -0.45, 5, 4, -0.35, SolidCollider.World)); var s = GrenadesRules.Launch(Hero(), ThrowKind.Long);
            var g = r.Sys.Throw(GrenadeId.Smoke, At(0, 1.64f, 0), s.P, s.V);
            r.Run(1.2f, () => Assert.That(g.Pos.Z, Is.GreaterThan(-0.35f)));
        }
        [Test] public void AMesmaEntradaDaSempreOMesmoVoo()
        {
            (Vec3, Vec3, int, float) Fly() { var r = new Field(b => b.Clip(4, 0, -9, 5, 1.2, 9, SolidCollider.World)); var g = r.Toss(GrenadeId.Smoke, At(0, 1.6f, 0), At(11, 4, 5.5f)); r.Run(2); return (g.Pos, g.Vel, r.Log.Count, r.Bounces.Sum(b => b.Speed)); }
            Assert.That(Fly(), Is.EqualTo(Fly()));
        }
        [Test] public void OndeOPisoAcabaVoltaParaDentro()
        {
            var r = new Field(b => b.Floor(-20, -20, 0, 20, "concrete"), false); var g = r.Toss(GrenadeId.Smoke, At(-3, 1, 0), At(9, 0, 0));
            r.Run(4);
            Assert.That(g.Resting, Is.True);
            Assert.That(g.Pos.X, Is.LessThan(0.05f));
            Assert.That(g.Pos.Y, Is.GreaterThan(-0.1f));
            Assert.That(r.Bursts.Count, Is.EqualTo(1));
        }
        [Test] public void TelhadoDecorativoSeguraAGranadaMasNaoAVisao()
        {
            var r = new Field(b => b.Deco(At(0, 4, 0), At(20, 0.2f, 20), "corrugated")); var g = r.Toss(GrenadeId.Smoke, At(0, 1.6f, 0), At(0, 14, 0));
            r.Run(2, () => Assert.That(g.Pos.Y, Is.LessThan(4)));
            Assert.That(r.Bounces[0].Surface, Is.EqualTo(SurfaceKind.Metal));
            Assert.That(r.Phys.Clear(At(0, 1, 0), At(0, 7, 0), G.Sight), Is.True);
        }
        [Test] public void NenhumArremessoTerminaForaDoCenario([Range(0, 4)] int index)
        {
            const int solid = G.World | G.Clip | G.Gate | G.Shell;
            var level = Levels.Get(index); var phys = new ManagedPhysics(level); var sys = new GrenadeSystem(phys, level);
            phys.Step(Dt);
            var spots = new List<Vec3> { level.StartP };
            spots.AddRange(level.Spawns.Where((_, i) => i % 2 == 0).Select(s => s.P));
            var bursts = new List<Vec3>();
            foreach (var at in spots)
            {
                for (int a = 0; a < 6; a++) foreach (float pitch in new[] { -0.4f, 0.2f, 0.9f })
                {
                    var s = GrenadesRules.Launch(new Thrower(at, at.Y + 1.64f, a / 6f * Mathx.Pi * 2, pitch, Vec3.Zero), ThrowKind.Long);
                    sys.Throw(GrenadeId.Frag, at + At(0, 1.64f, 0), s.P, s.V).Fuse = 6;
                }
                for (int k = 0; k < 361; k++) foreach (var e in sys.Update(Dt)) if (e is GrenadeBurst b) bursts.Add(b.P);
            }
            Assert.That(bursts.Count, Is.EqualTo(spots.Count * 18));
            Vec3 min = level.BoundsMin, max = level.BoundsMax;
            var lost = bursts.Where(b => b.X < min.X || b.X > max.X || b.Z < min.Z || b.Z > max.Z || !phys.Raycast(b + At(0, 0.02f, 0), At(0, -1, 0), 1.5f, solid, out _)).ToList();
            Assert.That(lost, Is.Empty, level.Id);
        }

        // ------------------------------------------------ estouro
        [Test] public void ExplosivaELuzEstouramNoPavioFumacaQuandoPara()
        {
            float When(GrenadeId id) { var r = new Field(); r.Toss(id, At(0, 1, 0), At(1, 0, 0)); float t = 0; while (r.Bursts.Count == 0 && t < 9) { r.Run(Dt); t += Dt; } return t; }
            Assert.That(When(GrenadeId.Frag), Is.EqualTo(1.6f).Within(0.05f));
            Assert.That(When(GrenadeId.Flash), Is.EqualTo(1.5f).Within(0.05f));
            Assert.That(When(GrenadeId.Smoke), Is.LessThan(Grenades.Get(GrenadeId.Smoke).Fuse));
        }
        [Test] public void DanoCaiComADistancia()
        {
            Assert.That(Enumerable.Range(0, 15).Select(i => GrenadesRules.BlastDamage(i * 0.5f)), Is.Ordered.Descending);
            Assert.That(GrenadesRules.BlastDamage(1), Is.GreaterThan(260));
            Assert.That(GrenadesRules.BlastDamage(3), Is.GreaterThan(100));
            Assert.That(GrenadesRules.BlastDamage(5), Is.LessThan(50));
            Assert.That(GrenadesRules.BlastDamage(7), Is.EqualTo(0));
            Assert.That(GrenadesRules.BlastDamage(float.PositiveInfinity), Is.EqualTo(0));
        }
        [Test] public void CoberturaProtege()
        {
            float Hurt(float h) => GrenadesRules.BlastOn(new Field(b => { if (h > 0) b.Clip(-3, 0, -1.6, 3, h, -1.4, SolidCollider.World); }).Phys, At(0, 0.2f, 0), new Body(At(0, 0, -3), 1.76f));
            Assert.That(Hurt(0), Is.GreaterThan(100));
            Assert.That(Hurt(3), Is.EqualTo(0));
            Assert.That(Hurt(0.7f), Is.GreaterThan(0).And.LessThan(Hurt(0)));
        }
        [Test] public void EncostadaNoPisoAindaFereQuemEstaAoLado()
        {
            var r = new Field();
            r.Toss(GrenadeId.Frag, At(0, 0.5f, 0), Vec3.Zero); r.Run(1.7f);
            Assert.That(GrenadesRules.BlastOn(r.Phys, r.Bursts[0].P, new Body(At(2.5f, 0, 0), 1.76f)), Is.GreaterThan(120));
        }
        [Test] public void QuemVeAExplosivaPertoPercebeOPerigo()
        {
            var r = new Field(b => b.Clip(1, 0, -4, 1.2, 4, 4, SolidCollider.World));
            r.Toss(GrenadeId.Frag, At(0, 0.3f, 0), Vec3.Zero); r.Run(0.2f);
            Assert.That(r.Sys.Threat(At(-3, 1.6f, 0)), Is.Null);
            r.Run(0.3f);
            Assert.That(r.Sys.Threat(At(-3, 1.6f, 0)), Is.Not.Null);
            Assert.That(r.Sys.Threat(At(-3, 1.6f, 0), g => false), Is.Null);
            Assert.That(r.Sys.Threat(At(3, 1.6f, 0)), Is.Null);
            Assert.That(r.Sys.Threat(At(-12, 1.6f, 0)), Is.Null);
        }

        // ------------------------------------------------ clarão
        [Test] public void CegaPelaDistanciaEPeloAnguloDoOlhar()
        {
            float Look(float yaw, float d = 4) => GrenadesRules.FlashStrength(d, GrenadesRules.Facing(yaw, 0, At(0, 1.6f, 0), At(0, 1.6f, -d)));
            Assert.That(Look(0), Is.EqualTo(1).Within(0.005f));
            Assert.That(Look(0.7f), Is.GreaterThan(0.8f));
            Assert.That(Look(Mathx.Pi / 2), Is.LessThan(0.3f));
            Assert.That(Look(Mathx.Pi), Is.LessThan(0.15f));
            Assert.That(Look(0, 12), Is.LessThan(Look(0, 6)));
            Assert.That(Look(0, 20), Is.EqualTo(0));
        }
        [Test] public void AtordoaDeDoisAQuatroSegundosOuNada()
        {
            Assert.That(GrenadesRules.StunSeconds(1), Is.EqualTo(4));
            Assert.That(GrenadesRules.StunSeconds(0.2f), Is.GreaterThan(2));
            Assert.That(GrenadesRules.StunSeconds(0.1f), Is.EqualTo(0));
        }
        [Test] public void AVisaoVoltaSemPiscar()
        {
            foreach (float k in new[] { 0.2f, 0.6f, 1 })
            {
                Assert.That(Enumerable.Range(0, 300).Select(i => GrenadesRules.Blindness(i / 60f, k)), Is.Ordered.Descending);
                Assert.That(GrenadesRules.Blindness(GrenadesRules.BlindSeconds(k), k), Is.EqualTo(0));
            }
            Assert.That(GrenadesRules.Blindness(0, 1), Is.EqualTo(1));
        }

        // ------------------------------------------------ fumaça
        private static Field Cloud(Action<LevelBuilder> build = null) { var r = new Field(build); r.Toss(GrenadeId.Smoke, At(0, 0.3f, 0), Vec3.Zero); return r.Run(3); }
        [Test] public void EscondeNosDoisSentidosESoPeloTempoPrevisto()
        {
            var r = Cloud(); Vec3 a = At(-8, 1.6f, 0), b = At(8, 1.6f, 0);
            Assert.That(r.Sys.BlocksSight(a, b) && r.Sys.BlocksSight(b, a), Is.True);
            Assert.That(r.Sys.BlocksSight(At(-8, 1.6f, 5), At(8, 1.6f, 5)), Is.False);
            r.Run(Grenades.Get(GrenadeId.Smoke).Duration);
            Assert.That(r.Sys.Clouds, Is.Empty);
            Assert.That(r.Sys.BlocksSight(a, b), Is.False);
        }
        [Test] public void DentroDelaSoSeEnxergaQuemEstaColado()
        {
            var r = Cloud(); var eye = At(0, 1.6f, 0);
            Assert.That(new[] { -1f, -2.5f, -9 }.Select(z => r.Sys.BlocksSight(eye, At(0, 1.6f, z))), Is.EqualTo(new[] { false, true, true }));
        }
        [Test] public void ParedeSeguraANuvem()
        {
            Vec3 a = At(2.2f, 1.6f, -7), b = At(2.2f, 1.6f, 7);
            Assert.That(Cloud(k => k.Clip(1, 0, -20, 1.2, 6, 20, SolidCollider.World)).Sys.BlocksSight(a, b), Is.False);
            Assert.That(Cloud().Sys.BlocksSight(a, b), Is.True);
        }
        [Test] public void ContornaCaixaEPassaPorPorta()
        {
            var box = Cloud(b => b.Clip(1, 0, -0.6, 2, 1.3, 0.6, SolidCollider.World)).Sys.Clouds[0];
            var door = Cloud(b => b.Clip(1, 0, -20, 1.2, 6, -0.6, SolidCollider.World).Clip(1, 0, 0.6, 1.2, 6, 20, SolidCollider.World)).Sys.Clouds[0];
            Assert.That(box.Sample(2.6f, 0.6f, 0), Is.GreaterThan(0.5f));
            Assert.That(door.Sample(2, 1, 0), Is.GreaterThan(0.5f));
        }

        // ------------------------------------------------ cinto e mão
        [Test] public void RespeitaOLimiteDeCadaTipo()
        {
            var b = new GrenadeBelt(new GrenadeCounts(5, 1, 9));
            Assert.That(b.Count, Is.EqualTo(new GrenadeCounts(1, 1, 2)));
            Assert.That(b.Add(GrenadeId.Flash, 1), Is.EqualTo(0));
            Assert.That(new GrenadeBelt(new GrenadeCounts(0, 0, -3)).Empty, Is.True);
        }
        [Test] public void ATeclaPassaSoPelasQueExistem()
        {
            var b = new GrenadeBelt(new GrenadeCounts(0, 1, 2));
            Assert.That(b.Selected, Is.EqualTo(GrenadeId.Smoke));
            b.Cycle(); Assert.That(b.Selected, Is.EqualTo(GrenadeId.Flash));
            b.Cycle(); Assert.That(b.Selected, Is.EqualTo(GrenadeId.Smoke));
            Assert.That(b.Take(), Is.EqualTo(GrenadeId.Smoke));
            Assert.That(b.Selected, Is.EqualTo(GrenadeId.Flash));
            Assert.That(new[] { b.Take(), b.Take(), b.Take() }, Is.EqualTo(new[] { GrenadeId.Flash, GrenadeId.Flash, GrenadeId.None }));
            Assert.That(b.Used, Is.EqualTo(new GrenadeCounts(0, 1, 2)));
        }
        private static string Play(GrenadeHand h, float seconds, bool lng, bool shrt)
        {
            var o = new List<string>();
            for (int i = 0; i < (int)MathF.Round(seconds / Dt); i++) { var e = h.Update(Dt, lng, shrt); if (e.Pin) o.Add("Pin"); if (e.Release.HasValue) o.Add(e.Release.ToString()); if (e.Done) o.Add("Done"); }
            return string.Join(" ", o);
        }
        [Test] public void SegurarGuardaAGranadaESoltarArremessaUmaVez()
        {
            var h = new GrenadeHand();
            Assert.That(new[] { Play(h, 2, true, false), Play(h, 1, false, false), Play(h, 0.5f, false, true), Play(h, 1, false, false) }, Is.EqualTo(new[] { "Pin", "Long Done", "Pin", "Short Done" }));
        }
        [Test] public void ToqueRapidoEsperaOPinoSair()
        {
            var h = new GrenadeHand();
            Assert.That(new[] { Play(h, Dt, true, false), Play(h, GrenadesRules.PinTime - 0.05f, false, false), Play(h, 1, false, false) }, Is.EqualTo(new[] { "Pin", "", "Long Done" }));
        }
        [Test] public void ArremessoDiretoDispensaOBotaoEGuardarCancela()
        {
            var h = new GrenadeHand();
            h.Hurry();
            Assert.That(Play(h, GrenadesRules.PinTime + GrenadesRules.ThrowTime + 0.1f, false, false), Is.EqualTo("Pin Long Done"));
            Play(h, 0.5f, true, false); h.Cancel();
            Assert.That(Play(h, 1, false, false), Is.EqualTo(""));
        }
        [Test] public void UmCintoCheioCabeNoQueUmaFaseRende()
        {
            var l = Levels.Get(0);
            // Repetir a primeira fase paga metade dos objetivos e da conclusão.
            Assert.That(Grenades.List.Sum(g => g.Cost * g.Max), Is.LessThan((l.Objectives.Sum(o => o.Reward) + l.Reward) / 2f));
            Assert.That(Grenades.List.All(g => g.RequiresLevel == 0 && g.Cost > 0), Is.True);
        }
    }
}
