using System;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>
    /// Conquista: setores no placar, no minimapa e no mundo, aviso de captura e mapa grande.
    /// O mapa abre com HudState.ShowMap ou sozinho, para quem caiu escolher onde voltar.
    /// </summary>
    public sealed partial class HudView
    {
        const int MaxSectors = 7;
        /// <summary>Um setor em um lugar da tela: a letra e o preenchimento de quem está tomando.</summary>
        sealed class Chip
        {
            public VisualElement El, Fill; public Label Letter; int _owner = 9, _taking = 9; SquadId _squad = (SquadId)(-1); Flag _fight, _here; public bool On = true;
            public Chip(string cls) { Fill = Kit.Box("chip-fill").Ghost(); Letter = Kit.Txt("", "chip-letter"); El = Kit.Box("sector " + cls, Fill, Letter).Ghost(); }
            static string Of(int side, SquadId mine) => side == 0 ? null : (side > 0) == (mine == SquadId.Police) ? "police" : "rust";
            public void Set(in SectorMark s, SquadId mine, bool here)
            {
                Letter.Set(s.Name); _fight.Set(El, "fight", s.Contested); _here.Set(El, "here", here);
                if (_owner != s.Owner || _taking != s.Taking || _squad != mine)
                {
                    _owner = s.Owner; _taking = s.Taking; _squad = mine; string own = Of(s.Owner, mine), take = Of(s.Taking, mine);
                    El.EnableInClassList("police", own == "police"); El.EnableInClassList("rust", own == "rust"); Fill.EnableInClassList("police", take == "police"); Fill.EnableInClassList("rust", take == "rust");
                    // Neutralizar esvazia o do outro; o preenchimento é da cor de quem toma.
                }
                Fill.style.height = Length.Percent(s.Taking != 0 && s.Taking != s.Owner ? 100 * Mathf.Clamp01(s.Progress) : 0);
            }
            public void Show(bool on) { if (On == on) return; On = on; El.Show(on); }
        }
        sealed class SectorRow { public Button El; public Chip Chip; public Label Name, State; public int Say = -9; }

        readonly Chip[] _chips = new Chip[MaxSectors], _mapChips = new Chip[MaxSectors], _farChips = new Chip[MaxSectors], _bigChips = new Chip[MaxSectors]; readonly Label[] _farText = new Label[MaxSectors]; readonly VisualElement[] _farEls = new VisualElement[MaxSectors]; readonly bool[] _farOn = new bool[MaxSectors];
        readonly VisualElement _sectorBar = Kit.Box("sectors").Ghost(), _hold = Kit.Box("hold").Ghost(); readonly Label _holdTitle = Kit.Txt("", "hold-title"), _holdCount = Kit.Txt("", "hold-count"); readonly Rail _holdRail = new Rail("hold-rail") { Smooth = true };
        // mapa grande
        readonly VisualElement _war = Kit.Box("war"), _warArea = Kit.Box("war-area").Ghost(), _warImg = Kit.Box("plan-img").Ghost(), _warList = Kit.Box("war-list"); readonly VisualElement _warMe = new MapArrow(); readonly Label _warTitle = Kit.Txt("", "stage-name"), _warNote = Kit.Txt("", "body lead"), _warIn = Kit.Txt("", "war-in"); readonly VisualElement[] _warBlips = new VisualElement[40]; readonly bool[] _warBlipOn = new bool[40]; readonly Flag[] _warRival = new Flag[40];
        readonly SectorRow[] _rows = new SectorRow[MaxSectors + 1]; bool _warOn = true, _deploying, _holdOn = true, _barOn = true; int _holdSay = -9, _holdAt = -9, _rowsN = -1, _warLeft = -1; float _k, _ox, _oy;

        /// <summary>Quem caiu está escolhendo onde voltar: o cursor aparece e as setas andam na lista.</summary>
        public bool Deploying => _deploying && _warOn;
        /// <summary>Onde voltar: 0 é a base; os setores contam de 1. Volta a 0 se o setor escolhido for perdido ou entrar em disputa.</summary>
        public int DeployPick { get; private set; }
        /// <summary>A pessoa trocou o lugar de volta. Opcional: DeployPick diz o mesmo.</summary>
        public Action<int> Deployed;

        void BuildSectors(VisualElement marks)
        {
            for (int i = 0; i < MaxSectors; i++)
            {
                _chips[i] = new Chip("bar"); _sectorBar.Add(_chips[i].El); _mapChips[i] = new Chip("dot"); _mapBox.Insert(_mapBox.IndexOf(_mapMe), _mapChips[i].El);
                _farChips[i] = new Chip("far"); _farText[i] = Kit.Txt("", "post-far"); var e = _farEls[i] = Kit.Box("post", _farChips[i].El, _farText[i]).Ghost(); e.usageHints = UsageHints.DynamicTransform; e.Show(false); marks.Add(e);
            }
            _hold.With(_holdTitle, _holdRail, _holdCount);
            for (int i = 0; i < _warBlips.Length; i++) { _warBlips[i] = Kit.Box("blip").Ghost(); _warBlips[i].Show(false); }
            _warArea.With(_warImg); foreach (var b in _warBlips) _warArea.Add(b);
            for (int i = 0; i < MaxSectors; i++) { _bigChips[i] = new Chip("big"); _warArea.Add(_bigChips[i].El); } _warArea.Add(_warMe);
            for (int i = 0; i <= MaxSectors; i++)
            {
                int k = i; var r = _rows[i] = new SectorRow { Chip = new Chip("row"), Name = Kit.Txt("", "war-name"), State = Kit.Txt("", "war-state") };
                r.El = Kit.Press(() => Pick(k), "war-row", i == 0 ? Kit.Box("sector row", new Icon("flag")) : r.Chip.El, r.Name, Kit.Box("grow"), r.State); _warList.Add(r.El);
            }
            _war.With(Kit.Box("war-side", _warTitle, _warNote, _warList, _warIn), _warArea); _war.Show(false); _warOn = false;
            _warArea.RegisterCallback<GeometryChangedEvent>(e => FitWar());
        }
        void RelabelSectors() { _holdSay = _rowsN = _warLeft = -9; foreach (var r in _rows) if (r != null) r.Say = -9; _warWas = -1; }

        void Pick(int i) { if (!Deploying || DeployPick == i) return; DeployPick = i; Mark(); Deployed?.Invoke(i); }
        internal void DeployMove(NavigationMoveEvent.Direction d) { if (Deploying) Focusing.Move(_war, d == NavigationMoveEvent.Direction.Left ? -1 : d == NavigationMoveEvent.Direction.Right ? 1 : 0, d == NavigationMoveEvent.Direction.Up ? -1 : d == NavigationMoveEvent.Direction.Down ? 1 : 0); }
        void Mark() { for (int i = 0; i < _rows.Length; i++) _rows[i].El.EnableInClassList("on", _deploying && i == DeployPick); }
        void FitWar()
        {
            var r = _warArea.contentRect; if (_plan == null || _plan.Size.x <= 0 || !(r.width > 1)) return; _k = Mathf.Min(r.width / _plan.Size.x, r.height / _plan.Size.y); float w = _plan.Size.x * _k, h = _plan.Size.y * _k; _ox = r.x + (r.width - w) / 2; _oy = r.y + (r.height + h) / 2;
            _warImg.style.left = _ox; _warImg.style.top = _oy - h; _warImg.style.width = w; _warImg.style.height = h;
        }
        Translate OnWar(Vector3 p) => new Translate(_ox + (p.x - _plan.Min.x) * _k, _oy - (p.z - _plan.Min.y) * _k);
        int _warWas = -1;

        void Sectors(in HudState s)
        {
            bool war = s.Mode == PlayMode.Conquest && s.Sectors != null; int n = war ? Mathf.Min(s.SectorCount, MaxSectors) : 0; bool over = _ending || s.Phase == Phase.Over;
            if (_barOn != war) { _barOn = war; _sectorBar.Show(war); }
            float half = _mapBox.contentRect.width * 0.5f, a = s.Yaw * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            for (int i = 0; i < MaxSectors; i++)
            {
                bool on = i < n; _chips[i].Show(on); _mapChips[i].Show(on && _map); if (on) { ref var q = ref s.Sectors[i]; bool here = s.InSector == i + 1; _chips[i].Set(in q, s.Squad, here); _mapChips[i].Set(in q, s.Squad, here); }
                if (on && _map && half > 1) { ref var q = ref s.Sectors[i]; float dx = (q.Pos.x - s.Pos.x) * MapPx, dz = (q.Pos.z - s.Pos.z) * MapPx, x = dx * cos - dz * sin, y = -(dx * sin + dz * cos), r = half - 16, k = Mathf.Max(1, Mathf.Abs(x) / r, Mathf.Abs(y) / r); _mapChips[i].El.style.translate = new Translate(half + x / k, half + y / k); }
                // No mundo, só o que está à vista: cinco placas presas à borda seriam ruído.
                float px = 0, py = 0; bool see = on && _hasCam && s.Alive && !_warOn && !Buying && !_scopeOn && !over && s.InSector != i + 1 && Project(s.Sectors[i].Pos + Vector3.up * 3, out px, out py) && Mathf.Abs(px) < 0.97f && Mathf.Abs(py) < 0.8f;
                if (_farOn[i] != see) { _farOn[i] = see; _farEls[i].Show(see); }
                if (see) { ref var q = ref s.Sectors[i]; _farChips[i].Set(in q, s.Squad, false); _farEls[i].style.translate = new Translate((px + 1) * 0.5f * _w, (1 - py) * 0.5f * _h); _farText[i].Set(Num.Metres(Vector3.Distance(q.Pos, _eye))); }
            }

            // captura do setor em que se está
            bool hold = war && s.Alive && s.InSector > 0 && s.InSector <= n && !over; if (_holdOn != hold) { _holdOn = hold; _hold.Show(hold); }
            if (hold)
            {
                ref var q = ref s.Sectors[s.InSector - 1]; int say = q.Contested ? 0 : q.Taking > 0 && q.Owner < 0 ? 1 : q.Taking > 0 && q.Owner == 0 ? 2 : q.Taking < 0 && q.Owner > 0 ? 3 : q.Owner > 0 ? 4 : 5;
                if (_holdSay != say || _holdAt != s.InSector) { _holdSay = say; _holdAt = s.InSector; _holdTitle.text = say == 5 ? Text.Get("sector.name", q.Name) : Text.Get(say == 0 ? "sector.fight.at" : say == 1 ? "sector.clear" : say == 2 ? "sector.take" : say == 3 ? "sector.lose" : "sector.hold", q.Name); _hold.EnableInClassList("fight", say == 0); _hold.EnableInClassList("lose", say == 3); }
                _holdRail.Value = q.Taking != 0 && q.Taking != q.Owner ? Mathf.Clamp01(q.Progress) : q.Owner != 0 ? 1 : 0; _holdCount.Set(Num.Versus(q.Mine, q.Rivals));
            }
            WarFrame(in s, n, war, over);
        }

        void WarFrame(in HudState s, int n, bool war, bool over)
        {
            bool deploy = war && !s.Alive && !over, on = (deploy || s.ShowMap) && _plan != null && !_tableOn && !_ending;
            if (_deploying != deploy) { _deploying = deploy; DeployPick = 0; Mark(); _warWas = -1; if (!deploy && _warOn) _ui.Root?.focusController?.focusedElement?.Blur(); }
            if (_warOn != on) { _warOn = on; _war.Show(on); El.EnableInClassList("mapping", on); if (on && deploy) { _warWas = -1; UiRoot.Play(UiCue.Open); } }
            if (!on) return;
            if (_warWas != (deploy ? 1 : 0)) { _warWas = deploy ? 1 : 0; _warTitle.text = Kit.Caps(Text.Get(deploy ? "war.deploy" : "war.map")); _warNote.text = Text.Get(deploy ? "war.pick" : "setup.rule." + s.Mode); _warIn.Show(deploy); if (deploy) Focusing.First(_war, _rows[0].El); }
            if (deploy) { int left = Mathf.Max(1, Mathf.CeilToInt(s.RespawnIn)); if (_warLeft != left) { _warLeft = left; _warIn.text = Text.Get("war.in", Num.Secs(left)); } }
            if (_rowsN != n) { _rowsN = n; for (int i = 0; i < _rows.Length; i++) _rows[i].El.Show(i == 0 || i <= n); FitWar(); }
            for (int i = 0; i <= n; i++)
            {
                var r = _rows[i]; int say; bool can = deploy;
                if (i == 0) say = 5; else { ref var q = ref s.Sectors[i - 1]; say = q.Contested ? 3 : q.Owner > 0 ? 1 : q.Owner < 0 ? 2 : 0; can &= say == 1; r.Chip.Set(in q, s.Squad, false); }
                if (r.El.enabledSelf != can) r.El.SetEnabled(can); if (r.Say != say) { r.Say = say; r.Name.text = i == 0 ? Text.Get("sector.base") : Text.Get("sector.name", s.Sectors[i - 1].Name); r.State.text = Text.Get(say switch { 0 => "sector.none", 1 => "sector.mine", 2 => "sector.rival", 3 => "sector.fight", _ => "sector.safe" }); }
                if (i == DeployPick && !can && deploy) { DeployPick = 0; Mark(); Deployed?.Invoke(0); }
            }
            if (!(_k > 0)) { FitWar(); if (!(_k > 0)) return; }
            for (int i = 0; i < MaxSectors; i++) { _bigChips[i].Show(i < n); if (i < n) { _bigChips[i].Set(in s.Sectors[i], s.Squad, deploy && DeployPick == i + 1); _bigChips[i].El.style.translate = OnWar(s.Sectors[i].Pos); } }
            for (int i = 0; i < _warBlips.Length; i++) { bool b = s.Blips != null && i < s.BlipCount; if (_warBlipOn[i] != b) { _warBlipOn[i] = b; _warBlips[i].Show(b); } if (b) { _warBlips[i].style.translate = OnWar(s.Blips[i].Pos); _warRival[i].Set(_warBlips[i], "rival", s.Blips[i].Enemy); } }
            _warMe.style.translate = OnWar(s.Pos); _warMe.style.rotate = new Rotate(s.Yaw);
        }
    }
}
