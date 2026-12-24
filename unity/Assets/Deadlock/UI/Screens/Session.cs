using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Placar (dois times ou classificação) e linha das rodadas. Usado no Tab, no fim de rodada e no resultado.</summary>
    static class Board
    {
        static string Cls(SquadId q) => q == SquadId.Police ? "police" : "rust";
        static VisualElement Side(ScoresVm s, bool ours)
        {
            var squad = ours ? s.Squad : Look.Other(s.Squad); bool money = s.Live && ours && s.Rounds != null; string name = Text.Name(squad);
            var t = Kit.Box("board " + Cls(squad), Kit.Box("board-head", Kit.Txt(ours ? Text.Get("score.yours", name) : name, "board-team"), Kit.Box("grow"), Kit.Txt(Num.Int(ours ? s.Ours : s.Theirs), "board-score")),
                Kit.Box("board-row board-cols", Kit.Txt(Text.Get("score.name"), "c-name"), money ? Kit.Txt(Text.Get("score.money"), "c-n wide") : null, Kit.Txt(Text.Get("score.kills"), "c-n"), Kit.Txt(Text.Get("score.deaths"), "c-n")));
            foreach (var r in ours ? s.OursRows : s.TheirsRows)
                t.Add(Kit.Box("board-row" + (r.Me ? " me" : "") + (s.Live && !r.Alive ? " out" : ""), Kit.Box("c-name", Kit.Txt(r.Name), r.Bomb && ours && s.Mode == PlayMode.Bomb ? new Icon("bomb", "row-icon") : null, s.Live && !r.Alive ? Kit.Txt(Text.Get("score.down"), "row-out") : null), money ? Kit.Txt(Num.Fmt(r.Money), "c-n wide cash") : null, Kit.Txt(Num.Int(r.Kills), "c-n"), Kit.Txt(Num.Int(r.Deaths), "c-n")));
            return t;
        }
        /// <summary>Cada um por si: uma lista só, partida em duas colunas acima de 8.</summary>
        static VisualElement Ranking(ScoresVm s)
        {
            var box = Kit.Box("boards solo"); int n = s.OursRows.Count, per = n > 8 ? (n + 1) / 2 : n;
            for (int c = 0; c * per < n; c++)
            {
                var t = Kit.Box("board rank", Kit.Box("board-row board-cols", Kit.Txt("", "c-place"), Kit.Txt(Text.Get("score.name"), "c-name"), Kit.Txt(Text.Get("score.kills"), "c-n"), Kit.Txt(Text.Get("score.deaths"), "c-n")));
                for (int i = c * per; i < n && i < (c + 1) * per; i++)
                {
                    var r = s.OursRows[i];
                    t.Add(Kit.Box("board-row" + (r.Me ? " me" : ""), Kit.Txt(Num.Int(i + 1), "c-place"), Kit.Box("c-name", Kit.Box("swatch " + Cls(r.Squad)), Kit.Txt(r.Name)), Kit.Txt(Num.Int(r.Kills), "c-n"), Kit.Txt(Num.Int(r.Deaths), "c-n")));
                }
                box.Add(t);
            }
            return box;
        }
        public static VisualElement Table(ScoresVm s) => (s.Mode == PlayMode.FreeForAll ? Ranking(s) : Kit.Box("boards", Side(s, true), Side(s, false))).Ghost();

        /// <summary>Linha das rodadas: vitória do seu time acima do trilho, derrota abaixo, na cor de quem venceu, com o motivo. Empate fica no trilho.</summary>
        public static VisualElement Trail(ScoresVm s, bool legend = false)
        {
            var line = Kit.Box("trail-line"); if (s.Rounds == null) return line; bool draws = false;
            for (int i = 0; i < s.RoundsMax; i++)
            {
                bool played = i < s.Rounds.Count; var up = Kit.Box("trail-half up"); var down = Kit.Box("trail-half down"); var dot = Kit.Box("trail-dot", Kit.Txt(Num.Int(i + 1), "trail-n"));
                if (played)
                {
                    var r = s.Rounds[i]; dot.AddToClassList("done");
                    if (r.Draw) { draws = true; dot.AddToClassList("draw"); dot.Q<Label>().text = "="; }
                    else (r.Won ? up : down).Add(Kit.Box("trail-mark " + Cls(r.Winner), new Icon(IconOf(r.Reason))));
                }
                line.Add(Kit.Box("trail-cell" + (i + 1 == s.Now ? " now" : "") + (i == s.SwapAfter || i == s.SwapAfter * 2 ? " side-change" : ""), up, dot, down));
            }
            var el = Kit.Box("trail", Kit.Box("trail-names", Kit.Txt(Text.Get("score.ours")), Kit.Txt(Text.Get("score.theirs"))), line); if (!legend) return el;
            var key = Kit.Box("legend");
            foreach (var r in s.Mode == PlayMode.Bomb ? (EndReason[])Enum.GetValues(typeof(EndReason)) : new[] { EndReason.Elimination, EndReason.Time }) key.Add(Kit.Box("legend-item", new Icon(IconOf(r)), Kit.Txt(Text.Get("why." + r))));
            if (draws) key.Add(Kit.Box("legend-item", Kit.Txt("=", "legend-draw"), Kit.Txt(Text.Get("end.draw"))));
            key.Add(Kit.Box("legend-item", Kit.Box("legend-swap"), Kit.Txt(Text.Get("score.swap")))); return Kit.Box("trail-block", el, key).Ghost();
        }
        public static string IconOf(EndReason r) => r switch { EndReason.Explosion => "explosion", EndReason.Defuse => "defuse", EndReason.Time => "time", _ => "elimination" };
        public static VisualElement Score(ScoresVm s, string cls = null) => Kit.Box("big-score " + cls, Kit.Txt(Num.Int(s.Ours), Cls(s.Squad)), Kit.Box("big-score-bar"), Kit.Txt(Num.Int(s.Theirs), Cls(Look.Other(s.Squad)))).Ghost();
    }

    sealed class LoadingScreen : Screen
    {
        readonly Rail _rail = new Rail("load-rail"); readonly Label _what = Kit.Txt(Text.Get("load.map"), "load-what"), _pct = Kit.Txt("0%", "load-pct"); readonly Button _go; readonly bool _auto; bool _ready;
        public LoadingScreen(LoadingVm v)
        {
            var l = v.Level; var m = v.Match; _auto = v.AutoStart; var k = Ui.Keys; var brief = Kit.Box("load-brief"); bool rounds = m.Mode == PlayMode.Bomb || m.Mode == PlayMode.Elimination, solo = m.Mode == PlayMode.FreeForAll;
            SquadId squad = rounds ? (m.Side == Side.Attack ? SquadId.Rust : SquadId.Police) : m.Squad;
            brief.Add(Kit.Txt(Text.Name(m.Mode) + ", " + Text.Sizes(m).ToLowerInvariant() + ", " + Text.Condition(m), "h3"));
            if (!solo) brief.Add(Kit.Box("versus-line", Kit.Txt(Text.Name(squad), "versus-name " + (squad == SquadId.Police ? "police" : "rust")), new Icon("elimination", "versus-icon"), Kit.Txt(Text.Name(Look.Other(squad)), "versus-name " + (squad == SquadId.Police ? "rust" : "police"))));
            if (m.Mode == PlayMode.Bomb) { brief.Add(Kit.Txt(m.Side == Side.Attack ? Text.Get("load.bomb.attack") : Text.Get("load.bomb.defense", v.DefuseTime, v.KitTime), "body lead")); brief.Add(Kit.Txt(Text.Get("load.bomb.rule", m.WinRounds, v.SwapAfter), "body")); }
            else brief.Add(Kit.Txt(Text.Get("setup.rule." + m.Mode), "body lead"));
            var keys = Kit.Box("load-keys", Kit.KeyCap(k.MoveName(), Text.Get("do.move")), Kit.KeyCap(k.Name("Sprint"), Text.Get("do.sprint")), Kit.KeyCap(k.Name(k.UsingPad ? "CrouchToggle" : "Crouch"), Text.Get("do.crouch")), Kit.KeyCap(k.Name("Jump"), Text.Get("do.jump")), Kit.KeyCap(k.Name("Reload"), Text.Get("do.reload")), Kit.KeyCap(k.Name("Grenade"), Text.Get("do.grenade")), Kit.KeyCap(k.Name("Quick"), Text.Get("do.quick")), Kit.KeyCap(k.Name("Last"), Text.Get("do.last")),
                m.Mode == PlayMode.Bomb ? Kit.KeyCap(k.Name("Interact"), Text.Get("do.plant")) : null, Kit.KeyCap(k.Name("Buy"), Text.Get("do.buy")), Kit.KeyCap(k.Name("Scores"), Text.Get("do.scores")), Kit.KeyCap(k.Name("Pause"), Text.Get("do.pause")));
            _go = Kit.Btn(Text.Get("load.start"), Go, "primary"); _go.SetEnabled(false); First = _go;
            El = Kit.Box("loading", Kit.Backdrop(Host.Photo(l.Id)), Kit.Box("load-body", Kit.Box("load-main", Kit.Box("grow"), Kit.Sign(l, "huge"), brief, keys), new PlanView("load-plan").Set(Host.Plan(l.Id), m.Mode == PlayMode.Bomb)), Kit.Box("load-foot", _rail, Kit.Box("load-line", _pct, _what, Kit.Box("grow"), _go)));
        }
        void Go() { Ui.ShowGame(); Host.Resume(); }
        public void Progress(float k, string what) { _rail.Value = k; _pct.Set(Num.Pct(k)); if (what != null) _what.text = what; }
        public void Ready() { if (_ready) return; _ready = true; Progress(1, Text.Get("load.ready")); if (_auto) { Go(); return; } _go.SetEnabled(true); El.AddToClassList("ready"); Focusing.First(El, _go); }
        public override bool Back() { if (!_ready) return false; Host.LeaveGame(); Ui.ShowMenu(); return true; }
    }

    sealed class PauseScreen : Screen
    {
        public PauseScreen(PauseVm v)
        {
            Overlay = true; bool rounds = v.Mode == PlayMode.Bomb || v.Mode == PlayMode.Elimination, solo = v.Mode == PlayMode.FreeForAll;
            string line = v.Net ? Text.Get("pause.net") : rounds ? Text.Get("pause.round", v.Round, v.WinRounds) : solo ? Text.Get("pause.place", v.Place, v.People) : null;
            if (!v.Net && !rounds && v.Timed) line = (line == null ? "" : line + ". ") + Text.Get("pause.left", Num.Clock(v.SecondsLeft));
            Button Item(string key, Action run) => Kit.Press(run, "item", Kit.Box("node"), Kit.Txt(Text.Get(key), "item-name")); First = Item("pause.resume", Resume);
            VisualElement Side(string cls, string name, int n) => Kit.Box("pause-side " + cls, Kit.Txt(Num.Int(n), "pause-n"), Kit.Txt(name, "pause-team"));
            string Cls(SquadId q) => q == SquadId.Police ? "police" : "rust";
            var score = solo ? Kit.Box("pause-score", Side("mine", Text.Get("score.you"), v.Ours), Side("", Text.Get("score.leader"), v.Theirs)) : Kit.Box("pause-score", Side(Cls(v.Squad), Text.Name(v.Squad), v.Ours), Side(Cls(Look.Other(v.Squad)), Text.Name(Look.Other(v.Squad)), v.Theirs));
            El = Kit.Box("pause", Kit.Box("pause-box", Kit.Sign(v.Level, "wide-sign"), line == null ? null : Kit.Txt(line, "body"), score, Kit.Box("menu-list", new Rail("menu-rail", 0, true), First, Item("menu.settings", () => Ui.OpenSettings()),
                v.Net ? null : Item("pause.restart", () => Ui.Confirm(Text.Get("pause.restart.title"), Text.Get("pause.restart.text"), Text.Get("pause.restart"), Host.Restart)),
                Item(v.Net ? "lan.leave" : "pause.menu", () => Ui.Confirm(Text.Get("pause.menu.title"), Text.Get("pause.menu.text"), Text.Get(v.Net ? "lan.leave" : "pause.menu"), () => { if (v.Net) Host.LeaveRoom(); Host.LeaveGame(); Ui.ShowMenu(); })))), new PlanView("pause-plan").Set(Host.Plan(v.Level.Id), v.Mode == PlayMode.Bomb));
        }
        void Resume() { Ui.ShowGame(); Host.Resume(); }
        public override bool Back() { Resume(); return true; }
    }

    sealed class MatchEndScreen : Screen
    {
        public MatchEndScreen(MatchEndVm v)
        {
            var s = v.Scores; bool solo = s.Mode == PlayMode.FreeForAll; First = Kit.Btn(Text.Get("end.again"), Host.Restart, "primary");
            var w = v.Outcome > 0 ? s.Squad : Look.Other(s.Squad);
            string verdict = v.Outcome == 0 ? Text.Get("end.draw") : !solo ? Text.Get(w == SquadId.Police ? "squad.police.win" : "squad.rust.win") : v.Outcome > 0 ? Text.Get("end.ffa.win") : Text.Get("end.ffa.lose", s.OursRows.Count > 0 ? s.OursRows[0].Name : "");
            El = Kit.Box("end", Kit.Backdrop(Host.Photo(v.Level.Id)), Kit.Box("sheet broad " + (v.Outcome >= 0 ? "win" : "lose"), Kit.Box("end-top", Kit.Box("end-words", Kit.Txt(verdict, "verdict"), Kit.Txt(Text.Name(s.Mode) + ", " + Text.LevelName(v.Level) + ". " + Text.Get("end.place", v.Place, v.People, Num.Pct(v.Accuracy)), "body")), Kit.Box("grow"), solo ? null : Board.Score(s)),
                Board.Table(s), Kit.Box("grow"), Kit.Box("actions", First, Kit.Btn(Text.Get("end.change"), () => { Host.LeaveGame(); Ui.ShowSetup(s.Mode); }), Kit.Btn(Text.Get("end.menu"), () => Back()))));
        }
        public override bool Back() { Host.LeaveGame(); Ui.ShowMenu(); return true; }
    }

    sealed class RoundsEndScreen : Screen
    {
        public RoundsEndScreen(RoundsEndVm v)
        {
            First = Kit.Btn(Text.Get("end.again"), Host.Restart, "primary"); var s = v.Scores; int n = s.Rounds?.Count ?? 0; bool bomb = s.Mode == PlayMode.Bomb;
            El = Kit.Box("end", Kit.Backdrop(Host.Photo(v.Level.Id)), Kit.Box("sheet broad " + (v.Outcome >= 0 ? "win" : "lose"), Kit.Box("end-top", Kit.Box("end-words", Kit.Txt(Text.Get(v.Outcome > 0 ? "end.win" : v.Outcome == 0 ? "end.draw" : "end.lose"), "verdict"), Kit.Txt(Text.Name(s.Mode) + ", " + Text.LevelName(v.Level) + ". " + Text.Get("end.rounds", n, Mathf.Max(1, Mathf.RoundToInt(v.Time / 60))) + ".", "body")), Kit.Box("grow"), Board.Score(s)),
                Kit.Box("end-mid", Board.Table(s), Kit.Box("facts mine", Kit.Txt(Text.Get("end.mine"), "h3"), bomb ? Kit.Fact(Text.Get("end.plants"), Num.Int(v.Plants)) : null, bomb ? Kit.Fact(Text.Get("end.defuses"), Num.Int(v.Defuses)) : null, Kit.Fact(Text.Get("end.heads"), Num.Int(v.Heads)), Kit.Fact(Text.Get("end.survived"), Num.Int(v.Survived)))),
                Board.Trail(s, true), Kit.Box("grow"), Kit.Box("actions", First, Kit.Btn(Text.Get("end.change"), () => { Host.LeaveGame(); Ui.ShowSetup(s.Mode); }), Kit.Btn(Text.Get("end.menu"), () => Back()))));
        }
        public override bool Back() { Host.LeaveGame(); Ui.ShowMenu(); return true; }
    }
}
