using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.UI
{
    /// <summary>Cores que o código precisa e imagens por id. As mesmas cores estão em Theme.uss.</summary>
    public static class Look
    {
        public static readonly Color Night = C(0x1A2136), Panel = C(0x252E49), High = C(0x334063), Line = C(0x5E6E96), White = C(0xEEF2FA), Soft = C(0xB3BFD8), Lamp = C(0xFFD66B),
            Police = C(0x74B9FF), Rust = C(0xFF9A5C), Danger = C(0xFF6B78), Money = C(0x86E3A6);

        static Color C(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static Color Of(SquadId s) => s == SquadId.Police ? Police : Rust;
        public static SquadId Other(SquadId s) => s == SquadId.Police ? SquadId.Rust : SquadId.Police;
        public static Color Alpha(Color c, float a) { c.a = a; return c; }

        /// <summary>Silhueta branca com alfa para o HUD e as listas. Troque para usar captura dos modelos; nulo volta à do pacote.</summary>
        public static Func<string, Texture2D> Silhouette;

        static readonly string[] WeaponIds = Lower<WeaponId>(), GrenadeIds = Lower<GrenadeId>(), GearIds = Lower<GearId>();
        static readonly Dictionary<string, Texture2D> Small = new Dictionary<string, Texture2D>(), Large = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>();

        static string[] Lower<T>() where T : Enum { var v = (T[])Enum.GetValues(typeof(T)); var s = new string[v.Length]; for (int i = 0; i < v.Length; i++) s[i] = v[i].ToString().ToLowerInvariant(); return s; }
        public static string Id(WeaponId id) => WeaponIds[(int)id];
        public static string Id(GrenadeId id) => GrenadeIds[(int)id];
        public static string Id(GearId id) => GearIds[(int)id];
        public static string Id(CauseId c) => c.Bomb ? "bomb" : c.Grenade != GrenadeId.None ? Id(c.Grenade) : Id(c.Weapon);

        public static Texture2D Shape(string id)
        {
            if (string.IsNullOrEmpty(id) || id == "none" || id == "bomb") return null;
            if (Small.TryGetValue(id, out var t)) return t;
            t = Silhouette?.Invoke(id); if (t == null) t = Resources.Load<Texture2D>("DeadlockUi/Weapons/" + id);
            return Small[id] = t;
        }
        public static Texture2D BigShape(string id) { if (!Large.TryGetValue(id, out var t)) Large[id] = t = Resources.Load<Texture2D>("DeadlockUi/WeaponsLarge/" + id); return t; }
        /// <summary>Esqueça as silhuetas guardadas (depois de trocar Silhouette).</summary>
        public static void Forget() { Small.Clear(); Large.Clear(); }

        /// <summary>UiRoot aprende os nomes pela loja do host.</summary>
        internal static void Learn(ShopVm s)
        {
            if (s == null) return;
            foreach (var w in s.Weapons) Names[Id(w.Id)] = w.Name;
            foreach (var g in s.Grenades) Names[Id(g.Id)] = g.Name;
            foreach (var g in s.Gear) Names[Id(g.Id)] = g.Name;
        }
        public static string NameOf(string id) => id == "kit" ? Text.Get("buy.kit") : id == "none" ? Text.Get("hud.empty") : Names.TryGetValue(id, out var n) ? n : id;
        public static string WeaponName(WeaponId id) => NameOf(Id(id));
        public static string GrenadeName(GrenadeId id) => NameOf(Id(id));

        /// <summary>Ícone de proteção e de melhoria, que não têm silhueta.</summary>
        public static string IconOf(string id) => id switch { "vest" => "vest", "military" => "helmet", "shield" => "riot", "kit" => "defuse", "reserve" => "belt", "armor" => "plates", "mobility" => "speed", "reload" => "cycle", "vitality" => "pulse", "stability" => "level", _ => null };
    }
}
