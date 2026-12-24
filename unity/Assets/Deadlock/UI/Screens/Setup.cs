using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Monta a partida: modo no alto, cenário com foto e planta à esquerda, regras à direita. As listas vêm de Host.Setup.</summary>
    sealed class SetupScreen : Screen
    {
        readonly bool _room; MatchSetup _m; ModeVm _mode;
        readonly Dictionary<PlayMode, MatchSetup> _drafts = new Dictionary<PlayMode, MatchSetup>(); readonly List<(PlayMode mode, Button b)> _tabs = new List<(PlayMode, Button)>();
        readonly VisualElement _body = Kit.Box("setup-body"), _photo = Kit.Box("stage-photo"), _sign = Kit.Box("stage-sign"); readonly PlanView _plan = new PlanView("stage-plan");
        readonly List<(int level, Button b)> _maps = new List<(int, Button)>(); readonly List<(SquadId id, Button b)> _teams = new List<(SquadId, Button)>();
        SetupVm Data => Host.Setup;
        bool Rounds => _m.Mode == PlayMode.Bomb || _m.Mode == PlayMode.Elimination;

        public SetupScreen(MatchSetup m, bool room)
        {
            _m = m; _room = room; _mode = Data.Of(m.Mode); if (_mode == null || !_mode.Available) { _mode = Data.Modes[0]; _m.Mode = _mode.Mode; }
            var modes = Kit.Box("mode-row");
            foreach (var v in Data.Modes)
            {
                var q = v; var b = Kit.Press(() => Switch(q.Mode), "mode-tab", Kit.Box("node", v.Available ? null : new Icon("lock")), Kit.Box("mode-words", Kit.Txt(Text.Name(v.Mode), "mode-name"), Kit.Txt(Text.Get(v.Available ? "mode." + v.Mode + ".short" : "mode.soon"), "mode-note")));
                b.SetEnabled(v.Available); _tabs.Add((v.Mode, b)); modes.Add(b);
            }
            El = Kit.Box("setup", Kit.Header(Text.Get("menu.play"), Cancel), modes, _body);
            Build();
        }

        public override void Tab(int d)
        {
            int n = Data.Modes.Count, i = 0; while (i < n - 1 && Data.Modes[i].Mode != _m.Mode) i++;
            for (int k = 0; k < n; k++) { i = (i + d + n) % n; if (Data.Modes[i].Available) break; }
            UiRoot.Play(UiCue.Click); Switch(Data.Modes[i].Mode); foreach (var (mode, b) in _tabs) if (mode == _m.Mode) b.Focus();
        }
        void Switch(PlayMode mode)
        {
            if (mode == _m.Mode) return; _drafts[_m.Mode] = _m;
            var next = _drafts.TryGetValue(mode, out var d) ? d : Host.LastOf(mode).Clone(); next.Mode = mode; next.Level = _m.Level; next.Skill = _m.Skill; _m = next; _mode = Data.Of(mode); Build();
        }

        static int Fit(int[] list, int value, int fallback) => list == null || System.Array.IndexOf(list, value) >= 0 ? value : System.Array.IndexOf(list, fallback) >= 0 ? fallback : list[0];
        /// <summary>Valores fora das listas voltam para dentro delas, e a partida nunca fica sem fim.</summary>
        void Clamp()
        {
            _m.PerTeam = Fit(_mode.PerTeam, _m.PerTeam, 5); _m.Rivals = Fit(_mode.PerTeam, _m.Rivals > 0 ? _m.Rivals : _m.PerTeam, _m.PerTeam); _m.Players = Fit(_mode.Players, _m.Players, 8);
            _m.Minutes = Fit(_mode.Minutes, _m.Minutes, 5); _m.KillLimit = Fit(_mode.KillLimits, _m.KillLimit, 0); _m.WinRounds = Fit(_mode.WinRounds, _m.WinRounds, 7); _m.RoundTime = Fit(_mode.RoundTimes, _m.RoundTime, 105); _m.StartMoney = Fit(_mode.StartMoney, _m.StartMoney, 800);
            if (!Rounds && _m.Minutes == 0 && _m.KillLimit == 0 && _mode.Minutes != null) _m.Minutes = System.Array.Find(_mode.Minutes, n => n > 0);
        }

        void Build()
        {
            Clamp(); _body.Clear(); _maps.Clear(); _teams.Clear(); foreach (var (mode, b) in _tabs) b.EnableInClassList("on", mode == _m.Mode);
            var row = Kit.Box("map-row");
            foreach (var l in Data.Levels.Where(l => _m.Mode != PlayMode.Bomb || l.Bomb)) { int k = l.Index; var b = Kit.Press(() => Pick(k), "map-card", Kit.Picture(Host.Photo(l.Id), "fill"), Kit.Box("map-lamp"), Kit.Txt(Text.LevelName(l), "map-name")); _maps.Add((k, b)); row.Add(b); }

            VisualElement side = null;
            if (_m.Mode != PlayMode.FreeForAll)
            {
                var pair = Kit.Box("team-pair");
                foreach (var id in new[] { SquadId.Police, SquadId.Rust })
                {
                    var q = id; string look = Rounds ? Text.Get((id == SquadId.Rust ? "setup.attack" : "setup.defense") + (_m.Mode == PlayMode.Bomb ? "" : "First")) : Text.Get(id == SquadId.Police ? "squad.police.look" : "squad.rust.look");
                    var t = Kit.Press(() => PickTeam(q), "team " + (id == SquadId.Police ? "police" : "rust"), Kit.Picture(Host.TeamPhoto(id), "team-photo"), Kit.Box("team-words", Kit.Txt(Text.Name(id), "team-name"), Kit.Txt(look, "team-look"))); _teams.Add((id, t)); pair.Add(t);
                }
                side = Kit.Box("team-block", Kit.Txt(Text.Get(Rounds ? "setup.side" : "setup.team"), "h3"), pair);
            }
            else side = Kit.Box("team-block", Kit.Txt(Text.Get("setup.ffa"), "h3"), Kit.Txt(Text.Get("setup.ffa.note"), "body"));

            var opts = Kit.Scroll("opts"); Options(opts);
            First = Kit.Btn(Text.Get(_room ? "setup.use" : "setup.start"), Start, "primary wide");
            _body.With(Kit.Box("stage", Kit.Box("stage-view", _photo, Kit.Box("stage-side", _plan), _sign), row), Kit.Box("setup-side", side, opts, Kit.Txt(Text.Get("setup.rule." + _m.Mode), "hint"), First));
            int level = _maps.Any(x => x.level == _m.Level) ? _m.Level : _maps.Count > 0 ? _maps[0].level : 0; Pick(level); if (_m.Mode != PlayMode.FreeForAll) PickTeam(Rounds ? (_m.Side == Side.Attack ? SquadId.Rust : SquadId.Police) : _m.Squad);
        }

        void Options(ScrollView to)
        {
            Segment Choice(string label, string note, int[] list, int now, System.Func<int, string> show, System.Action<int> set, bool full = false)
            {
                if (list == null || list.Length == 0) return null;
                var seg = new Segment(list.Select(show).ToArray(), Mathf.Max(0, System.Array.IndexOf(list, now)), i => set(list[i]), full ? "full" : "tight");
                to.Add(full ? Kit.Box("opt tall", Words(label, note), seg) : Kit.Row(label, note, seg)); return seg;
            }
            VisualElement Words(string label, string note) => Kit.Box("opt-words", Kit.Txt(label, "opt-name"), note == null ? null : Kit.Txt(note, "opt-note")).Ghost();
            string N(int n) => Num.Int(n);

            Choice(Text.Get("setup.mine"), Text.Get("setup.mine.note"), _mode.PerTeam, _m.PerTeam, N, v => _m.PerTeam = v);
            Choice(Text.Get("setup.rivals"), null, _mode.PerTeam, _m.Rivals, N, v => _m.Rivals = v);
            if (_mode.Players != null) { var p = _mode.Players; to.Add(Kit.Row(Text.Get("setup.players"), Text.Get("setup.mine.note"), new Stepper(p.Select(N).ToArray(), Mathf.Max(0, System.Array.IndexOf(p, _m.Players)), i => _m.Players = p[i]))); }

            // Sem tempo e sem limite de abates a partida não acaba: a casa que faria isso fica desligada.
            Segment time = null, kills = null;
            void Guard() { if (time == null || kills == null) return; time.Allow(System.Array.IndexOf(_mode.Minutes, 0), _m.KillLimit > 0); kills.Allow(System.Array.IndexOf(_mode.KillLimits, 0), _m.Minutes > 0); }
            time = Choice(Text.Get("setup.minutes"), null, _mode.Minutes, _m.Minutes, n => n == 0 ? Text.Get("setup.none") : n + " min", v => { _m.Minutes = v; Guard(); }, true);
            kills = Choice(Text.Get("setup.kills"), _mode.Minutes != null && _mode.KillLimits != null ? Text.Get("setup.end.note") : null, _mode.KillLimits, _m.KillLimit, n => n == 0 ? Text.Get("setup.none") : N(n), v => { _m.KillLimit = v; Guard(); }, true);
            Guard();

            Choice(Text.Get("setup.rounds"), null, _mode.WinRounds, _m.WinRounds, N, v => _m.WinRounds = v);
            Choice(Text.Get("setup.roundTime"), null, _mode.RoundTimes, _m.RoundTime, n => n + " s", v => _m.RoundTime = v);
            Choice(Text.Get("setup.money"), null, _mode.StartMoney, _m.StartMoney, n => Num.Fmt(n), v => _m.StartMoney = v);

            string[] skills = { Text.Get("skill.easy"), Text.Get("skill.normal"), Text.Get("skill.hard"), Text.Get("skill.extreme") };
            to.Add(Kit.Box("opt tall", Words(Text.Get("setup.bots"), Text.Get("setup.bots.note")), new Segment(skills, (int)_m.Skill, i => _m.Skill = (BotSkill)i, "full")));
            if (_m.Mode != PlayMode.FreeForAll) to.Add(Kit.Row(Text.Get("setup.fire"), Text.Get(Rounds ? "setup.fire.rounds" : "setup.fire.teams"), new Switch(_m.FriendlyFire, v => _m.FriendlyFire = v)));
        }

        void Pick(int level)
        {
            _m.Level = level; var l = Data.Levels[level]; Kit.SetPicture(_photo, Host.Photo(l.Id)); _plan.Set(Host.Plan(l.Id), _m.Mode == PlayMode.Bomb); _sign.Clear(); _sign.Add(Kit.Sign(l)); if (!string.IsNullOrEmpty(l.Description)) _sign.Add(Kit.Txt(Text.Or("level." + l.Id + ".desc", l.Description), "stage-desc")); foreach (var (i, b) in _maps) b.EnableInClassList("on", i == level);
        }
        void PickTeam(SquadId id) { if (Rounds) _m.Side = id == SquadId.Rust ? Side.Attack : Side.Defense; else _m.Squad = id; foreach (var (q, b) in _teams) b.EnableInClassList("on", q == id); }
        void Start() { if (_room) Host.SetRoomMatch(_m); else Host.StartMatch(_m); }
        void Cancel() { if (_room) Host.SetRoomMatch(null); else Ui.ShowMenu(); }
        public override bool Back() { Cancel(); return true; }
    }

    /// <summary>Entrada da rede local: criar sala ou entrar em uma.</summary>
    sealed class LanScreen : Screen
    {
        public LanScreen()
        {
            var name = new TextField { value = Host.PlayerName, maxLength = 16 }.Cls("field"); var address = new TextField { value = "", maxLength = 40 }.Cls("field");
            string Name() => string.IsNullOrWhiteSpace(name.value) ? Host.PlayerName : name.value.Trim();
            First = Kit.Btn(Text.Get("lan.create"), () => Host.HostRoom(Name()), "primary"); var join = Kit.Btn(Text.Get("lan.join.go"), () => { if (address.value.Trim().Length > 0) Host.JoinRoom(Name(), address.value.Trim()); else { UiRoot.Play(UiCue.Deny); address.Focus(); } });
            El = Kit.Box("plain", Kit.Header(Text.Get("menu.lan"), Ui.ShowMenu), Kit.Box("lan", Kit.Txt(Text.Get("lan.intro"), "body lead"), Kit.Box("lan-name", Kit.Txt(Text.Get("lan.name"), "h3"), name),
                Kit.Box("lan-pair", Kit.Box("plate lan-card", new Icon("wifi", "lan-icon"), Kit.Txt(Text.Get("lan.create"), "h2"), Kit.Txt(Text.Get("lan.create.note"), "body"), Kit.Box("grow"), First), Kit.Box("plate lan-card", new Icon("user", "lan-icon"), Kit.Txt(Text.Get("lan.join"), "h2"), Kit.Txt(Text.Get("lan.address"), "opt-name"), address, Kit.Txt(Text.Get("lan.address.hint"), "hint"), Kit.Box("grow"), join))));
        }
        public override bool Back() { Ui.ShowMenu(); return true; }
    }

    sealed class RoomScreen : Screen
    {
        public RoomScreen(RoomVm r)
        {
            var l = Host.Setup.Levels[r.Match.Level]; var crew = Kit.Box("crew"); RoomGuest me = r.Guests.FirstOrDefault(g => g.You); SquadId ours = r.Match.Squad; bool solo = r.Match.Mode == PlayMode.FreeForAll;
            for (int i = 0; i < r.Max; i++)
            {
                if (i >= r.Guests.Count) { crew.Add(Kit.Box("guest empty", Kit.Box("node"), Kit.Txt(Text.Get("lan.waiting"), "guest-name"))); continue; }
                var g = r.Guests[i]; var q = g.Rival ? Look.Other(ours) : ours;
                crew.Add(Kit.Box("guest", Kit.Box("node lit"), Kit.Txt(g.Name, "guest-name"), g.Host ? Kit.Txt(Text.Get("lan.host"), "tag") : null, g.You ? Kit.Txt(Text.Get("lan.you"), "tag") : null, Kit.Box("grow"), solo ? null : Kit.Txt(Text.Name(q), "guest-team " + (q == SquadId.Police ? "police" : "rust"))));
            }
            var go = r.YouHost ? Kit.Btn(Text.Get("setup.start"), Host.StartRoom, "primary") : null; go?.SetEnabled(r.CanStart); var leave = Kit.Btn(Text.Get("lan.leave"), Quit); First = go != null && r.CanStart ? go : leave;
            string summary = Text.Name(r.Match.Mode) + ", " + Text.LevelName(l) + ". " + Text.Sizes(r.Match) + ", " + Text.Condition(r.Match) + ", " + Text.Get("lan.bots", Text.Get("skill." + r.Match.Skill.ToString().ToLowerInvariant()).ToLowerInvariant()) + ".";
            El = Kit.Box("room", Kit.Backdrop(Host.Photo(l.Id)), Kit.Box("room-body", Kit.Txt(Text.Get("lan.room"), "h1"), Kit.Txt(summary, "body"), crew,
                r.YouHost ? Kit.Box("share", Kit.Txt(Text.Get("lan.share"), "opt-note"), Kit.Txt(r.Address, "share-code")) : solo ? null : Kit.Row(Text.Get("lan.side"), null, new Segment(new[] { Text.Get("lan.side.same"), Text.Get("lan.side.rival") }, me != null && me.Rival ? 1 : 0, i => Host.SetRoomSide(i == 1))),
                Kit.Txt(Text.Get(!r.YouHost ? "lan.wait.host" : r.CanStart ? "lan.ready" : "lan.wait.guest"), "hint"), Kit.Box("actions", go, r.YouHost ? Kit.Btn(Text.Get("lan.change"), () => Ui.Open(new SetupScreen(r.Match.Clone(), true))) : null, leave)));
        }
        void Quit() { Host.LeaveRoom(); Ui.OpenLan(); }
        public override bool Back() { Quit(); return true; }
    }
}
