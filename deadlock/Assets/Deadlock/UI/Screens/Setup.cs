using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>
    /// Monta a partida sobre a foto do mapa: modos no alto, lista de mapas à esquerda, planta, nome e clima no meio, time e regras à direita.
    /// As listas vêm de Host.Setup; o mapa corta o tamanho dos times (MaxPerTeam) e os climas (Weathers).
    /// </summary>
    sealed class SetupScreen : Screen
    {
        readonly bool _room; MatchSetup _m; ModeVm _mode; int _builtMax;
        readonly Dictionary<PlayMode, MatchSetup> _drafts = new Dictionary<PlayMode, MatchSetup>(); readonly List<(PlayMode mode, Button b)> _tabs = new List<(PlayMode, Button)>();
        readonly VisualElement _body = Kit.Box("setup-body"), _photo = Kit.Box("setup-photo").Ghost(), _sign = Kit.Box("stage-sign").Ghost(), _sky = Kit.Box("sky"); readonly PlanView _plan = new PlanView("stage-plan"); ScrollView _opts;
        readonly List<(int level, Button b)> _maps = new List<(int, Button)>(); readonly List<(SquadId id, Button b)> _teams = new List<(SquadId, Button)>();
        SetupVm Data => Host.Setup;
        bool Rounds => _m.Mode == PlayMode.Bomb || _m.Mode == PlayMode.Elimination;
        LevelVm Map => Data.Levels[_m.Level];

        public SetupScreen(MatchSetup m, bool room)
        {
            _m = m; _room = room; _mode = Data.Of(m.Mode); if (_mode == null || !_mode.Available) { _mode = Data.Modes[0]; _m.Mode = _mode.Mode; }
            var modes = Kit.Box("mode-row");
            foreach (var v in Data.Modes)
            {
                var q = v; var b = Kit.Press(() => Switch(q.Mode), "mode-tab", Kit.Txt(Kit.Caps(Text.Name(v.Mode)), "mode-name"), v.Available ? null : Kit.Txt(Text.Get("mode.soon"), "mode-note"));
                b.SetEnabled(v.Available); _tabs.Add((v.Mode, b)); modes.Add(b);
            }
            El = Kit.Box("setup", _photo, Kit.Box("setup-shade").Ghost(), new Veil("setup-left-veil", false, 0.9f, 0.55f), new Veil("setup-right-veil", false, 0.96f, 0.78f, true), new Veil("setup-bottom-veil", true, 0.9f, 0.45f),
                Kit.Box("setup-frame", Kit.Box("setup-top", Kit.Back(Cancel), Kit.Txt(Kit.Caps(Text.Get("menu.play")), "setup-title"), modes), _body, new Hints(("Enter", "A", "hint.select"), ("Esc", "B", "hint.back"), ("Q  E", "LB  RB", "hint.modes"))));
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
            var next = _drafts.TryGetValue(mode, out var d) ? d : Host.LastOf(mode).Clone(); next.Mode = mode; next.Level = _m.Level; next.Skill = _m.Skill; next.Weather = _m.Weather; _m = next; _mode = Data.Of(mode); Build();
        }

        static int Fit(int[] list, int value, int fallback) => list == null || list.Length == 0 || System.Array.IndexOf(list, value) >= 0 ? value : System.Array.IndexOf(list, fallback) >= 0 ? fallback : list[0];
        static int[] UpTo(int[] list, int max) => list?.Where(n => n <= max).ToArray();
        int[] PerTeam => UpTo(_mode.PerTeam, Map.MaxPerTeam);
        int[] People => UpTo(_mode.Players, Map.MaxPerTeam * 2);
        /// <summary>Valores fora das listas voltam para dentro delas, e a partida nunca fica sem fim. Time grande demais para o mapa cai no máximo dele.</summary>
        void Clamp()
        {
            int max = Map.MaxPerTeam; _m.PerTeam = Fit(PerTeam, Mathf.Min(_m.PerTeam, max), 5); _m.Rivals = Fit(PerTeam, Mathf.Min(_m.Rivals > 0 ? _m.Rivals : _m.PerTeam, max), _m.PerTeam); _m.Players = Fit(People, Mathf.Min(_m.Players, max * 2), 8);
            _m.Minutes = Fit(_mode.Minutes, _m.Minutes, 5); _m.KillLimit = Fit(_mode.KillLimits, _m.KillLimit, 0); _m.WinRounds = Fit(_mode.WinRounds, _m.WinRounds, 7); _m.RoundTime = Fit(_mode.RoundTimes, _m.RoundTime, 105); _m.StartMoney = Fit(_mode.StartMoney, _m.StartMoney, 800); _m.Points = Fit(_mode.Points, _m.Points, 500);
            if (!Rounds && _m.Mode != PlayMode.Conquest && _m.Minutes == 0 && _m.KillLimit == 0 && _mode.Minutes != null) _m.Minutes = System.Array.Find(_mode.Minutes, n => n > 0);
            if (_m.Weather == MatchWeather.Dynamic ? !Host.Settings.DynamicWeather : !Map.Weathers.Contains(_m.Weather)) _m.Weather = Host.Settings.DynamicWeather ? MatchWeather.Dynamic : Map.Weathers[0];
        }

        void Build()
        {
            _body.Clear(); _maps.Clear(); _teams.Clear(); foreach (var (mode, b) in _tabs) b.EnableInClassList("on", mode == _m.Mode);
            var list = Kit.Scroll("map-list");
            foreach (var l in Data.Levels.Where(l => (_m.Mode != PlayMode.Bomb || l.Bomb) && (_m.Mode != PlayMode.Conquest || l.Conquest)))
            {
                int k = l.Index; var b = Kit.Press(() => Pick(k), "map-card", Kit.Box("map-frame", Kit.Picture(Look.Shot(Host, l.Id), "map-shot"), new Veil("map-veil", false, 0.9f, 0.45f)).Ghost(), Kit.Txt(Kit.Caps(Text.LevelName(l)), "map-name"), Kit.Txt(Text.Get("setup.upto", l.MaxPerTeam), "map-size")); _maps.Add((k, b)); list.Add(b);
            }
            if (!_maps.Any(x => x.level == _m.Level) && _maps.Count > 0) _m.Level = _maps[0].level;

            VisualElement side = null;
            if (_m.Mode != PlayMode.FreeForAll)
            {
                var pair = Kit.Box("team-pair");
                foreach (var id in new[] { SquadId.Police, SquadId.Rust })
                {
                    var q = id; string look = Rounds ? Text.Get(id == SquadId.Rust ? "setup.attack.short" : "setup.defense.short") : null;
                    var t = Kit.Press(() => PickTeam(q), "team " + (id == SquadId.Police ? "police" : "rust"), Kit.Box("team-frame", Kit.Picture(Look.Team(Host, id), "team-photo"), new Veil("team-veil", true, 0.95f, 0.55f)).Ghost(), Kit.Box("team-words", Kit.Txt(Kit.Caps(Text.Name(id)), "team-name"), look == null ? null : Kit.Txt(look, "team-look"))); _teams.Add((id, t)); pair.Add(t);
                }
                side = Kit.Box("team-block", Kit.Txt(Text.Get(Rounds ? "setup.side" : "setup.team"), "part"), pair);
            }
            else side = Kit.Box("team-block", Kit.Txt(Text.Get("setup.ffa"), "part"), Kit.Txt(Text.Get("setup.ffa.note"), "body"));

            _opts = Kit.Scroll("opts");
            First = Kit.Btn(Kit.Caps(Text.Get(_room ? "setup.use" : "setup.start")), Start, "go");
            _body.With(Kit.Box("maps", Kit.Txt(Text.Get("setup.maps"), "part"), list), Kit.Box("stage", new Shade("plan-shade", 0.5f, 0.4f, 0.85f), _plan, _sign, _sky), Kit.Box("setup-side", side, Kit.Txt(Text.Get("setup.rules"), "part"), _opts, First));
            _builtMax = 0; Pick(_m.Level); if (_m.Mode != PlayMode.FreeForAll) PickTeam(Rounds ? (_m.Side == Side.Attack ? SquadId.Rust : SquadId.Police) : _m.Squad);
        }

        void Options(ScrollView to)
        {
            void Choice(string label, int[] list, int now, System.Func<int, string> show, System.Action<int> set)
            {
                if (list == null || list.Length == 0) return;
                to.Add(Kit.Row(label, null, new Stepper(list.Select(show).ToArray(), Mathf.Max(0, System.Array.IndexOf(list, now)), i => set(list[i]))));
            }
            Segment Wide(string label, int[] list, int now, System.Func<int, string> show, System.Action<int> set)
            {
                if (list == null || list.Length == 0) return null;
                var seg = new Segment(list.Select(show).ToArray(), Mathf.Max(0, System.Array.IndexOf(list, now)), i => set(list[i]), "full"); to.Add(Kit.Box("opt tall", Kit.Txt(label, "opt-name"), seg)); return seg;
            }
            string N(int n) => Num.Int(n);

            Choice(Text.Get("setup.mine"), PerTeam, _m.PerTeam, N, v => _m.PerTeam = v);
            Choice(Text.Get("setup.rivals"), PerTeam, _m.Rivals, N, v => _m.Rivals = v);
            Choice(Text.Get("setup.players"), People, _m.Players, N, v => _m.Players = v);

            // Sem tempo e sem limite de abates a partida não acaba: a casa que faria isso fica desligada.
            Segment time = null, kills = null;
            void Guard() { if (time == null || kills == null) return; time.Allow(System.Array.IndexOf(_mode.Minutes, 0), _m.KillLimit > 0); kills.Allow(System.Array.IndexOf(_mode.KillLimits, 0), _m.Minutes > 0); }
            time = Wide(Text.Get("setup.minutes"), _mode.Minutes, _m.Minutes, n => n == 0 ? Text.Get("setup.none") : n + " min", v => { _m.Minutes = v; Guard(); });
            kills = Wide(Text.Get("setup.kills"), _mode.KillLimits, _m.KillLimit, n => n == 0 ? Text.Get("setup.none") : N(n), v => { _m.KillLimit = v; Guard(); });
            Guard();

            Choice(Text.Get("setup.points"), _mode.Points, _m.Points, Num.Fmt, v => _m.Points = v);
            Choice(Text.Get("setup.rounds"), _mode.WinRounds, _m.WinRounds, N, v => _m.WinRounds = v);
            Choice(Text.Get("setup.roundTime"), _mode.RoundTimes, _m.RoundTime, n => n + " s", v => _m.RoundTime = v);
            Choice(Text.Get("setup.money"), _mode.StartMoney, _m.StartMoney, n => "$ " + Num.Fmt(n), v => _m.StartMoney = v);
            Choice(Text.Get("setup.bots"), new[] { 0, 1, 2, 3 }, (int)_m.Skill, n => Text.Get("skill." + ((BotSkill)n).ToString().ToLowerInvariant()), v => _m.Skill = (BotSkill)v);
            if (_m.Mode != PlayMode.FreeForAll) to.Add(Kit.Row(Text.Get("setup.fire"), null, new Switch(_m.FriendlyFire, v => _m.FriendlyFire = v)));
        }

        /// <summary>Dinâmico e os climas fixos que o mapa aceita, cada um com o que muda na partida.</summary>
        void Sky()
        {
            var kinds = new List<MatchWeather>(); if (Host.Settings.DynamicWeather) kinds.Add(MatchWeather.Dynamic); foreach (var w in Map.Weathers) if (!kinds.Contains(w)) kinds.Add(w);
            var note = Kit.Txt("", "sky-note"); void Say() => note.text = Text.Get("weather." + _m.Weather + ".note"); Say(); _sky.Clear();
            _sky.With(Kit.Box("sky-top", Kit.Txt(Text.Get("setup.weather"), "part"), note).Ghost(), new Segment(kinds.Select(w => Text.Get("weather." + w)).ToArray(), kinds.IndexOf(_m.Weather), i => { _m.Weather = kinds[i]; Say(); }, "full weather", kinds.Select(w => "w-" + w).ToArray()) { Leaves = true });
        }

        void Pick(int level)
        {
            _m.Level = level; Clamp(); var l = Map; Kit.SetPicture(_photo, Look.Shot(Host, l.Id)); _plan.Set(Host.Plan(l.Id), _m.Mode == PlayMode.Bomb);
            _sign.Clear(); _sign.With(Kit.Txt(Kit.Caps(Text.LevelName(l)), "stage-name"), Kit.Txt(Text.LevelPlace(l), "stage-place"), string.IsNullOrEmpty(l.Description) ? null : Kit.Txt(Text.Or("level." + l.Id + ".desc", l.Description), "stage-desc"));
            foreach (var (i, b) in _maps) b.EnableInClassList("on", i == level); Sky();
            if (_builtMax != l.MaxPerTeam) { _builtMax = l.MaxPerTeam; _opts.Clear(); Options(_opts); }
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
            First = Kit.Btn(Text.Get("lan.create"), () => Host.HostRoom(Name()), "primary wide"); var join = Kit.Btn(Text.Get("lan.join.go"), () => { if (address.value.Trim().Length > 0) Host.JoinRoom(Name(), address.value.Trim()); else { UiRoot.Play(UiCue.Deny); address.Focus(); } }, "wide");
            El = Kit.Box("lan", Kit.Wall(Look.Art("menu")), Kit.Box("setup-frame", Kit.Top(Text.Get("menu.lan"), Ui.ShowMenu), Kit.Box("set-body lan-body", Kit.Txt(Text.Get("lan.intro"), "body lead"),
                Kit.Box("lan-pair", Kit.Box("lan-card", Kit.Txt(Kit.Caps(Text.Get("lan.create")), "stage-name"), Kit.Txt(Text.Get("lan.create.note"), "body"), Kit.Txt(Text.Get("lan.name"), "part"), name, Kit.Box("grow"), First),
                    Kit.Box("lan-card", Kit.Txt(Kit.Caps(Text.Get("lan.join")), "stage-name"), Kit.Txt(Text.Get("lan.address.hint"), "body"), Kit.Txt(Text.Get("lan.address"), "part"), address, Kit.Box("grow"), join))), new Hints(("Enter", "A", "hint.select"), ("Esc", "B", "hint.back"))));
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
                if (i >= r.Guests.Count) { crew.Add(Kit.Box("guest empty", Kit.Txt(Text.Get("lan.waiting"), "guest-name"))); continue; }
                var g = r.Guests[i]; var q = g.Rival ? Look.Other(ours) : ours;
                crew.Add(Kit.Box("guest" + (g.You ? " me" : ""), Kit.Txt(g.Name, "guest-name"), g.Host ? Kit.Txt(Text.Get("lan.host"), "tag") : null, g.You ? Kit.Txt(Text.Get("lan.you"), "tag") : null, Kit.Box("grow"), solo ? null : Kit.Txt(Text.Name(q), "guest-team " + (q == SquadId.Police ? "police" : "rust"))));
            }
            var go = r.YouHost ? Kit.Btn(Kit.Caps(Text.Get("setup.start")), Host.StartRoom, "go") : null; go?.SetEnabled(r.CanStart); var leave = Kit.Btn(Text.Get("lan.leave"), Quit); First = go != null && r.CanStart ? go : leave;
            string rules = Text.Sizes(r.Match) + ", " + Text.Condition(r.Match) + ", " + Text.Get("lan.bots", Text.Get("skill." + r.Match.Skill.ToString().ToLowerInvariant()).ToLowerInvariant());
            El = Kit.Box("room", Kit.Wall(Look.Shot(Host, l.Id), true), Kit.Box("setup-frame", Kit.Top(Text.Get("lan.room"), Quit), Kit.Box("set-body room-body",
                Kit.Box("room-side", Kit.Txt(Text.Get("lan.crew", r.Guests.Count, r.Max), "part"), crew, r.YouHost ? null : solo ? null : Kit.Row(Text.Get("lan.side"), null, new Segment(new[] { Text.Get("lan.side.same"), Text.Get("lan.side.rival") }, me != null && me.Rival ? 1 : 0, i => Host.SetRoomSide(i == 1))),
                    r.YouHost ? Kit.Box("share", Kit.Txt(Text.Get("lan.share"), "part"), Kit.Txt(r.Address, "share-code")) : null),
                Kit.Box("grow"), Kit.Box("room-main", Kit.Txt(Kit.Caps(Text.Name(r.Match.Mode)), "h2"), Kit.Txt(Kit.Caps(Text.LevelName(l)), "stage-name"), Kit.Txt(rules, "body lead"), Kit.Txt(Text.Get(!r.YouHost ? "lan.wait.host" : r.CanStart ? "lan.ready" : "lan.wait.guest"), "body"), Kit.Box("actions", leave, r.YouHost ? Kit.Btn(Text.Get("lan.change"), () => Ui.Open(new SetupScreen(r.Match.Clone(), true))) : null), go)), new Hints(("Enter", "A", "hint.select"), ("Esc", "B", "hint.back"))));
        }
        void Quit() { Host.LeaveRoom(); Ui.OpenLan(); }
        public override bool Back() { Quit(); return true; }
    }
}
