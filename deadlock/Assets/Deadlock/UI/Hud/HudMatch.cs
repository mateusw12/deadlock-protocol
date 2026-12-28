using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    public sealed partial class HudView
    {
        VisualElement _score, _act, _seen, _fell, _purse, _carry, _kit, _visor, _shopKey, _seenCarry, _timeIcon, _purseMoney, _actFuse; readonly VisualElement _end = Kit.Box("round-end").Ghost(), _swap = Kit.Box("swap").Ghost(), _table = Kit.Box("scores").Ghost();
        readonly Label _nameA = Kit.Txt("", "vs-name"), _nameB = Kit.Txt("", "vs-name"), _nA = Kit.Txt("0", "vs-n"), _nB = Kit.Txt("0", "vs-n"), _time = Kit.Txt("0:00", "vs-time"), _round = Kit.Txt("", "vs-round"), _risk = Kit.Txt("", "vs-risk"), _cash = Kit.Txt("0", "money-n"), _earned = Kit.Txt("", "earned"), _purseKey = Kit.Txt("", "keycap");
        /// <summary>O maior time dos modos de rodada.</summary>
        const int MaxPips = 16;
        readonly VisualElement[] _pipsA = new VisualElement[MaxPips], _pipsB = new VisualElement[MaxPips]; readonly Flag[] _pipOnA = new Flag[MaxPips], _pipOnB = new Flag[MaxPips]; VisualElement _boxA, _boxB, _pipBoxA, _pipBoxB;
        readonly Label _actTitle = Kit.Txt("", "act-title"), _actTime = Kit.Txt("", "act-time"), _actName = Kit.Txt("", "act-name"), _fuseTime = Kit.Txt("", "act-time"), _fuseName = Kit.Txt("", "act-name"), _actLate = Kit.Txt("", "act-late"); readonly Rail _actRail = new Rail("act-rail") { Smooth = true }, _fuseRail = new Rail("act-rail boom") { Smooth = true };
        readonly Label _seenName = Kit.Txt("", "seen-name"), _seenHp = Kit.Txt("", "seen-n"), _seenAr = Kit.Txt("", "seen-n"), _seenGun = Kit.Txt("", "seen-gun"), _seenKey = Kit.Txt("", "keycap"), _seenHint = Kit.Txt("", "opt-note"), _seenWord = Kit.Txt("", "opt-note");
        readonly Label _fellTitle = Kit.Txt("", "fell-title"), _fellBy = Kit.Txt("", "fell-by"), _fellIn = Kit.Txt("", "fell-in"), _carryText = Kit.Txt("", "chip-text"), _kitText = Kit.Txt("", "chip-text"), _visorText = Kit.Txt("", "chip-text"), _seenCarryText = Kit.Txt("", "chip-text"), _shopText = Kit.Txt("", "keyhint-text");
        SquadId _squad = (SquadId)(-1); PlayMode _modeWas = (PlayMode)(-1); int _perTeam = -1, _money = int.MinValue; float _earnT; bool _actOn = true, _seenOn = true, _fellOn = true, _purseOn = true, _fuseOn = true, _riskOn = true, _pipsOn = true, _tableOn, _ending; WeaponId _seenGunWas = (WeaponId)(-1); string _killerWas; Label _endWait;
        Flag _fPlanted, _fLate, _fBomb, _fActLate, _fCarry, _fKit, _fVisor, _fVisorOn, _fSeenCarry, _fShop, _fEnd; PromptKind _actKind; bool _actKit;

        void BuildMatch()
        {
            VisualElement Pips(VisualElement[] to, string cls) { var b = Kit.Box("pips " + cls).Ghost(); for (int i = 0; i < to.Length; i++) { to[i] = Kit.Box("pip").Ghost(); b.Add(to[i]); } return b; }
            _pipBoxA = Pips(_pipsA, "left"); _pipBoxB = Pips(_pipsB, "right"); _timeIcon = new Icon("bomb", "vs-bomb"); _boxA = Kit.Box("vs-side left", Kit.Box("vs-words", _nameA, _pipBoxA), _nA).Ghost(); _boxB = Kit.Box("vs-side right", _nB, Kit.Box("vs-words", _nameB, _pipBoxB)).Ghost();
            _score = Kit.Box("versus", new Shade("score-shade", 0.5f, 0, 0.85f), Kit.Box("vs-line", _boxA, Kit.Box("vs-mid", Kit.Box("vs-clock", _timeIcon, _time)), _boxB), _sectorBar, _round, _risk).Ghost();
            _carry = Kit.Box("chip hot", new Icon("bomb"), _carryText); _kit = Kit.Box("chip", new Icon("defuse"), _kitText); _visor = Kit.Box("chip gone", new Icon("nvg"), _visorText); _shopKey = Kit.Box("keyhint", _purseKey, _shopText); _purseMoney = Kit.Box("money big", new Icon("money"), _cash, _earned); _purse = Kit.Box("purse", Kit.Box("chips", _carry, _kit, _visor), Kit.Box("purse-line", _purseMoney, _shopKey)).Ghost(); _earned.Show(false);
            _actFuse = Kit.Box("act-row", _fuseName, _fuseRail, _fuseTime); _act = Kit.Box("act", _actTitle, Kit.Box("act-row", _actName, _actRail, _actTime), _actFuse, _actLate).Ghost();
            _seenCarry = Kit.Box("chip hot", new Icon("bomb"), _seenCarryText); _seen = Kit.Box("seen", Kit.Box("seen-top", Kit.Box("seen-who", _seenWord, _seenName), Kit.Box("seen-stat", new Icon("health"), _seenHp), Kit.Box("seen-stat", new Icon("armor"), _seenAr), _seenGun, _seenCarry), Kit.Box("keyhint", _seenKey, _seenHint)).Ghost();
            _fell = Kit.Box("fell", _fellTitle, _fellBy, _fellIn).Ghost(); _end.Show(false); _swap.Show(false); _table.Show(false); _score.AddToClassList("late"); RelabelMatch();
        }
        void RelabelMatch()
        {
            _risk.text = Text.Get("hud.fire"); _carryText.text = Text.Get("hud.carry"); _kitText.text = Text.Get("hud.kit"); _visorText.text = Text.Get("hud.nvg"); _seenCarryText.text = Text.Get("hud.carries"); _seenHint.text = Text.Get("hud.nextMate"); _seenWord.text = Text.Get("hud.watching"); _fellTitle.text = Kit.Caps(Text.Get("hud.fell")); _shopText.text = Text.Get("hud.shop"); _fuseName.text = Text.Get("hud.actFuse"); _actLate.text = Text.Get("hud.late");
            _squad = (SquadId)(-1); _actKind = PromptKind.None; _killerWas = null;
        }
        static void Colour(VisualElement e, SquadId q) { e.EnableInClassList("police", q == SquadId.Police); e.EnableInClassList("rust", q == SquadId.Rust); }

        void Match(in HudState s)
        {
            bool bomb = s.Mode == PlayMode.Bomb, rounds = bomb || s.Mode == PlayMode.Elimination, solo = s.Mode == PlayMode.FreeForAll, war = s.Mode == PlayMode.Conquest; int limit = war ? s.GoalPoints : s.KillLimit;
            if (_modeWas != s.Mode) { _modeWas = s.Mode; _fBomb.Set(_score, "bomb", bomb); _fSolo.Set(_score, "solo", solo); _fWar.Set(_score, "conquest", war); _shopKey.Show(!rounds); _squad = (SquadId)(-1); _limit = -1; _placeWas = -1; _leaderWas = null; }
            if (_squad != s.Squad) { _squad = s.Squad; var o = Look.Other(s.Squad); if (!solo) { _nameA.text = Text.Name(s.Squad); _nameB.text = Text.Name(o); Colour(_boxA, s.Squad); Colour(_boxB, o); } Colour(_mapBox, s.Squad); foreach (var m in _mates) Colour(m.El, s.Squad); }
            if (solo)
            {
                // Sem times: o meu número à esquerda e o do melhor dos outros à direita, cada um com a sua farda.
                if (_leaderWas == null || !ReferenceEquals(_leaderWas, s.LeaderName) || _leaderSquad != s.LeaderSquad) { _leaderWas = s.LeaderName ?? ""; _leaderSquad = s.LeaderSquad; _nameA.text = Text.Get("score.you"); _nameB.text = _leaderWas; Colour(_boxA, s.Squad); Colour(_boxB, s.LeaderSquad); }
            }
            // Embaixo do relógio: a rodada, ou a colocação e o limite de abates.
            if (rounds) _round.Set(Num.Round(s.Round));
            else if (_limit != limit || _placeWas != s.Place)
            {
                _limit = limit; _placeWas = s.Place; string goal = limit > 0 ? war ? Text.Get("cond.points", Num.Fmt(limit)) : Text.Get("cond.kills", limit) : null;
                _round.text = !solo ? goal ?? "" : goal == null ? Text.Get("hud.place", s.Place, s.People) : Text.Get("hud.place", s.Place, s.People) + ", " + goal;
                _round.Show(_round.text.Length > 0);
            }
            if (rounds) _round.Show(true);
            bool purse = !(rounds && !s.Alive) && !Buying; if (_purseOn != purse) { _purseOn = purse; _purse.Show(purse); }
            _fVisor.Set(_visor, "gone", !s.Visor); _fVisorOn.Set(_visor, "on", s.VisorOn);
            {
                _nA.Set(Num.Int(s.Ours)); _nB.Set(Num.Int(s.Theirs)); bool risk = s.FriendlyFire && !solo && (!rounds || s.Phase == Phase.Buy); if (_riskOn != risk) { _riskOn = risk; _risk.Show(_riskOn); }
                if (_pipsOn != rounds) { _pipsOn = rounds; _pipBoxA.Show(rounds); _pipBoxB.Show(rounds); }
                bool timed = rounds || s.Timed; if (_timedOn != timed) { _timedOn = timed; _time.Show(timed); }
                if (rounds)
                {
                    if (_perTeam != s.PerTeam) { _perTeam = s.PerTeam; bool many = _perTeam > 8; _pipBoxA.EnableInClassList("many", many); _pipBoxB.EnableInClassList("many", many); for (int i = 0; i < MaxPips; i++) { _pipsA[i].Show(i < _perTeam); _pipsB[i].Show(i < _perTeam); } }
                    // O lado de dentro apaga por último: os vivos ficam junto do número.
                    for (int i = 0; i < _perTeam && i < MaxPips; i++) { _pipOnA[i].Set(_pipsA[i], "on", i >= _perTeam - s.AliveOurs); _pipOnB[i].Set(_pipsB[i], "on", i < s.AliveTheirs); }
                    int left = Mathf.Max(0, Mathf.CeilToInt(s.Left)); bool planted = s.Phase == Phase.Planted, ended = s.Phase == Phase.Ended || s.Phase == Phase.Over; _time.Set(planted ? Num.Int(left) : ended ? "0:00" : Num.Clock(left)); _fPlanted.Set(_score, "planted", planted); _fLate.Set(_score, "late", s.Phase == Phase.Buy || (s.Phase == Phase.Live && left <= 20)); if (_endWait != null && _ending) _endWait.Set(left != _waitWas ? NextIn(left) : _endWait.text);
                }
                else { _time.Set(Num.Clock(Mathf.Ceil(s.Time))); _fPlanted.Set(_score, "planted", false); _fLate.Set(_score, "late", s.Time <= 30); }
                if (_money != s.Money) { int won = s.Money - _money; if (!rounds && _money != int.MinValue && won > 0) { _earned.text = Num.Plus(won); _earned.Show(true); _earnT = 2; } _money = s.Money; _cash.text = Num.Fmt(s.Money); }
                _fCarry.Set(_carry, "gone", !(bomb && s.MeCarry)); _fKit.Set(_kit, "gone", !(bomb && s.Kit));
                _timeIcon.Show(bomb && s.Phase == Phase.Planted);
            }

            // plantar e desarmar: no desarme, duas réguas na mesma escala, para ver se dá tempo
            bool act = s.Act != PromptKind.None; if (_actOn != act) { _actOn = act; _act.Show(act); }
            if (act)
            {
                bool plant = s.Act == PromptKind.Plant; if (_actKind != s.Act || _actKit != s.Kit) { _actKind = s.Act; _actKit = s.Kit; _actTitle.text = Text.Get(plant ? "hud.planting" : s.Kit ? "hud.defusingKit" : "hud.defusing"); _actName.text = Text.Get(plant ? "hud.actLeft" : "hud.actDefuse"); }
                if (_fuseOn == plant) { _fuseOn = !plant; _actFuse.Show(!plant); }
                if (plant) { _actRail.Value = s.ActProgress; _actTime.Set(Num.Tenths(s.ActLeft)); _fActLate.Set(_act, "late", false); }
                else { float total = s.ActProgress < 0.999f ? s.ActLeft / (1 - s.ActProgress) : s.ActLeft, scale = Mathf.Max(1, Mathf.Max(total, s.Left + total * s.ActProgress)); _actRail.Value = s.ActLeft / scale; _fuseRail.Value = s.Left / scale; _actTime.Set(Num.Secs(Mathf.CeilToInt(s.ActLeft))); _fuseTime.Set(Num.Secs(Mathf.CeilToInt(s.Left))); _fActLate.Set(_act, "late", s.ActLeft > s.Left); }
            }

            // quem assiste
            bool seen = s.WatchName != null && !_ending; if (_seenOn != seen) { _seenOn = seen; _seen.Show(seen); }
            if (seen) { _seenName.Set(s.WatchName); _seenHp.Set(Num.Int(Mathf.CeilToInt(s.WatchHealth))); _seenAr.Set(Num.Int(Mathf.CeilToInt(s.WatchArmor))); if (_seenGunWas != s.WatchWeapon) { _seenGunWas = s.WatchWeapon; _seenGun.text = Look.WeaponName(s.WatchWeapon); } _fSeenCarry.Set(_seenCarry, "gone", !s.WatchCarries); }
            bool fell = !s.Alive && !war && !_ending && !_tableOn && s.Phase != Phase.Over; if (_fellOn != fell) { _fellOn = fell; _fell.Show(fell); _killerWas = null; }
            if (fell)
            {
                if (rounds) { _fellBy.Set(Text.Get("hud.fell.round")); _fellIn.Set(""); }
                else { string who = s.KillerName ?? ""; if (!ReferenceEquals(_killerWas, who)) { _killerWas = who; _fellBy.text = s.KillerName == null ? Text.Get("hud.fell.self") : Text.Get(s.KillerMate ? "hud.fell.mate" : "hud.fell.by", s.KillerName, Text.Name(s.KillerCause)); } int left = Mathf.Max(1, Mathf.CeilToInt(s.RespawnIn)); if (left != _backWas) { _backWas = left; _fellIn.text = Text.Get("hud.fell.in", Num.Secs(left)); } }
            }
            if (_tableOn != s.ShowScores) { _tableOn = s.ShowScores; _table.Show(_tableOn && _table.childCount > 0); _cross.Show(!_tableOn); Between(_tableOn || _ending); }
        }
        int _backWas = -1, _waitWas = -1, _limit = -1, _placeWas = -1; bool _over, _timedOn = true; string _leaderWas; SquadId _leaderSquad; Flag _fSolo, _fWar;
        /// <summary>Placar, fim de rodada e troca de lado: o resto do HUD sai de trás.</summary>
        void Between(bool on) { _fEnd.Set(_frame, "between", on); _marks.Show(!on); }
        string NextIn(int left) { _waitWas = left; return _over ? Text.Get("round.over") : Text.Get("round.next", Mathf.Max(1, left)); }

        /// <summary>Conteúdo do placar do Tab. Chame quando algum número mudar; HudState.ShowScores mostra e esconde.</summary>
        public void SetScores(ScoresVm s) { _table.Clear(); _table.EnableInClassList("solo", s.Mode == PlayMode.FreeForAll); _table.Add(Kit.Box("scores-box", Kit.Txt(Kit.Caps(Text.Name(s.Mode)), "load-mode"), Board.Table(s), s.Rounds == null ? null : Board.Trail(s, true))); }
        void ShowScores(bool on) { _tableOn = on; _table.Show(on && _table.childCount > 0); _cross.Show(!on); }

        /// <summary>Resultado da rodada. Some com HideRound ou na troca de lado.</summary>
        public void RoundEnd(RoundEndVm v)
        {
            bool elim = v.Mode == PlayMode.Elimination; string why = v.Draw ? Text.Get("round.draw") : elim && v.Reason == EndReason.Time ? Text.Get(v.Won ? "round.more" : "round.fewer") : v.Reason switch { EndReason.Defuse => Text.Get("round.defuse", v.Hero, v.Site), EndReason.Explosion => Text.Get("round.explosion", v.Site), EndReason.Time => Text.Get("round.time"), _ => Text.Get(v.Won ? "round.wiped" : "round.wipedOurs") }; _over = v.Over; _waitWas = -1; _endWait = Kit.Txt("", "round-wait");
            var gains = Kit.Box("gains"); foreach (var g in v.Gains) gains.Add(Kit.Box("fact", Kit.Txt(Text.Get("gain." + g.Key) + (g.Times > 1 ? " (" + g.Times + ")" : ""), "fact-name"), Kit.Txt(Num.Plus(g.Total), "fact-value cash"))); gains.Add(Kit.Box("fact sum", Kit.Txt(Text.Get(v.MoneyMax ? "buy.max" : "buy.money"), "fact-name"), Kit.Money(v.Money)));
            _end.Clear(); var top = v.Won ? v.Scores.Squad : Look.Other(v.Scores.Squad);
            _end.Add(Kit.Box("round-band " + (v.Draw ? "draw" : Board.Cls(top)), Kit.Box("round-top", v.Draw ? null : Kit.Box("round-face", Kit.Picture(Look.Team(_ui.Host, top), "round-art")), Kit.Box("round-words", Kit.Txt(Kit.Caps(Text.Get(v.Draw ? "round.tied" : v.Won ? "round.won" : "round.lost")), "round-title"), Kit.Txt(why, "body lead")), Kit.Box("grow"), Board.Score(v.Scores))));
            _end.Add(Kit.Box("round-low", Kit.Box("round-trail", Board.Trail(v.Scores, true)), gains)); _end.Add(_endWait); _end.Show(true); _swap.Show(false); _ending = true; Between(true); UiRoot.Play(v.Won && !v.Draw ? UiCue.RoundWon : UiCue.RoundLost);
        }
        public void SideSwap(SideSwapVm v)
        {
            var s = v.Scores; var now = v.Attacking ? SquadId.Rust : SquadId.Police; VisualElement Line(string icon, string text) => Kit.Box("swap-line", new Icon(icon), Kit.Txt(text, "body")); var money = Line("money", Text.Get("swap.money", Num.Fmt(v.StartMoney))); _swap.Clear(); _end.Show(false); _endWait = null;
            _swap.Add(v.Decisive ? Kit.Box("swap-box", new Icon("swap", "swap-icon"), Kit.Txt(Kit.Caps(Text.Get("swap.decisive")), "swap-title"), Kit.Txt(Text.Get("swap.decisive.sub"), "body lead"), Board.Score(s), Kit.Box("swap-lines", Line("time", Text.Get("swap.draw")), money))
                : Kit.Box("swap-box " + (now == SquadId.Police ? "police" : "rust"), Kit.Box("swap-frame", Kit.Picture(Look.Team(_ui.Host, now), "swap-team")), Kit.Txt(Kit.Caps(Text.Get(v.Attacking ? "swap.attack" : "swap.defend")), "swap-title"), Kit.Txt(Text.Get("swap.wear", Text.Name(now)), "body lead"), Board.Score(s), Kit.Txt(Text.Get("swap.keep", v.WinRounds - s.Ours), "body"),
                    v.Mode == PlayMode.Elimination ? Kit.Box("swap-lines", Line("elimination", Text.Get("swap.e1")), money)
                        : Kit.Box("swap-lines", v.Attacking ? Line("bomb", Text.Get("swap.a1")) : Line("elimination", Text.Get("swap.d1")), v.Attacking ? Line("time", Text.Get("swap.a2", v.FuseTime)) : Line("defuse", Text.Get("swap.d2", v.DefuseTime, v.KitTime)), money)));
            _swap.Show(true); _ending = true; Between(true);
        }
        /// <summary>Rodada nova: tira o resultado e a troca de lado.</summary>
        public void HideRound() { _end.Show(false); _swap.Show(false); _ending = false; _endWait = null; Between(_tableOn); }
    }
}
