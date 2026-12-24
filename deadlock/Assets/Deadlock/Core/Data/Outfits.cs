using System.Collections.Generic;
using System.Linq;

namespace Deadlock.Core
{
    /// <summary>Como se consegue uma farda. Money é dinheiro de verdade: aparece bloqueada e não há como liberar pelo jogo.</summary>
    public enum OutfitSource { Free, Goal, Coins, Money }
    public enum OutfitGoal { None, Matches, Wins, Kills, Heads }

    /// <summary>Farda de um time. Só muda a aparência; a cor que identifica o time continua em todas.</summary>
    public sealed class OutfitDef
    {
        public string Id; public SquadId Squad; public OutfitSource Source; public int Price; public OutfitGoal Goal; public int Amount;
    }

    public static class Outfits
    {
        public static readonly IReadOnlyList<OutfitDef> All = new[]
        {
            Free("police_standard", SquadId.Police),
            Coins("police_night", SquadId.Police, 1500), Coins("police_urban", SquadId.Police, 3000), Coins("police_winter", SquadId.Police, 5000),
            Earn("police_veteran", SquadId.Police, OutfitGoal.Wins, 25), Earn("police_marksman", SquadId.Police, OutfitGoal.Heads, 200),
            Paid("police_ceremony", SquadId.Police), Paid("police_blackgold", SquadId.Police),

            Free("rust_standard", SquadId.Rust),
            Coins("rust_mechanic", SquadId.Rust, 1500), Coins("rust_desert", SquadId.Rust, 3000), Coins("rust_winter", SquadId.Rust, 5000),
            Earn("rust_veteran", SquadId.Rust, OutfitGoal.Matches, 50), Earn("rust_reaper", SquadId.Rust, OutfitGoal.Kills, 1000),
            Paid("rust_chrome", SquadId.Rust), Paid("rust_warlord", SquadId.Rust),
        };

        public static OutfitDef Get(string id) => All.FirstOrDefault(o => o.Id == id);
        public static OutfitDef Standard(SquadId squad) => All.First(o => o.Squad == squad && o.Source == OutfitSource.Free);

        private static OutfitDef Free(string id, SquadId s) => new OutfitDef { Id = id, Squad = s };
        private static OutfitDef Coins(string id, SquadId s, int price) => new OutfitDef { Id = id, Squad = s, Source = OutfitSource.Coins, Price = price };
        private static OutfitDef Earn(string id, SquadId s, OutfitGoal goal, int amount) => new OutfitDef { Id = id, Squad = s, Source = OutfitSource.Goal, Goal = goal, Amount = amount };
        private static OutfitDef Paid(string id, SquadId s) => new OutfitDef { Id = id, Squad = s, Source = OutfitSource.Money };
    }
}
