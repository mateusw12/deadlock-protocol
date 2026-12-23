using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>O que os dois modos por equipes têm em comum.</summary>
    public abstract class ModeConfig
    {
        /// <summary>Índice do cenário.</summary>
        public int Level;
        public BotSkill Skill = BotSkill.Normal;
        /// <summary>Ligado, tiro, faca e explosão também ferem quem é do mesmo time. Pode mudar no meio da partida.</summary>
        public bool FriendlyFire;
    }

    public sealed class MatchConfig : ModeConfig
    {
        /// <summary>Personagens em cada time, contando o jogador.</summary>
        public int PerTeam = 5;
        public int Minutes = 5;
        /// <summary>Time do jogador; os rivais ficam com o outro.</summary>
        public SquadId Squad = SquadId.Police;
        public MatchConfig Clone() => (MatchConfig)MemberwiseClone();
    }

    public static class MatchConfigRules
    {
        public static readonly IReadOnlyList<int> Minutes = new[] { 3, 5, 10, 15 };
        public static readonly IReadOnlyList<BotSkill> Skills = new[] { BotSkill.Easy, BotSkill.Normal, BotSkill.Hard, BotSkill.Extreme };
        public static string SkillLabel(BotSkill s) => s == BotSkill.Easy ? "Fácil" : s == BotSkill.Normal ? "Normal" : s == BotSkill.Hard ? "Difícil" : "Muito difícil";
        public const int MaxTeam = 8;
        private const string Key = "match";

        public static MatchConfig DefaultMatch() => new MatchConfig();

        /// <summary>Aceita qualquer coisa guardada e troca o que não serve pelo padrão.</summary>
        public static MatchConfig ParseMatch(string raw, int levels)
        {
            var o = new MatchConfig();
            var d = Json.ParseObject(raw);
            if (d == null) return o;
            if (Whole(d, "level", 0, levels - 1, out int level)) o.Level = level;
            if (Whole(d, "perTeam", 1, MaxTeam, out int perTeam)) o.PerTeam = perTeam;
            if (Whole(d, "minutes", 0, 60, out int minutes)) foreach (int m in Minutes) if (m == minutes) o.Minutes = m;
            if (Names.TryParse(d.Text("skill"), out BotSkill skill)) o.Skill = skill;
            if (Names.TryParse(d.Text("squad"), out SquadId squad)) o.Squad = squad;
            o.FriendlyFire = d.Is("friendlyFire");
            return o;
        }
        internal static bool Whole(JsonObject d, string key, int min, int max, out int value)
        {
            value = 0;
            if (!d.Number(key, out double v) || v != Math.Floor(v) || v < min || v > max) return false;
            value = (int)v;
            return true;
        }

        public static MatchConfig LoadMatch(ISaveStore store, int levels) => ParseMatch(Storage.Read(store, Key), levels);
        public static bool StoreMatch(ISaveStore store, MatchConfig c) => Storage.Write(store, Key, WriteMatch(c));
        public static string WriteMatch(MatchConfig c) => Json.Write(new JsonObject
        {
            ["level"] = c.Level, ["perTeam"] = c.PerTeam, ["minutes"] = c.Minutes, ["skill"] = Names.Of(c.Skill), ["squad"] = Names.Of(c.Squad), ["friendlyFire"] = c.FriendlyFire,
        });

        private static Difficulty DifficultyOf(BotSkill s)
        {
            switch (s)
            {
                case BotSkill.Easy: return new Difficulty { Reaction = 1.7f, Accuracy = 0.6f, Health = 1 };
                case BotSkill.Hard: return new Difficulty
                {
                    Reaction = 0.6f, Accuracy = 1.45f, Health = 1,
                    Doctrine = new Doctrine { Radio = 24, Suppress = 1.8f, Flank = 0.34f, Caution = 0.6f, NadeFrag = 1, NadeSmoke = 0, NadeFlash = 1, Regroup = true, Siege = false, PushMin = 14, PushMax = 24 },
                };
                case BotSkill.Extreme: return new Difficulty
                {
                    Reaction = 0.35f, Accuracy = 2, Health = 1,
                    Doctrine = new Doctrine { Radio = 34, Suppress = 2.6f, Flank = 0.5f, Caution = 0.75f, NadeFrag = 1, NadeSmoke = 1, NadeFlash = 2, Regroup = false, Siege = true, PushMin = 8, PushMax = 16 },
                };
                default: return new Difficulty();
            }
        }

        /// <summary>O cenário sem nada da campanha: portões abertos, sem objetivos, terminais nem inimigos marcados.</summary>
        public static LevelDef FreeLevel(LevelDef l, BotSkill skill)
        {
            var o = l.Clone();
            o.Spawns = new List<EnemySpawn>(); o.Objectives = new List<ObjectiveDef>(); o.Terminals = new List<TerminalDef>(); o.Gates = new List<GateDef>();
            o.Difficulty = DifficultyOf(skill);
            return o;
        }
    }
}
