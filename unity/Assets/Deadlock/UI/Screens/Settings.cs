using System;
using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    sealed class SettingsScreen : Screen
    {
        static readonly string[] Names = { "video", "sound", "controls", "keys", "game" }; static readonly string[] Icons = { "video", "sound", "mouse", "keys", "game" };
        static readonly int[] Limits = { 0, 75, 90, 120, 144, 165, 240 }; static readonly float[] Memory = { 0.85f, 1.7f, 2.6f, 3.5f };
        static int _last;
        readonly List<Button> _tabs = new List<Button>(); readonly VisualElement _side = Kit.Box("set-tabs"), _page = Kit.Box("set-page"); ScrollView _body; int _tab; Label _say; readonly List<(KeyRow row, int slot, Button b)> _caps = new List<(KeyRow, int, Button)>();
        GameSettings S => Host.Settings; UiKeys Keys => Ui.Keys;

        public SettingsScreen(string tab) { if (tab != null) _last = Mathf.Max(0, Array.IndexOf(Names, tab)); El = Kit.Box("settings"); Build(_last); Keys.Changed += Paint; }
        void Build(int tab)
        {
            El.Clear(); _side.Clear(); _tabs.Clear(); _side.Add(new Rail("tabs-rail", 0, true));
            for (int i = 0; i < Names.Length; i++) { int k = i; var b = Kit.Press(() => Open(k), "side-tab", Kit.Box("node"), new Icon(Icons[i]), Kit.Txt(Text.Get("set." + Names[i]), "side-text")); b.RegisterCallback<FocusEvent>(e => Open(k)); _tabs.Add(b); _side.Add(b); }
            El.With(Kit.Header(Text.Get("menu.settings"), Ui.Pop), Kit.Box("set-body", _side, _page)); _tab = -1; Open(tab);
        }
        void Open(int i)
        {
            if (_tab == i) return; Keys.Stop(); _tab = _last = i; First = _tabs[i]; for (int k = 0; k < _tabs.Count; k++) _tabs[k].EnableInClassList("on", k == i);
            _page.Clear(); _caps.Clear(); _body = Kit.Scroll("set-scroll"); _page.Add(_body); switch (i) { case 0: Video(); break; case 1: Sound(); break; case 2: Controls(); break; case 3: KeysTab(); break; default: Game(); break; }
        }
        public override void Tab(int d) { int n = (_tab + d + Names.Length) % Names.Length; UiRoot.Play(UiCue.Click); Open(n); _tabs[n].Focus(); }
        public override bool Back() { Ui.Pop(); return true; }
        public override void Leave() { Keys.Stop(); Keys.Changed -= Paint; }

        // ---- peças
        void Head(string key) => _body.Add(Kit.Txt(Text.Get(key), "h3 group"));
        void Toggle(string key, Func<GameSettings, bool> get, Action<GameSettings, bool> set) => _body.Add(Kit.Row(Text.Get("set." + key), Text.Has("set." + key + ".note") ? Text.Get("set." + key + ".note") : null, new Switch(get(S), v => Ui.Change(s => set(s, v)))));
        void Slide(string key, float min, float max, float step, float now, Func<float, string> show, Action<GameSettings, float> set, bool live = true) => _body.Add(Kit.Row(Text.Get("set." + key), Text.Has("set." + key + ".note") ? Text.Get("set." + key + ".note") : null, new Range(min, max, step, now, show, (v, done) => { if (live || done) Ui.Change(s => set(s, v)); })));

        // ---- vídeo
        void Video()
        {
            var v = Host.Video; Head("set.mode"); var modes = Kit.Box("cards two"); VisualElement limit = null;
            foreach (PerfMode m in new[] { PerfMode.Quality, PerfMode.Performance })
            {
                var q = m; string k = m == PerfMode.Quality ? "set.mode.quality" : "set.mode.performance"; var card = Kit.Press(null, "card mode", Kit.Box("card-top", Kit.Box("node"), Kit.Txt(Text.Get(k), "card-name")), Kit.Txt(Text.Get(k + ".text"), "card-text"));
                card.clicked += () => { Ui.Change(s => s.Mode = q); Mark(modes, card); limit.SetEnabled(q == PerfMode.Performance); }; card.EnableInClassList("on", S.Mode == m); modes.Add(card);
            }
            _body.Add(modes); limit = Kit.Row(Text.Get("set.limit"), Text.Get("set.limit.note"), new Stepper(Limits.Select(n => n == 0 ? Text.Get("set.limit.none") : n + " FPS").ToArray(), Mathf.Max(0, Array.IndexOf(Limits, S.FpsLimit)), i => Ui.Change(s => s.FpsLimit = Limits[i]))); limit.SetEnabled(S.Mode == PerfMode.Performance); _body.Add(limit);
            Toggle("vsync", s => s.VSync, (s, b) => s.VSync = b);

            _body.Add(Kit.Box("group-line", Kit.Txt(Text.Get("set.quality"), "h3 group"), Kit.Box("grow"), Kit.Txt(Text.Get("set.quality.gpu", v.Gpu, Num.Dec(v.VramMb / 1024f, 1)), "opt-note"))); var tiers = Kit.Box("cards four"); float gb = v.VramMb / 1024f;
            for (int i = 0; i < 4; i++)
            {
                var t = (QualityTier)i; bool over = gb > 0 && Memory[i] > gb; string tag = over ? Text.Get("set.quality.over") : t == v.Suggested ? Text.Get("set.quality.best") : " ";
                // A régua é a mesma nos quatro: a memória da placa, ou 4 GB se ela tiver menos.
                var card = Kit.Press(null, "card tier" + (over ? " over" : ""), Kit.Box("card-top", Kit.Box("node"), Kit.Txt(Text.Get("set.quality." + t.ToString().ToLowerInvariant()), "card-name")), new Rail("vram", Memory[i] / Mathf.Max(4f, gb)) { Smooth = true, Ghost = gb > 0 && gb < 4 ? gb / 4 : -1 }, Kit.Txt(Text.Get("set.quality.use", Num.Dec(Memory[i], Memory[i] == 0.85f ? 2 : 1)), "card-text"), Kit.Txt(tag, "card-tag"));
                card.clicked += () => { Ui.Change(s => s.Quality = t); Mark(tiers, card); }; card.EnableInClassList("on", S.Quality == t); tiers.Add(card);
            }
            _body.Add(tiers); _body.Add(Kit.Txt(Text.Get("set.quality.later"), "hint"));

            Head("set.screen"); var sizes = new List<ScreenMode> { default }; sizes.AddRange(v.Modes); int at = Mathf.Max(0, sizes.FindIndex(m => m.Width == S.Width && m.Height == S.Height));
            _body.Add(Kit.Row(Text.Get("set.size"), null, new Stepper(sizes.Select(m => m.Width == 0 ? Text.Get("set.size.native") : m.Width + " × " + m.Height).ToArray(), at, i => Ui.Change(s => { s.Width = sizes[i].Width; s.Height = sizes[i].Height; }))));
            Toggle("fullscreen", s => s.Fullscreen, (s, b) => s.Fullscreen = b); Slide("scale", 0.5f, 1, 0.05f, S.Resolution, Num.Pct, (s, x) => s.Resolution = x, false); Toggle("auto", s => s.AutoResolution, (s, b) => s.AutoResolution = b);
            Head("set.image"); Slide("fov", 60, 100, 1, S.Fov, x => Mathf.RoundToInt(x) + "°", (s, x) => s.Fov = x); Toggle("reduce", s => s.ReduceEffects, (s, b) => s.ReduceEffects = b); Toggle("blood", s => s.Blood, (s, b) => s.Blood = b); Toggle("fps", s => s.ShowFps, (s, b) => s.ShowFps = b);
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
            string pad = null; if (Application.isPlaying && Gamepad.current != null) pad = Gamepad.current.displayName; _body.Add(Kit.Row(Text.Get("set.pad"), Text.Get("set.pad.note"), Kit.Box("pad-state", new Icon("pad"), Kit.Txt(pad ?? Text.Get("set.pad.none"), "opt-value")).Ghost()));
        }
        void Game()
        {
            Head("set.game"); _body.Add(Kit.Row(Text.Get("set.language"), null, new Segment(new[] { "Português", "English" }, (int)S.Language, i => { Ui.Change(s => s.Language = (Language)i); int t = _tab; El.schedule.Execute(() => { Build(t); Focusing.First(El, First); }); })));
            Toggle("minimap", s => s.Minimap, (s, b) => s.Minimap = b);
            Head("set.progress"); _body.Add(Kit.Row(Text.Get("set.reset"), Text.Get("set.reset.note"), Kit.Btn(Text.Get("set.reset"), () => Ui.Confirm(Text.Get("set.reset.title"), Text.Get("set.reset.text"), Text.Get("set.reset"), () => { Host.ResetProgress(); Ui.Toast(Text.Get("set.reset.done")); }), "danger")));
        }

        // ---- teclas
        void KeysTab()
        {
            _say = Kit.Txt(Text.Get("keys.hint"), "keys-say"); _page.Insert(0, Kit.Box("keys-top", _say, Kit.Btn(Text.Get("keys.reset"), () => Ui.Confirm(Text.Get("keys.reset.title"), Text.Get("keys.reset.text"), Text.Get("keys.reset.yes"), () => { Keys.Reset(); Store(); _say.text = Text.Get("keys.reset.done"); }))));
            void Group(string key, List<KeyRow> rows)
            {
                _body.Add(Kit.Box("key-row key-head", Kit.Txt(Text.Get(key), "h3"), Kit.Txt(Text.Get("keys.main"), "key-col"), Kit.Txt(Text.Get("keys.alt"), "key-col"), Kit.Txt(Text.Get("keys.pad"), "key-col")));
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
