using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.UI
{
    /// <summary>Cores que o código precisa e imagens por id. As mesmas cores estão em Theme.uss.</summary>
    public static class Look
    {
        public static readonly Color Night = C(0x0C0E10), Panel = C(0x15181B), High = C(0x262A2E), Line = C(0x575D62), White = C(0xF2F0EA), Soft = C(0xB4B7B8), Lamp = C(0xEDEAE0),
            Police = C(0x82B4E6), Rust = C(0xEB9748), Danger = C(0xF2594B), Money = C(0xA9CC83), Go = C(0x86BF5B);

        static Color C(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static Color Of(SquadId s) => s == SquadId.Police ? Police : Rust;
        public static SquadId Other(SquadId s) => s == SquadId.Police ? SquadId.Rust : SquadId.Police;
        public static Color Alpha(Color c, float a) { c.a = a; return c; }

        /// <summary>
        /// Imagens de fundo dos menus: "menu" e "mode_teams", "mode_bomb"... Troque os arquivos de Resources/DeadlockUi/Art (tools/unity/ui/KeyArt.cs os refaz)
        /// ou responda aqui com outra textura; nulo volta à do pacote.
        /// </summary>
        public static Func<string, Texture> ArtSource;
        public static Texture Art(string id) { var t = ArtSource?.Invoke(id); return t != null ? t : Resources.Load<Texture2D>("DeadlockUi/Art/" + id); }

        /// <summary>Time de corpo inteiro: o do host ou, sem ele, a arte do pacote.</summary>
        public static Texture Team(IUiHost h, SquadId q) { var t = h.TeamPhoto(q); return t != null ? t : Art(q == SquadId.Police ? "team_police" : "team_rust"); }
        /// <summary>Foto da fase: a do host ou, sem ela, o pátio de trens do pacote.</summary>
        public static Texture Shot(IUiHost h, string level) { var t = h.Photo(level); return t != null ? t : Art("yard"); }

        /// <summary>Fotos da fase para o carregamento; sem álbum, a única que houver.</summary>
        public static IReadOnlyList<Texture> Shots(IUiHost h, string level) { var a = h.Photos(level); return a != null && a.Count > 0 ? a : new[] { Shot(h, level) }; }

        /// <summary>Silhueta branca com alfa para o HUD e as listas. Troque para usar captura dos modelos; nulo volta à do pacote.</summary>
        public static Func<string, Texture2D> Silhouette;

        static readonly string[] WeaponIds = Lower<WeaponId>(), GrenadeIds = Lower<GrenadeId>(), GearIds = Lower<GearId>();
        static readonly Dictionary<string, Texture2D> Small = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>();

        static string[] Lower<T>() where T : Enum { var v = (T[])Enum.GetValues(typeof(T)); var s = new string[v.Length]; for (int i = 0; i < v.Length; i++) s[i] = v[i].ToString().ToLowerInvariant(); return s; }
        public static string Id(WeaponId id) => WeaponIds[(int)id];
        public static string Id(GrenadeId id) => GrenadeIds[(int)id];
        public static string Id(GearId id) => GearIds[(int)id];
        public static string Id(CauseId c) => c.Bomb ? "bomb" : c.Object ? "object" : c.Grenade != GrenadeId.None ? Id(c.Grenade) : Id(c.Weapon);

        public static Texture2D Shape(string id)
        {
            if (string.IsNullOrEmpty(id) || id == "none" || id == "bomb" || id == "object") return null;
            if (Small.TryGetValue(id, out var t)) return t;
            t = Silhouette?.Invoke(id); if (t == null) t = Resources.Load<Texture2D>("DeadlockUi/Weapons/" + id);
            return Small[id] = t;
        }
        /// <summary>Esqueça as silhuetas guardadas (depois de trocar Silhouette).</summary>
        public static void Forget() => Small.Clear();

        /// <summary>UiRoot aprende os nomes pelo host.</summary>
        internal static void Learn(IReadOnlyList<ItemVm> items)
        {
            if (items == null) return;
            foreach (var i in items) Names[i.Id] = i.Name;
        }
        public static string NameOf(string id) => id == "kit" ? Text.Get("buy.kit") : id == "nvg" ? Text.Get("buy.nvg") : id == "none" ? Text.Get("hud.empty") : Names.TryGetValue(id, out var n) ? n : id;
        public static string WeaponName(WeaponId id) => NameOf(Id(id));
        public static string GrenadeName(GrenadeId id) => NameOf(Id(id));

        /// <summary>Ícone de proteção, que não tem silhueta.</summary>
        public static string IconOf(string id) => id switch { "vest" => "vest", "military" => "helmet", "shield" => "riot", "kit" => "defuse", "nvg" => "nvg", _ => null };
    }
}
