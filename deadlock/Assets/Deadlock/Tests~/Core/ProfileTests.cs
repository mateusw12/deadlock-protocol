using System.Linq;
using Deadlock.Core;
using NUnit.Framework;

namespace Deadlock.Tests
{
    public class ProfileTests
    {
        private static MatchDone Win(int kills = 10, float seconds = 600) => new MatchDone { Outcome = 1, Kills = kills, Heads = 3, Skill = BotSkill.Normal, Seconds = seconds };

        [Test] public void PartidaPagaEVitoriaPagaMais()
        {
            var lose = Win(); lose.Outcome = -1; Assert.That(ProfileRules.Reward(Win()), Is.GreaterThan(ProfileRules.Reward(lose))); Assert.That(ProfileRules.Reward(lose), Is.GreaterThan(0));
        }
        [Test] public void PartidaRelampagoNaoPagaNemConta()
        {
            var p = new Profile(); Assert.That(ProfileRules.Finish(p, Win(seconds: 30)), Is.Zero); Assert.That(ProfileRules.Finish(p, Win(seconds: float.NaN)), Is.Zero); Assert.That(p.Matches + p.Coins + p.Wins, Is.Zero);
        }
        [Test] public void PremioTemTeto() => Assert.That(ProfileRules.Reward(Win(9999, 99999)), Is.EqualTo(ProfileRules.Reward(Win(40, 1200))));

        [Test] public void CompraGastaUmaVezSo()
        {
            var p = new Profile { Coins = 1600 }; Assert.That(ProfileRules.Wear(p, "police_night"), Is.False);
            Assert.That(ProfileRules.Buy(p, "police_night"), Is.True); Assert.That(p.Coins, Is.EqualTo(100));
            p.Coins = 9000; Assert.That(ProfileRules.Buy(p, "police_night"), Is.False); Assert.That(p.Coins, Is.EqualTo(9000));
            Assert.That(ProfileRules.Wear(p, "police_night"), Is.True); Assert.That(ProfileRules.Worn(p, SquadId.Police).Id, Is.EqualTo("police_night")); Assert.That(ProfileRules.Worn(p, SquadId.Rust).Id, Is.EqualTo("rust_standard"));
        }
        [Test] public void SemMoedasNaoCompra() { var p = new Profile { Coins = 10 }; Assert.That(ProfileRules.Buy(p, "rust_mechanic"), Is.False); Assert.That(p.Coins, Is.EqualTo(10)); }

        [Test] public void FardaDeDinheiroNuncaSaiPeloJogo()
        {
            var p = new Profile { Coins = ProfileRules.MaxCoins, Matches = 99999, Wins = 99999, Kills = 99999, Heads = 99999 };
            foreach (var o in Outfits.All.Where(o => o.Source == OutfitSource.Money))
            {
                p.Bought.Add(o.Id); p.Worn[o.Squad] = o.Id; Assert.That(ProfileRules.Buy(p, o.Id), Is.False); Assert.That(ProfileRules.Wear(p, o.Id), Is.False);
                Assert.That(ProfileRules.Worn(p, o.Squad).Source, Is.EqualTo(OutfitSource.Free)); Assert.That(ProfileRules.Parse(ProfileRules.Write(p)).Bought, Has.No.Member(o.Id));
            }
        }
        [Test] public void ObjetivoLiberaSozinho()
        {
            var p = new Profile { Wins = 24 }; var o = Outfits.Get("police_veteran"); Assert.That(ProfileRules.Has(p, o), Is.False); ProfileRules.Finish(p, Win()); Assert.That(ProfileRules.Has(p, o), Is.True); Assert.That(ProfileRules.Buy(p, o.Id), Is.False);
        }
        [Test] public void IdaEVolta()
        {
            var p = new Profile { Coins = 5000, Matches = 7, Wins = 3, Kills = 80, Heads = 12 }; ProfileRules.Buy(p, "rust_desert"); ProfileRules.Wear(p, "rust_desert"); var b = ProfileRules.Parse(ProfileRules.Write(p));
            Assert.That((b.Coins, b.Matches, b.Wins, b.Kills, b.Heads), Is.EqualTo((2000, 7, 3, 80, 12))); Assert.That(ProfileRules.Worn(b, SquadId.Rust).Id, Is.EqualTo("rust_desert"));
        }
        [TestCase(null)] [TestCase("")] [TestCase("{")] [TestCase("{\"version\":9,\"coins\":50}")] [TestCase("{\"version\":1,\"coins\":-5,\"bought\":[3,\"x\"],\"worn\":{\"police\":\"rust_standard\"}}")]
        public void ArquivoEstragadoViraPerfilNovo(string raw) => Assert.That(ProfileRules.Write(ProfileRules.Parse(raw)), Is.EqualTo(ProfileRules.Write(new Profile())));
        [Test] public void CadaTimeTemUmaComumEIdsNaoRepetem()
        {
            Assert.That(Outfits.All.Select(o => o.Id).Distinct().Count(), Is.EqualTo(Outfits.All.Count)); foreach (var s in new[] { SquadId.Police, SquadId.Rust }) Assert.That(Outfits.All.Count(o => o.Squad == s && o.Source == OutfitSource.Free), Is.EqualTo(1));
        }
    }
}
