using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using Deadlock.UI;
using CoreCredits = Deadlock.Core.Credits;
using PlayMode = Deadlock.UI.PlayMode;

namespace Deadlock.Game
{
    /// <summary>Liga a montagem da tela às regras: listas de opções, gravação e a simulação pronta para começar.</summary>
    public static class Setups
    {
        private const string LastKey = "last-mode", WeatherKey = "weather"; private static LevelDef[] _levels;
        public static LevelDef Level(int i) { _levels ??= Levels.All().ToArray(); return _levels[i < 0 || i >= _levels.Length ? 0 : i]; }
        public static LevelDef Level(string id) { Level(0); return _levels.FirstOrDefault(l => l.Id == id) ?? _levels[0]; }

        public static SetupVm Options()
        {
            Level(0); int[] team = Enumerable.Range(1, MatchConfigRules.MaxTeam).ToArray(), wins = RoundConfigRules.WinRounds.ToArray(), times = RoundConfigRules.RoundTimes.ToArray(), money = RoundConfigRules.StartMoney.ToArray();
            ModeVm Rounds(PlayMode m) => new ModeVm { Mode = m, PerTeam = team, WinRounds = wins, RoundTimes = times, StartMoney = money };
            return new SetupVm
            {
                Levels = _levels.Select(l => new LevelVm { Index = l.Index, Id = l.Id, Name = l.Name, Place = l.Place, Weathers = Climate.Of(l).Distinct().Select(k => (MatchWeather)((int)k + 1)).ToArray(), Description = l.Briefing, Bomb = BombConfigRules.BombLevels.Contains(l.Index), Conquest = ConquestRules.Fits(l), MaxPerTeam = ConquestRules.Fits(l) ? ConquestRules.MaxTeam : MatchConfigRules.SmallTeam }).ToList(),
                Modes = new[]
                {
                    new ModeVm { Mode = PlayMode.Teams, PerTeam = team, Minutes = MatchConfigRules.Minutes.ToArray(), KillLimits = MatchConfigRules.KillLimits.ToArray() }, Rounds(PlayMode.Bomb), Rounds(PlayMode.Elimination),
                    new ModeVm { Mode = PlayMode.FreeForAll, Players = Enumerable.Range(FreeForAllConfigRules.MinPlayers, FreeForAllConfigRules.MaxPlayers - FreeForAllConfigRules.MinPlayers + 1).ToArray(), Minutes = FreeForAllConfigRules.Minutes.ToArray(), KillLimits = FreeForAllConfigRules.KillLimits.ToArray() },
                    new ModeVm { Mode = PlayMode.Conquest, Available = _levels.Any(ConquestRules.Fits), PerTeam = Enumerable.Range(ConquestRules.MinTeam, ConquestRules.MaxTeam - ConquestRules.MinTeam + 1).ToArray(), Minutes = ConquestRules.Minutes.ToArray(), Points = ConquestRules.Points.ToArray() },
                },
            };
        }

        public static IReadOnlyList<UI.CreditGroup> Credits() => CoreCredits.All.Select(g => new UI.CreditGroup { Title = g.Title, Items = g.Items.Select(i => new UI.CreditItem { Name = i.Name, Note = i.Note, Licence = i.Licence }).ToList() }).ToList();

        // ---------------------------------------------------------------- gravação

        public static MatchSetup Load(ISaveStore store, PlayMode mode)
        {
            var s = Rules(store, mode); if (System.Enum.TryParse(Read(store, WeatherKey), out MatchWeather w)) s.Weather = w; return s;
        }

        private static MatchSetup Rules(ISaveStore store, PlayMode mode)
        {
            switch (mode)
            {
                case PlayMode.Bomb: return From(mode, BombConfigRules.LoadBomb(store));
                case PlayMode.Elimination: return From(mode, EliminationConfigRules.Load(store, Levels.Count));
                case PlayMode.FreeForAll: { var c = FreeForAllConfigRules.Load(store, Levels.Count); var s = From(mode, c); s.Players = c.Players; s.Minutes = c.Minutes; s.KillLimit = c.KillLimit; return s; }
                case PlayMode.Conquest: { var c = ConquestRules.Load(store, Levels.Count); var s = From(mode, c); s.Squad = c.Squad; s.Minutes = c.Minutes; s.Points = c.Points; return s; }
                default: { var c = MatchConfigRules.LoadMatch(store, Levels.Count); var s = From(PlayMode.Teams, c); s.Squad = c.Squad; s.Minutes = c.Minutes; s.KillLimit = c.KillLimit; return s; }
            }
        }

        public static PlayMode LastMode(ISaveStore store) => System.Enum.TryParse(Read(store, LastKey), out PlayMode m) && (m != PlayMode.Conquest || Levels.All().Any(ConquestRules.Fits)) ? m : PlayMode.Bomb;

        private static string Read(ISaveStore store, string key) { try { return store.Read(key)?.Trim('"'); } catch (System.Exception) { return null; } }

        public static void Save(ISaveStore store, MatchSetup s)
        {
            try { store.Write(LastKey, "\"" + s.Mode + "\""); store.Write(WeatherKey, "\"" + s.Weather + "\""); } catch (System.Exception) { }
            switch (Config(s))
            {
                case BombConfig c: BombConfigRules.StoreBomb(store, c); break;
                case EliminationConfig c: EliminationConfigRules.Store(store, c); break;
                case FreeForAllConfig c: FreeForAllConfigRules.Store(store, c); break;
                case ConquestConfig c: ConquestRules.Store(store, c); break;
                case MatchConfig c: MatchConfigRules.StoreMatch(store, c); break;
            }
        }

        private static MatchSetup From(PlayMode mode, ModeConfig c)
        {
            var s = new MatchSetup { Mode = mode, Level = c.Level, Skill = c.Skill, FriendlyFire = c.FriendlyFire, PerTeam = c.PerTeam, Rivals = c.SizeOf(1) };
            if (c is RoundConfig r) { s.WinRounds = r.WinRounds; s.RoundTime = r.RoundTime; s.StartMoney = r.StartMoney; s.Side = r.Side; }
            return s;
        }

        public static ModeConfig Config(MatchSetup s)
        {
            ModeConfig c; switch (s.Mode)
            {
                case PlayMode.Bomb: c = Rounds(new BombConfig(), s); break; case PlayMode.Elimination: c = Rounds(new EliminationConfig(), s); break;
                case PlayMode.FreeForAll: { var f = new FreeForAllConfig { Players = s.Players, Minutes = s.Minutes, KillLimit = s.KillLimit }; FreeForAllConfigRules.Bound(f); f.Level = s.Level; f.Skill = s.Skill; f.Sky = SkyOf(s.Weather); return f; }
                case PlayMode.Conquest: { var w = new ConquestConfig { Squad = s.Squad, Minutes = s.Minutes, Points = s.Points }; c = w; break; }
                default: { var m = new MatchConfig { Squad = s.Squad, Minutes = s.Minutes, KillLimit = s.KillLimit }; MatchConfigRules.Bound(m); c = m; break; }
            }
            c.Level = s.Level; c.Skill = s.Skill; c.FriendlyFire = s.FriendlyFire; int most = s.Mode == PlayMode.Conquest ? ConquestRules.MaxTeam : MatchConfigRules.TeamLimit(Level(s.Level)); c.PerTeam = System.Math.Min(s.PerTeam, most); c.Rivals = s.Rivals == s.PerTeam ? 0 : System.Math.Min(s.Rivals, most); c.Sky = SkyOf(s.Weather); return c;
        }
        // MatchWeather é o Dynamic seguido dos mesmos tempos de Sky.
        private static Sky? SkyOf(MatchWeather w) => w == MatchWeather.Dynamic ? (Sky?)null : (Sky)((int)w - 1);
        private static T Rounds<T>(T c, MatchSetup s) where T : RoundConfig { c.WinRounds = s.WinRounds; c.RoundTime = s.RoundTime; c.StartMoney = s.StartMoney; c.Side = s.Side; return c; }

        // ---------------------------------------------------------------- partida

        /// <summary>Só regras, sem motor: pode rodar fora da linha principal.</summary>
        public static Simulation Begin(MatchSetup s, LevelDef level, int seed, IReadOnlyDictionary<WeaponId, AttachmentId[]> kits = null)
        {
            var c = Config(s); var gear = new Loadout { Kits = kits };
            if (c is RoundConfig) { var o = ArsenalRules.Outfit(new string[0]); gear.Primary = o.Primary; gear.Sidearm = o.Sidearm; gear.Vest = o.Vest; gear.Grenades = o.Grenades; gear.Stats.StartArmor = 0; return new Simulation(BombConfigRules.BombLevel(level, s.Skill, MatchConfigRules.TeamPlay(c)), gear, seed, c); }
            gear.Primary = WeaponId.Smg; return new Simulation(MatchConfigRules.FreeLevel(level, s.Skill, MatchConfigRules.TeamPlay(c)), gear, seed, c);
        }
    }
}
