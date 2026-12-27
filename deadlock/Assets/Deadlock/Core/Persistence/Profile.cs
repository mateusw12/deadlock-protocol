using System;
using System.Collections.Generic;
using System.Linq;

namespace Deadlock.Core
{
    /// <summary>O que a pessoa junta entre partidas: moedas, números e fardas. Não tem relação com o dinheiro da Bomba.</summary>
    public sealed class Profile
    {
        public int Coins, Matches, Wins, Kills, Heads;
        /// <summary>Só as compradas; as de objetivo saem dos números.</summary>
        public readonly HashSet<string> Bought = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>Farda vestida em cada time; sem entrada, a comum.</summary>
        public readonly Dictionary<SquadId, string> Worn = new Dictionary<SquadId, string>();
        /// <summary>Acessórios comprados e o que vai em cada arma.</summary>
        public readonly HashSet<AttachmentId> Parts = new HashSet<AttachmentId>();
        public readonly Dictionary<WeaponId, AttachmentId[]> Kits = new Dictionary<WeaponId, AttachmentId[]>();
    }

    /// <summary>Partida que chegou ao fim. Outcome: 1 vitória, 0 empate, -1 derrota.</summary>
    public struct MatchDone { public int Outcome, Kills, Heads; public BotSkill Skill; public float Seconds; }

    public static class ProfileRules
    {
        public const string Key = "profile";
        public const int Version = 1, MaxCoins = 9999999;
        /// <summary>Partida mais curta que isto não paga, para não render ficar repetindo partida de um minuto.</summary>
        public const float MinSeconds = 60;
        private static readonly float[] Bonus = { 0.8f, 1f, 1.25f, 1.5f };

        // ---- ganho

        /// <summary>Por minuto jogado, por abate e por vitória. O tempo e os abates têm teto; partida longa não vira fábrica de moeda.</summary>
        public static int Reward(in MatchDone m)
        {
            if (!(m.Seconds >= MinSeconds)) return 0;
            float minutes = Math.Min(m.Seconds / 60, 20), raw = 8 * minutes + 4 * Math.Min(Math.Max(0, m.Kills), 40) + 2 * Math.Min(Math.Max(0, m.Heads), 40) + (m.Outcome > 0 ? 80 : m.Outcome == 0 ? 30 : 0);
            return (int)Math.Round(raw * Bonus[Math.Max(0, Math.Min(Bonus.Length - 1, (int)m.Skill))]);
        }

        /// <summary>Soma a partida e devolve as moedas ganhas.</summary>
        public static int Finish(Profile p, in MatchDone m)
        {
            int coins = Reward(m); if (coins == 0) return 0;
            p.Coins = Add(p.Coins, coins); p.Matches = Add(p.Matches, 1); if (m.Outcome > 0) p.Wins = Add(p.Wins, 1);
            p.Kills = Add(p.Kills, Math.Max(0, m.Kills)); p.Heads = Add(p.Heads, Math.Max(0, m.Heads)); return coins;
        }
        private static int Add(int a, int b) => (int)Math.Min(MaxCoins, (long)a + b);

        // ---- fardas

        public static int Progress(Profile p, OutfitGoal goal) => goal switch { OutfitGoal.Matches => p.Matches, OutfitGoal.Wins => p.Wins, OutfitGoal.Kills => p.Kills, OutfitGoal.Heads => p.Heads, _ => 0 };

        public static bool Has(Profile p, OutfitDef o) => o != null && o.Source switch
        {
            OutfitSource.Free => true, OutfitSource.Goal => Progress(p, o.Goal) >= o.Amount, OutfitSource.Coins => p.Bought.Contains(o.Id), _ => false,
        };

        public static bool Buy(Profile p, string id)
        {
            var o = Outfits.Get(id); if (o == null || o.Source != OutfitSource.Coins || Has(p, o) || p.Coins < o.Price) return false;
            p.Coins -= o.Price; p.Bought.Add(o.Id); return true;
        }

        public static bool Wear(Profile p, string id) { var o = Outfits.Get(id); if (!Has(p, o)) return false; p.Worn[o.Squad] = o.Id; return true; }

        public static OutfitDef Worn(Profile p, SquadId squad)
        {
            var o = p.Worn.TryGetValue(squad, out var id) ? Outfits.Get(id) : null; return o != null && o.Squad == squad && Has(p, o) ? o : Outfits.Standard(squad);
        }

        // ---- acessórios

        public static bool Buy(Profile p, AttachmentId id)
        {
            var a = Attachments.Get(id); if (a == null || p.Parts.Contains(id) || p.Coins < a.Price) return false;
            p.Coins -= a.Price; p.Parts.Add(id); return true;
        }

        /// <summary>Põe ou tira um acessório comprado. Pôr troca o que estiver no mesmo encaixe; com a arma cheia, não entra.</summary>
        public static bool Fit(Profile p, WeaponId weapon, AttachmentId id, bool on)
        {
            var a = Attachments.Get(id); if (a == null || !p.Parts.Contains(id)) return false;
            var now = p.Kits.TryGetValue(weapon, out var k) ? k : new AttachmentId[0]; var rest = now.Where(o => on ? Attachments.Get(o).Slot != a.Slot : o != id).ToList(); if (on) rest.Add(id);
            var next = AttachmentRules.Clean(weapon, rest); if (next.Length != rest.Count) return false;
            if (next.Length > 0) p.Kits[weapon] = next; else p.Kits.Remove(weapon); return true;
        }

        // ---- gravação

        /// <summary>Campo ausente ou estragado fica no padrão; farda desconhecida, de dinheiro ou não conquistada é descartada.</summary>
        public static Profile Parse(string raw)
        {
            var p = new Profile(); var d = Json.ParseObject(raw); if (d == null || !d.Number("version", out double version) || version != Version) return p;
            int I(string key) => d.Number(key, out double v) ? (int)Math.Max(0, Math.Min(MaxCoins, Math.Floor(v))) : 0;
            p.Coins = I("coins"); p.Matches = I("matches"); p.Wins = I("wins"); p.Kills = I("kills"); p.Heads = I("heads");
            foreach (var id in (d.List("bought") ?? new List<object>()).OfType<string>()) if (Outfits.Get(id)?.Source == OutfitSource.Coins) p.Bought.Add(id);
            foreach (SquadId squad in Enum.GetValues(typeof(SquadId))) { string id = d.Obj("worn")?.Text(Names.Of(squad)); if (Outfits.Get(id)?.Squad == squad) Wear(p, id); }
            foreach (var id in (d.List("parts") ?? new List<object>()).OfType<string>()) if (Names.TryParse(id, out AttachmentId part)) p.Parts.Add(part);
            foreach (var w in Weapons.All) foreach (var id in (d.Obj("kits")?.List(Names.Of(w.Id)) ?? new List<object>()).OfType<string>()) if (Names.TryParse(id, out AttachmentId part)) Fit(p, w.Id, part, true);
            return p;
        }

        public static string Write(Profile p)
        {
            var kits = new JsonObject(); foreach (var w in Weapons.All) if (p.Kits.TryGetValue(w.Id, out var kit)) kits[Names.Of(w.Id)] = kit.Select(Names.Of).Cast<object>().ToList();
            var worn = new JsonObject(); foreach (var w in p.Worn) worn[Names.Of(w.Key)] = w.Value;
            return Json.Write(new JsonObject { ["version"] = Version, ["coins"] = p.Coins, ["matches"] = p.Matches, ["wins"] = p.Wins, ["kills"] = p.Kills, ["heads"] = p.Heads, ["bought"] = p.Bought.OrderBy(x => x, StringComparer.Ordinal).Cast<object>().ToList(), ["worn"] = worn, ["parts"] = p.Parts.OrderBy(x => x).Select(Names.Of).Cast<object>().ToList(), ["kits"] = kits });
        }

        public static Profile Load(ISaveStore store) => Parse(Storage.Read(store, Key));
        public static bool Store(ISaveStore store, Profile p) => Storage.Write(store, Key, Write(p));
    }
}
