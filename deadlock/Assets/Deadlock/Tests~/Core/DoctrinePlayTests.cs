using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/doctrine.test.ts: partidas com bots (o resto está em DoctrineTests).
    public class DoctrinePlayTests
    {
        private static Simulation Play(BotSkill skill, int seed, bool friendlyFire = false) =>
            new Simulation(MatchConfigRules.FreeLevel(Levels.Get(1), skill), new Loadout { Primary = WeaponId.Smg }, seed,
                new MatchConfig { Level = 1, PerTeam = 6, Minutes = 3, Skill = skill, FriendlyFire = friendlyFire });
        private static void Run(Simulation sim, double seconds, Action<SimEvent> each = null, Action step = null)
        {
            var input = new PlayerInput();
            for (int i = 0; i < seconds * 60 && sim.Status == SimStatus.Running; i++)
            {
                sim.Step(input);
                foreach (var e in sim.Drain()) each?.Invoke(e);
                step?.Invoke();
            }
        }

        [TestCase(BotSkill.Hard)]
        [TestCase(BotSkill.Extreme)]
        public void LancamGranadasAtacamEmAlasEDaoAVolta(BotSkill skill)
        {
            int thrown = 0, wings = 0, flank = 0, noFrom = 0;
            var sim = Play(skill, 9); var match = (TeamMatch)sim.Match;
            Run(sim, 120, e => { if (e is GrenadeThrow g) { thrown++; if (!g.From.HasValue) noFrom++; } }, () =>
            {
                for (int team = 0; team < 2; team++) if (match.Wings(team) == 2) { wings++; break; }
                if (sim.Enemies.Any(e => e.Alive && e.Flanking)) flank++;
            });
            Assert.That(noFrom, Is.EqualTo(0));
            Assert.That(thrown, Is.GreaterThan(0));
            // No Difícil cada um luta por conta própria: ninguém combina ala nem volta.
            if (skill == BotSkill.Extreme) Assert.That(Math.Min(wings, flank), Is.GreaterThan(0), $"wings={wings} flank={flank}");
            else Assert.That(wings + flank, Is.EqualTo(0), $"wings={wings} flank={flank}");
            var plain = Play(BotSkill.Normal, 9);
            int plainThrown = 0;
            Run(plain, 60, e => { if (e is GrenadeThrow) plainThrown++; });
            Assert.That(plainThrown, Is.EqualTo(0));
        }

        [Test]
        public void ComFogoAmigoQuaseNuncaDerrubamDoProprioTime()
        {
            var sim = Play(BotSkill.Extreme, 5, true); var members = ((TeamMatch)sim.Match).Board.Members;
            int kills = 0, own = 0;
            Run(sim, 180, e => { if (e is Kill k) { kills++; if (k.By.HasValue && members[k.By.Value].Team == members[k.Victim].Team) own++; } });
            Assert.That(kills, Is.GreaterThan(12));
            Assert.That(own / (double)kills, Is.LessThan(0.12), $"own={own} kills={kills}");
        }

        /// <summary>Uma rodada só de bots: quem espera parado no posto e quantos deles agachados, antes e depois de plantar.</summary>
        private static (int waiting, int low, int after) Siege(BotSkill skill)
        {
            var sim = new Simulation(BombConfigRules.BombLevel(Levels.Get(0), skill), new Loadout(), 3,
                new BombConfig { Level = 0, Skill = skill, Side = Side.Attack, FriendlyFire = false, Watch = true });
            int waiting = 0, low = 0, after = 0;
            Run(sim, 420, null, () =>
            {
                var rules = sim.Bomb.Rules;
                if (rules.Phase != Phase.Live && rules.Phase != Phase.Planted) return;
                foreach (var e in sim.Enemies)
                {
                    if (!e.Alive || e.State != AIState.Patrol || e.Speed > 0.1f || (e.Team == rules.Attacker) != (rules.Phase == Phase.Planted)) continue;
                    waiting++;
                    if (e.Crouched) { low++; if (rules.Phase == Phase.Planted) after++; }
                }
            });
            return (waiting, low, after);
        }

        [Test]
        public void NoMuitoDificilSeEscondemNoDificilNinguemEsperaAgachado()
        {
            var extreme = Siege(BotSkill.Extreme); var hard = Siege(BotSkill.Hard);
            Assert.That(extreme.low / (double)extreme.waiting, Is.GreaterThan(0.25), $"{extreme}");
            Assert.That(extreme.after, Is.GreaterThan(0));
            Assert.That(hard.waiting, Is.GreaterThan(0));
            Assert.That(hard.low, Is.EqualTo(0));
        }
    }
}
