using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Deadlock.Core.Tests
{
    /// <summary>tests/economy.test.ts e a parte de loja e save de tests/gear.test.ts.</summary>
    public class EconomyTests
    {
        private static SaveData Rich(int credits = 100_000, int completed = 5) { var s = SaveRules.NewSave(); s.Credits = credits; s.Completed = completed; return s; }
        private static SaveData Ok(ShopResult r) => r.Ok ? r.Save : throw new Exception(r.Reason);
        private static int Cost(WeaponId id) => Weapons.Get(id).Cost;
        private static void Same(SaveData a, SaveData b) => Assert.That(SaveRules.WriteSave(a), Is.EqualTo(SaveRules.WriteSave(b)));

        // ------------------------------------------------ loja
        [Test] public void DescontaOPrecoEEquipaAArmaComprada()
        {
            var s = Ok(EconomyRules.BuyWeapon(Rich(), WeaponId.Carbine));
            Assert.That((s.Credits, s.Primary), Is.EqualTo((100_000 - Cost(WeaponId.Carbine), WeaponId.Carbine)));
        }
        [Test] public void NuncaDeixaOSaldoNegativo()
        {
            var s = Rich(Cost(WeaponId.Smg) - 1);
            var no = EconomyRules.BuyWeapon(s, WeaponId.Smg);
            Assert.That((no.Ok, no.Reason), Is.EqualTo((false, "Faltam 1 créditos")));
            Assert.That(s.Credits, Is.EqualTo(Cost(WeaponId.Smg) - 1));
            Assert.That(Ok(EconomyRules.BuyWeapon(Rich(Cost(WeaponId.Smg)), WeaponId.Smg)).Credits, Is.EqualTo(0));
        }
        [Test] public void ComprarNaoAlteraOSaveRecebido()
        {
            var s = Rich(); string was = SaveRules.WriteSave(s);
            EconomyRules.BuyWeapon(s, WeaponId.Smg); EconomyRules.BuyGear(s, GearId.Vest); EconomyRules.BuyGrenade(s, GrenadeId.Frag); EconomyRules.BuyUpgrade(s, UpgradeId.Armor);
            EconomyRules.CompleteLevel(s, new LevelOutcome { Level = 1, Bounty = 10, Grenades = new GrenadeCounts(1, 0, 0) }, 5);
            Assert.That(SaveRules.WriteSave(s), Is.EqualTo(was));
        }
        [Test] public void RecusaCompraDuplicada() => Assert.That(EconomyRules.BuyWeapon(Ok(EconomyRules.BuyWeapon(Rich(), WeaponId.Smg)), WeaponId.Smg).Ok, Is.False);
        [Test] public void RespeitaAFaseExigida()
        {
            var r = EconomyRules.BuyWeapon(Rich(completed: 0), WeaponId.Marksman);
            Assert.That((r.Ok, r.Reason), Is.EqualTo((false, "Conclua a fase 2")));
        }
        [Test] public void SoEquipaOQueFoiComprado()
        {
            Assert.That(EconomyRules.EquipWeapon(Rich(), WeaponId.Shotgun).Ok, Is.False);
            var s = Ok(EconomyRules.BuyWeapon(Rich(completed: 1), WeaponId.Revolver));
            Assert.That((s.Sidearm, s.Primary), Is.EqualTo((WeaponId.Revolver, WeaponId.None)));
            Assert.That(Ok(EconomyRules.EquipWeapon(s, WeaponId.Pistol)).Sidearm, Is.EqualTo(WeaponId.Pistol));
        }
        [Test] public void FacaCompradaVaiParaOProprioEspaco()
        {
            var had = Rich(); had.Primary = WeaponId.Smg; had.Weapons.Add(WeaponId.Smg);
            var s = Ok(EconomyRules.BuyWeapon(had, WeaponId.Karambit));
            Assert.That((s.Primary, s.Sidearm, s.Melee, s.Credits), Is.EqualTo((WeaponId.Smg, WeaponId.Pistol, WeaponId.Karambit, 100_000 - Cost(WeaponId.Karambit))));
            Assert.That(Ok(EconomyRules.EquipWeapon(s, WeaponId.Knife)).Melee, Is.EqualTo(WeaponId.Knife));
            Assert.That(EconomyRules.BuyWeapon(SaveRules.NewSave(), WeaponId.Knife).Ok, Is.False);
        }
        [Test] public void AsArmasNovasEquipamNoEspacoCertoERespeitamAFase()
        {
            foreach (var id in new[] { WeaponId.Autopistol, WeaponId.Pdw, WeaponId.Battle, WeaponId.Scout, WeaponId.Lever, WeaponId.Rotary, WeaponId.Minigun, WeaponId.Pump, WeaponId.Antimat, WeaponId.Precision })
            {
                var w = Weapons.Get(id);
                Assert.That(EconomyRules.BuyWeapon(Rich(completed: w.RequiresLevel - 1), id).Ok, Is.False, id.ToString());
                Assert.That(Ok(EconomyRules.BuyWeapon(Rich(completed: w.RequiresLevel), id))[w.Slot], Is.EqualTo(id));
            }
        }
        [Test] public void NenhumaArmaDeFogoEPiorEmTudoQueOutraMaisBarata()
        {
            var guns = Weapons.List.Where(w => w.Melee == null).ToArray();
            float[] Score(WeaponDef w) => new[] { w.Damage * w.Pellets, w.Damage * w.Pellets * w.FireRate / 60, w.Range, w.Capacity, w.Capacity * w.Damage * w.Pellets, -w.Spread * w.AimSpread, -w.ReloadTime, w.Mobility, -w.Recoil, -w.AimZoom };
            foreach (var w in guns) foreach (var o in guns)
            {
                if (o == w || o.Slot != w.Slot || o.Cost > w.Cost) continue;
                var rival = Score(o);
                Assert.That(Score(w).Where((v, i) => v > rival[i]).Any(), Is.True, $"{w.Id} não supera {o.Id} em nada");
            }
        }
        [Test] public void SobeCadaUpgradeAteOMaximoEPara()
        {
            foreach (var u in Upgrades.List)
            {
                var s = Rich();
                if (u.Requires != UpgradeId.None) s.Upgrades[u.Requires] = u.RequiresLevel;
                for (int i = 0; i < u.Costs.Length; i++) s = Ok(EconomyRules.BuyUpgrade(s, u.Id));
                Assert.That((s.Upgrades[u.Id], s.Credits), Is.EqualTo((u.Costs.Length, 100_000 - u.Costs.Sum())));
                Assert.That(EconomyRules.UpgradeBlocker(s, u.Id), Is.EqualTo("Nível máximo"));
                Assert.That(EconomyRules.BuyUpgrade(s, u.Id).Ok, Is.False);
            }
        }
        [Test] public void ExigeOPreRequisito()
        {
            Assert.That(EconomyRules.UpgradeBlocker(Rich(), UpgradeId.Vitality), Does.Contain("Placas compostas"));
            var s = Rich(); s.Upgrades[UpgradeId.Armor] = 1;
            Assert.That(EconomyRules.UpgradeBlocker(s, UpgradeId.Vitality), Is.Null);
        }
        [Test] public void NaoAcumulaBonusEIgnoraNiveisAcimaDoMaximo()
        {
            var st = StatsRules.ComputeStats(new UpgradeLevels { [UpgradeId.Reserve] = 2, [UpgradeId.Armor] = 3 });
            Assert.That((st.ReserveMul, st.StartArmor, st.MaxHealth), Is.EqualTo((1.5f, 125f, 100f)));
            Assert.That(StatsRules.UpgradeValue(UpgradeId.Armor, 99), Is.EqualTo(StatsRules.UpgradeValue(UpgradeId.Armor, 3)));
        }

        // ------------------------------------------------ granadas
        [Test] public void GranadaSomaNoCintoEParaNoLimite()
        {
            var s = Rich();
            foreach (var g in Grenades.List) for (int i = 0; i < g.Max; i++) s = Ok(EconomyRules.BuyGrenade(s, g.Id));
            Assert.That(s.Grenades, Is.EqualTo(new GrenadeCounts(1, 1, 2)));
            Assert.That(s.Credits, Is.EqualTo(100_000 - Grenades.List.Sum(g => g.Cost * g.Max)));
            foreach (var g in Grenades.List) Assert.That(EconomyRules.BuyGrenade(s, g.Id).Ok, Is.False);
        }
        [Test] public void SemCreditoNaoCompraGranada() => Assert.That(EconomyRules.BuyGrenade(Rich(Grenades.Get(GrenadeId.Flash).Cost - 1), GrenadeId.Flash).Ok, Is.False);
        [Test] public void ConcluirAFaseGastaSoAsUsadas()
        {
            var s = Rich(); s.Grenades = new GrenadeCounts(1, 1, 2);
            var o = new LevelOutcome { Level = 0, Time = 60, Accuracy = 0.5f };
            Assert.That(EconomyRules.CompleteLevel(s, o, 5).Grenades, Is.EqualTo(s.Grenades));
            o.Grenades = new GrenadeCounts(1, 0, 1);
            Assert.That(EconomyRules.CompleteLevel(s, o, 5).Grenades, Is.EqualTo(new GrenadeCounts(0, 1, 1)));
        }

        // ------------------------------------------------ progressão
        private static LevelOutcome Out(int level, float time = 90, float accuracy = 0.5f) => new LevelOutcome { Level = level, Objectives = 300, Bounty = 100, LevelReward = 400, Time = time, Accuracy = accuracy };
        [Test] public void DesbloqueiaEmSequencia()
        {
            var s = SaveRules.NewSave();
            Assert.That(new[] { 0, 1 }.Select(l => EconomyRules.IsUnlocked(s, l)), Is.EqualTo(new[] { true, false }));
            s = EconomyRules.CompleteLevel(s, Out(0), 5);
            Assert.That(new[] { 0, 1, 2 }.Select(l => EconomyRules.IsUnlocked(s, l)), Is.EqualTo(new[] { true, true, false }));
        }
        [Test] public void NaoAceitaPularFase() { var s = SaveRules.NewSave(); Same(EconomyRules.CompleteLevel(s, Out(3), 5), s); }
        [Test] public void RepeticaoRendeMetadeENaoRegride()
        {
            var s = EconomyRules.CompleteLevel(EconomyRules.CompleteLevel(SaveRules.NewSave(), Out(0), 5), Out(1), 5);
            int before = s.Credits;
            var r = EconomyRules.RewardFor(s, Out(0));
            Assert.That((r.Total, r.FirstTime), Is.EqualTo((400, false)));
            s = EconomyRules.CompleteLevel(s, Out(0, 60, 0.2f), 5);
            Assert.That((s.Credits, s.Completed, s.Records[0].BestTime, s.Records[0].BestAccuracy), Is.EqualTo((before + 400, 2, 60f, 0.5f)));
        }
        [Test] public void AUltimaFaseNaoPassaDoTotal() => Assert.That(EconomyRules.CompleteLevel(Rich(completed: 4), Out(4), 5).Completed, Is.EqualTo(5));

        // ------------------------------------------------ coletes e escudo
        [Test] public void TrocaDeColeteSemPerderOOutro()
        {
            var s = Ok(EconomyRules.BuyGear(Ok(EconomyRules.BuyGear(Rich(99_999, 4), GearId.Vest)), GearId.Military));
            Assert.That(s.Gear, Is.EqualTo(new[] { GearId.Vest, GearId.Military }));
            Assert.That((s.Vest, s.Credits), Is.EqualTo((GearId.Military, 99_999 - Gears.Get(GearId.Vest).Cost - Gears.Get(GearId.Military).Cost)));
            Assert.That(Ok(EconomyRules.Wear(s, GearId.Vest, true)).Vest, Is.EqualTo(GearId.Vest));
            Assert.That(Ok(EconomyRules.Wear(s, GearId.Military, false)).Vest, Is.EqualTo(GearId.None));
            Assert.That(EconomyRules.BuyGear(s, GearId.Vest).Ok, Is.False);
        }
        [Test] public void EscudoEArmaPrincipalSeRevezam()
        {
            var s = Ok(EconomyRules.BuyGear(Ok(EconomyRules.BuyWeapon(Rich(99_999, 4), WeaponId.Carbine)), GearId.Shield));
            Assert.That((s.Shield, s.Primary), Is.EqualTo((true, WeaponId.None)));
            var back = Ok(EconomyRules.EquipWeapon(s, WeaponId.Carbine));
            Assert.That((back.Shield, back.Primary), Is.EqualTo((false, WeaponId.Carbine)));
            Assert.That(Ok(EconomyRules.EquipWeapon(s, WeaponId.Pistol)).Shield, Is.True);
        }
        [Test] public void ProtecaoRespeitaSaldoEFase()
        {
            Assert.That(EconomyRules.BuyGear(Rich(10, 4), GearId.Vest).Ok, Is.False);
            Assert.That(EconomyRules.BuyGear(Rich(99_999, 0), GearId.Military).Ok, Is.False);
            Assert.That(EconomyRules.Wear(Rich(), GearId.Shield, true).Ok, Is.False);
            Assert.That(Gears.List.All(g => g.RequiresLevel < 5), Is.True);
        }
        [Test] public void SaveDaProtecaoMigraEDescartaAdulterado()
        {
            var s = SaveRules.ParseSave(SaveRules.WriteSave(Ok(EconomyRules.BuyGear(Ok(EconomyRules.BuyGear(Rich(99_999, 4), GearId.Shield)), GearId.Vest))), 5);
            Assert.That(s.Gear, Is.EqualTo(new[] { GearId.Vest, GearId.Shield }));
            Assert.That((s.Vest, s.Shield, s.Primary), Is.EqualTo((GearId.Vest, true, WeaponId.None)));
            s = SaveRules.ParseSave("{\"version\":5,\"credits\":7,\"weapons\":[\"smg\"],\"primary\":\"smg\",\"completed\":1}", 5);
            Assert.That((s.Gear.Count, s.Vest, s.Shield, s.Primary), Is.EqualTo((0, GearId.None, false, WeaponId.Smg)));
            s = SaveRules.ParseSave("{\"version\":6,\"gear\":[\"vest\",\"tanque\"],\"vest\":\"military\",\"shield\":true,\"weapons\":[\"smg\"],\"primary\":\"smg\"}", 5);
            Assert.That((s.Gear.Count, s.Gear[0], s.Vest, s.Shield, s.Primary), Is.EqualTo((1, GearId.Vest, GearId.None, false, WeaponId.Smg)));
        }

        // ------------------------------------------------ save
        [Test] public void IdaEVoltaPreservaTudo()
        {
            var s = Ok(EconomyRules.BuyUpgrade(Ok(EconomyRules.BuyWeapon(Rich(), WeaponId.Carbine)), UpgradeId.Armor));
            s = EconomyRules.CompleteLevel(s, new LevelOutcome { Level = 2, Time = 61.37f, Accuracy = 0.123f }, 5);
            var back = SaveRules.ParseSave(SaveRules.WriteSave(s), 5);
            Same(back, s);
            Assert.That((back.Records[2].BestTime, back.Records[2].BestAccuracy), Is.EqualTo((61.37f, 0.123f)));
        }
        [TestCase(null)] [TestCase("")] [TestCase("{")] [TestCase("[]")] [TestCase("42")] [TestCase("null")] [TestCase("{\"version\":7,\"credits\":5}")] [TestCase("{\"credits\":5}")] [TestCase("{\"version\":6,\"credits\":5}x")]
        public void SobreviveALixoEVersoesFuturas(string raw) => Same(SaveRules.ParseSave(raw, 5), SaveRules.NewSave());
        [Test] public void SanitizaValoresAdulterados()
        {
            var s = SaveRules.ParseSave("{\"version\":2,\"credits\":-50,\"weapons\":[\"bazuca\",\"smg\",\"smg\"],\"primary\":\"marksman\",\"upgrades\":{\"armor\":99,\"foo\":3},\"completed\":42,\"records\":{\"0\":\"x\"}}", 5);
            Assert.That(s.Weapons, Is.EqualTo(new[] { WeaponId.Pistol, WeaponId.Knife, WeaponId.Smg }));
            Assert.That((s.Credits, s.Primary, s.Upgrades[UpgradeId.Armor], s.Completed, s.Records.Count), Is.EqualTo((0, WeaponId.None, 3, 5, 0)));
        }
        [Test] public void MigraAVersao1() => Assert.That(SaveRules.ParseSave("{\"version\":1,\"credits\":10,\"completed\":[0,1,3]}", 5).Completed, Is.EqualTo(2));
        [Test] public void MigraAVersao2SemPerderACompra()
        {
            var s = SaveRules.ParseSave("{\"version\":2,\"credits\":10,\"weapons\":[\"pistol\",\"smg\"],\"primary\":\"smg\",\"completed\":1}", 5);
            Assert.That((s.Primary, s.Sidearm, s.Melee), Is.EqualTo((WeaponId.Smg, WeaponId.Pistol, WeaponId.Knife)));
            Assert.That(s.Weapons, Is.EqualTo(new[] { WeaponId.Pistol, WeaponId.Knife, WeaponId.Smg }));
        }
        [Test] public void MigraAVersao3EGanhaAFaca()
        {
            var s = SaveRules.ParseSave("{\"version\":3,\"credits\":777,\"weapons\":[\"pistol\",\"revolver\",\"lmg\"],\"primary\":\"lmg\",\"sidearm\":\"revolver\",\"upgrades\":{\"armor\":2},\"completed\":4,\"records\":{}}", 5);
            var want = new SaveData { Version = SaveRules.SaveVersion, Credits = 777, Weapons = new List<WeaponId> { WeaponId.Pistol, WeaponId.Knife, WeaponId.Revolver, WeaponId.Lmg }, Primary = WeaponId.Lmg, Sidearm = WeaponId.Revolver, Completed = 4 };
            want.Upgrades[UpgradeId.Armor] = 2;
            Same(s, want);
        }
        [Test] public void MigraAVersao4ComOCintoVazio()
        {
            var s = SaveRules.ParseSave("{\"version\":4,\"credits\":321,\"weapons\":[\"pistol\",\"knife\",\"smg\",\"karambit\"],\"primary\":\"smg\",\"sidearm\":\"pistol\",\"melee\":\"karambit\",\"upgrades\":{\"reload\":1},\"completed\":2,\"records\":{\"0\":{\"bestTime\":90,\"bestAccuracy\":0.5}}}", 5);
            var want = new SaveData { Version = SaveRules.SaveVersion, Credits = 321, Weapons = new List<WeaponId> { WeaponId.Pistol, WeaponId.Knife, WeaponId.Smg, WeaponId.Karambit }, Primary = WeaponId.Smg, Melee = WeaponId.Karambit, Completed = 2 };
            want.Upgrades[UpgradeId.Reload] = 1; want.Records[0] = new LevelRecord { BestTime = 90, BestAccuracy = 0.5f };
            Same(s, want);
        }
        [Test] public void GranadasAdulteradasVoltamAoLimite() => Assert.That(SaveRules.ParseSave("{\"version\":6,\"grenades\":{\"frag\":99,\"smoke\":-1,\"flash\":\"x\",\"bomba\":3}}", 5).Grenades, Is.EqualTo(new GrenadeCounts(1, 0, 0)));
        [Test] public void NaoAceitaArmaNoEspacoErrado()
        {
            Assert.That(SaveRules.ParseSave("{\"version\":6,\"weapons\":[\"smg\"],\"melee\":\"smg\"}", 5).Melee, Is.EqualTo(WeaponId.Knife));
            Assert.That(SaveRules.ParseSave("{\"version\":3,\"weapons\":[\"smg\"],\"sidearm\":\"smg\"}", 5).Sidearm, Is.EqualTo(WeaponId.Pistol));
        }
        [Test] public void TodasAsArmasCabemNaCampanha() => Assert.That(Weapons.List.All(w => w.RequiresLevel < 5), Is.True);
    }
}
