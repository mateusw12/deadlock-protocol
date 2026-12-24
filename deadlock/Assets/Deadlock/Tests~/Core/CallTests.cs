using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    public class CallTests
    {
        private static Simulation Match() => new Simulation(MatchConfigRules.FreeLevel(Levels.Get(0), BotSkill.Normal), new Loadout(), 5, new MatchConfig { PerTeam = 6 });
        private static Called Tap(Simulation sim, PlayerInput input)
        {
            sim.Drain(); input.Call = true; sim.Step(input); return sim.Drain().OfType<Called>().FirstOrDefault();
        }

        [Test]
        public void MarcaDeLugarChamaOsAliadosMaisProximosEVence()
        {
            var sim = Match(); var input = new PlayerInput { Yaw = sim.Player.Yaw, Pitch = -0.12f }; for (int i = 0; i < 30; i++) sim.Step(input);
            var c = Tap(sim, input); Assert.That(c, Is.Not.Null); Assert.That(c.Foe, Is.EqualTo(-1)); Assert.That(c.Crew, Is.InRange(1, 3)); Assert.That(input.Call, Is.False);
            bool came = false; for (int i = 0; i < 60 * 15 && !came; i++) { sim.Step(input); came = sim.Enemies.Any(e => e.Alive && e.Team == 0 && Vec3.Flat(e.Pos, c.P) < 1.6f); }
            Assert.That(came, Is.True);
        }

        [Test]
        public void InimigoNaMiraEMarcadoComPausaEntreMarcas()
        {
            var sim = Match(); var input = new PlayerInput { Yaw = sim.Player.Yaw }; for (int i = 0; i < 10; i++) sim.Step(input);
            var foe = sim.Enemies.First(e => e.Team != 0); var p = sim.Player; var at = p.Eye; foe.Frozen = true; foe.Pos = sim.Nav.Point(sim.Nav.Nearest(new Vec3(p.Pos.X - System.MathF.Sin(p.Yaw) * 5, p.Pos.Y, p.Pos.Z - System.MathF.Cos(p.Yaw) * 5), 3));
            Vec3 d = new Vec3(foe.Pos.X, foe.Pos.Y + foe.BodyHeight * 0.7f, foe.Pos.Z) - at; input.Yaw = System.MathF.Atan2(-d.X, -d.Z); input.Pitch = System.MathF.Atan2(d.Y, Mathx.Hypot(d.X, d.Z));
            var c = Tap(sim, input); Assert.That(c?.Foe, Is.EqualTo(foe.Id)); Assert.That(Tap(sim, input), Is.Null);
        }
    }
}
