using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/bombPlayer.test.ts
    public class BombPlayerTests
    {
        private const double Dt = 1.0 / 60;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        /// <summary>Partida com o jogador no lugar 0 e os bots só quando o teste deixa.</summary>
        private sealed class Play
        {
            public readonly Simulation Sim;
            public readonly PlayerInput Input = new PlayerInput();
            public readonly List<SimEvent> Events = new List<SimEvent>();

            public Play(Side side, int seed = 6)
            {
                var stats = StatsRules.ComputeStats(); stats.StartArmor = 0;
                Sim = new Simulation(BombConfigRules.BombLevel(Levels.Get(0), BotSkill.Normal), new Loadout { Stats = stats }, seed,
                    new BombConfig { Level = 0, Skill = BotSkill.Normal, Side = side, FriendlyFire = false, Watch = false });
            }
            public BombPlay Bomb => Sim.Bomb;
            public BombMatch Rules => Sim.Bomb.Rules;
            public Player Me => Sim.Player;
            public List<Enemy> Bots(bool mates) => Sim.Enemies.Where(e => e.Alive && (e.Team == 0) == mates).ToList();
            public bool Run(double seconds, Func<bool> until = null)
            {
                for (int i = 0; i < (int)Math.Round(seconds * 60); i++)
                {
                    foreach (var e in Sim.Enemies) if (e.Alive) e.Stunned = 1;
                    Sim.Step(Input);
                    Events.AddRange(Sim.Drain());
                    if (until != null && until()) return true;
                }
                return false;
            }
            public Play Live() { Run(20, () => Rules.Phase == Phase.Live); return this; }
            /// <summary>Põe a bomba onde o teste precisa.</summary>
            public void Give(Bomb b) => typeof(BombMatch).GetProperty("Bomb").SetValue(Rules, b);
            public void Stand(Vec3 at) { Me.Pos = new Vec3(at.X, at.Y + 0.02f, at.Z); Run(0.2); }
            public void Drop(IEnumerable<Enemy> list, Enemy by = null)
            {
                foreach (var e in list.ToList())
                {
                    if (by != null) Sim.HurtEnemy(e.Id, 9999, false, e.Pos, Vec3.Zero, false, new Author(by, by.Def.Weapon));
                    else Sim.HurtEnemy(e.Id, 9999, false, e.Pos, Vec3.Zero);
                }
            }
            public void Die()
            {
                var by = Bots(false)[0];
                Sim.Me.Safe = false;
                var hurt = typeof(Simulation).GetMethod("HurtPlayer", Hidden);
                hurt.Invoke(Sim, new object[] { Sim.Humans[0], 9999f, by.Pos, null, new Vec3(0, 0, 1), new Author(by, by.Def.Weapon), 0f, null, false, false });
            }
            /// <summary>Bomba plantada pela regra, no meio do ponto.</summary>
            public void Planted(Site site)
            {
                var at = Mid(site); int by = Rules.Members.First(m => Rules.SideOf(m.Team) == Side.Attack).Id;
                Give(Core.Bomb.Carried(by));
                Rules.Plant(by, site, at);
                Rules.Update(BombRules.PlantTime);
                Run(Dt);
                Assert.That(Rules.Phase, Is.EqualTo(Phase.Planted));
            }
            public Vec3 Mid(Site s) => ArenaRules.Middle(Sim.Nav, Bomb.Arena.Sites[s]);
            public Refusal Refused(string id) => Bomb.Offers.First(o => o.Id == id).Refused;
        }

        private static (WeaponId, WeaponId, GearId, int, int, int) Kit(params string[] items)
        {
            var o = ArsenalRules.Outfit(items);
            return (o.Primary, o.Sidearm, o.Vest, o.Grenades.Frag, o.Grenades.Smoke, o.Grenades.Flash);
        }

        [Test]
        public void DeCadaTipoValeOUltimoCompradoEOColeteMelhorCobre()
        {
            Assert.That(Kit(), Is.EqualTo((WeaponId.None, WeaponId.Pistol, GearId.None, 0, 0, 0)));
            Assert.That(Kit("smg", "revolver", "vest", "flash", "carbine", "flash", BombRules.Kit, "military"), Is.EqualTo((WeaponId.Carbine, WeaponId.Revolver, GearId.Military, 0, 0, 2)));
        }

        [Test]
        public void RecusaOQueJaTemOQueNaoCabeEKitParaOAtaque()
        {
            Refusal U(string id, Side side, params string[] items) => ArsenalRules.Unfit(id, items, side);
            var kit = BombRules.Kit;
            Assert.That(new[] { U(kit, Side.Attack), U(kit, Side.Defense), U(kit, Side.Defense, kit) }, Is.EqualTo(new[] { Refusal.Side, Refusal.None, Refusal.Owned }));
            Assert.That(new[] { U("vest", Side.Attack, "military"), U("military", Side.Attack, "vest"), U("pistol", Side.Attack) }, Is.EqualTo(new[] { Refusal.Owned, Refusal.None, Refusal.Owned }));
            Assert.That(new[] { U("flash", Side.Attack, "flash"), U("flash", Side.Attack, "flash", "flash") }, Is.EqualTo(new[] { Refusal.None, Refusal.Owned }));
            // Trocar de arma e voltar atrás é outra compra.
            Assert.That(new[] { U("smg", Side.Attack, "smg", "carbine"), U("carbine", Side.Attack, "smg", "carbine") }, Is.EqualTo(new[] { Refusal.None, Refusal.Owned }));
        }

        [Test]
        public void AVitrineNaoTemItemRepetidoNemDeGraca()
        {
            var ids = ArsenalRules.Catalog.Select(c => c.Id).ToList();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count));
            Assert.That(ArsenalRules.Catalog.All(c => c.Price > 0), Is.True);
            foreach (var id in new[] { "carbine", "minigun", "revolver", "vest", "military", "frag", BombRules.Kit }) Assert.That(ids, Does.Contain(id));
            foreach (var id in new[] { "pistol", "knife", "karambit", "shield" }) Assert.That(ids, Does.Not.Contain(id));
        }

        [Test]
        public void NaCompraOJogadorOlhaMasNaoAndaNemAtira()
        {
            var p = new Play(Side.Attack);
            p.Run(0.2);
            var from = p.Me.Pos;
            var i = p.Input; i.Forward = 1; i.Right = 1; i.Sprint = true; i.Jump = true; i.Fire = true; i.Quick = true; i.Yaw = 1.2f;
            p.Run(2);
            Assert.That((p.Me.Pos - from).Length, Is.LessThan(0.05f));
            Assert.That((p.Me.Shots, p.Me.Yaw, p.Input.Quick), Is.EqualTo((0, 1.2f, false)));
            p.Live();
            p.Run(1);
            Assert.That(Vec3.Flat(p.Me.Pos, from), Is.GreaterThan(1));
            Assert.That(p.Me.Shots, Is.GreaterThan(0));
        }

        [Test]
        public void CompraVesteNaHoraDescontaEAvisaPorQueRecusou()
        {
            var p = new Play(Side.Defense);
            p.Run(0.1);
            Assert.That((p.Me.Armor, p.Me.Weapon.Def.Id), Is.EqualTo((0f, WeaponId.Pistol)));
            Assert.That((p.Refused("carbine"), p.Refused(BombRules.Kit), p.Refused("vest")), Is.EqualTo((Refusal.Money, Refusal.None, Refusal.None)));
            Assert.That(p.Bomb.Purchase("carbine"), Is.False);
            Assert.That(p.Bomb.Purchase(BombRules.Kit), Is.True);
            Assert.That((p.Rules.Money(0), p.Refused(BombRules.Kit), p.Refused("vest")), Is.EqualTo((BombRules.StartMoney - BombRules.KitPrice, Refusal.Owned, Refusal.Money)));
            ((Wallet)typeof(BombMatch).GetField("_wallet", Hidden).GetValue(p.Rules)).Earn(0, 8000);
            foreach (var id in new[] { "smg", "vest", "frag", "carbine", "military", "revolver" }) Assert.That(p.Bomb.Purchase(id), Is.True, id);
            Assert.That(p.Me.Slots.Select(s => s?.Def.Id), Is.EqualTo(new WeaponId?[] { WeaponId.Carbine, WeaponId.Revolver, WeaponId.Knife }));
            Assert.That((p.Me.Weapon.Def.Id, p.Me.Armor, p.Me.Belt.Count.Frag), Is.EqualTo((WeaponId.Revolver, (float)Gears.Get(GearId.Military).Armor, 1)));
            int spent = Weapons.Get(WeaponId.Smg).Cost + Gears.Get(GearId.Vest).Cost + Grenades.Get(GrenadeId.Frag).Cost + Weapons.Get(WeaponId.Carbine).Cost + Gears.Get(GearId.Military).Cost + Weapons.Get(WeaponId.Revolver).Cost;
            Assert.That(p.Rules.Money(0), Is.EqualTo(BombRules.StartMoney - BombRules.KitPrice + 8000 - spent));
            // Granada não mexe na arma da mão nem recarrega as outras.
            p.Me.Weapon.Ammo = 1;
            Assert.That(p.Bomb.Purchase("flash"), Is.True);
            Assert.That((p.Me.Weapon.Def.Id, p.Me.Weapon.Ammo), Is.EqualTo((WeaponId.Revolver, 1)));
            p.Live();
            Assert.That((p.Refused("smoke"), p.Bomb.Purchase("smoke")), Is.EqualTo((Refusal.Closed, false)));
        }

        [Test]
        public void SegurarTresSegundosDentroDoPontoPlanta()
        {
            var p = new Play(Side.Attack).Live();
            p.Give(Core.Bomb.Carried(0));
            p.Input.Interact = true;
            p.Run(1);
            Assert.That((p.Bomb.Chance, p.Rules.Action.HasValue), Is.EqualTo((ActKind.None, false)));
            p.Input.Interact = false;
            p.Stand(p.Mid(Site.A));
            Assert.That(p.Bomb.Chance, Is.EqualTo(ActKind.Plant));
            var from = p.Me.Pos;
            p.Input.Interact = true; p.Input.Forward = 1; p.Input.Fire = true;
            p.Run(BombRules.PlantTime - 0.5);
            Assert.That((p.Rules.Action.Value.Kind, p.Rules.Action.Value.By), Is.EqualTo((ActKind.Plant, 0)));
            Assert.That(p.Me.Shots, Is.EqualTo(0));
            Assert.That(Vec3.Flat(p.Me.Pos, from), Is.LessThan(0.05f));
            p.Input.Interact = false; p.Input.Forward = 0; p.Input.Fire = false;
            p.Run(0.1);
            Assert.That(p.Rules.Action.HasValue, Is.False);
            int cash = p.Rules.Money(0);
            p.Input.Interact = true;
            p.Run(BombRules.PlantTime - 0.5);
            Assert.That(p.Rules.Phase, Is.EqualTo(Phase.Live));
            p.Run(0.7);
            Assert.That((p.Rules.Phase, p.Rules.Bomb.Site), Is.EqualTo((Phase.Planted, Site.A)));
            Assert.That(p.Rules.Money(0), Is.GreaterThan(cash));
        }

        [Test]
        public void EmpurradoPorExplosaoOPlantioRecomeca()
        {
            var p = new Play(Side.Attack).Live();
            p.Give(Core.Bomb.Carried(0));
            p.Stand(p.Mid(Site.B));
            p.Input.Interact = true;
            p.Run(2);
            Assert.That(p.Rules.Action.Value.Progress, Is.GreaterThan(0.6f));
            p.Me.Shove(3, 1, 0);
            p.Run(0.1);
            Assert.That(p.Rules.Action.HasValue, Is.False);
        }

        [Test]
        public void ABombaCaidaERecolhidaSoPeloAtaque()
        {
            foreach (var side in new[] { Side.Attack, Side.Defense })
            {
                var p = new Play(side).Live(); var at = p.Mid(Site.A);
                p.Give(Core.Bomb.Dropped(at));
                p.Stand(at + new Vec3(0.6f, 0, 0));
                if (side == Side.Attack) Assert.That((p.Rules.Bomb.State, p.Rules.Bomb.By), Is.EqualTo((BombState.Carried, 0)));
                else Assert.That((p.Rules.Bomb.State, p.Rules.Bomb.At), Is.EqualTo((BombState.Dropped, at)));
            }
        }

        [TestCase(false, BombRules.DefuseTime)]
        [TestCase(true, BombRules.KitTime)]
        public void Desarmar(bool kit, float seconds)
        {
            var p = new Play(Side.Defense);
            p.Run(0.1);
            if (kit) Assert.That(p.Bomb.Purchase(BombRules.Kit), Is.True);
            p.Live();
            p.Drop(p.Bots(true), p.Bots(false)[0]);
            p.Planted(Site.A);
            p.Drop(p.Bots(false));
            var at = p.Mid(Site.A);
            p.Stand(at + new Vec3(3, 0, 0));
            Assert.That(p.Bomb.Chance, Is.EqualTo(ActKind.None));
            p.Stand(at + new Vec3(1, 0, 0));
            Assert.That(p.Bomb.Chance, Is.EqualTo(ActKind.Defuse));
            p.Input.Interact = true;
            p.Run(seconds - 0.3);
            Assert.That(p.Rules.Phase, Is.EqualTo(Phase.Planted));
            p.Run(0.5);
            Assert.That(p.Rules.Phase, Is.EqualTo(Phase.Ended));
            Assert.That(p.Events.OfType<BombDefused>().Select(e => e.By), Does.Contain(0));
        }

        [Test]
        public void ComOJogadorDesarmandoNenhumBotTomaOLugar()
        {
            var p = new Play(Side.Defense, 8);
            p.Live();
            p.Planted(Site.B);
            var at = p.Mid(Site.B); var foe = p.Bots(false)[0];
            p.Stand(at + new Vec3(1, 0, 0));
            p.Input.Interact = true;
            p.Run(0.5);
            // Só um atacante, sem ver ninguém: o que importa é a ordem que ele recebe.
            p.Drop(p.Bots(false).Skip(1));
            p.Drop(p.Bots(true).Skip(1), foe);
            p.Run(1);
            Assert.That((p.Rules.Action.Value.Kind, p.Rules.Action.Value.By), Is.EqualTo((ActKind.Defuse, 0)));
            var goal = p.Bomb.Goal(foe);
            if (goal.HasValue) Assert.That(Vec3.Flat(goal.Value, at), Is.LessThan(0.1f));
            Assert.That(foe.Orders.Stay, Is.False);
            Assert.That(foe.Orders.Look, Is.EqualTo(at));
        }

        [TestCase(Site.A)]
        [TestCase(Site.B)]
        public void ComABombaNaMaoOsBotsEntramNoPontoJunto(Site site)
        {
            var p = new Play(Side.Attack, 9).Live();
            p.Give(Core.Bomb.Carried(0));
            p.Run(1);
            p.Stand(p.Mid(site));
            p.Run(1);
            foreach (var b in p.Bots(true)) Assert.That(Vec3.Flat(p.Bomb.Goal(b).Value, p.Mid(site)), Is.LessThan(16));
        }

        // tests/bombTally.test.ts
        [Test]
        public void AExplosaoMataQuemEstaNoPontoEPoupaQuemEstaLonge()
        {
            var p = new Play(Side.Attack);
            p.Run(20, () => p.Rules.Phase != Phase.Buy);
            var at = p.Me.Pos; var far = p.Sim.Enemies.Where(e => e.Team == 1).ToList();
            p.Give(Core.Bomb.Planted(Site.B, at));
            typeof(BombMatch).GetMethod("Enter", Hidden).Invoke(p.Rules, new object[] { Phase.Planted, 0.1 });
            p.Events.Clear();
            p.Run(20 * Dt);
            Assert.That((p.Rules.Phase, p.Me.Alive, p.Bomb.Tally.Marks[0].Deaths), Is.EqualTo((Phase.Ended, false, 1)));
            Assert.That(far.All(e => e.Alive), Is.True);
            Assert.That(p.Events.OfType<Kill>().All(k => k.By == null && k.Weapon.Equals(CauseId.BombSite)), Is.True);
        }

        /// <summary>Encerra a rodada com vitória do time do jogador.</summary>
        private static void Next(Play p, Action how) { int r = p.Rules.Round; how(); p.Run(30, () => p.Rules.Round > r); }

        [Test]
        public void QuemSobreviveMantemOQueTemMenosAGranadaGasta()
        {
            var p = new Play(Side.Attack);
            p.Run(0.1);
            Assert.That(new[] { p.Bomb.Purchase("flash"), p.Bomb.Purchase("flash"), p.Bomb.Purchase("smoke") }, Is.EqualTo(new[] { true, true, true }));
            p.Live();
            p.Input.Pitch = -1;
            p.Input.Quick = true;
            p.Run(1.2);
            Assert.That(p.Me.Belt.Total, Is.EqualTo(2));
            Next(p, () => p.Drop(p.Bots(false)));
            Assert.That(p.Rules.Members[0].Items.Count, Is.EqualTo(2));
            Assert.That(p.Me.Belt.Total, Is.EqualTo(2));
            Assert.That(p.Bomb.Purchase("smg"), Is.True);
            Next(p, () => { p.Live(); p.Drop(p.Bots(false)); });
            Assert.That(p.Me.Weapon.Def.Id, Is.EqualTo(WeaponId.Smg));
        }

        [Test]
        public void QuemMorreVoltaSoComAPistolaNaBase()
        {
            var p = new Play(Side.Attack);
            p.Run(0.1);
            p.Bomb.Purchase("vest");
            p.Live();
            p.Die();
            Assert.That(p.Me.Alive, Is.False);
            p.Input.Yaw = 99;
            Next(p, () => p.Drop(p.Bots(false)));
            p.Run(Dt);
            Assert.That((p.Me.Alive, p.Me.Armor, p.Me.Weapon.Def.Id, ArenaRules.Inside(p.Bomb.Arena.Bases.Attack, p.Me.Pos)), Is.EqualTo((true, 0f, WeaponId.Pistol, true)));
            TestArena.Near(p.Input.Yaw, p.Me.Yaw);
            Assert.That(p.Input.Yaw, Is.Not.EqualTo(99));
            Assert.That(p.Bomb.Watching, Is.Null);
        }

        [Test]
        public void CaidoVeUmAliadoEPodeTrocar()
        {
            var p = new Play(Side.Attack).Live();
            p.Input.Fire = true;
            p.Run(0.1);
            p.Die();
            p.Run(1.8);
            Assert.That(p.Bomb.Watching, Is.Null);
            p.Run(0.4);
            var first = p.Bomb.Watching;
            Assert.That((first.Team, first.Alive), Is.EqualTo((0, true)));
            Assert.That(p.Input.Yaw, Is.EqualTo(first.Yaw));
            p.Input.Fire = false; p.Run(0.1);
            var seen = new HashSet<int> { first.Id };
            for (int i = 0; i < 3; i++) { p.Input.Fire = true; p.Run(0.3); p.Input.Fire = false; p.Run(0.1); seen.Add(p.Bomb.Watching.Id); }
            Assert.That(seen.Count, Is.EqualTo(4));
            var last = p.Bomb.Watching;
            p.Input.Fire = true; p.Run(0.1); p.Input.Fire = false; p.Run(0.1);
            Assert.That(p.Bomb.Watching, Is.SameAs(first));
            p.Input.Aim = true; p.Run(0.1); p.Input.Aim = false; p.Run(0.1);
            Assert.That(p.Bomb.Watching, Is.SameAs(last));
            // O assistido cai: a câmera fica nele um instante e passa a outro.
            p.Drop(new[] { last }, p.Bots(false)[0]);
            p.Run(1);
            Assert.That(p.Bomb.Watching, Is.SameAs(last));
            p.Run(1);
            Assert.That(p.Bomb.Watching, Is.Not.SameAs(last));
            Assert.That(p.Bomb.Watching.Alive, Is.True);
        }

        [Test]
        public void SemAliadoDePeACameraFica()
        {
            var p = new Play(Side.Attack).Live();
            p.Die();
            p.Planted(Site.A);
            p.Drop(p.Bots(true), p.Bots(false)[0]);
            p.Run(4);
            Assert.That(p.Bomb.Watching?.Alive ?? false, Is.False);
            Assert.That(p.Me.Alive, Is.False);
        }
    }
}
