using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Imagens de tela cheia que se revezam, cada uma se aproximando devagar.</summary>
    sealed class Slides
    {
        const float Each = 5, Drift = 0.05f; readonly VisualElement[] _shots; float _t; int _at;
        public readonly VisualElement El = Kit.Box("splash-show").Ghost();
        public Slides(System.Collections.Generic.IReadOnlyList<Texture> art)
        {
            _shots = new VisualElement[art.Count]; for (int i = 0; i < _shots.Length; i++) El.Add(_shots[i] = Kit.Picture(art[i], "splash-shot")); _shots[0].AddToClassList("in");
        }
        public void Tick(float dt, bool still)
        {
            _t += dt; int at = (int)(_t / Each) % _shots.Length; if (at != _at) { _shots[_at].RemoveFromClassList("in"); _shots[at].AddToClassList("in"); _at = at; }
            if (!still) _shots[_at].style.scale = new Scale(Vector3.one * (1 + Drift * (_t % Each) / Each));
        }
    }

    /// <summary>Abertura: primeiro só a marca, no preto; depois as artes do jogo se revezam ao fundo. A barra mostra a leitura do que é comum a todas as partidas. Pronto, qualquer tecla passa.</summary>
    sealed class SplashScreen : Screen
    {
        /// <summary>Segundos em que a marca fica sozinha na tela. Uma tecla pula.</summary>
        const float Alone = 2.6f;
        static readonly string[] Art = { "menu", "mode_teams", "mode_conquest", "mode_bomb", "mode_elimination", "mode_freeforall" };
        readonly Rail _rail = new Rail("splash-rail") { Smooth = true }; readonly VisualElement _words; readonly Label _what = Kit.Txt("", "splash-what"); readonly Slides _show = new Slides(Array.ConvertAll(Art, Look.Art)); readonly VisualElement _intro = Kit.Box("splash-intro", Kit.Picture(Look.Art("logo_stacked"), "splash-logo")).Ghost(); float _t; bool _gone, _ready, _open;
        public SplashScreen(bool loading)
        {
            var go = Kit.Press(Go, "splash-go", Kit.Txt(Text.Get("splash.press"), "splash-press"));
            _words = Kit.Box("splash-words", Kit.Wordmark(), Kit.Txt(Text.Get("splash.line"), "splash-line")).Ghost();
            El = Kit.Box("splash", _show.El, new Veil("menu-left-veil", false, 0.82f, 0.42f), new Veil("menu-bottom-veil", true, 0.92f, 0.5f), _words, go, _intro, _what, _rail); First = go; El.RegisterCallback<PointerDownEvent>(e => Go()); if (!loading) Ready();
        }
        public void Progress(float k, string what) { _rail.Value = k; _what.text = what; }
        public void Ready() { _ready = true; Progress(1, ""); }
        void Go() { if (!_open) { Open(); return; } if (_gone || !_ready) return; _gone = true; Ui.ShowMenu(); }
        void Open() { _open = true; _t = 0; _intro.AddToClassList("out"); }
        public override void Tick(float dt)
        {
            bool still = Host.Settings.ReduceEffects; _t += dt; if (!_open) { _intro.EnableInClassList("in", _t > 0.1f); if (_t > Alone) Open(); }
            _words.EnableInClassList("in", _open && (still || _t > 0.35f)); First.EnableInClassList("in", _open && _ready && (still || _t > 0.8f));
            if (_open) _show.Tick(dt, still);
            if (_t > 0.3f && Application.isPlaying && !_gone && ((Keyboard.current?.anyKey.wasPressedThisFrame ?? false) || (Gamepad.current?.startButton.wasPressedThisFrame ?? false) || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false))) Go();
        }
    }

    /// <summary>Lista à esquerda, arte cheia ao fundo e modos em cartões embaixo. O primeiro cartão repete a última partida.</summary>
    sealed class MenuScreen : Screen
    {
        public MenuScreen()
        {
            var setup = Host.Setup; var last = Host.LastMatch; var level = setup.Levels[Mathf.Clamp(last.Level, 0, setup.Levels.Count - 1)];
            Button Item(string key, Action run) => Kit.Item(Text.Get(key), run);
            First = Item("menu.play", () => Ui.ShowSetup()); var lan = Item("menu.lan", Ui.OpenLan); if (!setup.Lan) { lan.Add(Kit.Txt(Text.Get("mode.soon"), "item-soon")); lan.AddToClassList("soon"); lan.SetEnabled(false); }
            var list = Kit.Box("menu-list", First, lan, Item("menu.arsenal", Ui.OpenArsenal), Item("menu.outfits", Ui.OpenOutfits), Item("menu.settings", () => Ui.OpenSettings()), Item("menu.credits", Ui.OpenCredits),
                Item("menu.quit", () => Ui.Confirm(Text.Get("menu.quit.title"), Text.Get("menu.quit.text"), Text.Get("menu.quit.yes"), Host.QuitGame)));

            var row = Kit.Box("tiles"); row.Add(Tile(last.Mode, true, Text.LevelName(level) + ", " + Text.Sizes(last).ToLowerInvariant()));
            foreach (var m in setup.Modes) if (m.Mode != last.Mode) row.Add(Tile(m.Mode, m.Available, Text.Get(m.Available ? "mode." + m.Mode + ".short" : "mode.soon")));
            row[0].AddToClassList("wide"); row[0].Insert(1, Kit.Txt(Text.Get("menu.last"), "tile-tag"));

            El = Kit.Box("menu", Kit.Picture(Look.Art("menu"), "menu-art"), new Veil("menu-left-veil", false, 0.82f, 0.42f), new Veil("menu-bottom-veil", true, 0.92f, 0.5f),
                Kit.Box("menu-body", Kit.Wordmark(), list, row,
                    new Hints(("Enter", "A", "hint.select"))));
        }
        VisualElement Tile(PlayMode mode, bool on, string note)
        {
            var t = Kit.Press(() => Ui.ShowSetup(mode), "tile", Kit.Box("tile-frame", Kit.Picture(Look.Art("mode_" + mode.ToString().ToLowerInvariant()), "tile-art"), new Veil("tile-veil", true, 0.96f, 0.72f)).Ghost(),
                Kit.Box("tile-words", Kit.Txt(Kit.Caps(Text.Name(mode)), "tile-name"), Kit.Txt(note, "tile-note"))); t.SetEnabled(on); return t;
        }
    }

    sealed class DialogScreen : Screen
    {
        public DialogScreen(string title, string text, string yes, Action run, bool confirm)
        {
            Overlay = true; void Close() { Ui.Pop(); }
            var no = Kit.Btn(Text.Get(confirm || run != null ? "ui.cancel" : "ui.back"), Close); var go = yes == null ? null : Kit.Btn(yes, () => { Close(); run?.Invoke(); }, confirm ? "danger" : "primary");
            First = confirm || go == null ? no : go; El = Kit.Box("dialog", Kit.Box("dialog-box", Kit.Txt(Kit.Caps(title), "h2"), Kit.Txt(text, "body lead"), Kit.Box("actions", go, no)));
        }
        public override bool Back() { Ui.Pop(); return true; }
    }

    sealed class CreditsScreen : Screen
    {
        public CreditsScreen()
        {
            var cols = Kit.Box("credit-cols");
            foreach (var g in Host.Credits) { var col = Kit.Box("credit-col", Kit.Txt(Kit.Caps(g.Title), "h2")); foreach (var i in g.Items) col.Add(Kit.Box("credit", Kit.Txt(i.Name, "credit-name"), Kit.Txt(i.Note, "credit-note"), Kit.Txt(i.Licence, "credit-lic"))); cols.Add(col); }
            var s = Kit.Scroll("credit-scroll"); s.Add(cols); s.Add(Kit.Txt(Text.Get("credits.fiction"), "hint"));
            El = Kit.Box("credits", Kit.Wall(Look.Art("menu")), Kit.Box("setup-frame", Kit.Top(Text.Get("menu.credits"), Ui.Pop), Kit.Box("set-body", s), new Hints(("Esc", "B", "hint.back"))));
        }
        public override bool Back() { Ui.Pop(); return true; }
    }

}
