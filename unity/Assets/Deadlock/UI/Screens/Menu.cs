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

    sealed class MenuScreen : Screen
    {
        public MenuScreen()
        {
            var setup = Host.Setup; var last = Host.LastMatch; var level = setup.Levels[Mathf.Clamp(last.Level, 0, setup.Levels.Count - 1)];
            Button Item(string key, Action run, string sub = null, string cls = null) => Kit.Press(run, "item " + cls, Kit.Box("node"), Kit.Txt(Text.Get(key), "item-name"), sub == null ? null : Kit.Txt(sub, "item-sub"));
            First = Item("menu.play", () => Ui.ShowSetup(), Text.Name(last.Mode) + ", " + Text.LevelName(level) + ", " + Text.Sizes(last).ToLowerInvariant(), "main");
            var list = Kit.Box("menu-list", new Rail("menu-rail", 0, true), First,
                Item("menu.lan", Ui.OpenLan, Text.Get("menu.lan.sub"), "last"),
                Item("menu.settings", () => Ui.OpenSettings(), null, "minor"), Item("menu.credits", Ui.OpenCredits, null, "minor"),
                Item("menu.quit", () => Ui.Confirm(Text.Get("menu.quit.title"), Text.Get("menu.quit.text"), Text.Get("menu.quit.yes"), Host.QuitGame), null, "minor"));
            var stops = Kit.Box("strip-stops"); int at = 0, n = setup.Modes.Count;
            for (int i = 0; i < n; i++)
            {
                var m = setup.Modes[i]; if (m.Mode == last.Mode) at = i; string state = !m.Available ? "locked" : m.Mode == last.Mode ? "open" : "free";
                var stop = Kit.Press(() => Ui.ShowSetup(m.Mode), "strip-stop " + state, Kit.Box("node", m.Available ? null : new Icon("lock")), Kit.Txt(Text.Name(m.Mode), "strip-name"), m.Available ? null : Kit.Txt(Text.Get("mode.soon"), "strip-note"));
                stop.SetEnabled(m.Available); stops.Add(stop);
            }
            var strip = Kit.Box("strip", Kit.Txt(Text.Get("menu.modes"), "strip-story"), Kit.Box("strip-line", new Rail("strip-rail", n > 1 ? (float)at / (n - 1) : 1), stops));
            El = Kit.Box("menu", Kit.Backdrop(Host.Photo(level.Id)), Kit.Box("menu-body", Kit.Box("menu-left", Kit.Box("menu-title", Kit.Txt("Deadlock", "title"), Kit.Txt("Protocol", "title second")).Ghost(), list), Kit.Box("menu-right", Kit.Box("grow").Ghost(), strip)));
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
