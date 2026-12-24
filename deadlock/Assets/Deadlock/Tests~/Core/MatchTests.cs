using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/match.test.ts (placar e o resto da configuração estão em MatchSetupTests)
    public class MatchTests
    {
        private const double Dt = 1.0 / 60;
        private const int PlayerId = Teams.PlayerId;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static void Blast(Simulation sim, Vec3 at, Author? by = null) =>
            typeof(Simulation).GetMethod("Blast", Hidden).Invoke(sim, new object[] { at, by ?? new Author(sim.Me, GrenadeId.Frag), ShockRules.FragBlast });
        private static void Flash(Simulation sim, Vec3 at) => typeof(Simulation).GetMethod("Flash", Hidden).Invoke(sim, new object[] { at, sim.Me });
        private static AIContext Ctx(Simulation sim) => (AIContext)typeof(Simulation).GetField("_ctx", Hidden).GetValue(sim);

        private static LevelDef Field_()
        {
            var b = new LevelBuilder();
            b.Floor(-20, -20, 20, 20, "concrete");
            var l = MatchConfigRules.FreeLevel(Levels.Get(0), BotSkill.Normal).Clone();
            l.Solids = b.Solids; l.Props = new List<PropInstance>(); l.Lights = new List<LevelLight>(); l.Shafts = new List<LightShaft>(); l.Pickups = new List<PickupDef>();
            l.BoundsMin = new Vec3(-20, -2, -20); l.BoundsMax = new Vec3(20, 6, 20); l.StartP = Vec3.Zero; l.StartYaw = 0;
            return l;
        }

        private static Loadout Kit() => new Loadout { Primary = WeaponId.Carbine, Grenades = new GrenadeCounts { Frag = 1, Flash = 1 } };

        /// <summary>Campo aberto com um aliado e dois adversários, todos parados até o teste mandar.</summary>
        private sealed class Field
        {
            public readonly Simulation Sim;
            public readonly PlayerInput Input = new PlayerInput();
            public readonly List<SimEvent> Events = new List<SimEvent>();
            public readonly Enemy Ally;
            public readonly Enemy[] Foes;
            public Field(int perTeam = 2, int minutes = 5, SquadId squad = SquadId.Police, bool friendlyFire = false)
            {
                Sim = new Simulation(Field_(), Kit(), 9, new MatchConfig { PerTeam = perTeam, Minutes = minutes, Squad = squad, FriendlyFire = friendlyFire });
                Ally = Sim.Enemies.First(e => e.Team == 0);
                Foes = Sim.Enemies.Where(e => e.Team == 1).ToArray();
                Sim.Drain();
                foreach (var e in Sim.Enemies) e.Frozen = true;
                Input.Yaw = 0;
            }
            public TeamMatch Match => (TeamMatch)Sim.Match;
            public void Place(Enemy e, float x, float z, float yaw = 0) { e.Pos = new Vec3(x, 0, z); e.Yaw = yaw; e.Safe = false; e.Sync(); }
            public void Stand(float x, float z) => Sim.Player.Pos = new Vec3(x, 0.02f, z);
            public bool Run(double seconds, Func<bool> until = null)
            {
                for (int i = 0; i < (int)Math.Round(seconds / Dt); i++) { Sim.Step(Input); Events.AddRange(Sim.Drain()); if (until != null && until()) return true; }
                return false;
            }
            /// <summary>Tira a proteção de quem acabou de nascer.</summary>
            public Field Open() { Run(TeamMatchRules.Shielded + 0.1); Events.Clear(); return this; }
            public int[] Score => Match.Board.Score.ToArray();
            public void Slay(Enemy e) => Sim.HurtEnemy(e.Id, 9999, false, e.Pos, new Vec3(0, 0, -1));
        }

        [Test]
        public void SaveAntigoSemTimeNemFogoAmigoAbreComoPolicia()
        {
            var c = MatchConfigRules.ParseMatch("{\"level\":2,\"perTeam\":3,\"minutes\":10,\"skill\":\"easy\"}", 5);
            Assert.That((c.Level, c.PerTeam, c.Minutes, c.Skill, c.Squad, c.FriendlyFire), Is.EqualTo((2, 3, 10, BotSkill.Easy, SquadId.Police, false)));
            var d = MatchConfigRules.ParseMatch("{\"squad\":\"gang\",\"friendlyFire\":\"sim\"}", 5);
            Assert.That(MatchConfigRules.WriteMatch(d), Is.EqualTo(MatchConfigRules.WriteMatch(new MatchConfig())));
        }

        [TestCase(SquadId.Police, SquadId.Rust)]
        [TestCase(SquadId.Rust, SquadId.Police)]
        public void EscolhaDeTimeAliadosVestemOMesmo(SquadId mine, SquadId other)
        {
            var f = new Field(8, squad: mine); var board = f.Match.Board; var bodies = new[] { new HashSet<string>(), new HashSet<string>() };
            foreach (var e in f.Sim.Enemies)
            {
                Assert.That(e.Def.Body, Is.EqualTo(SquadsRules.BodyOf(e.Team == 0 ? mine : other, e.Def.Kind)));
                bodies[e.Team].Add(e.Def.Body);
            }
            Assert.That(bodies.Select(b => b.Count), Is.EqualTo(new[] { 3, 3 }));
            List<WeaponId> Armed(int team) => f.Sim.Enemies.Where(e => e.Team == team).Select(e => e.Def.Weapon).ToList();
            var police = Armed(mine == SquadId.Police ? 0 : 1); var rust = Armed(mine == SquadId.Police ? 1 : 0);
            Assert.That((police.Contains(WeaponId.Minigun), police.Contains(WeaponId.Pump), rust.Contains(WeaponId.Minigun), rust.Contains(WeaponId.Pump)), Is.EqualTo((true, false, false, true)));
            Assert.That(board.Sides.Select(s => s.Id), Is.EqualTo(new[] { mine, other }));
            Assert.That((board.Members[0].Human, board.Members[0].Team), Is.EqualTo((true, 0)));
            foreach (var m in board.Members) if (!m.Human) Assert.That(board.Sides[m.Team].Names, Does.Contain(m.Name));
        }

        /// <summary>Um aliado a 4 m na mira e os adversários longe.</summary>
        private static Field Facing(bool on, float d = 4)
        {
            var f = new Field(friendlyFire: on).Open();
            f.Stand(0, 10); f.Place(f.Ally, 0, 10 - d); f.Place(f.Foes[0], 15, -15); f.Place(f.Foes[1], -15, -15);
            return f;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FogoAmigoTiroFacaEGranadaDoJogador(bool on)
        {
            var shot = Facing(on); float full = shot.Ally.Health;
            shot.Input.Fire = true; shot.Run(0.3); shot.Input.Fire = false;
            Assert.That(shot.Ally.Health < full, Is.EqualTo(on));
            Assert.That(shot.Events.OfType<EnemyHit>().Any(e => e.Id == shot.Ally.Id), Is.EqualTo(on));
            Assert.That((shot.Sim.Player.Hits, shot.Ally.Target), Is.EqualTo((0, (ITargetView)null)));

            var blade = Facing(on, 1.2f);
            blade.Input.Slot = SlotPick.Melee; blade.Run(1); blade.Input.Fire = true; blade.Run(0.6);
            Assert.That(blade.Sim.Player.Weapon.Def.Melee, Is.Not.Null);
            Assert.That(blade.Ally.Health < full, Is.EqualTo(on));

            var nade = Facing(on);
            Blast(nade.Sim, new Vec3(1, 0.5f, 6));
            Assert.That(nade.Ally.Health < full, Is.EqualTo(on));
        }

        [Test]
        public void DesligadoAliadoNaoFereOJogadorNemComExplosao()
        {
            foreach (bool on in new[] { false, true })
            {
                var f = Facing(on); var p = f.Sim.Player; float full = p.Health + p.Armor;
                Ctx(f.Sim).Hurt(PlayerId, 20, false, f.Ally.Pos, p.Pos, new Vec3(0, 0, 1), f.Ally);
                Assert.That(p.Health + p.Armor < full, Is.EqualTo(on));
                float mid = p.Health + p.Armor;
                Blast(f.Sim, new Vec3(p.Pos.X + 2.5f, 0.5f, p.Pos.Z), new Author(f.Ally, GrenadeId.Frag));
                Assert.That(p.Health + p.Armor < mid, Is.EqualTo(on));
            }
        }

        [Test]
        public void AbaterAliadoTiraUmPontoENaoViraAbateDoJogador()
        {
            var f = Facing(true);
            f.Slay(f.Ally); f.Run(0.1);
            Assert.That((f.Ally.Alive, f.Score[0], f.Score[1], f.Sim.Kills, f.Match.Board.Members[0].Kills), Is.EqualTo((false, -1, 0, 0, -1)));
            var k = f.Events.OfType<Kill>().First();
            Assert.That((k.By, k.Victim), Is.EqualTo(((int?)0, 1)));
        }

        [Test]
        public void BotNaoAtiraComAliadoNaFrente()
        {
            var f = Facing(true); var a = f.Foes[0]; var b = f.Foes[1];
            f.Stand(0, 4); f.Place(f.Ally, 0, 8, 0); f.Place(a, 0, -8, MathF.PI); f.Place(b, 18, 18);
            a.Health = 1e6f; f.Sim.Player.Health = 1000;
            f.Ally.Frozen = false;
            float full = f.Ally.Health;
            f.Run(8);
            Assert.That((f.Sim.Player.Health, f.Ally.Health), Is.EqualTo((1000f, full)));
            Assert.That(a.Health, Is.LessThan(1e6f), "achou outro ângulo");
        }

        [Test]
        public void CadaBotSoMiraNoOutroTime()
        {
            var f = new Field(4).Open(); var seen = new[] { new HashSet<int>(), new HashSet<int>() };
            foreach (var e in f.Sim.Enemies) e.Frozen = false;
            f.Run(20, () => { foreach (var e in f.Sim.Enemies) if (e.Alive && e.Target != null) seen[e.Team].Add(e.Target.Team); return false; });
            Assert.That(seen[0], Is.EquivalentTo(new[] { 1 }));
            Assert.That(seen[1], Is.EquivalentTo(new[] { 0 }));
        }

        [Test]
        public void AtaquesDoJogadorNaoAtingemAliado()
        {
            var f = new Field().Open(); var a = f.Foes[0]; var b = f.Foes[1];
            f.Stand(0, 10); f.Place(f.Ally, 0, 6); f.Place(a, 0, 0); f.Place(b, 15, -15);
            float full = f.Ally.Health;
            a.Health = 1000;
            f.Input.Fire = true; f.Run(0.5); f.Input.Fire = false;
            Assert.That(f.Ally.Health, Is.EqualTo(full));
            Assert.That(a.Health, Is.LessThan(1000), "a bala segue até o adversário atrás");
            f.Place(a, 1, 6);
            float hurt = a.Health + a.Armor;
            Blast(f.Sim, new Vec3(0.5f, 0.5f, 5));
            Assert.That((f.Ally.Health, a.Health + a.Armor < hurt), Is.EqualTo((full, true)));
            a.Yaw = f.Ally.Yaw = 0;
            f.Place(a, 1, 12);
            Flash(f.Sim, new Vec3(0.5f, 1.5f, 3));
            Assert.That((f.Ally.Stunned, a.Stunned > 0), Is.EqualTo((0f, true)));
        }

        [Test]
        public void OJogadorSeFereComAPropriaGranadaESemPonto()
        {
            var f = new Field().Open(); var p = f.Sim.Player;
            Blast(f.Sim, new Vec3(p.Pos.X + 0.3f, 0.4f, p.Pos.Z));
            Assert.That(p.Alive, Is.False);
            Assert.That(f.Score, Is.EqualTo(new[] { 0, 0 }));
            Assert.That(f.Sim.Status, Is.EqualTo(SimStatus.Running));
        }

        [Test]
        public void ComOJogadorNaLinhaDeTiroOAliadoSaiDeLado()
        {
            var f = new Field().Open(); var a = f.Foes[0]; var b = f.Foes[1];
            f.Stand(0, 4); f.Place(f.Ally, 0, 8, 0); f.Place(a, 0, -4, MathF.PI); f.Place(b, 0, 0, MathF.PI);
            f.Ally.Frozen = false;
            f.Ally.Health = 1e6f; f.Sim.Player.Health = 1000;
            Assert.That(f.Run(12, () => !a.Alive || !b.Alive), Is.True);
            Assert.That(f.Sim.Player.Health, Is.EqualTo(1000));
        }

        [Test]
        public void BotMataBotEOPontoVaiParaOTime()
        {
            var f = new Field().Open(); var a = f.Foes[0]; var b = f.Foes[1];
            f.Stand(-18, 18); f.Place(f.Ally, 0, 5, 0); f.Place(a, 0, -5, MathF.PI); f.Place(b, 18, -18);
            f.Ally.Frozen = a.Frozen = false;
            Assert.That(f.Run(30, () => !f.Ally.Alive || !a.Alive), Is.True);
            var k = f.Events.OfType<Kill>().First();
            int win = a.Alive ? 1 : 0;
            Assert.That(f.Score[win], Is.EqualTo(1));
            var who = f.Match.Board.Members.First(m => m.Id == (k.By ?? -1));
            Assert.That((who.Team, who.Kills, who.Human), Is.EqualTo((win, 1, false)));
            Assert.That(f.Sim.Kills, Is.EqualTo(0));
        }

        private sealed class Stage
        {
            public readonly Simulation Sim;
            public readonly List<string> Seen = new List<string>();
            public Stage(MatchConfig mode)
            {
                var level = Field_();
                level.Pickups = new List<PickupDef> { new PickupDef { Kind = PickupKind.Health, P = new Vec3(5, 0, 5) } };
                Sim = new Simulation(level, new Loadout { Primary = WeaponId.Carbine }, 9, mode);
                foreach (var e in Sim.Enemies) e.Frozen = true;
            }
            public void Run(double seconds)
            {
                for (double t = 0; t < seconds; t += Dt) { Sim.Step(new PlayerInput()); foreach (var e in Sim.Drain()) { if (e is Pickup) Seen.Add("pickup"); else if (e is Restock) Seen.Add("restock"); } }
            }
            public void Take() { Sim.Player.Health = 40; Sim.Player.Pos = new Vec3(5, 0.02f, 5); }
        }

        [Test]
        public void NaPartidaLivreOItemVolta()
        {
            var s = new Stage(new MatchConfig { PerTeam = 2 });
            s.Take(); s.Run(0.1);
            Assert.That(s.Sim.Player.Health, Is.EqualTo(90));
            s.Sim.Player.Health = 40;
            s.Run(SimulationRules.Restock - 1);
            Assert.That(s.Seen, Is.EqualTo(new[] { "pickup" }));
            Assert.That(s.Sim.Player.Health, Is.EqualTo(40));
            s.Run(1.2);
            Assert.That(s.Seen, Is.EqualTo(new[] { "pickup", "restock", "pickup" }));
            Assert.That(s.Sim.Player.Health, Is.EqualTo(90));
        }

        [Test]
        public void NaCampanhaOItemNaoVolta()
        {
            var s = new Stage(null);
            s.Take(); s.Run(SimulationRules.Restock + 2);
            Assert.That(s.Seen, Is.EqualTo(new[] { "pickup" }));
        }

        [Test]
        public void OBotVoltaDepoisDaEsperaComAMesmaIdentidadeEProtegido()
        {
            var f = new Field().Open(); var a = f.Foes[0]; var who = f.Match.MemberOf(a.Id);
            f.Slay(a);
            Assert.That((a.Alive, f.Score[0], who.Deaths), Is.EqualTo((false, 1, 1)));
            f.Run(TeamMatchRules.Respawn - 0.1);
            Assert.That(f.Sim.Enemies.Count, Is.EqualTo(3));
            f.Run(0.2);
            Assert.That(f.Sim.Enemies.Count, Is.EqualTo(3), "volta no mesmo lugar da lista"); var n = f.Sim.Enemies[a.Id]; Assert.That(n, Is.Not.SameAs(a));
            n.Frozen = true;
            Assert.That(f.Match.MemberOf(n.Id), Is.SameAs(who));
            Assert.That((n.Alive, n.Team, n.Def.Weapon), Is.EqualTo((true, 1, a.Def.Weapon)));
            Assert.That(Vec3.Flat(n.Pos, a.Pos), Is.GreaterThan(5));
            f.Slay(n);
            Assert.That(n.Alive, Is.True, "protegido ao nascer");
            f.Run(TeamMatchRules.Shielded + 0.1);
            f.Slay(n);
            Assert.That(n.Alive, Is.False);
        }

        [Test]
        public void OJogadorVoltaInteiroEAPartidaNaoAcaba()
        {
            var f = new Field().Open(); var p = f.Sim.Player;
            f.Input.Fire = true; f.Run(1); f.Input.Fire = false;
            f.Input.Quick = true; f.Run(1.2);
            Assert.That(p.Belt.Total, Is.EqualTo(1));
            var ctx = Ctx(f.Sim);
            ctx.Hurt(PlayerId, 9999, false, f.Foes[0].Pos, p.Pos, new Vec3(0, 0, 1), f.Foes[0]);
            Assert.That((p.Alive, f.Score[1], f.Match.Killer?.Name), Is.EqualTo((false, 1, "Lastro")));
            f.Run(TeamMatchRules.Respawn + 0.05);
            Assert.That((p.Alive, p.Health, p.Belt.Total, p.Weapon.Def.Id, p.Weapon.Ammo, f.Sim.Status), Is.EqualTo((true, p.Loadout.Stats.MaxHealth, 2, WeaponId.Carbine, 30, SimStatus.Running)));
            ctx.Hurt(PlayerId, 50, false, f.Foes[0].Pos, p.Pos, new Vec3(0, 0, 1), f.Foes[0]);
            Assert.That(p.Health, Is.EqualTo(p.Loadout.Stats.MaxHealth), "protegido ao nascer");
            Assert.That(f.Events.OfType<PlayerSpawn>().Any(), Is.True);
        }

        [Test]
        public void AcabaQuandoORelogioZera()
        {
            var f = new Field(minutes: 3);
            Assert.That(f.Run(179.9), Is.False);
            f.Run(0.3);
            Assert.That(f.Sim.Status, Is.EqualTo(SimStatus.Over));
            Assert.That(f.Events.Where(e => e is MatchOver || e is LastMinute).Select(e => e.GetType().Name), Is.EqualTo(new[] { "LastMinute", "MatchOver" }));
        }

        [Test]
        public void PartidaLivreNasceLongeForaDaVistaESemRepetir([Values(0, 1, 2, 3, 4)] int i)
        {
            var level = MatchConfigRules.FreeLevel(Levels.Get(i), BotSkill.Normal);
            var sim = new Simulation(level, new Loadout(), 5, new MatchConfig { Level = i });
            var foes = sim.Enemies.Where(e => e.Team == 1).ToList();
            var eyes = new[] { new Watcher(sim.Player.Pos, sim.Player.EyeY) };
            // No começo os dois lados não se veem.
            foreach (var e in foes) Assert.That(SpawnsRules.Exposed(sim.Phys, e.Pos, eyes), Is.False);
            var rng = new Rng(77 + i);
            var watchers = foes.Select(e => new Watcher(e)).ToList(); var taken = foes.Select(e => e.Pos).ToList();
            Vec3? last = null; int bad = 0;
            var cells = new HashSet<(int, int)>();
            for (int k = 0; k < 40; k++)
            {
                var p = SpawnsRules.PickSpawn(sim.Nav, sim.Phys, rng, watchers, taken, last);
                float near = foes.Min(e => Vec3.Flat(e.Pos, p));
                if (near < SpawnsRules.Far || SpawnsRules.Exposed(sim.Phys, p, watchers) || (last.HasValue && Vec3.Flat(last.Value, p) < 8)) bad++;
                Assert.That(sim.Nav.FindPath(p, sim.Player.Pos).Count, Is.GreaterThan(0));
                cells.Add(((int)MathF.Round(p.X / 6), (int)MathF.Round(p.Z / 6)));
                last = p;
            }
            Assert.That(bad, Is.EqualTo(0));
            Assert.That(cells.Count, Is.GreaterThan(12));
        }
    }
}
