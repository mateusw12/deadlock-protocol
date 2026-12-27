using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>Opções dos modos em rodadas, com compra e troca de lado.</summary>
    public abstract class RoundConfig : ModeConfig
    {
        /// <summary>Vitórias que fecham a partida; a troca de lado vem depois de WinRounds - 1 rodadas.</summary>
        public int WinRounds = BombRules.WinRounds;
        /// <summary>Segundos de rodada, fora a compra.</summary>
        public int RoundTime = (int)BombRules.LiveTime;
        public int StartMoney = BombRules.StartMoney;
        /// <summary>Lado em que o time do jogador começa.</summary>
        public Side Side = Side.Attack;
        /// <summary>Só bots; o jogador fica fora de campo.</summary>
        public bool Watch;
    }

    /// <summary>Rodadas sem bomba e sem renascer: leva quem derrubar o outro time ou tiver mais vivos no fim do tempo.</summary>
    public sealed class EliminationConfig : RoundConfig
    {
        public EliminationConfig Clone() => (EliminationConfig)MemberwiseClone();
    }

    public static class EliminationConfigRules
    {
        private const string Key = "elimination";

        /// <summary>Aceita qualquer coisa guardada e troca o que não serve pelo padrão.</summary>
        public static EliminationConfig Parse(string raw, int levels)
        {
            var o = new EliminationConfig();
            var d = Json.ParseObject(raw);
            if (d == null) return o;
            if (MatchConfigRules.Whole(d, "level", 0, levels - 1, out int level)) o.Level = level;
            if (Names.TryParse(d.Text("skill"), out BotSkill skill)) o.Skill = skill;
            if (d.Text("side") == "defense") o.Side = Side.Defense;
            o.FriendlyFire = d.Is("friendlyFire");
            RoundConfigRules.Read(d, o);
            return o;
        }

        public static EliminationConfig Load(ISaveStore store, int levels) => Parse(Storage.Read(store, Key), levels);
        public static bool Store(ISaveStore store, EliminationConfig c) => Storage.Write(store, Key, Write(c));
        public static string Write(EliminationConfig c)
        {
            var d = new JsonObject { ["mode"] = "elimination", ["level"] = c.Level, ["skill"] = Names.Of(c.Skill), ["side"] = Names.Of(c.Side), ["friendlyFire"] = c.FriendlyFire, ["watch"] = c.Watch };
            RoundConfigRules.Write(d, c);
            return Json.Write(d);
        }
    }

    public static class RoundConfigRules
    {
        public static readonly IReadOnlyList<int> WinRounds = new[] { 4, 7, 10, 13 };
        public static readonly IReadOnlyList<int> RoundTimes = new[] { 75, 105, 150 };
        public static readonly IReadOnlyList<int> StartMoney = new[] { 800, 2400, 9000 };
        internal static void Read(JsonObject d, RoundConfig o)
        {
            MatchConfigRules.ReadSizes(d, o, MatchConfigRules.MaxTeam);
            o.WinRounds = MatchConfigRules.Listed(d, "winRounds", WinRounds, o.WinRounds);
            o.RoundTime = MatchConfigRules.Listed(d, "roundTime", RoundTimes, o.RoundTime);
            o.StartMoney = MatchConfigRules.Listed(d, "startMoney", StartMoney, o.StartMoney);
        }
        internal static void Write(JsonObject d, RoundConfig c)
        {
            d["perTeam"] = c.PerTeam; d["rivals"] = c.Rivals; d["winRounds"] = c.WinRounds; d["roundTime"] = c.RoundTime; d["startMoney"] = c.StartMoney;
        }
    }

    public sealed class BombConfig : RoundConfig
    {
        public BombConfig Clone() => (BombConfig)MemberwiseClone();
    }

    public static class BombConfigRules
    {
        /// <summary>Cenários adaptados: Galpão 12 e Avenida do Relógio.</summary>
        public static readonly IReadOnlyList<int> BombLevels = new[] { 0, 2, 6, 7, 8 };
        private const string Key = "bomb";

        public static BombConfig DefaultBomb() => new BombConfig();

        /// <summary>Aceita qualquer coisa guardada e troca o que não serve pelo padrão.</summary>
        public static BombConfig ParseBomb(string raw)
        {
            var o = new BombConfig();
            var d = Json.ParseObject(raw);
            if (d == null) return o;
            if (d.Number("level", out double level)) foreach (int l in BombLevels) if (l == level) o.Level = l;
            if (Names.TryParse(d.Text("skill"), out BotSkill skill)) o.Skill = skill;
            if (d.Text("side") == "defense") o.Side = Side.Defense;
            o.FriendlyFire = d.Is("friendlyFire");
            RoundConfigRules.Read(d, o);
            return o;
        }

        public static BombConfig LoadBomb(ISaveStore store) => ParseBomb(Storage.Read(store, Key));
        public static bool StoreBomb(ISaveStore store, BombConfig c) => Storage.Write(store, Key, WriteBomb(c));
        public static string WriteBomb(BombConfig c)
        {
            var d = new JsonObject { ["mode"] = "bomb", ["level"] = c.Level, ["skill"] = Names.Of(c.Skill), ["side"] = Names.Of(c.Side), ["friendlyFire"] = c.FriendlyFire, ["watch"] = c.Watch };
            RoundConfigRules.Write(d, c);
            return Json.Write(d);
        }

        /// <summary>O cenário sem itens no chão: aqui munição e colete se compram.</summary>
        public static LevelDef BombLevel(LevelDef l, BotSkill skill, bool? team = null)
        {
            var o = MatchConfigRules.FreeLevel(l, skill, team);
            o.Pickups = new List<PickupDef>();
            return o;
        }
    }
}
