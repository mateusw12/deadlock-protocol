using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>Placar, configurações, elenco, carteira e loja: as partes puras de match, bombTally, bombMatch, bombPlay e freeShop.</summary>
    public class MatchSetupTests
    {
        // ------------------------------------------------ placar
        [Test] public void VenceQuemFezMaisMortesQuandoOTempoAcaba()
        {
            var b = new Scoreboard(2, 10);
            b.Kill(0, 2); b.Kill(1, 3); b.Kill(2, 0);
            Assert.That(b.Score, Is.EqualTo(new[] { 2, 1 }));
            Assert.That(new[] { b.Tick(9), b.Over, b.Tick(1), b.Over, b.Tick(1) }, Is.EqualTo(new[] { false, false, true, true, false }));
            Assert.That(b.Winner, Is.EqualTo(0));
            b.Kill(2, 0);
            Assert.That(b.Score, Is.EqualTo(new[] { 2, 1 }));
        }
        [Test] public void MesmoNumeroDeMortesEEmpate() { var b = new Scoreboard(1, 1); b.Kill(0, 1); b.Kill(1, 0); Assert.That(b.Winner, Is.Null); }
        [Test] public void QuedaSozinhoNaoMudaOPlacarEAliadoTiraPonto()
        {
            var b = new Scoreboard(2, 1);
            b.Kill(null, 0); b.Kill(0, 0);
            Assert.That((b.Score[0], b.Score[1], b.Members[0].Deaths, b.Members[0].Kills), Is.EqualTo((0, 0, 2, 0)));
            b.Kill(1, 0); b.Kill(2, 3); b.Kill(2, 0);
            Assert.That((b.Score[0], b.Score[1], b.Members[1].Kills, b.Members[2].Kills), Is.EqualTo((-1, 0, -1, 0)));
            Assert.That(b.Winner, Is.EqualTo(1));
        }
        [Test] public void OitoPorTimeTemNomesDiferentes() => Assert.That(new Scoreboard(8, 1).Members.Select(m => m.Name).Distinct().Count(), Is.EqualTo(16));
        [Test] public void PessoasOcupamOsPrimeirosLugaresDoTimeDelas()
        {
            var crew = new[] { new Crew("Ana", 1), new Crew("Bia", 0), new Crew("Caio", 1) };
            var b = new Scoreboard(3, 1, null, crew, crew[2]);
            Assert.That(b.Members.Select(m => m.Crew), Is.EqualTo(new[] { 1, -1, -1, 0, 2, -1 }));
            Assert.That(b.Members.Where(m => m.Human).Select(m => m.Name), Is.EqualTo(new[] { "Caio" }));
            Assert.That(new Scoreboard(3, 1).Members[0].Name, Is.EqualTo("Você"));
        }

        // ------------------------------------------------ configurações guardadas
        [Test] public void PartidaLivreVoltaIgualEConsertaOQueNaoServe()
        {
            var c = new MatchConfig { Level = 3, PerTeam = 8, Minutes = 15, Skill = BotSkill.Hard, Squad = SquadId.Rust, FriendlyFire = true };
            string W(MatchConfig m) => MatchConfigRules.WriteMatch(m);
            Assert.That(W(MatchConfigRules.ParseMatch(W(c), 5)), Is.EqualTo(W(c)));
            foreach (string bad in new[] { null, "", "{", "[]", "7", "{\"level\":9,\"perTeam\":0,\"minutes\":4,\"skill\":\"x\"}", "{\"perTeam\":2.5}", "{\"squad\":\"gang\",\"friendlyFire\":\"sim\"}" }) Assert.That(W(MatchConfigRules.ParseMatch(bad, 5)), Is.EqualTo(W(new MatchConfig())), bad);
            Assert.That(W(MatchConfigRules.ParseMatch("{\"level\":2,\"perTeam\":3,\"minutes\":10,\"skill\":\"easy\"}", 5)), Is.EqualTo(W(new MatchConfig { Level = 2, PerTeam = 3, Minutes = 10, Skill = BotSkill.Easy })));
        }
        [Test] public void ModoComBombaVoltaIgualEConsertaOQueNaoServe()
        {
            var c = new BombConfig { Skill = BotSkill.Hard, Side = Side.Defense, FriendlyFire = true };
            string W(BombConfig m) => BombConfigRules.WriteBomb(m);
            Assert.That(W(BombConfigRules.ParseBomb(W(c))), Is.EqualTo(W(c)));
            foreach (string bad in new[] { null, "", "{", "7", "null", "[]", "{\"skill\":\"x\",\"side\":\"meio\",\"friendlyFire\":1,\"watch\":true}", "{\"level\":1}" }) Assert.That(W(BombConfigRules.ParseBomb(bad)), Is.EqualTo(W(new BombConfig())), bad);
        }
        [Test] public void CenarioLivreNaoMexeNoOriginal()
        {
            var l = new LevelDef { Difficulty = new Difficulty { Reaction = 9 } };
            l.Spawns.Add(new EnemySpawn()); l.Pickups.Add(new PickupDef()); l.Gates.Add(new GateDef());
            var free = MatchConfigRules.FreeLevel(l, BotSkill.Extreme); var bomb = BombConfigRules.BombLevel(l, BotSkill.Easy);
            Assert.That((free.Spawns.Count, free.Gates.Count, free.Pickups.Count, bomb.Pickups.Count), Is.EqualTo((0, 0, 1, 0)));
            Assert.That((l.Spawns.Count, l.Pickups.Count, l.Difficulty.Reaction), Is.EqualTo((1, 1, 9f)));
            Assert.That((free.Difficulty.Reaction, free.Difficulty.Doctrine.Siege, free.Difficulty.Doctrine.NadeFlash, bomb.Difficulty.Doctrine), Is.EqualTo((0.35f, true, 2, (Doctrine)null)));
        }

        // ------------------------------------------------ elenco
        [Test] public void CadaTimeTemASuaArmaEASuaRoupa()
        {
            WeaponId[] Armed(SquadId s) => Enumerable.Range(0, 8).Select(i => RosterRules.ProfileOf(i, s).Weapon).ToArray();
            Assert.That(Armed(SquadId.Police), Is.EqualTo(new[] { WeaponId.Carbine, WeaponId.Smg, WeaponId.Marksman, WeaponId.Pdw, WeaponId.Minigun, WeaponId.Shotgun, WeaponId.Bullpup, WeaponId.Dmr }));
            Assert.That(Armed(SquadId.Rust), Is.EqualTo(new[] { WeaponId.Carbine, WeaponId.Pump, WeaponId.Marksman, WeaponId.Pdw, WeaponId.Lmg, WeaponId.Shotgun, WeaponId.Bullpup, WeaponId.Dmr }));
            foreach (var s in Squads.Ids) for (int i = 0; i < 8; i++) { var d = RosterRules.ProfileOf(i, s); Assert.That(d.Body, Is.EqualTo(SquadsRules.BodyOf(s, d.Kind))); Assert.That(d.Roams && !d.HoldsPosition, Is.True); }
            Assert.That(SquadsRules.BodyOf(SquadId.Rust, EnemyKind.Marksman), Is.EqualTo("rust_marksman"));
            Assert.That(Enemies.Get(EnemyKind.Marksman).HoldsPosition, Is.True, "a ficha da campanha não pode mudar");
            // Arma sem jeito próprio usa o do fuzileiro.
            var odd = RosterRules.Gunner(WeaponId.Battle, SquadId.Police);
            Assert.That((odd.Weapon, odd.Name, RosterRules.Gunner(WeaponId.Carbine, SquadId.Police).Weapon), Is.EqualTo((WeaponId.Battle, "Fuzileiro", WeaponId.Carbine)));
        }

        // ------------------------------------------------ compras dos bots
        private static readonly string[] Nothing = { };
        private static string[] Buys(int seat, int money, Side side, params string[] items) => ArsenalRules.Shopping(seat, money, items, side).Select(p => p.Id).ToArray();
        [Test] public void PrimeiraRodadaEDePistolaEColete()
        {
            for (int seat = 0; seat < 5; seat++) Assert.That(ArsenalRules.Shopping(seat, BombRules.StartMoney, Nothing, Side.Attack), Is.EqualTo(new[] { new Purchase("vest", Gears.Get(GearId.Vest).Cost) }));
            var d = ArsenalRules.FighterDef(new[] { "vest" }, SquadId.Rust);
            Assert.That((d.Weapon, d.Health, d.Armor, d.Body), Is.EqualTo((WeaponId.Pistol, 100f, Gears.Get(GearId.Vest).Armor, "rust_scout")));
        }
        [Test] public void NuncaGastaMaisDoQueTemENaoRecompra([Values] Side side, [Values] bool tactical)
        {
            for (int seat = 0; seat < 5; seat++) for (int money = 0; money <= BombRules.MaxMoney; money += 150)
            {
                var first = ArsenalRules.Shopping(seat, money, Nothing, side, tactical); var items = first.Select(p => p.Id).ToArray();
                Assert.That(first.Sum(p => p.Price), Is.LessThanOrEqualTo(money));
                Assert.That(items, Is.Unique);
                foreach (var p in ArsenalRules.Shopping(seat, BombRules.MaxMoney, items, side, tactical)) Assert.That(items, Does.Not.Contain(p.Id));
            }
        }
        [Test] public void SoADefesaCompraKitEDoisGarantemODeles()
        {
            bool Has(int seat, int money, Side side) => Buys(seat, money, side).Contains(BombRules.Kit);
            Assert.That(Enumerable.Range(0, 5).Select(s => Has(s, BombRules.StartMoney, Side.Defense)), Is.EqualTo(new[] { true, false, false, true, false }));
            Assert.That(Enumerable.Range(0, 5).All(s => Has(s, BombRules.MaxMoney, Side.Defense) && !Has(s, BombRules.MaxMoney, Side.Attack)), Is.True);
        }
        [Test] public void ComDinheiroSobrandoCompramAGiratoria()
        {
            string First(int seat, Side side) => Buys(seat, BombRules.MaxMoney, side)[0];
            Assert.That(new[] { First(4, Side.Attack), First(4, Side.Defense), First(3, Side.Attack), First(3, Side.Defense) }, Is.EqualTo(new[] { "minigun", "minigun", "pdw", "pump" }));
            Assert.That(Buys(4, Weapons.Get(WeaponId.Minigun).Cost, Side.Attack, "lmg", "vest"), Is.EqualTo(new[] { "minigun" }));
            EnemyDef a = ArsenalRules.FighterDef(new[] { "minigun" }, SquadId.Police), b = ArsenalRules.FighterDef(new[] { "pump" }, SquadId.Rust);
            Assert.That((a.Weapon, a.Body, b.Weapon, b.Body), Is.EqualTo((WeaponId.Minigun, "police_heavy", WeaponId.Pump, "rust_scout")));
        }
        [Test] public void QuemGuardouArmaFracaTrocaPelaMelhor()
        {
            Assert.That(Buys(0, Weapons.Get(WeaponId.Carbine).Cost, Side.Defense, "smg", "vest"), Is.EqualTo(new[] { "carbine" }));
            var d = ArsenalRules.FighterDef(new[] { "smg", "vest", "carbine" }, SquadId.Police);
            Assert.That((d.Weapon, d.Armor), Is.EqualTo((WeaponId.Carbine, Gears.Get(GearId.Vest).Armor)));
        }
        [Test] public void EquipamentoPelosItensEOQueNaoSeVende()
        {
            var o = ArsenalRules.Outfit(new[] { "smg", "revolver", "vest", "flash", "carbine", "flash", "kit" });
            Assert.That((o.Primary, o.Sidearm, o.Vest, o.Grenades), Is.EqualTo((WeaponId.Carbine, WeaponId.Revolver, GearId.Vest, new GrenadeCounts(0, 0, 2))));
            Assert.That(ArsenalRules.Outfit(Nothing).Sidearm, Is.EqualTo(WeaponId.Pistol));
            var all = new[] { "carbine", "military", "frag", "flash" };
            Refusal No(string id, Side side = Side.Attack) => ArsenalRules.Unfit(id, all, side);
            Assert.That(new[] { No("carbine"), No("pistol"), No("vest"), No("military"), No("frag"), No("flash"), No("smg"), No("kit"), No("kit", Side.Defense) },
                Is.EqualTo(new[] { Refusal.Owned, Refusal.Owned, Refusal.Owned, Refusal.Owned, Refusal.Owned, Refusal.None, Refusal.None, Refusal.Side, Refusal.None }));
            Assert.That(ArsenalRules.Unfit("kit", new[] { "kit" }, Side.Defense), Is.EqualTo(Refusal.Owned));
        }
        [Test] public void CatalogoNaOrdemDaLojaWeb()
        {
            // Lista tirada de CATALOG em src/match/bomb/arsenal.ts.
            Assert.That(ArsenalRules.Catalog.Select(p => p.Id), Is.EqualTo(new[]
            {
                "autopistol", "revolver", "smg", "shotgun", "lever", "carbine", "pdw", "pump", "bullpup", "marksman", "drum", "battle", "dmr", "scout", "precision", "lmg", "rotary", "antimat", "minigun",
                "vest", "military", "frag", "smoke", "flash", "kit",
            }));
        }

        // ------------------------------------------------ dinheiro
        [Test] public void CarteiraFicaEntreZeroEOTeto()
        {
            var w = new Wallet(new[] { 0, 0, 1 });
            Assert.That((w.Spend(0, 900), w.Spend(0, -1), w.Spend(9, 0), w.Spend(0, 800), w.Of(0)), Is.EqualTo((false, false, false, true, 0)));
            w.Kill(0, 1); Assert.That(w.Of(0), Is.EqualTo(0));
            w.Kill(0, 2); w.Kill(0, 0); Assert.That(w.Of(0), Is.EqualTo(BombRules.KillPrize));
            w.Earn(1, 99_999); Assert.That(w.Of(1), Is.EqualTo(BombRules.MaxMoney));
        }
        [Test] public void DerrotasSeguidasPagamMaisAteOTeto()
        {
            var w = new Wallet(new[] { 0, 1 }); var loss = new List<int>();
            for (int i = 0; i < 5; i++) loss.Add(w.Round(0)[1]);
            Assert.That(loss, Is.EqualTo(new[] { 1400, 1900, 2400, 2900, 2900 }));
            Assert.That(w.Round(1), Is.EqualTo(new[] { 1400, 3000 }));
            Assert.That(w.Round(0)[1], Is.EqualTo(1400));
        }
        [Test] public void LojaLivreNaoVendeKitEODinheiroTemLimites()
        {
            Assert.That(FreeShopRules.Stock.Any(o => o.Id == BombRules.Kit), Is.False);
            Assert.That(FreeShopRules.Stock.Count, Is.EqualTo(ArsenalRules.Catalog.Count - 1));
            var shop = new FreeShop(null);
            Assert.That(shop.Money, Is.EqualTo(BombRules.StartMoney));
            for (int i = 0; i < 40; i++) shop.Kill(false);
            Assert.That(shop.Money, Is.EqualTo(BombRules.MaxMoney));
            for (int i = 0; i < 40; i++) shop.Kill(true);
            Assert.That(shop.Money, Is.EqualTo(0));
        }
    }
}
