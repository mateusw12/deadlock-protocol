using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    // tests/bombPlay.test.ts
    public class BombPlayTests
    {
        private static Simulation Open(int seed, int level = 0, Side side = Side.Attack, bool watch = true) =>
            new Simulation(BombConfigRules.BombLevel(Levels.Get(level), BotSkill.Normal), new Loadout(), seed,
                new BombConfig { Level = level, Skill = BotSkill.Normal, Side = side, FriendlyFire = false, Watch = watch });
        private static Arena Warehouse => ArenaRules.Get(Levels.Get(0).Id);

        /// <summary>Quem está em campo por um dos lados.</summary>
        private static List<Enemy> SideOf(Simulation sim, bool attack) => sim.Enemies.Where(e => e.Alive && (e.Team == sim.Bomb.Rules.Attacker) == attack).ToList();
        private static void Fell(Simulation sim, IEnumerable<Enemy> list, Enemy by) { foreach (var e in list.ToList()) sim.HurtEnemy(e.Id, 9999, false, e.Pos, Vec3.Zero, false, new Author(by, by.Def.Weapon)); }
        /// <summary>Avança até o evento pedido ou até o limite de segundos.</summary>
        private static T Until<T>(Simulation sim, double seconds, Action each = null) where T : SimEvent
        {
            var input = new PlayerInput();
            for (int i = 0; i < seconds * 60; i++)
            {
                sim.Step(input);
                each?.Invoke();
                var hit = sim.Drain().OfType<T>().FirstOrDefault();
                if (hit != null) return hit;
            }
            return null;
        }
        /// <summary>Passa da compra para a rodada valendo.</summary>
        private static void Start(Simulation sim) { var input = new PlayerInput(); while (sim.Bomb.Rules.Phase == Phase.Buy) sim.Step(input); sim.Drain(); }

        private static string[] Ids(IEnumerable<Purchase> list) => list.Select(p => p.Id).ToArray();

        [Test]
        public void SemDinheiroParaArmaAPrimeiraRodadaEDePistolaEColete()
        {
            for (int seat = 0; seat < 5; seat++)
                Assert.That(ArsenalRules.Shopping(seat, BombRules.StartMoney, new string[0], Side.Attack).Select(p => (p.Id, p.Price)), Is.EqualTo(new[] { ("vest", Gears.Get(GearId.Vest).Cost) }));
            var d = ArsenalRules.FighterDef(new[] { "vest" }, SquadId.Rust);
            Assert.That((d.Weapon, d.Health, d.Armor, d.Body), Is.EqualTo((WeaponId.Pistol, 100f, (float)Gears.Get(GearId.Vest).Armor, "rust_scout")));
        }

        [Test]
        public void NuncaGastaMaisDoQueTemENaoRecompraOQueCarrega()
        {
            foreach (var side in new[] { Side.Attack, Side.Defense })
                for (int seat = 0; seat < 5; seat++)
                    for (int money = 0; money <= BombRules.MaxMoney; money += 150)
                    {
                        var first = ArsenalRules.Shopping(seat, money, new string[0], side); var items = Ids(first);
                        Assert.That(first.Sum(p => p.Price), Is.LessThanOrEqualTo(money));
                        Assert.That(items.Distinct().Count(), Is.EqualTo(items.Length));
                        foreach (var p in ArsenalRules.Shopping(seat, BombRules.MaxMoney, items, side)) Assert.That(items, Does.Not.Contain(p.Id));
                    }
        }

        [Test]
        public void SoADefesaCompraKit()
        {
            bool Has(int seat, int money, Side side) => ArsenalRules.Shopping(seat, money, new string[0], side).Any(p => p.Id == BombRules.Kit);
            var seats = new[] { 0, 1, 2, 3, 4 };
            Assert.That(seats.Select(s => Has(s, BombRules.StartMoney, Side.Defense)), Is.EqualTo(new[] { true, false, false, true, false }));
            Assert.That(seats.All(s => Has(s, BombRules.MaxMoney, Side.Defense) && !Has(s, BombRules.MaxMoney, Side.Attack)), Is.True);
        }

        [Test]
        public void ComDinheiroSobrandoCompramAGiratoria()
        {
            string Gun(int seat, Side side) => ArsenalRules.Shopping(seat, BombRules.MaxMoney, new string[0], side)[0].Id;
            Assert.That(new[] { Gun(4, Side.Attack), Gun(4, Side.Defense), Gun(3, Side.Attack), Gun(3, Side.Defense) }, Is.EqualTo(new[] { "minigun", "minigun", "pdw", "pump" }));
            Assert.That(Ids(ArsenalRules.Shopping(4, Weapons.Get(WeaponId.Minigun).Cost, new[] { "lmg", "vest" }, Side.Attack)), Is.EqualTo(new[] { "minigun" }));
            var a = ArsenalRules.FighterDef(new[] { "minigun" }, SquadId.Police); var b = ArsenalRules.FighterDef(new[] { "pump" }, SquadId.Rust);
            Assert.That((a.Weapon, a.Body, b.Weapon, b.Body), Is.EqualTo((WeaponId.Minigun, "police_heavy", WeaponId.Pump, "rust_scout")));
        }

        [Test]
        public void QuemGuardouArmaFracaTrocaPelaMelhor()
        {
            Assert.That(Ids(ArsenalRules.Shopping(0, Weapons.Get(WeaponId.Carbine).Cost, new[] { "smg", "vest" }, Side.Defense)), Is.EqualTo(new[] { "carbine" }));
            var d = ArsenalRules.FighterDef(new[] { "smg", "vest", "carbine" }, SquadId.Police);
            Assert.That((d.Weapon, d.Armor), Is.EqualTo((WeaponId.Carbine, (float)Gears.Get(GearId.Vest).Armor)));
        }

        [Test]
        public void NaCompraCadaTimeFicaParadoEProtegidoNaBase()
        {
            var sim = Open(3); var input = new PlayerInput(); var from = sim.Enemies.ToDictionary(e => e.Id, e => e.Pos);
            Assert.That(sim.Enemies.Count, Is.EqualTo(10));
            for (int i = 0; i < (BombRules.BuyTime - 0.5) * 60; i++) sim.Step(input);
            foreach (var e in sim.Enemies)
            {
                Assert.That(ArenaRules.Inside(Warehouse.Bases[e.Team == 0 ? Side.Attack : Side.Defense], e.Pos), Is.True);
                Assert.That(Vec3.Flat(e.Pos, from[e.Id]), Is.LessThan(0.6f));
            }
            var a = SideOf(sim, true)[0]; var d = SideOf(sim, false)[0];
            Fell(sim, new[] { d }, a);
            Assert.That(d.Alive, Is.True);
        }

        [TestCase(4)] [TestCase(21)] [TestCase(22)] [TestCase(23)] [TestCase(24)] [TestCase(25)]
        public void SemDefesaNoCaminhoOAtaquePlanta(int seed)
        {
            var sim = Open(seed);
            Start(sim);
            // Um defensor fica vivo e fora do jogo, para a rodada não acabar por eliminação.
            var defense = SideOf(sim, false); var last = defense[0];
            Fell(sim, defense.Skip(1), SideOf(sim, true)[0]);
            var e = Until<BombPlanted>(sim, 70, () => last.Stun(5));
            Assert.That(e, Is.Not.Null);
            Assert.That(ArenaRules.SiteAt(Warehouse, e.At), Is.EqualTo(e.Site));
        }

        [Test]
        public void QuemCarregaCaiEOutroAtacanteRecolhe()
        {
            var sim = Open(5); var rules = sim.Bomb.Rules;
            Start(sim);
            var defense = SideOf(sim, false); var d = defense[0];
            Fell(sim, defense.Skip(1), SideOf(sim, true)[0]);
            int holder = rules.Bomb.State == BombState.Carried ? rules.Bomb.By : -1;
            Fell(sim, new[] { (Enemy)sim.Bomb.BodyOf(holder) }, d);
            Assert.That(rules.Bomb.State, Is.EqualTo(BombState.Dropped));
            var e = Until<BombPicked>(sim, 20, () => d.Stun(5));
            Assert.That(e, Is.Not.Null);
            Assert.That(e.By, Is.Not.EqualTo(holder));
        }

        [Test]
        public void PlantadaESemAtacantesADefesaDesarma()
        {
            var sim = Open(4); var rules = sim.Bomb.Rules;
            Start(sim);
            var defense = SideOf(sim, false); var d = defense[0];
            Fell(sim, defense.Skip(1), SideOf(sim, true)[0]);
            Assert.That(Until<BombPlanted>(sim, 70, () => d.Stun(5)), Is.Not.Null);
            d.Stunned = 0;
            float t = sim.Time;
            Fell(sim, SideOf(sim, true), d);
            var e = Until<BombRoundEnd>(sim, 41);
            Assert.That((e.Side, e.Reason), Is.EqualTo((Side.Defense, EndReason.Defuse)));
            Assert.That(sim.Time - t, Is.GreaterThan(BombRules.KitTime));
            Assert.That(rules.Score[1], Is.EqualTo(1));
        }

        [Test]
        public void OJogadorOcupaUmLugarCaiEVoltaNaRodadaSeguinte()
        {
            var sim = Open(6, watch: false); var rules = sim.Bomb.Rules;
            Assert.That((sim.Enemies.Count, sim.Player.Alive, ArenaRules.Inside(Warehouse.Bases.Attack, sim.Player.Pos)), Is.EqualTo((9, true, true)));
            Start(sim);
            var foe = SideOf(sim, false)[0];
            typeof(Simulation).GetMethod("HurtPlayer", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(sim, new object[] { sim.Humans[0], 9999f, foe.Pos, null, new Vec3(0, 0, 1), new Author(foe, foe.Def.Weapon), 0f, null, false, false });
            Assert.That((sim.Player.Alive, rules.Members[0].Alive), Is.EqualTo((false, false)));
            Assert.That(sim.Drain().OfType<Kill>().Select(k => k.Victim), Is.EqualTo(new[] { 0 }));
            Assert.That(Until<BombRound>(sim, 160)?.Round, Is.EqualTo(2));
            Assert.That((sim.Player.Alive, rules.Members[0].Alive, ArenaRules.Inside(Warehouse.Bases.Attack, sim.Player.Pos)), Is.EqualTo((true, true, true)));
        }

        /// <summary>Partidas inteiras só de bots. O equilíbrio fino foi medido em centenas de rodadas; aqui só se pega o que quebrar feio.</summary>
        // No cenário 2 a defesa vence perto de 4 em cada 5 rodadas, com ou sem coronhada: há semente em que o ataque passa em branco (11 e 14).
        // No cenário 0 o ataque vence perto de 6 em cada 10, com ou sem o pulo dos bots, e há semente em que a defesa passa em branco (11 com pulo, 25 sem; 21 com acessórios nos bots, que não mudam o equilíbrio: 62% e 34% de vitórias do ataque com, 68% e 37% sem, em 20 partidas por cenário).
        // No cenário 7 o ataque vence 52% (388 rodadas).
        [TestCase(0, 5)] [TestCase(0, 14)] [TestCase(2, 12)] [TestCase(2, 16)] [TestCase(7, 502)] [TestCase(7, 514)]
        public void PartidaSoDeBotsVaiAteOFimComVitoriasDosDoisLados(int level, int seed)
        {
            var arena = ArenaRules.Get(Levels.Get(level).Id);
            var sim = Open(seed, level, seed % 2 != 0 ? Side.Attack : Side.Defense); var rules = sim.Bomb.Rules; var input = new PlayerInput();
            int attack = 0, defense = 0;
            var rest = new Dictionary<int, (float x, float z, float t)>(); var astray = new HashSet<int>();
            int planted = 0, off = 0, alone = 0, wrongSite = 0; float still = 0; BombMatchEnd over = null;
            for (int i = 0; sim.Status == SimStatus.Running && sim.Time < 2400; i++)
            {
                sim.Step(input);
                foreach (var ev in sim.Drain())
                {
                    if (ev is Kill k && k.By.HasValue && rules.Members[k.By.Value].Team == rules.Members[k.Victim].Team) alone++;
                    if (ev is BombPlanted p) { planted++; if (ArenaRules.SiteAt(arena, p.At) != p.Site) wrongSite++; }
                    if (ev is BombRoundEnd r2) { if (r2.Side == Side.Attack) attack++; else defense++; }
                    if (ev is BombMatchEnd m) over = m;
                }
                if (i % 30 != 0) continue;
                foreach (var e in sim.Enemies)
                {
                    if (!e.Alive || e.Climbing) continue;
                    if (sim.Nav.Nearest(e.Pos.X, e.Pos.Y, e.Pos.Z, 0.5f, 0.7f) >= 0) astray.Remove(e.Id); else if (astray.Contains(e.Id)) off++; else astray.Add(e.Id);
                    // Preso é ter para onde ir e não sair do lugar, sem adversário à vista.
                    Vec3? goal = rules.Phase == Phase.Live || rules.Phase == Phase.Planted ? sim.Bomb.Goal(e) : null;
                    if (!rest.TryGetValue(e.Id, out var r) || !goal.HasValue || e.SeesTarget || Mathx.Hypot(r.x - e.Pos.X, r.z - e.Pos.Z) > 1) rest[e.Id] = (e.Pos.X, e.Pos.Z, sim.Time);
                    else still = MathF.Max(still, sim.Time - r.t);
                }
            }
            var score = rules.Score.ToArray();
            string info = $"time={sim.Time} score={score[0]}x{score[1]} plants={planted} attack={attack} defense={defense} still={still}";
            TestContext.Progress.WriteLine(info);
            Assert.That(over, Is.Not.Null, info);
            Assert.That(score.Max(), Is.EqualTo(BombRules.WinRounds), info);
            Assert.That((off, alone, wrongSite), Is.EqualTo((0, 0, 0)), info);
            Assert.That(still, Is.LessThan(8), info);
            Assert.That(planted, Is.GreaterThan(1), info);
            Assert.That(Math.Min(attack, defense), Is.GreaterThan(0), info);
        }
    }
}
