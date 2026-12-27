using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Pegar a arma de quem caiu.</summary>
    public class DropsTests
    {
        private const double Dt = 1.0 / 60;
        /// <summary>Inclinação que põe no centro da mira o chão a 1,2 m.</summary>
        private const float AtFeet = -0.9f;

        private static DroppedGun Lay(Simulation sim, WeaponId id, float x, float z, int ammo = 5, int reserve = 7)
            => sim.Drops.Put(Weapons.Get(id), ammo, reserve, new Vec3(x, sim.Player.Pos.Y - 0.02f, z), 0, 0);

        private static TestArena Looking(Action<Loadout> loadout = null, Action<LevelBuilder> build = null)
        {
            var a = new TestArena(loadout: loadout, build: build);
            a.Input.Pitch = AtFeet;
            a.Run(0.5);
            a.Events.Clear();
            return a;
        }

        private static void Press(TestArena a, double held = Dt) { a.Input.Interact = true; a.Run(held); a.Input.Interact = false; a.Run(Dt); }

        private static void Kill(Simulation sim)
        {
            var hurt = typeof(Simulation).GetMethod("HurtPlayer", BindingFlags.Instance | BindingFlags.NonPublic);
            var by = sim.Enemies.First(e => e.Alive && e.Team != Teams.Player);
            sim.Me.Safe = false;
            hurt.Invoke(sim, new object[] { sim.Humans[0], 9999f, by.Pos, null, new Vec3(0, 0, 1), new Author(by, by.Def.Weapon), 0f, null, false, false });
        }

        [Test]
        public void OBotQueCaiDeixaAArmaNoChao()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10) });
            var e = a.Sim.Enemies[0]; var gun = Weapons.Get(e.Gun);
            a.Sim.HurtEnemy(0, 9999, false, e.Pos, Vec3.Zero);
            var g = a.Sim.Drops.Items.Single();
            Assert.That(g.Def.Id, Is.EqualTo(gun.Id));
            Assert.That((g.Ammo, g.Reserve), Is.EqualTo((gun.Capacity, gun.Reserve)));
            TestArena.Near(g.P.Y, 0);
            Assert.That(Vec3.Flat(g.P, e.Pos), Is.InRange(0.5f, 0.8f));
        }

        [Test]
        public void OBotQueAtirouDeixaMenosMunicao()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10, MathF.PI) }, k => { var s = StatsRules.ComputeStats(); s.MaxHealth = 5000; k.Stats = s; });
            var e = a.Sim.Enemies[0]; var gun = Weapons.Get(e.Gun);
            e.OnDamaged(a.Sim.Me);
            Assert.That(a.Run(10, () => a.Of<EnemyShot>().Count >= 3), Is.True);
            a.Sim.HurtEnemy(0, 9999, false, e.Pos, Vec3.Zero);
            var g = a.Sim.Drops.Items.Single();
            Assert.That(g.Ammo + g.Reserve, Is.EqualTo(gun.Capacity + gun.Reserve - a.Of<EnemyShot>().Count));
        }

        [Test]
        public void APessoaQueCaiComAFacaDeixaAPrincipalComAMunicaoEOsAcessorios()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10) }, k => { k.Primary = WeaponId.Carbine; k.Kits = new System.Collections.Generic.Dictionary<WeaponId, AttachmentId[]> { { WeaponId.Carbine, new[] { AttachmentId.Silencer } } }; });
            a.Sim.Player.Slots[0].Ammo = 11; a.Sim.Player.Slots[0].Reserve = 13;
            a.Draw();
            Kill(a.Sim);
            var g = a.Sim.Drops.Items.Single();
            Assert.That((g.Def.Id, g.Ammo, g.Reserve), Is.EqualTo((WeaponId.Carbine, 11, 13)));
            Assert.That(g.Def.Kit, Is.EqualTo(new[] { AttachmentId.Silencer }));
        }

        [Test]
        public void EspacoVazioSoPegaESacaAArma()
        {
            var a = Looking();
            Lay(a.Sim, WeaponId.Carbine, 0, -1.2f);
            a.Run(Dt);
            Assert.That(a.Sim.Humans[0].NearGun, Is.Not.Null);
            Assert.That(a.Sim.Humans[0].NearSwap, Is.False);
            Press(a);
            var p = a.Sim.Player;
            Assert.That(p.Weapon.Def.Id, Is.EqualTo(WeaponId.Carbine));
            Assert.That((p.Weapon.Ammo, p.Weapon.Reserve), Is.EqualTo((5, 7)));
            Assert.That(a.Sim.Drops.Items, Is.Empty);
            Assert.That(a.Of<GunTaken>().Count, Is.EqualTo(1));
        }

        [Test]
        public void TrocaPelaDoMesmoEspacoEAAntigaFicaNoLugar()
        {
            var a = Looking(k => k.Primary = WeaponId.Smg);
            a.Sim.Player.Slots[0].Ammo = 3;
            var g = Lay(a.Sim, WeaponId.Carbine, 0, -1.2f);
            a.Run(Dt);
            Assert.That(a.Sim.Humans[0].NearSwap, Is.True);
            Press(a);
            var old = a.Sim.Drops.Items.Single();
            Assert.That((old.Def.Id, old.Ammo), Is.EqualTo((WeaponId.Smg, 3)));
            Assert.That(old.P, Is.EqualTo(g.P));
            Assert.That(a.Sim.Player.Slots[0].Def.Id, Is.EqualTo(WeaponId.Carbine));
            Assert.That(a.Sim.Player.Slots[1].Def.Id, Is.EqualTo(WeaponId.Pistol));
        }

        [Test]
        public void AMesmaArmaSomaAMunicaoAteOLimiteESome()
        {
            var a = Looking(k => k.Primary = WeaponId.Carbine);
            var w = a.Sim.Player.Slots[0];
            w.Reserve = w.MaxReserve - 4;
            Lay(a.Sim, WeaponId.Carbine, 0, -1.2f, 30, 30);
            Press(a);
            Assert.That(a.Sim.Player.Slots[0], Is.SameAs(w));
            Assert.That(w.Reserve, Is.EqualTo(w.MaxReserve));
            Assert.That(a.Sim.Drops.Items, Is.Empty);

            // Sem nada a ganhar, fica no chão e não há aviso.
            Lay(a.Sim, WeaponId.Carbine, 0, -1.2f);
            Press(a);
            Assert.That(a.Sim.Drops.Items.Count, Is.EqualTo(1));
            Assert.That(a.Sim.Humans[0].NearGun, Is.Null);
        }

        [Test]
        public void OEscudoRecusaAPrincipalMasTrocaDePistola()
        {
            var a = Looking(k => k.Shield = true);
            Lay(a.Sim, WeaponId.Carbine, 0, -1.2f);
            Press(a);
            Assert.That(a.Sim.Player.Slots[0], Is.Null);
            Assert.That(a.Sim.Humans[0].NearGun, Is.Null);
            a.Sim.Drops.Clear();
            Lay(a.Sim, WeaponId.Revolver, 0, -1.2f);
            Press(a);
            Assert.That(a.Sim.Player.Weapon.Def.Id, Is.EqualTo(WeaponId.Revolver));
        }

        [TestCase(0, 1.2f)]
        [TestCase(0, -2.4f)]
        [TestCase(1.5f, 0)]
        public void ForaDoAlcanceOuDaMiraNaoPega(float x, float z)
        {
            var a = Looking();
            Lay(a.Sim, WeaponId.Carbine, x, z);
            Press(a);
            Assert.That(a.Sim.Player.Slots[0], Is.Null);
            Assert.That(a.Sim.Drops.Items.Count, Is.EqualTo(1));
        }

        [Test]
        public void SegurarATeclaNaoTrocaEmSequencia()
        {
            var a = Looking(k => k.Primary = WeaponId.Smg);
            Lay(a.Sim, WeaponId.Carbine, 0, -1.2f);
            Press(a, 1.5);
            Assert.That(a.Of<GunTaken>().Count, Is.EqualTo(1));
            Press(a);
            Assert.That(a.Sim.Player.Slots[0].Def.Id, Is.EqualTo(WeaponId.Smg));
        }

        private static readonly Action<LevelBuilder> Door = b => b.Wall(-20, -3, 20, -3, 0, 3, "concrete", new SolidOpts { Gaps = new[] { new Gap { A = 19, B = 21, Y1 = 2.4 } } });

        private static TestArena AtDoor(float pitch)
        {
            var a = new TestArena(build: Door);
            a.Sim.Player.Pos = new Vec3(0, a.Sim.Player.Pos.Y, -1.2f);
            a.Input.Pitch = pitch;
            a.Run(0.5);
            Lay(a.Sim, WeaponId.Carbine, 0, -2.7f);
            a.Run(Dt);
            a.Events.Clear();
            return a;
        }

        [Test]
        public void OlhandoParaAPortaATeclaAbreAPorta()
        {
            var a = AtDoor(-0.4f);
            Assert.That(a.Sim.NearHint, Is.EqualTo(UseHint.OpenDoor));
            Assert.That(a.Sim.Humans[0].NearGun, Is.Null);
            Press(a);
            Assert.That(a.Of<DoorMove>().Count, Is.EqualTo(1));
            Assert.That(a.Sim.Drops.Items.Count, Is.EqualTo(1));
        }

        [Test]
        public void OlhandoParaAArmaATeclaPegaENaoMexeNaPorta()
        {
            var a = AtDoor(-0.81f);
            Assert.That(a.Sim.Humans[0].NearGun, Is.Not.Null);
            Assert.That(a.Sim.NearHint, Is.EqualTo(UseHint.None));
            Press(a, 1);
            Assert.That(a.Of<GunTaken>().Count, Is.EqualTo(1));
            Assert.That(a.Of<DoorMove>(), Is.Empty);
        }

        [Test]
        public void NoChaoCabemVinteEQuatroENosModosComRenascimentoElasSomem()
        {
            var a = new TestArena();
            var first = Lay(a.Sim, WeaponId.Carbine, 0, -5);
            for (int i = 0; i < 29; i++) Lay(a.Sim, WeaponId.Smg, i % 6, -6 - i / 6);
            Assert.That(a.Sim.Drops.Items.Count, Is.EqualTo(Drops.Max));
            Assert.That(a.Sim.Drops.Has(first), Is.False);
            a.Run(Drops.Life - 1);
            Assert.That(a.Sim.Drops.Items.Count, Is.EqualTo(Drops.Max));
            a.Run(2);
            Assert.That(a.Sim.Drops.Items, Is.Empty);
        }

        [Test]
        public void CaiAteOPisoEForaDoMapaSome()
        {
            var a = new TestArena();
            var up = a.Sim.Drops.Fall(Weapons.Get(WeaponId.Smg), 1, 1, new Vec3(3, 4, -3), 0);
            TestArena.Near(up.P.Y, 0);
            Assert.That(a.Sim.Drops.Fall(Weapons.Get(WeaponId.Smg), 1, 1, new Vec3(30, 0, 0), 0), Is.Null);
        }

        [Test]
        public void BotComArmaFracaPegaAMelhorEDeixaADele()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10) });
            var e = a.Sim.Enemies[0]; var had = e.Gun;
            Lay(a.Sim, WeaponId.Antimat, 3, -10);
            Assert.That(a.Run(8, () => e.Gun == WeaponId.Antimat), Is.True);
            Assert.That(e.Def.Damage, Is.EqualTo(RosterRules.Gunner(WeaponId.Antimat, SquadId.Police).Damage));
            Assert.That(a.Sim.Drops.Items.Single().Def.Id, Is.EqualTo(had));
        }

        [Test]
        public void BotEmCombateNaoVaiAtrasDeArma()
        {
            var a = new TestArena(new[] { TestArena.Foe(0, -10, MathF.PI) }, k => { var s = StatsRules.ComputeStats(); s.MaxHealth = 5000; k.Stats = s; });
            var e = a.Sim.Enemies[0];
            e.OnDamaged(a.Sim.Me);
            Lay(a.Sim, WeaponId.Antimat, 4, -10);
            a.Run(6);
            Assert.That(e.Gun, Is.Not.EqualTo(WeaponId.Antimat));
            Assert.That(a.Sim.Drops.Items.Count, Is.EqualTo(1));
        }

        [Test]
        public void EmEquipesQuemRenasceVoltaComOQueEraDele()
        {
            var sim = new Simulation(Levels.Get(0), new Loadout { Primary = WeaponId.Smg }, 7, new MatchConfig());
            var input = new PlayerInput { Pitch = AtFeet };
            void Run(double s) { for (int i = 0; i < (int)Math.Ceiling(s * 60); i++) { foreach (var e in sim.Enemies) if (e.Alive) e.Stunned = 1; sim.Step(input); sim.Drain(); } }
            Run(0.5);
            var p = sim.Player; var own = p.Slots[0];
            sim.Drops.Clear();
            sim.Drops.Put(Weapons.Get(WeaponId.Carbine), 5, 7, new Vec3(p.Pos.X - MathF.Sin(input.Yaw) * 1.2f, p.Pos.Y, p.Pos.Z - MathF.Cos(input.Yaw) * 1.2f), 0, 0);
            input.Interact = true; Run(Dt); input.Interact = false;
            Assert.That(p.Slots[0].Def.Id, Is.EqualTo(WeaponId.Carbine));
            Kill(sim);
            Run(TeamMatchRules.Respawn + 0.5);
            Assert.That(p.Alive, Is.True);
            Assert.That(p.Slots[0], Is.SameAs(own));
        }

        private sealed class Rounds
        {
            public readonly Simulation Sim;
            public readonly PlayerInput Input = new PlayerInput();
            public Rounds()
            {
                Sim = new Simulation(BombConfigRules.BombLevel(Levels.Get(0), BotSkill.Normal), new Loadout(), 6,
                    new BombConfig { Level = 0, Skill = BotSkill.Normal, Side = Side.Attack, FriendlyFire = false, Watch = false });
                Run(20, () => Sim.Bomb.Rules.Phase == Phase.Live);
                // Nascer zera a inclinação da mira.
                Input.Pitch = AtFeet; Run(Dt);
            }
            public bool Run(double seconds, Func<bool> until = null)
            {
                for (int i = 0; i < (int)Math.Ceiling(seconds * 60); i++)
                {
                    foreach (var e in Sim.Enemies) if (e.Alive) e.Stunned = 1;
                    Sim.Step(Input); Sim.Drain();
                    if (until != null && until()) return true;
                }
                return false;
            }
            public DroppedGun Ahead(WeaponId id)
            {
                var p = Sim.Player;
                return Sim.Drops.Put(Weapons.Get(id), 5, 7, new Vec3(p.Pos.X - MathF.Sin(Input.Yaw) * 1.2f, p.Pos.Y, p.Pos.Z - MathF.Cos(Input.Yaw) * 1.2f), 0, 0);
            }
            public void Press() { Input.Interact = true; Run(Dt); Input.Interact = false; Run(Dt); }
            public void NextRound()
            {
                foreach (var e in Sim.Enemies.Where(x => x.Alive && x.Team != Teams.Player).ToList()) Sim.HurtEnemy(e.Id, 9999, false, e.Pos, Vec3.Zero);
                Assert.That(Run(30, () => Sim.Bomb.Rules.Round == 2), Is.True);
            }
        }

        [Test]
        public void NaRodadaNovaOChaoFicaLimpoEQuemSobreviveuLevaAArma()
        {
            var r = new Rounds();
            r.Ahead(WeaponId.Carbine);
            r.Press();
            Assert.That(r.Sim.Player.Slots[0]?.Def.Id, Is.EqualTo(WeaponId.Carbine));
            r.Ahead(WeaponId.Smg);
            r.NextRound();
            Assert.That(r.Sim.Drops.Items, Is.Empty);
            Assert.That(r.Sim.Player.Slots[0]?.Def.Id, Is.EqualTo(WeaponId.Carbine));
        }

        [Test]
        public void NaRodadaNovaQuemCaiuNaoLevaAArma()
        {
            var r = new Rounds();
            r.Ahead(WeaponId.Carbine);
            r.Press();
            Assert.That(r.Sim.Player.Slots[0]?.Def.Id, Is.EqualTo(WeaponId.Carbine));
            Kill(r.Sim);
            r.NextRound();
            Assert.That(r.Sim.Player.Slots[0], Is.Null);
        }

        [Test]
        public void PlantarVenceAArmaNoChao()
        {
            var r = new Rounds();
            var sim = r.Sim; var mid = ArenaRules.Middle(sim.Nav, sim.Bomb.Arena.Sites[Site.A]);
            typeof(BombMatch).GetProperty("Bomb").SetValue(sim.Bomb.Rules, Core.Bomb.Carried(BombPlayRules.Human));
            sim.Player.Pos = new Vec3(mid.X, mid.Y + 0.02f, mid.Z);
            r.Run(0.3);
            sim.Drops.Clear();
            r.Ahead(WeaponId.Carbine);
            r.Run(Dt);
            Assert.That(sim.Bomb.Chance, Is.EqualTo(ActKind.Plant));
            Assert.That(sim.Humans[0].NearGun, Is.Null);
            r.Press();
            Assert.That(sim.Player.Slots[0], Is.Null);
            Assert.That(sim.Drops.Items.Count, Is.EqualTo(1));
        }
    }
}
