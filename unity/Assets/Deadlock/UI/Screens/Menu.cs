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
            var c = Host.Campaign; int next = Mathf.Min(c.Completed, c.Levels.Count - 1); bool done = c.Completed >= c.Levels.Count; var level = c.Levels[next]; var bomb = Host.LastBomb; var match = Host.LastMatch;
            Button Item(string key, Action run, string sub = null, string cls = null) => Kit.Press(run, "item " + cls, Kit.Box("node"), Kit.Txt(Text.Get(key), "item-name"), sub == null ? null : Kit.Txt(sub, "item-sub"));
            First = Item("menu.bomb", Ui.ShowBombSetup, Text.Get("menu.bomb.sub", Text.LevelName(c.Levels[bomb.Level])), "main");
            var list = Kit.Box("menu-list", new Rail("menu-rail", 0, true), First,
                Item("menu.free", Ui.ShowMatchSetup, Text.Get("menu.free.sub", match.PerTeam, Text.LevelName(c.Levels[match.Level]))),
                Item("menu.campaign", () => Ui.ShowCampaign(), done ? Text.Get("menu.campaign.done") : Text.Get("menu.campaign.sub", Text.LevelName(level))),
                Item("menu.lan", Ui.OpenLan, Text.Get("menu.lan.sub"), "last"),
                Item("menu.shop", () => Ui.OpenShop(Ui.ShowMenu), null, "minor"), Item("menu.settings", () => Ui.OpenSettings(), null, "minor"), Item("menu.credits", Ui.OpenCredits, null, "minor"),
                Item("menu.quit", () => Ui.Confirm(Text.Get("menu.quit.title"), Text.Get("menu.quit.text"), Text.Get("menu.quit.yes"), Host.QuitGame), null, "minor"));
            var stops = Kit.Box("strip-stops");
            for (int i = 0; i < c.Levels.Count; i++) { int k = i; string s = i < c.Completed ? "done" : i == c.Completed ? "open" : "locked"; stops.Add(Kit.Press(() => Ui.ShowCampaign(k), "strip-stop " + s, Kit.Box("node", s == "done" ? new Icon("check") : s == "locked" ? new Icon("lock") : null), Kit.Txt(Text.LevelName(c.Levels[i]), "strip-name"))); }
            var strip = Kit.Box("strip", Kit.Txt(Text.Get("menu.story"), "strip-story"), Kit.Box("strip-line", new Rail("strip-rail", c.Levels.Count > 1 ? Mathf.Clamp01((float)c.Completed / (c.Levels.Count - 1)) : 1), stops));
            El = Kit.Box("menu", Kit.Backdrop(Host.Photo(level.Id)), Kit.Box("menu-body", Kit.Box("menu-left", Kit.Box("menu-title", Kit.Txt("Deadlock", "title"), Kit.Txt("Protocol", "title second")).Ghost(), list), Kit.Box("menu-right", Kit.Money(c.Credits, "big"), Kit.Box("grow").Ghost(), strip)));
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

    sealed class CampaignScreen : Screen
    {
        readonly VisualElement _detail = Kit.Box("camp-detail"); readonly List<Button> _stops = new List<Button>(); readonly CampaignVm _c; Button _play; int _at = -1;
        public CampaignScreen(int wanted)
        {
            _c = Host.Campaign; var map = Kit.Box("camp-map", new LineMap(_c.Completed)); int start = wanted >= 0 ? wanted : Mathf.Min(_c.Completed, _c.Levels.Count - 1);
            for (int i = 0; i < _c.Levels.Count && i < LineMap.Stops.Length; i++)
            {
                int k = i; var l = _c.Levels[i]; string st = i < _c.Completed ? "done" : i == _c.Completed ? "open" : "locked"; var plan = new PlanView("stop-plan").Set(Host.Plan(l.Id), false);
                var b = Kit.Press(() => { Select(k); if (_play.enabledSelf) _play.Focus(); }, "stop " + st + (LineMap.Stops[i].y < 250 ? " up" : " down"), plan, Kit.Box("node", st == "done" ? new Icon("check") : st == "locked" ? new Icon("lock") : null), Kit.Txt(Text.LevelName(l), "stop-name"));
                b.style.left = Length.Percent(LineMap.Stops[i].x / 10); b.style.top = Length.Percent(LineMap.Stops[i].y / 6.2f); b.RegisterCallback<FocusEvent>(e => Select(k)); _stops.Add(b); map.Add(b);
            }
            El = Kit.Box("campaign", Kit.Header(Text.Get("menu.campaign"), Ui.ShowMenu, Kit.Txt(Text.Get("campaign.count", _c.Completed, _c.Levels.Count), "head-note"), Kit.Money(_c.Credits, "big"), Kit.Btn(Text.Get("menu.shop"), () => Ui.OpenShop(() => Ui.ShowCampaign(_at)))), Kit.Box("camp-body", map, _detail));
            First = _stops[start]; Select(start);
        }
        void Select(int i)
        {
            if (_at == i) return; _at = i; for (int k = 0; k < _stops.Count; k++) _stops[k].EnableInClassList("sel", k == i);
            var l = _c.Levels[i]; bool open = i <= _c.Completed; _detail.Clear();
            _play = Kit.Btn(Text.Get(i < _c.Completed ? "campaign.again" : "campaign.play"), () => Host.StartLevel(i), "primary wide"); _play.SetEnabled(open);
            var goals = Kit.Box("goals"); for (int g = 0; g < l.Objectives.Length; g++) goals.Add(Kit.Box("goal-line", Kit.Txt((g + 1).ToString(), "goal-n"), Kit.Txt(Text.Or("level." + l.Id + ".goal" + g, l.Objectives[g]), "goal-text")));
            _detail.With(Kit.Box("camp-photo", Kit.Picture(Host.Photo(l.Id), "fill"), Kit.Sign(l)), Kit.Txt(open ? Text.Or("level." + l.Id + ".brief", l.Briefing) : Text.Get("campaign.locked", Text.LevelName(_c.Levels[Mathf.Max(0, i - 1)])), "body"), open ? goals : null, Kit.Box("grow"),
                Kit.Box("facts", Kit.Box("fact", Kit.Txt(Text.Get("campaign.reward"), "fact-name"), Kit.Money(l.Reward)), l.BestTime > 0 ? Kit.Fact(Text.Get("campaign.time"), Num.Clock(l.BestTime)) : null, l.BestTime > 0 ? Kit.Fact(Text.Get("campaign.accuracy"), Num.Pct(l.BestAccuracy)) : null), _play);
        }
        public override bool Back() { Ui.ShowMenu(); return true; }
    }
}
