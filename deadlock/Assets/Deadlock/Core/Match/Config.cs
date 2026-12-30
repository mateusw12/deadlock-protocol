using System;
using System.Collections.Generic;

namespace Deadlock.Core
{
    /// <summary>O que todos os modos têm em comum. Modo novo: derivar daqui e entrar no switch da Simulation.</summary>
    public abstract class ModeConfig
    {
        /// <summary>Índice do cenário.</summary>
        public int Level;
        public BotSkill Skill = BotSkill.Normal;
        /// <summary>Ligado, tiro, faca e explosão também ferem quem é do mesmo time. Pode mudar no meio da partida.</summary>
        public bool FriendlyFire;
        /// <summary>Tempo fixo; nulo muda durante a partida.</summary>
        public Sky? Sky = Core.Sky.Clear;
        /// <summary>Personagens no time do jogador (0), contando ele. Os bots completam as vagas.</summary>
        public int PerTeam = 5;
        /// <summary>Personagens no time rival (1); 0 é o mesmo que PerTeam.</summary>
        public int Rivals;
        public int SizeOf(int team) => team == Teams.Player || Rivals == 0 ? PerTeam : Rivals;
    }

    public class MatchConfig : ModeConfig
    {
        /// <summary>Duração; 0 é sem limite.</summary>
        public int Minutes = 5;
        /// <summary>Abates que encerram a partida; 0 é sem limite. Um dos dois limites é obrigatório.</summary>
        public int KillLimit;
        /// <summary>Time do jogador; os rivais ficam com o outro.</summary>
        public SquadId Squad = SquadId.Police;
        public MatchConfig Clone() => (MatchConfig)MemberwiseClone();
    }

    /// <summary>Cada um por si: sem times, todos se ferem. Level, Skill, Minutes e KillLimit valem como no mata-mata; PerTeam, Rivals e Squad não contam.</summary>
    public sealed class FreeForAllConfig : MatchConfig
    {
        /// <summary>Participantes, contando o jogador.</summary>
        public int Players = 8;
        public FreeForAllConfig() { Minutes = 10; KillLimit = 30; FriendlyFire = true; }
    }

    public static class FreeForAllConfigRules
    {
        public static readonly IReadOnlyList<int> Minutes = new[] { 5, 10, 15, 0 };
        public static readonly IReadOnlyList<int> KillLimits = new[] { 0, 10, 20, 30, 50 };
        public const int MinPlayers = 2, MaxPlayers = 16;
        private const string Key = "ffa";

        /// <summary>Sem tempo nem abates a partida não acabaria: volta o tempo padrão. Fogo amigo não se desliga.</summary>
        public static void Bound(FreeForAllConfig c)
        {
            if (c.Minutes <= 0 && c.KillLimit <= 0) c.Minutes = new FreeForAllConfig().Minutes;
            c.Players = Math.Min(MaxPlayers, Math.Max(MinPlayers, c.Players));
            c.FriendlyFire = true;
        }

        /// <summary>Aceita qualquer coisa guardada e troca o que não serve pelo padrão.</summary>
        public static FreeForAllConfig Parse(string raw, int levels)
        {
            var o = new FreeForAllConfig();
            var d = Json.ParseObject(raw);
            if (d == null) return o;
            if (MatchConfigRules.Whole(d, "level", 0, levels - 1, out int level)) o.Level = level;
            if (MatchConfigRules.Whole(d, "players", MinPlayers, MaxPlayers, out int players)) o.Players = players;
            o.Minutes = MatchConfigRules.Listed(d, "minutes", Minutes, o.Minutes);
            o.KillLimit = MatchConfigRules.Listed(d, "killLimit", KillLimits, o.KillLimit);
            if (Names.TryParse(d.Text("skill"), out BotSkill skill)) o.Skill = skill;
            Bound(o);
            return o;
        }

        public static FreeForAllConfig Load(ISaveStore store, int levels) => Parse(Storage.Read(store, Key), levels);
        public static bool Store(ISaveStore store, FreeForAllConfig c) => Storage.Write(store, Key, Write(c));
        public static string Write(FreeForAllConfig c) => Json.Write(new JsonObject
        {
            ["mode"] = "ffa", ["level"] = c.Level, ["players"] = c.Players, ["minutes"] = c.Minutes, ["killLimit"] = c.KillLimit, ["skill"] = Names.Of(c.Skill),
        });
    }

    public static class MatchConfigRules
    {
        public static readonly IReadOnlyList<int> Minutes = new[] { 3, 5, 10, 15, 0 };
        public static readonly IReadOnlyList<int> KillLimits = new[] { 0, 25, 50, 75, 100 };
        public static readonly IReadOnlyList<BotSkill> Skills = new[] { BotSkill.Easy, BotSkill.Normal, BotSkill.Hard, BotSkill.Extreme };
        public static string SkillLabel(BotSkill s) => s == BotSkill.Easy ? "Fácil" : s == BotSkill.Normal ? "Normal" : s == BotSkill.Hard ? "Difícil" : "Muito difícil";
        /// <summary>Maior time fora da Conquista: SmallTeam nos mapas comuns, MaxTeam nos grandes.</summary>
        public const int SmallTeam = 10, MaxTeam = 16;
        /// <summary>Maior time que o cenário comporta fora da Conquista.</summary>
        public static int TeamLimit(LevelDef l) => ConquestRules.Fits(l) ? MaxTeam : SmallTeam;
        private const string Key = "match";

        public static MatchConfig DefaultMatch() => new MatchConfig();

        /// <summary>Aceita qualquer coisa guardada e troca o que não serve pelo padrão.</summary>
        public static MatchConfig ParseMatch(string raw, int levels)
        {
            var o = new MatchConfig();
            var d = Json.ParseObject(raw);
            if (d == null) return o;
            if (Whole(d, "level", 0, levels - 1, out int level)) o.Level = level;
            ReadSizes(d, o, MaxTeam);
            o.Minutes = Listed(d, "minutes", Minutes, o.Minutes);
            o.KillLimit = Listed(d, "killLimit", KillLimits, o.KillLimit);
            Bound(o);
            if (Names.TryParse(d.Text("skill"), out BotSkill skill)) o.Skill = skill;
            if (Names.TryParse(d.Text("squad"), out SquadId squad)) o.Squad = squad;
            o.FriendlyFire = d.Is("friendlyFire");
            return o;
        }
        /// <summary>Sem tempo nem abates a partida não acabaria: volta o tempo padrão.</summary>
        public static void Bound(MatchConfig c) { if (c.Minutes <= 0 && c.KillLimit <= 0) c.Minutes = DefaultMatch().Minutes; }
        internal static void ReadSizes(JsonObject d, ModeConfig o, int max)
        {
            if (Whole(d, "perTeam", 1, max, out int perTeam)) o.PerTeam = perTeam;
            if (Whole(d, "rivals", 1, max, out int rivals)) o.Rivals = rivals;
        }
        /// <summary>O número guardado, se estiver entre as opções.</summary>
        internal static int Listed(JsonObject d, string key, IReadOnlyList<int> options, int fallback)
        {
            if (Whole(d, key, 0, int.MaxValue, out int v)) foreach (int o in options) if (o == v) return v;
            return fallback;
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
            ["level"] = c.Level, ["perTeam"] = c.PerTeam, ["rivals"] = c.Rivals, ["minutes"] = c.Minutes, ["killLimit"] = c.KillLimit, ["skill"] = Names.Of(c.Skill), ["squad"] = Names.Of(c.Squad), ["friendlyFire"] = c.FriendlyFire,
        });

        private static Difficulty DifficultyOf(BotSkill s)
        {
            switch (s)
            {
                case BotSkill.Easy: return new Difficulty { Reaction = 1.7f, Accuracy = 0.6f, Health = 1 };
                case BotSkill.Hard: return new Difficulty
                {
                    Reaction = 0.6f, Accuracy = 1.45f, Health = 1,
                    Doctrine = new Doctrine { Radio = 24, Suppress = 1.8f, Flank = 0.34f, Caution = 0.7f, NadeFrag = 1, NadeSmoke = 0, NadeFlash = 1, Regroup = true, Siege = false, PushMin = 14, PushMax = 24 },
                };
                case BotSkill.Extreme: return new Difficulty
                {
                    Reaction = 0.35f, Accuracy = 2, Health = 1,
                    Doctrine = new Doctrine { Radio = 34, Suppress = 2.6f, Flank = 0.5f, Caution = 0.85f, NadeFrag = 1, NadeSmoke = 1, NadeFlash = 2, Regroup = false, Siege = true, PushMin = 8, PushMax = 16 },
                };
                default: return new Difficulty();
            }
        }

        /// <summary>Tática de equipe: sempre no Muito difícil; no Difícil, só nos modos em que o time luta por um objetivo comum sem a bomba. No resto cada bot joga do seu jeito.</summary>
        public static bool TeamPlay(ModeConfig c) => !(c is FreeForAllConfig) && (c.Skill == BotSkill.Extreme || (c.Skill == BotSkill.Hard && (c is EliminationConfig || c is ConquestConfig)));

        /// <summary>O cenário com a dificuldade dos bots escolhida. `team`: tática de equipe (TeamPlay); nulo é só no Muito difícil.</summary>
        public static LevelDef FreeLevel(LevelDef l, BotSkill skill, bool? team = null)
        {
            var o = l.Clone();
            o.Difficulty = DifficultyOf(skill);
            if (o.Difficulty.Doctrine != null) o.Difficulty.Doctrine.Team = team ?? skill == BotSkill.Extreme;
            return o;
        }
    }
}
