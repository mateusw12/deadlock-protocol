using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Abertura: as lâmpadas correm de ponta a ponta e o título entra. Qualquer tecla passa.</summary>
    sealed class SplashScreen : Screen
    {
        readonly Rail _rail = new Rail("splash-rail"); readonly VisualElement _words; float _t; bool _gone;
        public SplashScreen()
        {
            var go = Kit.Press(Go, "splash-go", Kit.Txt(Text.Get("splash.press"), "splash-press"));
            _words = Kit.Box("splash-words", Kit.Txt("Deadlock", "title"), Kit.Txt("Protocol", "title second"), Kit.Txt(Text.Get("splash.line"), "splash-line")).Ghost();
            El = Kit.Box("splash", _words, _rail, go); First = go; El.RegisterCallback<PointerDownEvent>(e => Go());
        }
        void Go() { if (_gone) return; _gone = true; Ui.ShowMenu(); }
        public override void Tick(float dt)
        {
            bool still = Host.Settings.ReduceEffects; _t += still ? 10 : dt; float k = Mathf.Clamp01(_t / 1.1f); _rail.Value = 1 - (1 - k) * (1 - k); _words.EnableInClassList("in", _t > 0.35f); First.EnableInClassList("in", _t > 1.2f);
            if (_t > 0.3f && Application.isPlaying && !_gone && ((Keyboard.current?.anyKey.wasPressedThisFrame ?? false) || (Gamepad.current?.startButton.wasPressedThisFrame ?? false) || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false))) Go();
        }
    }

    /// <summary>Lista à esquerda, arte cheia ao fundo e modos em cartões embaixo. O primeiro cartão repete a última partida.</summary>
    sealed class MenuScreen : Screen
    {
        public MenuScreen()
        {
            var setup = Host.Setup; var last = Host.LastMatch; var level = setup.Levels[Mathf.Clamp(last.Level, 0, setup.Levels.Count - 1)];
            Button Item(string key, Action run) => Kit.Press(run, "item", Kit.Txt(Kit.Caps(Text.Get(key)), "item-name"));
            First = Item("menu.play", () => Ui.ShowSetup());
            var list = Kit.Box("menu-list", First, Item("menu.lan", Ui.OpenLan), Item("menu.settings", () => Ui.OpenSettings()), Item("menu.credits", Ui.OpenCredits),
                Item("menu.quit", () => Ui.Confirm(Text.Get("menu.quit.title"), Text.Get("menu.quit.text"), Text.Get("menu.quit.yes"), Host.QuitGame)));

            var row = Kit.Box("tiles"); row.Add(Tile(last.Mode, true, Text.LevelName(level) + ", " + Text.Sizes(last).ToLowerInvariant()));
            foreach (var m in setup.Modes) if (m.Mode != last.Mode) row.Add(Tile(m.Mode, m.Available, Text.Get(m.Available ? "mode." + m.Mode + ".short" : "mode.soon")));
            row[0].AddToClassList("wide"); row[0].Insert(1, Kit.Txt(Text.Get("menu.last"), "tile-tag"));

            // Letra a letra: o espaçamento da fonte aplica o kerning por cima e sai desigual.
            var second = Kit.Box("wordmark-line"); foreach (char c in "PROTOCOL") second.Add(Kit.Txt(c.ToString(), "wordmark-b")); second.Add(Kit.Box("wordmark-bar"));
            El = Kit.Box("menu", Kit.Picture(Look.Art("menu") ?? Host.Photo(level.Id), "menu-art"), new Veil("menu-left-veil", false, 0.82f, 0.42f), new Veil("menu-bottom-veil", true, 0.92f, 0.5f),
                Kit.Box("menu-body", Kit.Box("wordmark", Kit.Txt("DEADLOCK", "wordmark-a"), second).Ghost(), list, row,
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
            First = confirm || go == null ? no : go; El = Kit.Box("dialog", Kit.Box("dialog-box", Kit.Txt(title, "h2"), Kit.Txt(text, "body"), Kit.Box("actions", go, no)));
        }
        public override bool Back() { Ui.Pop(); return true; }
    }

    sealed class CreditsScreen : Screen
    {
        public CreditsScreen()
        {
            var cols = Kit.Box("credit-cols");
            foreach (var g in Host.Credits) { var col = Kit.Box("credit-col", Kit.Txt(g.Title, "h3")); foreach (var i in g.Items) col.Add(Kit.Box("credit", Kit.Txt(i.Name, "credit-name"), Kit.Txt(i.Note, "credit-note"), Kit.Txt(i.Licence, "credit-lic"))); cols.Add(col); }
            var s = Kit.Scroll("credit-scroll"); s.Add(cols); s.Add(Kit.Txt(Text.Get("credits.fiction"), "hint"));
            El = Kit.Box("plain", Kit.Header(Text.Get("menu.credits"), Ui.Pop), s);
        }
        public override bool Back() { Ui.Pop(); return true; }
    }

}
