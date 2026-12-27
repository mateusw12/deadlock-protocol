using System;
using System.Collections.Generic;
using System.Globalization;
using Deadlock.Core;

namespace Deadlock.UI
{
    /// <summary>Textos da interface por chave. Tabelas em Texts.cs (interface) e TextsContent.cs (nomes do jogo em inglês).</summary>
    public static class Text
    {
        public static Language Language = Language.Pt;

        internal sealed class Table : Dictionary<string, string[]> { public void Add(string key, string pt, string en) => Add(key, new[] { pt, en }); }

        public static string Get(string key) => Texts.All.TryGetValue(key, out var t) ? t[(int)Language] : key;
        public static string Get(string key, object a) => string.Format(Get(key), a);
        public static string Get(string key, object a, object b) => string.Format(Get(key), a, b);
        public static string Get(string key, params object[] a) => string.Format(Get(key), a);
        public static bool Has(string key) => Texts.All.ContainsKey(key);

        /// <summary>Texto do jogo que chega em português: em inglês usa a tradução da chave, se houver.</summary>
        public static string Or(string key, string pt) => Language == Language.En && TextsContent.En.TryGetValue(key, out var en) ? en : pt;

        public static string Name(WeaponId id) => Look.WeaponName(id);
        public static string Name(GrenadeId id) => Look.GrenadeName(id);
        public static string Name(CauseId c) => c.Bomb ? Get("cause.bomb") : c.Object ? Get("cause.object") : c.Grenade != GrenadeId.None ? Name(c.Grenade) : Name(c.Weapon);
        public static string Name(SquadId id) => id == SquadId.Police ? Get("squad.police") : Get("squad.rust");
        public static string Name(PlayMode m) => Get("mode." + m);
        /// <summary>"5 contra 3" ou "8 jogadores".</summary>
        public static string Sizes(MatchSetup s) => s.Mode == PlayMode.FreeForAll ? Get("size.players", s.Players) : Get("size.teams", s.PerTeam, s.Rivals > 0 ? s.Rivals : s.PerTeam);
        /// <summary>Condição de vitória em poucas palavras.</summary>
        public static string Condition(MatchSetup s)
        {
            if (s.Mode == PlayMode.Bomb || s.Mode == PlayMode.Elimination) return Get("cond.rounds", s.WinRounds);
            if (s.Mode == PlayMode.Conquest) return Get("cond.points", Num.Fmt(s.Points));
            if (s.Minutes > 0 && s.KillLimit > 0) return Get("cond.both", s.Minutes, s.KillLimit);
            return s.KillLimit > 0 ? Get("cond.kills", s.KillLimit) : Get("cond.minutes", s.Minutes);
        }
        public static string LevelName(LevelVm l) => l == null ? "" : Or("level." + l.Id + ".name", l.Name);
        public static string LevelPlace(LevelVm l) => l == null ? "" : Or("level." + l.Id + ".place", l.Place);
    }

    /// <summary>Números como texto, guardados para o HUD não gerar lixo.</summary>
    public static class Num
    {
        static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR"), En = CultureInfo.GetCultureInfo("en-US");
        static readonly string[] Small = new string[1000];
        static readonly Dictionary<long, string> Cache = new Dictionary<long, string>();
        static CultureInfo Culture => Text.Language == Language.Pt ? Pt : En;

        public static string Int(int n) { if (n >= 0 && n < 1000) return Small[n] ??= n.ToString(CultureInfo.InvariantCulture); return Fmt(n); }
        /// <summary>Com separador de milhar.</summary>
        public static string Fmt(int n) => Keep(1, n, 0);
        public static string Fmt(float n) => Keep(1, (int)Math.Round(n), 0);
        public static string Pct(float v) => Keep(2, (int)Math.Round(v * 100), 0);
        public static string Metres(float m) => Keep(3, (int)Math.Round(m), 0);
        public static string Plus(int n) => Keep(4, n, 0);
        public static string Of(int a, int b) => Keep(5, a, b);
        /// <summary>1:47</summary>
        public static string Clock(float s) => Keep(6, (int)Math.Max(0, s), 0);
        public static string Secs(int s) => Keep(7, s, 0);
        /// <summary>Uma casa: 2,3 s.</summary>
        public static string Tenths(float s) => Keep(8, (int)Math.Ceiling(Math.Max(0, s) * 10), 0);
        public static string Reserve(int n) => Keep(9, n, 0);
        public static string Round(int n) => Keep(10, n, 0);
        public static string Dec(float v, int places) => v.ToString(places == 1 ? "0.0" : "0.00", Culture);
        public static string Missing(int n) => Keep(11, n, 0);
        public static string Versus(int a, int b) => Keep(12, a, b);
        public static void Clear() => Cache.Clear();

        static string Keep(int kind, int a, int b)
        {
            long k = ((long)kind << 56) ^ ((long)(b & 0xffff) << 33) ^ (uint)a;
            if (Cache.TryGetValue(k, out var s)) return s;
            if (Cache.Count > 6000) Cache.Clear();
            switch (kind)
            {
                case 1: s = a.ToString("N0", Culture); break;
                case 2: s = a + "%"; break;
                case 3: s = a + " m"; break;
                case 4: s = (a < 0 ? "–" : "+") + Math.Abs(a).ToString("N0", Culture); break;
                case 5: s = Text.Get("n.of", a, b); break;
                case 6: s = a / 60 + ":" + (a % 60).ToString("00"); break;
                case 7: s = a + " s"; break;
                case 8: s = (a / 10f).ToString("0.0", Culture) + " s"; break;
                case 9: s = "/ " + a; break;
                case 10: s = Text.Get("hud.round", a); break;
                case 12: s = Text.Get("sector.count", a, b); break;
                default: s = Text.Get("shop.missing", a.ToString("N0", Culture)); break;
            }
            return Cache[k] = s;
        }
    }
}
