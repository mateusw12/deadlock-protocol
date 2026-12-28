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
        /// <summary>Pessoas de um time que cabem em uma coluna.</summary>
        const int Column = 16;
        public static string Cls(SquadId q) => q == SquadId.Police ? "police" : "rust";
        /// <summary>Time com retrato, nome e placar; embaixo, as pessoas.</summary>
        static VisualElement Side(ScoresVm s, bool ours)
        {
            var squad = ours ? s.Squad : Look.Other(s.Squad); bool money = s.Live && ours && s.Rounds != null; var rows = ours ? s.OursRows : s.TheirsRows;
            var t = Kit.Box("board " + Cls(squad) + (rows.Count > 10 ? " tight" : ""), Kit.Box("board-head", Kit.Box("board-frame", Kit.Picture(Look.Team(UiRoot.I.Host, squad), "board-art")), Kit.Box("board-names", Kit.Txt(Kit.Caps(Text.Name(squad)), "board-team"), Kit.Txt(Text.Get(ours ? "score.ours" : "score.theirs"), "board-own")), Kit.Box("grow"), Kit.Txt(Num.Int(ours ? s.Ours : s.Theirs), "board-score")));
            VisualElement Cols() => Kit.Box("board-row board-cols", Kit.Txt(Text.Get("score.name"), "c-name"), money ? Kit.Txt(Text.Get("score.money"), "c-n wide") : null, Kit.Txt(Text.Get("score.kills"), "c-n"), Kit.Txt(Text.Get("score.deaths"), "c-n"));
            VisualElement Row(ScoreRow r) => Kit.Box("board-row" + (r.Me ? " me" : "") + (s.Live && !r.Alive ? " out" : ""), Kit.Box("c-name", Kit.Txt(r.Name), r.Bomb && ours && s.Mode == PlayMode.Bomb ? new Icon("bomb", "row-icon") : null, s.Live && !r.Alive ? Kit.Txt(Text.Get("score.down"), "row-out") : null), money ? Kit.Txt(Num.Fmt(r.Money), "c-n wide cash") : null, Kit.Txt(Num.Int(r.Kills), "c-n"), Kit.Txt(Num.Int(r.Deaths), "c-n"));
            if (rows.Count <= Column) { t.Add(Cols()); foreach (var r in rows) t.Add(Row(r)); return t; }
            // Time grande: duas colunas, para caber na tela.
            var pair = Kit.Box("board-pair"); int per = (rows.Count + 1) / 2;
            for (int c = 0; c < 2; c++) { var half = Kit.Box("board-half", Cols()); for (int i = c * per; i < rows.Count && i < (c + 1) * per; i++) half.Add(Row(rows[i])); pair.Add(half); }
            t.Add(pair); return t;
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

    /// <summary>Carregamento: fotos do mapa se revezam em tela cheia, o nome e a missão embaixo e a barra na borda da tela.</summary>
    sealed class LoadingScreen : Screen
    {
        readonly Slides _show; readonly Rail _rail = new Rail("load-rail") { Smooth = true }; readonly Label _what = Kit.Txt(Text.Get("load.map"), "load-what"), _pct = Kit.Txt("0%", "load-pct"); readonly Button _go; readonly bool _auto; bool _ready;
        public LoadingScreen(LoadingVm v)
        {
            var l = v.Level; var m = v.Match; _auto = v.AutoStart; var k = Ui.Keys; bool rounds = m.Mode == PlayMode.Bomb || m.Mode == PlayMode.Elimination, solo = m.Mode == PlayMode.FreeForAll;
            SquadId squad = rounds ? (m.Side == Side.Attack ? SquadId.Rust : SquadId.Police) : m.Squad;
            VisualElement Team(SquadId q, string note) => Kit.Box("load-team " + Board.Cls(q), Kit.Box("board-frame", Kit.Picture(Look.Team(Host, q), "board-art")), Kit.Box("board-names", Kit.Txt(Kit.Caps(Text.Name(q)), "board-team"), Kit.Txt(note, "board-own")));
            var teams = solo ? null : Kit.Box("load-teams", Team(squad, Text.Get("score.ours")), Team(Look.Other(squad), Text.Get("score.theirs"))).Ghost();
            var brief = Kit.Box("load-brief", Kit.Txt(m.Mode == PlayMode.Bomb ? m.Side == Side.Attack ? Text.Get("load.bomb.attack") : Text.Get("load.bomb.defense", v.DefuseTime, v.KitTime) : Text.Get("setup.rule." + m.Mode), "body lead"), m.Mode == PlayMode.Bomb ? Kit.Txt(Text.Get("load.bomb.rule", m.WinRounds, v.SwapAfter), "body") : null).Ghost();
            var keys = Kit.Box("load-keys", Kit.KeyCap(k.MoveName(), Text.Get("do.move")), Kit.KeyCap(k.Name("Sprint"), Text.Get("do.sprint")), Kit.KeyCap(k.Name(k.UsingPad ? "CrouchToggle" : "Crouch"), Text.Get("do.crouch")), Kit.KeyCap(k.Name("Jump"), Text.Get("do.jump")), Kit.KeyCap(k.Name("Reload"), Text.Get("do.reload")), Kit.KeyCap(k.Name("Grenade"), Text.Get("do.grenade")), Kit.KeyCap(k.Name("Quick"), Text.Get("do.quick")), Kit.KeyCap(k.Name("Last"), Text.Get("do.last")),
                m.Mode == PlayMode.Bomb ? Kit.KeyCap(k.Name("Interact"), Text.Get("do.plant")) : null, Kit.KeyCap(k.Name("Buy"), Text.Get("do.buy")), Kit.KeyCap(k.Name("Scores"), Text.Get("do.scores")), Kit.KeyCap(k.Name("Pause"), Text.Get("do.pause"))).Ghost();
            _go = Kit.Btn(Kit.Caps(Text.Get("load.start")), Go, "go"); _go.SetEnabled(false); First = _go;
            _show = new Slides(Look.Shots(Host, l.Id));
            El = Kit.Box("loading", _show.El, new Veil("setup-left-veil", false, 0.86f, 0.5f), new Veil("setup-bottom-veil", true, 0.95f, 0.66f),
                Kit.Box("load-body", Kit.Box("load-words", Kit.Txt(Kit.Caps(Text.Name(m.Mode)), "load-mode"), Kit.Txt(Kit.Caps(Text.LevelName(l)), "load-name"), Kit.Txt(Text.LevelPlace(l) + ".  " + Text.Sizes(m) + ", " + Text.Condition(m), "body lead"), teams, brief).Ghost(), keys, Kit.Box("load-line", _pct, _what, Kit.Box("grow"), _go)), _rail);
        }
        public override void Tick(float dt) => _show.Tick(dt, Host.Settings.ReduceEffects);
        void Go() { Ui.ShowGame(); Host.Resume(); }
        public void Progress(float k, string what) { _rail.Value = k; _pct.Set(Num.Pct(k)); if (what != null) _what.text = what; }
        public void Ready() { if (_ready) return; _ready = true; Progress(1, Text.Get("load.ready")); if (_auto) { Go(); return; } _go.SetEnabled(true); El.AddToClassList("ready"); Focusing.First(El, _go); }
        public override bool Back() { if (!_ready) return false; Host.LeaveGame(); Ui.ShowMenu(); return true; }
    }

    /// <summary>Pausa: a partida parada ao fundo, sem o HUD, lista na borda esquerda como no menu e a planta à direita.</summary>
    sealed class PauseScreen : Screen
    {
        public PauseScreen(PauseVm v)
        {
            bool rounds = v.Mode == PlayMode.Bomb || v.Mode == PlayMode.Elimination, solo = v.Mode == PlayMode.FreeForAll;
            string line = v.Net ? Text.Get("pause.net") : rounds ? Text.Get("pause.round", v.Round, v.WinRounds) : solo ? Text.Get("pause.place", v.Place, v.People) : null;
            if (!v.Net && !rounds && v.Timed) line = (line == null ? "" : line + ". ") + Text.Get("pause.left", Num.Clock(v.SecondsLeft));
            First = Kit.Item(Text.Get("pause.resume"), Resume);
            VisualElement Side(string cls, string name, int n) => Kit.Box("pause-side " + cls, Kit.Txt(Num.Int(n), "pause-n"), Kit.Txt(name, "pause-team"));
            var score = solo ? Kit.Box("pause-score", Side("mine", Text.Get("score.you"), v.Ours), Side("", Text.Get("score.leader"), v.Theirs)) : Kit.Box("pause-score", Side(Board.Cls(v.Squad), Text.Name(v.Squad), v.Ours), Side(Board.Cls(Look.Other(v.Squad)), Text.Name(Look.Other(v.Squad)), v.Theirs));
            El = Kit.Box("pause", new Veil("pause-veil", false, 0.95f, 0.8f), Kit.Box("pause-map", new Shade("plan-shade", 0.5f, 0.5f, 0.9f), new PlanView("pause-plan").Set(Host.Plan(v.Level.Id), v.Mode == PlayMode.Bomb)).Ghost(),
                Kit.Box("pause-words", Kit.Txt(Kit.Caps(Text.Name(v.Mode)), "load-mode"), Kit.Txt(Kit.Caps(Text.LevelName(v.Level)), "stage-name"), line == null ? null : Kit.Txt(line, "body lead"), score).Ghost(),
                Kit.Box("menu-list", First, Kit.Item(Text.Get("menu.settings"), () => Ui.OpenSettings()),
                    v.Net ? null : Kit.Item(Text.Get("pause.restart"), () => Ui.Confirm(Text.Get("pause.restart.title"), Text.Get("pause.restart.text"), Text.Get("pause.restart"), Host.Restart)),
                    Kit.Item(Text.Get(v.Net ? "lan.leave" : "pause.menu"), () => Ui.Confirm(Text.Get("pause.menu.title"), Text.Get("pause.menu.text"), Text.Get(v.Net ? "lan.leave" : "pause.menu"), () => { if (v.Net) Host.LeaveRoom(); Host.LeaveGame(); Ui.ShowMenu(); }))),
                new Hints(("Enter", "A", "hint.select"), ("Esc", "B", "pause.resume")));
        }
        void Resume() { Ui.ShowGame(); Host.Resume(); }
        public override bool Back() { Resume(); return true; }
    }

    /// <summary>Fim de partida: resultado e ações na coluna da esquerda, placar à direita, sobre a foto do mapa.</summary>
    abstract class ResultScreen : Screen
    {
        protected void Lay(LevelVm level, ScoresVm s, int outcome, string who, string line, int coins, VisualElement facts)
        {
            bool solo = s.Mode == PlayMode.FreeForAll; First = Kit.Item(Text.Get("end.again"), Host.Restart);
            El = Kit.Box("end " + (outcome > 0 ? "win" : outcome < 0 ? "lose" : "draw"), Kit.Wall(Look.Shot(Host, level.Id)), new Veil("pause-veil", false, 0.9f, 0.6f),
                Kit.Box("end-words", Kit.Txt(Kit.Caps(Text.Get(outcome > 0 ? "end.victory" : outcome < 0 ? "end.defeat" : "end.draw")), "end-verdict"), who == null ? null : Kit.Txt(who, "end-who"), Kit.Txt(Text.Name(s.Mode) + ", " + Text.LevelName(level) + ".", "body"), Kit.Txt(line, "body"), coins > 0 ? Kit.Txt(Text.Get("end.coins", Num.Fmt(coins)), "body end-coins") : null, facts).Ghost(),
                Kit.Box("menu-list", First, Kit.Item(Text.Get("end.change"), () => { Host.LeaveGame(); Ui.ShowSetup(s.Mode); }), Kit.Item(Text.Get("end.menu"), () => Back())),
                Kit.Box("end-main", Board.Table(s), s.Rounds == null ? null : Board.Trail(s, true)).Ghost(), new Hints(("Enter", "A", "hint.select")));
        }
        public override bool Back() { Host.LeaveGame(); Ui.ShowMenu(); return true; }
    }
    sealed class MatchEndScreen : ResultScreen
    {
        public MatchEndScreen(MatchEndVm v)
        {
            var s = v.Scores; bool solo = s.Mode == PlayMode.FreeForAll; var w = v.Outcome > 0 ? s.Squad : Look.Other(s.Squad);
            string who = v.Outcome == 0 ? null : !solo ? Text.Get(w == SquadId.Police ? "squad.police.win" : "squad.rust.win") : v.Outcome > 0 ? null : Text.Get("end.ffa.lose", s.OursRows.Count > 0 ? s.OursRows[0].Name : "");
            Lay(v.Level, s, v.Outcome, who, Text.Get("end.place", v.Place, v.People, Num.Pct(v.Accuracy)), v.Coins, null);
        }
    }
    sealed class RoundsEndScreen : ResultScreen
    {
        public RoundsEndScreen(RoundsEndVm v)
        {
            var s = v.Scores; bool bomb = s.Mode == PlayMode.Bomb;
            Lay(v.Level, s, v.Outcome, v.Outcome == 0 ? null : Text.Get(v.Outcome > 0 ? "end.win" : "end.lose"), Text.Get("end.rounds", s.Rounds?.Count ?? 0, Mathf.Max(1, Mathf.RoundToInt(v.Time / 60))) + ".", v.Coins,
                Kit.Box("facts", bomb ? Kit.Fact(Text.Get("end.plants"), Num.Int(v.Plants)) : null, bomb ? Kit.Fact(Text.Get("end.defuses"), Num.Int(v.Defuses)) : null, Kit.Fact(Text.Get("end.heads"), Num.Int(v.Heads)), Kit.Fact(Text.Get("end.survived"), Num.Int(v.Survived))));
        }
    }
}
