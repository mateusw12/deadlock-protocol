using System.Collections.Generic;
using System.Linq;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Monta o modo bomba ou a partida livre: cenário com foto e planta à esquerda, regras à direita.</summary>
    sealed class SetupScreen : Screen
    {
        static readonly int[] Minutes = { 3, 5, 10, 15 };
        readonly BombSetup _b; readonly MatchSetup _m; readonly bool _room; readonly VisualElement _photo = Kit.Box("stage-photo"), _sign = Kit.Box("stage-sign"), _team = Kit.Box("team-pair"); readonly PlanView _plan = new PlanView("stage-plan"); readonly List<(int level, Button b)> _maps = new List<(int, Button)>(); readonly List<(SquadId id, Button b)> _teams = new List<(SquadId, Button)>();
        int Level { get => _b?.Level ?? _m.Level; set { if (_b != null) _b.Level = value; else _m.Level = value; } }

        public SetupScreen(BombSetup b) { _b = b; Build(); }
        public SetupScreen(MatchSetup m, bool room) { _m = m; _room = room; Build(); }

        void Build()
        {
            var levels = Host.Campaign.Levels; var row = Kit.Box("map-row");
            foreach (var l in levels.Where(l => _b == null || l.Bomb)) { var b = Kit.Press(() => Pick(l.Index), "map-card", Kit.Picture(Host.Photo(l.Id), "fill"), Kit.Box("map-lamp"), Kit.Txt(Text.LevelName(l), "map-name")); _maps.Add((l.Index, b)); row.Add(b); }
            string[] skills = { Text.Get("skill.easy"), Text.Get("skill.normal"), Text.Get("skill.hard"), Text.Get("skill.extreme") };
            foreach (var id in new[] { SquadId.Police, SquadId.Rust })
            {
                var q = id; string look = _b != null ? Text.Get(id == SquadId.Rust ? "setup.attack" : "setup.defense") : Text.Get(id == SquadId.Police ? "squad.police.look" : "squad.rust.look");
                var t = Kit.Press(() => PickTeam(q), "team " + (id == SquadId.Police ? "police" : "rust"), Kit.Picture(Host.TeamPhoto(id), "team-photo"), Kit.Box("team-words", Kit.Txt(Text.Name(id), "team-name"), Kit.Txt(look, "team-look"))); _teams.Add((id, t)); _team.Add(t);
            }
            First = Kit.Btn(Text.Get(_room ? "setup.use" : "setup.start"), Start, "primary wide");
            var side = Kit.Box("setup-side", Kit.Txt(Text.Get(_b != null ? "setup.side" : "setup.team"), "h3"), _team, Kit.Box("opts",
                    _m == null ? null : Kit.Row(Text.Get("setup.people"), Text.Get("setup.people.note"), new Segment(new[] { "1", "2", "3", "4", "5", "6", "7", "8" }, _m.PerTeam - 1, i => _m.PerTeam = i + 1, "tight")),
                    _m == null ? null : Kit.Row(Text.Get("setup.minutes"), null, new Segment(Minutes.Select(n => n.ToString()).ToArray(), Mathf.Max(0, System.Array.IndexOf(Minutes, _m.Minutes)), i => _m.Minutes = Minutes[i], "tight")),
                    Kit.Box("opt tall", Kit.Box("opt-words", Kit.Txt(Text.Get("setup.bots"), "opt-name"), Kit.Txt(Text.Get("setup.bots.note"), "opt-note")).Ghost(), new Segment(skills, (int)(_b?.Skill ?? _m.Skill), i => { if (_b != null) _b.Skill = (BotSkill)i; else _m.Skill = (BotSkill)i; }, "full")),
                    Kit.Row(Text.Get("setup.fire"), Text.Get(_b != null ? "setup.fire.bomb" : "setup.fire.free"), new Switch(_b?.FriendlyFire ?? _m.FriendlyFire, v => { if (_b != null) _b.FriendlyFire = v; else _m.FriendlyFire = v; }))),
                Kit.Box("grow"), Kit.Txt(Text.Get(_b != null ? "setup.bomb.rule" : "setup.free.rule"), "hint"), First);
            El = Kit.Box("setup", Kit.Header(Text.Get(_b != null ? "menu.bomb" : "menu.free"), Cancel), Kit.Box("setup-body", Kit.Box("stage", Kit.Box("stage-view", _photo, Kit.Box("stage-side", _plan), _sign), row), side));
            Pick(Level); PickTeam(_b != null ? (_b.Side == Side.Attack ? SquadId.Rust : SquadId.Police) : _m.Squad);
        }
        void Pick(int level)
        {
            Level = level; var l = Host.Campaign.Levels[level]; Kit.SetPicture(_photo, Host.Photo(l.Id)); _plan.Set(Host.Plan(l.Id), _b != null); _sign.Clear(); _sign.Add(Kit.Sign(l)); foreach (var (i, b) in _maps) b.EnableInClassList("on", i == level);
        }
        void PickTeam(SquadId id) { if (_b != null) _b.Side = id == SquadId.Rust ? Side.Attack : Side.Defense; else _m.Squad = id; foreach (var (q, b) in _teams) b.EnableInClassList("on", q == id); }
        void Start() { if (_b != null) Host.StartBomb(_b); else if (_room) Host.SetRoomMatch(_m); else Host.StartMatch(_m); }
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
            var l = Host.Campaign.Levels[r.Match.Level]; var crew = Kit.Box("crew"); RoomGuest me = r.Guests.FirstOrDefault(g => g.You); SquadId ours = r.Match.Squad;
            for (int i = 0; i < r.Max; i++)
            {
                if (i >= r.Guests.Count) { crew.Add(Kit.Box("guest empty", Kit.Box("node"), Kit.Txt(Text.Get("lan.waiting"), "guest-name"))); continue; }
                var g = r.Guests[i]; var q = g.Rival ? Look.Other(ours) : ours;
                crew.Add(Kit.Box("guest", Kit.Box("node lit"), Kit.Txt(g.Name, "guest-name"), g.Host ? Kit.Txt(Text.Get("lan.host"), "tag") : null, g.You ? Kit.Txt(Text.Get("lan.you"), "tag") : null, Kit.Box("grow"), Kit.Txt(Text.Name(q), "guest-team " + (q == SquadId.Police ? "police" : "rust"))));
            }
            var go = r.YouHost ? Kit.Btn(Text.Get("setup.start"), Host.StartRoom, "primary") : null; go?.SetEnabled(r.CanStart); var leave = Kit.Btn(Text.Get("lan.leave"), Quit); First = go != null && r.CanStart ? go : leave;
            El = Kit.Box("room", Kit.Backdrop(Host.Photo(l.Id)), Kit.Box("room-body", Kit.Txt(Text.Get("lan.room"), "h1"), Kit.Txt(Text.LevelName(l) + ". " + Text.Get("lan.summary", r.Match.PerTeam, r.Match.Minutes, Text.Get("skill." + r.Match.Skill.ToString().ToLowerInvariant()).ToLowerInvariant()) + ".", "body"), crew,
                r.YouHost ? Kit.Box("share", Kit.Txt(Text.Get("lan.share"), "opt-note"), Kit.Txt(r.Address, "share-code")) : Kit.Row(Text.Get("lan.side"), null, new Segment(new[] { Text.Get("lan.side.same"), Text.Get("lan.side.rival") }, me != null && me.Rival ? 1 : 0, i => Host.SetRoomSide(i == 1))),
                Kit.Txt(Text.Get(!r.YouHost ? "lan.wait.host" : r.CanStart ? "lan.ready" : "lan.wait.guest"), "hint"), Kit.Box("actions", go, r.YouHost ? Kit.Btn(Text.Get("lan.change"), () => Ui.Open(new SetupScreen(r.Match.Clone(), true))) : null, leave)));
        }
        void Quit() { Host.LeaveRoom(); Ui.OpenLan(); }
        public override bool Back() { Quit(); return true; }
    }
}
