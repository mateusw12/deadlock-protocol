using System.Collections.Generic;

namespace Deadlock.Core
{
    public sealed class BombConfig : ModeConfig
    {
        /// <summary>Lado em que o time do jogador começa.</summary>
        public Side Side = Side.Attack;
        /// <summary>Só bots; o jogador fica fora de campo.</summary>
        public bool Watch;
        public BombConfig Clone() => (BombConfig)MemberwiseClone();
    }

    public static class BombConfigRules
    {
        /// <summary>Cenários adaptados: Galpão 12 e Avenida do Relógio.</summary>
        public static readonly IReadOnlyList<int> BombLevels = new[] { 0, 2 };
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
            return o;
        }

        public static BombConfig LoadBomb(ISaveStore store) => ParseBomb(Storage.Read(store, Key));
        public static bool StoreBomb(ISaveStore store, BombConfig c) => Storage.Write(store, Key, WriteBomb(c));
        public static string WriteBomb(BombConfig c) => Json.Write(new JsonObject
        {
            ["mode"] = "bomb", ["level"] = c.Level, ["skill"] = Names.Of(c.Skill), ["side"] = Names.Of(c.Side), ["friendlyFire"] = c.FriendlyFire, ["watch"] = c.Watch,
        });

        /// <summary>O cenário sem nada da campanha e sem itens no chão: aqui munição e colete se compram.</summary>
        public static LevelDef BombLevel(LevelDef l, BotSkill skill)
        {
            var o = MatchConfigRules.FreeLevel(l, skill);
            o.Pickups = new List<PickupDef>();
            return o;
        }
    }
}
