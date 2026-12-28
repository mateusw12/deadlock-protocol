using System;
using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Abas no alto; as opções à esquerda e, à direita, o que a opção em foco faz. No vídeo, também a memória da placa.</summary>
    sealed class SettingsScreen : Screen
    {
        static readonly string[] Names = { "video", "sound", "controls", "keys", "game" };
        static readonly int[] Limits = { 0, 30, 45, 60, 75, 90, 120, 144, 165, 240 }; static readonly float[] Memory = { 0.85f, 1.7f, 2.6f, 4f };
        /// <summary>Mapas de sombra de cada ShadowLevel, em MB: sol e lâmpadas, 16 bits por ponto.</summary>
        static readonly float[] ShadowMb = { 0, 0, 2, 10, 40, 64 };
        /// <summary>Teto de textura de cada nível, em MB; os mesmos TextureMb de TierDef.</summary>
        static readonly float[] TextureMb = { 350, 900, 1500, 2700 };
        static int _last;
        readonly List<Button> _tabs = new List<Button>(); readonly VisualElement _side = Kit.Box("mode-row"), _page = Kit.Box("set-page"), _info = Kit.Box("set-info").Ghost(), _mem = Kit.Box("mem"), _memFill = Kit.Box("mem-fill"); readonly Label _infoName = Kit.Txt("", "h2"), _infoText = Kit.Txt("", "body lead"), _memText = Kit.Txt("", "body"); bool _told; ScrollView _body; int _tab; Label _say; readonly List<(KeyRow row, int slot, Button b)> _caps = new List<(KeyRow, int, Button)>();
        GameSettings S => Host.Settings; UiKeys Keys => Ui.Keys;

        public SettingsScreen(string tab) { if (tab != null) _last = Mathf.Max(0, Array.IndexOf(Names, tab)); El = Kit.Box("settings"); Build(_last); Keys.Changed += Paint; }
        void Build(int tab)
        {
            El.Clear(); _side.Clear(); _tabs.Clear();
            for (int i = 0; i < Names.Length; i++) { int k = i; var b = Kit.Press(() => Open(k), "mode-tab side-tab", Kit.Txt(Kit.Caps(Text.Get("set." + Names[i])), "mode-name")); b.RegisterCallback<FocusEvent>(e => Open(k)); _tabs.Add(b); _side.Add(b); }
            var v = Host.Video; _mem.Clear(); _mem.With(Kit.Txt(Text.Get("set.quality.mem"), "part"), Kit.Txt(v.Gpu, "mem-gpu"), Kit.Box("mem-bar", _memFill), _memText); _info.Clear(); _info.With(_infoName, _infoText, Kit.Box("grow"), _mem);
            El.With(Kit.Wall(Look.Art("menu")), Kit.Box("setup-frame", Kit.Top(Text.Get("menu.settings"), Ui.Pop, _side), Kit.Box("set-body", _page, _info), new Hints(("Enter", "A", "hint.select"), ("Esc", "B", "hint.back"), ("Q E", "LB RB", "hint.tabs")))); _tab = -1; Open(tab);
        }
        void Open(int i)
        {
            if (_tab == i) return; Keys.Stop(); _tab = _last = i; First = _tabs[i]; for (int k = 0; k < _tabs.Count; k++) _tabs[k].EnableInClassList("on", k == i);
            _page.Clear(); _caps.Clear(); _told = false; _info.Show(i != 3); _mem.Show(i == 0); Say("", ""); _body = Kit.Scroll("set-scroll"); _page.Add(_body); switch (i) { case 0: Video(); break; case 1: Sound(); break; case 2: Controls(); break; case 3: KeysTab(); break; default: Game(); break; }
        }
        public override void Tab(int d) { int n = (_tab + d + Names.Length) % Names.Length; UiRoot.Play(UiCue.Click); Open(n); _tabs[n].Focus(); }
        public override bool Back() { Ui.Pop(); return true; }
        public override void Leave() { Keys.Stop(); Keys.Changed -= Paint; }

        // ---- peças
        void Head(string key) => _body.Add(Kit.Txt(Text.Get(key), "part group"));
        void Say(string name, string note) { _infoName.text = string.IsNullOrEmpty(note) ? "" : Kit.Caps(name); _infoText.text = note ?? ""; }
        /// <summary>Foco ou mouse sobre a peça mostra a explicação dela à direita. A primeira da página já aparece.</summary>
        VisualElement Tell(VisualElement e, string name, string note) { e.RegisterCallback<FocusInEvent>(x => Say(name, note)); e.RegisterCallback<PointerEnterEvent>(x => Say(name, note)); if (!_told) { _told = true; Say(name, note); } return e; }
        VisualElement Line(string key, VisualElement control) { string name = Text.Get("set." + key), note = Text.Has("set." + key + ".note") ? Text.Get("set." + key + ".note") : null; var row = Tell(Kit.Row(name, null, control), name, note); _body.Add(row); return row; }
        void Toggle(string key, Func<GameSettings, bool> get, Action<GameSettings, bool> set) => Line(key, new Switch(get(S), v => Ui.Change(s => set(s, v))));
        void Slide(string key, float min, float max, float step, float now, Func<float, string> show, Action<GameSettings, float> set, bool live = true) => Line(key, new Range(min, max, step, now, show, (v, done) => { if (live || done) Ui.Change(s => set(s, v)); }));

        // ---- vídeo
        void Video()
        {
            var v = Host.Video; float gb = v.VramMb / 1024f; Head("set.mode"); var modes = Kit.Box("cards two");
            foreach (PerfMode m in new[] { PerfMode.Quality, PerfMode.Performance })
            {
                var q = m; string k = m == PerfMode.Quality ? "set.mode.quality" : "set.mode.performance"; var card = Kit.Press(null, "card mode", Kit.Txt(Kit.Caps(Text.Get(k)), "card-name")); Tell(card, Text.Get(k), Text.Get(k + ".text"));
                card.clicked += () => { Ui.Change(s => s.Mode = q); Mark(modes, card); }; card.EnableInClassList("on", S.Mode == m); modes.Add(card);
            }
            _body.Add(modes);

            Head("set.quality"); var tiers = Kit.Box("cards four");
            for (int i = 0; i < 4; i++)
            {
                var t = (QualityTier)i; bool over = gb > 0 && Memory[i] > gb; string key = "set.quality." + t.ToString().ToLowerInvariant(), tag = over ? Text.Get("set.quality.over") : t == v.Suggested ? Text.Get("set.quality.best") : " ";
                var card = Kit.Press(null, "card tier" + (over ? " over" : ""), Kit.Txt(Kit.Caps(Text.Get(key)), "card-name"), Kit.Txt(Text.Get("set.quality.gb", Gb(i)), "card-mem"), Kit.Txt(tag, "card-tag")); Tell(card, Text.Get("set.quality") + ": " + Text.Get(key), Text.Get(key + ".text"));
                card.clicked += () => { Ui.Change(s => s.Quality = t); Mark(tiers, card); Fill((int)t); }; card.EnableInClassList("on", S.Quality == t); tiers.Add(card);
            }
            _body.Add(tiers); Fill((int)S.Quality);
            Line("limit", new Stepper(Limits.Select(n => n == 0 ? Text.Get("set.limit.none") : n + " FPS").ToArray(), Mathf.Max(0, Array.IndexOf(Limits, S.FpsLimit)), i => Ui.Change(s => s.FpsLimit = Limits[i])));
            Toggle("vsync", s => s.VSync, (s, b) => s.VSync = b);

            Head("set.screen"); var sizes = new List<ScreenMode> { default }; sizes.AddRange(v.Modes); int at = Mathf.Max(0, sizes.FindIndex(m => m.Width == S.Width && m.Height == S.Height));
            Line("size", new Stepper(sizes.Select(m => m.Width == 0 ? Text.Get("set.size.native") : m.Width + " × " + m.Height).ToArray(), at, i => Ui.Change(s => { s.Width = sizes[i].Width; s.Height = sizes[i].Height; })));
            Toggle("fullscreen", s => s.Fullscreen, (s, b) => s.Fullscreen = b); Slide("scale", 0.5f, 1, 0.05f, S.Resolution, Num.Pct, (s, x) => s.Resolution = x, false); Toggle("auto", s => s.AutoResolution, (s, b) => s.AutoResolution = b);
            Head("set.image"); Slide("fov", 60, 100, 1, S.Fov, x => Mathf.RoundToInt(x) + "°", (s, x) => s.Fov = x);
            Line("textures", new Stepper(Levels<TextureLevel>(), (int)S.Textures, i => { Ui.Change(s => s.Textures = (TextureLevel)i); Fill((int)S.Quality); })); Details();
            Line("shadows", new Stepper(Levels<ShadowLevel>(), (int)S.Shadows, i => { Ui.Change(s => s.Shadows = (ShadowLevel)i); Fill((int)S.Quality); })); Line("weather", new Stepper(Levels<WeatherLevel>(), (int)S.Weather, i => Ui.Change(s => s.Weather = (WeatherLevel)i))); Toggle("dynamic", s => s.DynamicWeather, (s, b) => s.DynamicWeather = b);
            Toggle("reflections", s => s.Reflections, (s, b) => s.Reflections = b); Toggle("lens", s => s.LensDrops, (s, b) => s.LensDrops = b); Toggle("reduce", s => s.ReduceEffects, (s, b) => s.ReduceEffects = b); Toggle("blood", s => s.Blood, (s, b) => s.Blood = b); Toggle("fps", s => s.ShowFps, (s, b) => s.ShowFps = b);
        }
        void Details() => Line("detail", new Stepper(new[] { "low", "normal", "high" }.Select(k => Text.Get("set.detail." + k)).ToArray(), (int)S.Detail, i => Ui.Change(s => s.Detail = (DetailLevel)i)));
        static string[] Levels<T>() => Enum.GetNames(typeof(T)).Select(n => Text.Get("set.level." + n.ToLowerInvariant())).ToArray();
        static string Gb(int tier) => Num.Dec(Memory[tier], tier == 0 ? 2 : 1);
        /// <summary>Quanto o nível usa da memória da placa; sem a placa conhecida, a barra vale 4 GB.</summary>
        void Fill(int tier)
        {
            float gb = Host.Video.VramMb / 1024f, use = Memory[tier]; if (S.Shadows != ShadowLevel.Auto) use += (ShadowMb[(int)S.Shadows] - ShadowMb[tier + 2]) / 1024;
            if (S.Textures != TextureLevel.Auto) use += (TextureMb[(int)S.Textures - 1] - TextureMb[tier]) / 1024;
            bool over = gb > 0 && use > gb; _memFill.style.width = Length.Percent(100 * Mathf.Min(1, use / (gb > 0 ? gb : 4))); _mem.EnableInClassList("over", over);
            _memText.text = (gb > 0 ? Text.Get("set.quality.of", Num.Dec(use, 2), Num.Dec(gb, 1)) : Text.Get("set.quality.use", Num.Dec(use, 2))) + ".";
        }
        static void Mark(VisualElement row, VisualElement on) { foreach (var c in row.Children()) c.EnableInClassList("on", c == on); }

        void Sound()
        {
            Head("set.sound"); Slide("master", 0, 1, 0.05f, S.VolMaster, Num.Pct, (s, v) => s.VolMaster = v); Slide("sfx", 0, 1, 0.05f, S.VolSfx, Num.Pct, (s, v) => s.VolSfx = v); Slide("ambience", 0, 1, 0.05f, S.VolAmbience, Num.Pct, (s, v) => s.VolAmbience = v);
            Slide("music", 0, 1, 0.05f, S.VolMusic, Num.Pct, (s, v) => s.VolMusic = v); Slide("ui", 0, 1, 0.05f, S.VolUi, Num.Pct, (s, v) => s.VolUi = v); Toggle("subtitles", s => s.Subtitles, (s, b) => s.Subtitles = b);
        }
        void Controls()
        {
            Head("set.controls"); Slide("sensitivity", 0.1f, 4, 0.05f, S.Sensitivity, v => Num.Dec(v, 2), (s, v) => s.Sensitivity = v); Toggle("invert", s => s.InvertY, (s, b) => s.InvertY = b);
            string pad = null; if (Application.isPlaying && Gamepad.current != null) pad = Gamepad.current.displayName; Line("pad", Kit.Box("pad-state", new Icon("pad"), Kit.Txt(pad ?? Text.Get("set.pad.none"), "opt-value")).Ghost());
        }
        void Game()
        {
            Head("set.game"); Line("language", new Segment(new[] { "Português", "English" }, (int)S.Language, i => { Ui.Change(s => s.Language = (Language)i); int t = _tab; El.schedule.Execute(() => { Build(t); Focusing.First(El, First); }); }));
            Toggle("minimap", s => s.Minimap, (s, b) => s.Minimap = b);
        }

        // ---- teclas
        void KeysTab()
        {
            _say = Kit.Txt(Text.Get("keys.hint"), "keys-say"); _page.Insert(0, Kit.Box("keys-top", _say, Kit.Btn(Text.Get("keys.reset"), () => Ui.Confirm(Text.Get("keys.reset.title"), Text.Get("keys.reset.text"), Text.Get("keys.reset.yes"), () => { Keys.Reset(); Store(); _say.text = Text.Get("keys.reset.done"); }))));
            void Group(string key, List<KeyRow> rows)
            {
                _body.Add(Kit.Box("key-row key-head", Kit.Txt(Text.Get(key), "part"), Kit.Txt(Text.Get("keys.main"), "key-col"), Kit.Txt(Text.Get("keys.alt"), "key-col"), Kit.Txt(Text.Get("keys.pad"), "key-col")));
                foreach (var r in rows) { var line = Kit.Box("key-row", Kit.Txt(Text.Get(r.Label), "opt-name")); for (int s = 0; s < 3; s++) { if (r.At(s) < 0) { line.Add(Kit.Box("cap blank")); continue; } int slot = s; Button b = null; b = Kit.Press(() => Listen(r, slot, b), "cap", Kit.Txt("", "cap-text")); _caps.Add((r, s, b)); line.Add(b); } _body.Add(line); }
            }
            Group("keys.move", Keys.Move); Group("keys.combat", Keys.Combat); Group("keys.gear", Keys.Gear); Paint();
        }
        void Paint() { foreach (var (r, s, b) in _caps) { var n = Keys.Name(r, s); bool none = n == null && s == 0 && Keys.Name(r, 1) == null; b.Q<Label>().text = n ?? (none ? Text.Get("keys.none") : "–"); b.RemoveFromClassList("wait"); b.EnableInClassList("none", none); b.EnableInClassList("blank-cap", n == null && !none); } }
        void Listen(KeyRow r, int slot, Button b)
        {
            string name = Text.Get(r.Label); Paint(); b.Q<Label>().text = Text.Get("keys.press"); b.AddToClassList("wait"); _say.text = Text.Get("keys.listen", name);
            Keys.Listen(r, slot, (key, from) => { Paint(); if (key == null) { _say.text = Text.Get("keys.hint"); return; } Store(); _say.text = key == "" ? Text.Get("keys.cleared", name) : from != null ? Text.Get("keys.moved", key, Text.Get(from.Label), name) : Text.Get("keys.set", name, key); });
        }
        void Store() => Ui.Change(s => s.Bindings = Keys.Save());
    }
}
