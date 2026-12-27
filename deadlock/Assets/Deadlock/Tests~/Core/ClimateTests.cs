using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class ClimateTests
    {
        private static readonly Vec3 Out = new Vec3(-8, 0, 0), Far = new Vec3(-8, 0, 8), In = new Vec3(8, 0, 0), Deep = new Vec3(8, 0, 2);

        /// <summary>Pátio aberto com um telhado sobre x maior que 4.</summary>
        private static LevelDef Yard(string floor = "grate", string particles = "none")
        {
            var l = new LevelDef { Id = "yard", BoundsMin = new Vec3(-20, -1, -20), BoundsMax = new Vec3(20, 8, 20), StartP = Out };
            l.Env.Particles = particles;
            l.Solids.Add(new Solid { P = new Vec3(0, -0.5f, 0), S = new Vec3(40, 1, 40), Mat = floor });
            l.Solids.Add(new Solid { P = new Vec3(12, 4, 0), S = new Vec3(16, 0.4f, 40), Mat = "concrete" });
            return l;
        }
        private static Climate Of(Sky? sky, LevelDef l = null, int seed = 1) { l ??= Yard(); return new Climate(new ManagedPhysics(l), l, sky, seed); }

        [Test]
        public void ChuvaEncobreOSomENeblinaTiraVisao()
        {
            var rain = Of(Sky.HeavyRain); var light = Of(Sky.LightRain); var fog = Of(Sky.Fog);
            Assert.That(rain.Sound(Out, Far), Is.LessThan(light.Sound(Out, Far)));
            Assert.That(light.Sound(Out, Far), Is.LessThan(1));
            Assert.That(fog.Sight(Out, Far), Is.LessThan(rain.Sight(Out, Far)));
            Assert.That(fog.Sound(Out, Far), Is.EqualTo(1));
            Assert.That(Of(Sky.Clear).Sight(Out, Far), Is.EqualTo(1));
        }

        [Test]
        public void DentroDeCasaOTempoQuaseNaoPesa()
        {
            var c = Of(Sky.HeavyRain);
            Assert.That(c.Sheltered(In) && !c.Sheltered(Out));
            Assert.That(c.Sight(In, Deep), Is.EqualTo(1));
            Assert.That(c.Sight(In, Out), Is.LessThan(1));
            Assert.That(c.Sound(In, Deep), Is.GreaterThan(c.Sound(Out, Far)).And.LessThan(1));
            Assert.That(c.Grip(In, SurfaceKind.Metal), Is.EqualTo(1));
            Assert.That(c.Grip(Out, SurfaceKind.Metal), Is.LessThan(1));
            Assert.That(c.Grip(Out, SurfaceKind.Concrete), Is.EqualTo(1));
        }

        private static List<string> Story(int seed)
        {
            var c = Of(null, seed: seed); var o = new List<string> { c.Now.ToString() }; float t = 0;
            for (int i = 0; i < 60 * 1200; i++) { t += 1 / 60f; c.Update(1 / 60f, e => o.Add(e is SkyChange s ? $"{s.To} {t:0}" : $"trovão {t:0}")); }
            return o;
        }

        [Test]
        public void MesmaSementeMesmoTempo()
        {
            Assert.That(Story(5), Is.EqualTo(Story(5)));
            Assert.That(Enumerable.Range(1, 6).Select(s => string.Join(",", Story(s))).Distinct().Count(), Is.EqualTo(6));
            Assert.That(Enumerable.Range(1, 6).SelectMany(Story).Any(s => s.StartsWith("Snow", StringComparison.Ordinal)), Is.False);
        }

        [Test]
        public void TempoFixoNaoMuda()
        {
            var c = Of(Sky.HeavyRain); int bolts = 0;
            for (int i = 0; i < 60 * 600; i++) c.Update(1 / 60f, e => { Assert.That(e, Is.InstanceOf<Thunder>()); bolts++; });
            Assert.That(c.Now, Is.EqualTo(Sky.HeavyRain));
            Assert.That(bolts, Is.InRange(20, 45));
        }

        [Test]
        public void NeveSoNasFasesDela()
        {
            Assert.That(Of(Sky.Snow).Now, Is.EqualTo(Sky.Cloudy));
            Assert.That(Of(Sky.Snow, Yard("snow", "snow")).Now, Is.EqualTo(Sky.Snow));
            Assert.That(Climate.Of(Yard("snow", "snow")), Has.No.Member(Sky.HeavyRain));
        }

        [Test]
        public void TempoSeguradoNaoMudaESoltoVoltaAMudar()
        {
            var c = Of(null, Yard("concrete"), 7); int turns = 0; c.Held = true;
            for (int i = 0; i < 1200; i++) c.Update(1, e => { if (e is SkyChange) turns++; });
            Assert.That(turns, Is.EqualTo(0)); c.Held = false;
            for (int i = 0; i < 1200; i++) c.Update(1, e => { if (e is SkyChange) turns++; });
            Assert.That(turns, Is.GreaterThan(0));
        }

        private static float Run(string floor, Sky sky, int stop, out float slide)
        {
            var sim = new Simulation(Yard(floor), new Loadout(), 1, new MatchConfig { PerTeam = 1, Sky = sky });
            var p = sim.Player; p.Pos = Out; var input = new PlayerInput { Forward = 1 };
            for (int i = 0; i < stop; i++) sim.Step(input);
            float top = Mathx.Hypot(p.Vel.X, p.Vel.Z); var from = p.Pos; input.Forward = 0;
            for (int i = 0; i < 30; i++) sim.Step(input);
            slide = Vec3.Flat(p.Pos, from); return top;
        }

        [Test]
        public void MetalMolhadoEscorregaENeveSegura()
        {
            float dry = Run("grate", Sky.Clear, 60, out float a), wet = Run("grate", Sky.HeavyRain, 60, out float b), snow = Run("snow", Sky.Clear, 60, out _);
            Assert.That(wet, Is.EqualTo(dry).Within(0.05f));
            Assert.That(b, Is.GreaterThan(a * 1.15f));
            Assert.That(snow, Is.InRange(dry * 0.9f, dry * 0.96f));
        }

        [Test]
        public void BotEnxergaMenosNaNeblina()
        {
            int Seen(Sky sky, float dist)
            {
                var sim = new Simulation(Yard("concrete"), new Loadout(), 1); if (sky != Sky.Clear) typeof(Climate).GetProperty("Now").SetValue(sim.Climate, sky);
                sim.Player.Pos = new Vec3(-8, 0, -14); sim.Step(new PlayerInput());
                var e = sim.AddEnemy(new EnemySpawn { Kind = EnemyKind.Scout, P = new Vec3(-8, 0, -14 + dist), Yaw = 0 }); int seen = 0;
                for (int i = 0; i < 240; i++) { sim.Step(new PlayerInput()); seen += sim.Drain().OfType<EnemySpotted>().Count(); }
                return seen;
            }
            Assert.That(Seen(Sky.Clear, 28), Is.GreaterThan(0));
            Assert.That(Seen(Sky.Fog, 28), Is.EqualTo(0));
            Assert.That(Seen(Sky.Fog, 12), Is.GreaterThan(0));
        }
    }
}
