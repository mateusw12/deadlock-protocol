using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Placar dos dois times e linha das rodadas. Usado no Tab, no fim de rodada e no resultado.</summary>
    static class Board
    {
        static VisualElement Side(ScoresVm s, bool ours)
        {
            var squad = ours ? s.Squad : Look.Other(s.Squad); bool money = s.Live && ours && s.Rounds != null; string name = Text.Name(squad);
            var t = Kit.Box("board " + (squad == SquadId.Police ? "police" : "rust"), Kit.Box("board-head", Kit.Txt(ours ? Text.Get("score.yours", name) : name, "board-team"), Kit.Box("grow"), Kit.Txt(Num.Int(ours ? s.Ours : s.Theirs), "board-score")),
                Kit.Box("board-row board-cols", Kit.Txt(Text.Get("score.name"), "c-name"), money ? Kit.Txt(Text.Get("score.money"), "c-n wide") : null, Kit.Txt(Text.Get("score.kills"), "c-n"), Kit.Txt(Text.Get("score.deaths"), "c-n")));
            foreach (var r in ours ? s.OursRows : s.TheirsRows)
                t.Add(Kit.Box("board-row" + (r.Me ? " me" : "") + (s.Live && !r.Alive ? " out" : ""), Kit.Box("c-name", Kit.Txt(r.Name), r.Bomb && ours ? new Icon("bomb", "row-icon") : null, s.Live && !r.Alive ? Kit.Txt(Text.Get("score.down"), "row-out") : null), money ? Kit.Txt(Num.Fmt(r.Money), "c-n wide cash") : null, Kit.Txt(Num.Int(r.Kills), "c-n"), Kit.Txt(Num.Int(r.Deaths), "c-n")));
            return t;
        }
        public static VisualElement Table(ScoresVm s) => Kit.Box("boards", Side(s, true), Side(s, false)).Ghost();

        /// <summary>Linha das rodadas: vitória do seu time acima do trilho, derrota abaixo, na cor de quem venceu, com o motivo.</summary>
        public static VisualElement Trail(ScoresVm s, bool legend = false)
        {
            var line = Kit.Box("trail-line"); if (s.Rounds == null) return line;
            for (int i = 0; i < s.RoundsMax; i++)
            {
                bool played = i < s.Rounds.Count; var up = Kit.Box("trail-half up"); var down = Kit.Box("trail-half down"); var dot = Kit.Box("trail-dot", Kit.Txt(Num.Int(i + 1), "trail-n"));
                if (played) { var r = s.Rounds[i]; (r.Won ? up : down).Add(Kit.Box("trail-mark " + (r.Winner == SquadId.Police ? "police" : "rust"), new Icon(IconOf(r.Reason)))); dot.AddToClassList("done"); }
                line.Add(Kit.Box("trail-cell" + (i + 1 == s.Now ? " now" : "") + (i == s.SwapAfter || i == s.SwapAfter * 2 ? " swap" : ""), up, dot, down));
            }
            var el = Kit.Box("trail", Kit.Box("trail-names", Kit.Txt(Text.Get("score.ours")), Kit.Txt(Text.Get("score.theirs"))), line); if (!legend) return el;
            var key = Kit.Box("legend"); foreach (EndReason r in Enum.GetValues(typeof(EndReason))) key.Add(Kit.Box("legend-item", new Icon(IconOf(r)), Kit.Txt(Text.Get("why." + r)))); key.Add(Kit.Box("legend-item", Kit.Box("legend-swap"), Kit.Txt(Text.Get("score.swap")))); return Kit.Box("trail-block", el, key).Ghost();
        }
        public static string IconOf(EndReason r) => r switch { EndReason.Explosion => "explosion", EndReason.Defuse => "defuse", EndReason.Time => "time", _ => "elimination" };
        public static VisualElement Score(ScoresVm s, string cls = null) => Kit.Box("big-score " + cls, Kit.Txt(Num.Int(s.Ours), s.Squad == SquadId.Police ? "police" : "rust"), Kit.Box("big-score-bar"), Kit.Txt(Num.Int(s.Theirs), s.Squad == SquadId.Police ? "rust" : "police")).Ghost();
    }

    sealed class LoadingScreen : Screen
    {
        readonly Rail _rail = new Rail("load-rail"); readonly Label _what = Kit.Txt(Text.Get("load.map"), "load-what"), _pct = Kit.Txt("0%", "load-pct"); readonly Button _go; readonly bool _auto; bool _ready;
        public LoadingScreen(LoadingVm v)
        {
            var l = v.Level; _auto = v.AutoStart; var k = Ui.Keys; var brief = Kit.Box("load-brief"); SquadId squad = v.Mode == PlayMode.Bomb ? (v.Bomb.Side == Side.Attack ? SquadId.Rust : SquadId.Police) : v.Match?.Squad ?? SquadId.Police;
            if (v.Mode == PlayMode.Campaign) { brief.Add(Kit.Txt(Text.Or("level." + l.Id + ".brief", l.Briefing), "body lead")); var goals = Kit.Box("goals"); for (int g = 0; g < l.Objectives.Length; g++) goals.Add(Kit.Box("goal-line", Kit.Txt((g + 1).ToString(), "goal-n"), Kit.Txt(Text.Or("level." + l.Id + ".goal" + g, l.Objectives[g]), "goal-text"))); brief.Add(goals); }
            else
            {
                brief.Add(Kit.Box("versus-line", Kit.Txt(Text.Name(squad), "versus-name " + (squad == SquadId.Police ? "police" : "rust")), new Icon("elimination", "versus-icon"), Kit.Txt(Text.Name(Look.Other(squad)), "versus-name " + (squad == SquadId.Police ? "rust" : "police"))));
                if (v.Mode == PlayMode.Bomb) { brief.Add(Kit.Txt(v.Bomb.Side == Side.Attack ? Text.Get("load.bomb.attack") : Text.Get("load.bomb.defense", v.DefuseTime, v.KitTime), "body lead")); brief.Add(Kit.Txt(Text.Get("load.bomb.rule", v.WinRounds, v.SwapAfter), "body")); }
                else brief.Add(Kit.Txt(Text.Get("load.free", v.Match.PerTeam, v.Match.Minutes), "body lead"));
            }
            var keys = Kit.Box("load-keys", Kit.KeyCap(k.MoveName(), Text.Get("do.move")), Kit.KeyCap(k.Name("Sprint"), Text.Get("do.sprint")), Kit.KeyCap(k.Name(k.UsingPad ? "CrouchToggle" : "Crouch"), Text.Get("do.crouch")), Kit.KeyCap(k.Name("Jump"), Text.Get("do.jump")), Kit.KeyCap(k.Name("Reload"), Text.Get("do.reload")), Kit.KeyCap(k.Name("Grenade"), Text.Get("do.grenade")), Kit.KeyCap(k.Name("Quick"), Text.Get("do.quick")), Kit.KeyCap(k.Name("Last"), Text.Get("do.last")),
                Kit.KeyCap(k.Name("Interact"), Text.Get(v.Mode == PlayMode.Bomb ? "do.plant" : "do.interact")), v.Mode == PlayMode.Campaign ? null : Kit.KeyCap(k.Name("Buy"), Text.Get("do.buy")), v.Mode == PlayMode.Campaign ? null : Kit.KeyCap(k.Name("Scores"), Text.Get("do.scores")), Kit.KeyCap(k.Name("Pause"), Text.Get("do.pause")));
            _go = Kit.Btn(Text.Get("load.start"), Go, "primary"); _go.SetEnabled(false); First = _go;
            El = Kit.Box("loading", Kit.Backdrop(Host.Photo(l.Id)), Kit.Box("load-body", Kit.Box("load-main", Kit.Box("grow"), Kit.Sign(l, "huge"), brief, keys), new PlanView("load-plan").Set(Host.Plan(l.Id), v.Mode == PlayMode.Bomb)), Kit.Box("load-foot", _rail, Kit.Box("load-line", _pct, _what, Kit.Box("grow"), _go)));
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
            Overlay = true; bool level = v.Mode == PlayMode.Campaign; string line = v.Net ? Text.Get("pause.net") : level ? v.Objective : v.Mode == PlayMode.Bomb ? Text.Get("pause.round", v.Round, v.WinRounds) : Text.Get("pause.left", Num.Clock(v.SecondsLeft)); string kind = level ? "level" : "match";
            Button Item(string key, Action run, string cls = "") => Kit.Press(run, "item " + cls, Kit.Box("node"), Kit.Txt(Text.Get(key), "item-name")); First = Item("pause.resume", Resume);
            var score = level ? null : Kit.Box("pause-score", Side(v.Squad, v.Ours), Side(Look.Other(v.Squad), v.Theirs)); VisualElement Side(SquadId q, int n) => Kit.Box("pause-side " + (q == SquadId.Police ? "police" : "rust"), Kit.Txt(Num.Int(n), "pause-n"), Kit.Txt(Text.Name(q), "pause-team"));
            El = Kit.Box("pause", Kit.Box("pause-box", Kit.Sign(v.Level, "wide-sign"), line == null ? null : Kit.Txt(line, "body"), score, Kit.Box("menu-list", new Rail("menu-rail", 0, true), First, Item("menu.settings", () => Ui.OpenSettings()),
                v.Net ? null : Item("pause.restart." + kind, () => Ui.Confirm(Text.Get("pause.restart.title"), Text.Get("pause.restart." + kind + ".text"), Text.Get("pause.restart." + kind), Host.Restart)),
                Item(v.Net ? "lan.leave" : "pause.menu", () => Ui.Confirm(Text.Get("pause.menu.title"), Text.Get("pause.menu." + kind + ".text"), Text.Get(v.Net ? "lan.leave" : "pause.menu"), () => { if (v.Net) Host.LeaveRoom(); Host.LeaveGame(); Ui.ShowMenu(); })))), new PlanView("pause-plan").Set(Host.Plan(v.Level.Id), v.Mode == PlayMode.Bomb));
        }
        void Resume() { Ui.ShowGame(); Host.Resume(); }
        public override bool Back() { Resume(); return true; }
    }

    sealed class CampaignEndScreen : Screen
    {
        public CampaignEndScreen(CampaignEndVm v)
        {
            var l = v.Level; var sheet = Kit.Box("sheet " + (v.Won ? "win" : "lose")); sheet.With(Kit.Txt(Text.Get(!v.Won ? "end.lost" : v.Last ? "end.last" : "end.won"), "verdict"), Kit.Sign(l)); void Shop() => Ui.OpenShop(() => Ui.ShowEnd(v)); void Menu() { Host.LeaveGame(); Ui.ShowMenu(); }
            if (v.Won)
            {
                if (v.Last) sheet.Add(Kit.Txt(Text.Get("end.last.text"), "body"));
                sheet.Add(Kit.Box("facts receipt", Kit.Fact(Text.Get("end.goals"), Num.Plus(v.Objectives)), Kit.Fact(Text.Get("end.bounty", v.Kills), Num.Plus(v.Bounty)), Kit.Fact(Text.Get("end.completion"), Num.Plus(v.Completion)), Kit.Box("fact sum", Kit.Txt(Text.Get("end.balance"), "fact-name"), Kit.Money(v.Balance, "big"))));
                if (!v.FirstTime) sheet.Add(Kit.Txt(Text.Get("end.half"), "hint"));
            }
            else { if (v.StoppedAt != null) sheet.Add(Kit.Txt(Text.Get("end.stopped", v.StoppedAt), "body lead")); sheet.Add(Kit.Txt(Text.Get("tip." + v.Tip), "body")); }
            string rec = Text.Get("end.record"); sheet.Add(Kit.Box("facts", Kit.Fact(Text.Get("end.time"), Num.Clock(v.Time), v.TimeRecord ? rec : null), v.Won ? null : Kit.Fact(Text.Get("end.kills"), Num.Int(v.Kills)), Kit.Fact(Text.Get("end.accuracy"), Num.Pct(v.Accuracy), v.AccuracyRecord ? rec : null)));
            if (v.Won && v.Unlocked.Count > 0) sheet.Add(Kit.Txt(Text.Get("end.unlocked", string.Join(", ", v.Unlocked)), "hint unlocked"));
            First = !v.Won ? Kit.Btn(Text.Get("end.retry"), () => Host.StartLevel(l.Index), "primary") : v.Last || v.Next == null ? Kit.Btn(Text.Get("end.campaign"), () => { Host.LeaveGame(); Ui.ShowCampaign(); }, "primary") : Kit.Btn(Text.Get("end.next"), () => Host.StartLevel(v.Next.Index), "primary", Text.LevelName(v.Next));
            sheet.Add(Kit.Box("grow")); sheet.Add(Kit.Box("actions", First, Kit.Btn(Text.Get("menu.shop"), Shop), v.Won ? Kit.Btn(Text.Get("end.repeat"), () => Host.StartLevel(l.Index)) : null, Kit.Btn(Text.Get("end.menu"), Menu)));
            El = Kit.Box("end", Kit.Backdrop(Host.Photo(l.Id)), sheet);
        }
        public override bool Back() { Host.LeaveGame(); Ui.ShowMenu(); return true; }
    }

    sealed class MatchEndScreen : Screen
    {
        public MatchEndScreen(MatchEndVm v)
        {
            var w = v.Outcome > 0 ? v.Scores.Squad : Look.Other(v.Scores.Squad); First = Kit.Btn(Text.Get("end.again"), Host.Restart, "primary");
            El = Kit.Box("end", Kit.Backdrop(Host.Photo(v.Level.Id)), Kit.Box("sheet broad " + (v.Outcome >= 0 ? "win" : "lose"), Kit.Box("end-top", Kit.Box("end-words", Kit.Txt(v.Outcome == 0 ? Text.Get("end.draw") : Text.Get(w == SquadId.Police ? "squad.police.win" : "squad.rust.win"), "verdict"), Kit.Txt(Text.LevelName(v.Level) + ". " + Text.Get("end.place", v.Place, v.People, Num.Pct(v.Accuracy)), "body")), Kit.Box("grow"), Board.Score(v.Scores)),
                Board.Table(v.Scores), Kit.Box("grow"), Kit.Box("actions", First, Kit.Btn(Text.Get("end.change"), () => { Host.LeaveGame(); Ui.ShowMatchSetup(); }), Kit.Btn(Text.Get("end.menu"), () => Back()))));
        }
        public override bool Back() { Host.LeaveGame(); Ui.ShowMenu(); return true; }
    }

    sealed class BombEndScreen : Screen
    {
        public BombEndScreen(BombEndVm v)
        {
            First = Kit.Btn(Text.Get("end.again"), Host.Restart, "primary"); int n = v.Scores.Rounds?.Count ?? 0;
            El = Kit.Box("end", Kit.Backdrop(Host.Photo(v.Level.Id)), Kit.Box("sheet broad " + (v.Won ? "win" : "lose"), Kit.Box("end-top", Kit.Box("end-words", Kit.Txt(Text.Get(v.Won ? "end.win" : "end.lose"), "verdict"), Kit.Txt(Text.LevelName(v.Level) + ". " + Text.Get("end.rounds", n, Mathf.Max(1, Mathf.RoundToInt(v.Time / 60))) + ".", "body")), Kit.Box("grow"), Board.Score(v.Scores)),
                Kit.Box("end-mid", Board.Table(v.Scores), Kit.Box("facts mine", Kit.Txt(Text.Get("end.mine"), "h3"), Kit.Fact(Text.Get("end.plants"), Num.Int(v.Plants)), Kit.Fact(Text.Get("end.defuses"), Num.Int(v.Defuses)), Kit.Fact(Text.Get("end.heads"), Num.Int(v.Heads)), Kit.Fact(Text.Get("end.survived"), Num.Int(v.Survived)))),
                Board.Trail(v.Scores, true), Kit.Box("grow"), Kit.Box("actions", First, Kit.Btn(Text.Get("end.change"), () => { Host.LeaveGame(); Ui.ShowBombSetup(); }), Kit.Btn(Text.Get("end.menu"), () => Back()))));
        }
        public override bool Back() { Host.LeaveGame(); Ui.ShowMenu(); return true; }
    }
}
