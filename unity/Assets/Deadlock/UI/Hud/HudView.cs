using System;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>
    /// HUD. Set a cada quadro com o estado; os acontecimentos têm método próprio. Só mexe no que mudou e não aloca por quadro.
    /// Em outros arquivos: HudWorld (mapa e marcas no mundo), HudMatch (times e modo bomba), HudBuy (loja da partida).
    /// </summary>
    public sealed partial class HudView
    {
        internal readonly VisualElement El = Kit.Box("hud").Ghost(); readonly VisualElement _frame = Kit.Box("hud-frame").Ghost(); readonly UiRoot _ui;
        bool _reduce, _map = true, _fps; float _w = 1920, _h = 1080, _dt;

        // corpo e arma
        readonly Label _hp = Kit.Txt("100", "hp-n"), _ar = Kit.Txt("0", "ar-n"), _ammo = Kit.Txt("0", "ammo-n"), _reserve = Kit.Txt("", "reserve-n"), _gun = Kit.Txt("", "gun-name"), _far = Kit.Txt("", "tip-far"), _near = Kit.Txt("", "tip-near");
        readonly Rail _hpRail = new Rail("hp-rail") { Smooth = true }, _arRail = new Rail("ar-rail") { Smooth = true }, _reload = new Rail("reload-rail") { Smooth = true };
        readonly VisualElement _vitals, _weapon, _tips; readonly Slot[] _slots = new Slot[4]; readonly NadeCell[] _nades = new NadeCell[3];
        // mira
        readonly VisualElement _cross, _hit, _scope, _low, _blind, _shock; readonly VisualElement[] _arms = new VisualElement[4]; readonly VisualElement _dot = Kit.Box("cross-dot").Ghost(); readonly Hurt[] _hurt = new Hurt[4]; readonly HitMark _hitMark = new HitMark();
        // avisos
        readonly VisualElement _prompt, _banner, _goal, _feed = Kit.Box("feed").Ghost(), _notes = Kit.Box("notes").Ghost(); readonly Label _promptKey = Kit.Txt("", "keycap"), _promptText = Kit.Txt("", "prompt-text"), _bannerTitle = Kit.Txt("", "banner-title"), _bannerSub = Kit.Txt("", "banner-sub"), _goalText = Kit.Txt("", "goal-now"), _goalSide = Kit.Txt("", "goal-side"), _clock = Kit.Txt("", "goal-clock"), _fpsText = Kit.Txt("", "fps");
        readonly Rail _promptRail = new Rail("prompt-rail") { Smooth = true }; readonly KillLine[] _kills = new KillLine[5]; readonly NoteLine[] _noteLines = new NoteLine[4]; int _killAt, _noteAt;

        float _hitT, _bannerT, _flashT, _flash, _veil, _shockT, _shockK, _painT; int _hpWas = -1, _fpsN; float _fpsT, _fpsMax; WeaponId _gunWas = (WeaponId)(-1); GrenadeId _nadeWas; bool _holdWas, _shieldWas;

        struct Hurt { public VisualElement El; public float T; public Vector3 From; public bool On; }
        sealed class Slot { public VisualElement El, Art; public Label Key; public WeaponId Id = (WeaponId)(-1); public bool Shield; public Flag On, None; }
        sealed class NadeCell { public VisualElement El; public Label N; public Flag On, None; public GrenadeId Id; }
        sealed class NoteLine { public VisualElement El; public Label Text; public float T; }
        sealed class KillLine { public VisualElement El, Art; public Label By, How, Victim; public Icon Head; public float T; }
        /// <summary>Liga uma classe só quando o valor muda.</summary>
        struct Flag { sbyte _v; public void Set(VisualElement e, string cls, bool on) { sbyte n = on ? (sbyte)1 : (sbyte)-1; if (n == _v) return; _v = n; e.EnableInClassList(cls, on); } }
        Flag _fLow, _fDry, _fBlade, _fAim, _fRun, _fScope, _fNade, _fTap, _fUse, _fDown, _fArmor;

        internal HudView(UiRoot ui)
        {
            _ui = ui; _low = Kit.Box("edge low").Ghost(); _shock = Kit.Box("edge shock").Ghost(); _blind = Kit.Box("blind").Ghost(); _scope = new ScopeView();
            _cross = Kit.Box("cross", _dot).Ghost(); for (int i = 0; i < 4; i++) { _arms[i] = Kit.Box(i < 2 ? "arm h" : "arm v").Ghost(); _arms[i].usageHints = UsageHints.DynamicTransform; _cross.Add(_arms[i]); }
            var center = Kit.Box("center").Ghost(); for (int i = 0; i < _hurt.Length; i++) { var a = new HurtArc { usageHints = UsageHints.DynamicTransform }; a.Show(false); _hurt[i].El = a; center.Add(a); }
            _hit = Kit.Box("hitmark", _hitMark).Ghost(); _hit.Show(false); center.With(_cross, _hit);

            _vitals = Kit.Box("vitals", Kit.Box("vital", new Icon("health", "vital-icon"), _hp, Kit.Box("vital-side", Kit.Txt(Text.Get("hud.health"), "vital-name"), _hpRail)), Kit.Box("vital armor", new Icon("armor", "vital-icon"), _ar, Kit.Box("vital-side", Kit.Txt(Text.Get("hud.armor"), "vital-name"), _arRail))).Ghost();
            var slots = Kit.Box("slots").Ghost(); for (int i = 0; i < 3; i++) { var art = Kit.Picture(null, "slot-art"); var key = Kit.Txt("", "slot-key"); var e = Kit.Box("slot", key, art).Ghost(); _slots[i] = new Slot { El = e, Art = art, Key = key }; slots.Add(e); }
            var belt = Kit.Box("slot belt").Ghost(); var beltKey = Kit.Txt("", "slot-key"); belt.Add(beltKey); _slots[3] = new Slot { El = belt, Key = beltKey };
            for (int i = 0; i < 3; i++) { var id = (GrenadeId)(i + 1); var n = Kit.Txt("", "nade-n"); var e = Kit.Box("nade", Kit.Picture(Look.Shape(Look.Id(id)), "nade-art"), n).Ghost(); _nades[i] = new NadeCell { El = e, N = n, Id = id }; belt.Add(e); }
            slots.Add(belt); _tips = Kit.Box("throw-tips", _far, _near).Ghost(); _weapon = Kit.Box("weapon", slots, _tips, Kit.Box("gun", Kit.Box("gun-left", _gun, _reload), Kit.Box("ammo", _ammo, _reserve))).Ghost();

            _prompt = Kit.Box("prompt", Kit.Box("prompt-line", _promptKey, _promptText), _promptRail).Ghost(); _prompt.Show(false); _banner = Kit.Box("banner", _bannerTitle, _bannerSub).Ghost();
            _goal = Kit.Box("goal", Kit.Box("node lit"), Kit.Box("goal-words", _goalText, Kit.Box("goal-row", _goalSide, _clock))).Ghost();
            for (int i = 0; i < _kills.Length; i++) { var k = new KillLine { By = Kit.Txt("", "kill-name"), Victim = Kit.Txt("", "kill-name"), How = Kit.Txt("", "kill-how"), Art = Kit.Picture(null, "kill-art"), Head = new Icon("head", "kill-head") }; k.El = Kit.Box("kill", k.By, k.Art, k.How, k.Head, k.Victim).Ghost(); k.El.Show(false); _kills[i] = k; _feed.Add(k.El); }
            for (int i = 0; i < _noteLines.Length; i++) { var n = new NoteLine { Text = Kit.Txt("", "note-text") }; n.El = Kit.Box("note", n.Text).Ghost(); n.El.Show(false); _noteLines[i] = n; _notes.Add(n.El); }

            var marks = BuildWorld(); BuildMatch();
            _frame.With(Kit.Box("hud-tl", _mapBox, _goal).Ghost(), Kit.Box("hud-tc", _score).Ghost(), Kit.Box("hud-tr", _fpsText, _feed).Ghost(), Kit.Box("hud-bl", _purse, _vitals).Ghost(), Kit.Box("hud-br", _weapon).Ghost(), Kit.Box("hud-bc", _notes, _seen).Ghost());
            El.With(marks, _scope, _low, _shock, center, _frame, _prompt, _act, _banner, _fell, _blind, _end, _swap, _table); BuildBuy(); El.Add(_buy);
            El.RegisterCallback<GeometryChangedEvent>(e => { _w = El.layout.width; _h = El.layout.height; }); ui.Keys.Changed += Labels; Labels();
        }

        // ---- ciclo
        public void Show(bool on) { El.Show(on); }
        /// <summary>Uma tela opaca cobre o HUD: some para não custar nada.</summary>
        internal void Covered(bool on) => El.style.visibility = on ? Visibility.Hidden : Visibility.Visible;
        internal void Options(GameSettings s) { _reduce = s.ReduceEffects; _map = s.Minimap; _fps = s.ShowFps; _mapBox.Show(_map); _fpsText.Show(_fps); _blind.EnableInClassList("soft", _reduce); }
        /// <summary>Idioma trocado no meio da partida.</summary>
        internal void Relabel() { _vitals[0].Q<Label>(null, "vital-name").text = Text.Get("hud.health"); _vitals[1].Q<Label>(null, "vital-name").text = Text.Get("hud.armor"); _gunWas = (WeaponId)(-1); Labels(); RelabelMatch(); RebuildBuy(); }
        void Labels()
        {
            var k = _ui.Keys; _slots[0].Key.text = k.Name("Primary"); _slots[1].Key.text = k.Name("Secondary"); _slots[2].Key.text = k.Name("Knife"); _slots[3].Key.text = k.Name("Grenade"); foreach (var s in _slots) s.Key.Show(!k.UsingPad || s == _slots[2] || s == _slots[3]);
            _promptKey.text = k.Name("Interact"); _far.text = k.Name("Fire") + ": " + Text.Get("hud.far"); _near.text = k.Name("Aim") + ": " + Text.Get("hud.near"); _seenKey.text = k.Name("Fire"); _purseKey.text = k.Name("Buy"); BuyLabels();
        }
        /// <summary>Começo de partida: apaga tudo o que sobrou da anterior.</summary>
        public void Reset()
        {
            _hitT = _bannerT = _flash = _flashT = _veil = _shockT = _painT = 0; _hpWas = -1; _hit.Show(false); _banner.RemoveFromClassList("on"); _blind.style.opacity = 0; _shock.style.opacity = 0; _low.style.opacity = 0;
            for (int i = 0; i < _hurt.Length; i++) { _hurt[i].On = false; _hurt[i].El.Show(false); } foreach (var k in _kills) { k.T = 0; k.El.Show(false); } foreach (var n in _noteLines) { n.T = 0; n.El.Show(false); } HideRound(); ShowScores(false); CloseBuy(); _money = int.MinValue;
        }

        // ---- quadro
        public void Set(in HudState s)
        {
            _dt = s.Dt; float max = Mathf.Max(1, s.MaxHealth); int hp = Mathf.CeilToInt(s.Health), ar = Mathf.CeilToInt(s.Armor); bool blade = s.HoldingGrenade || s.Weapon == WeaponId.Knife || s.Weapon == WeaponId.Karambit;
            _hp.Set(Num.Int(hp)); _ar.Set(Num.Int(ar)); _hpRail.Value = s.Health / max; _arRail.Value = s.MaxArmor > 0 ? s.Armor / s.MaxArmor : 0; bool low = s.Alive && s.Health < max * 0.3f; _fLow.Set(_vitals, "low", low); _fArmor.Set(_vitals, "bare", ar <= 0); if (_hpWas >= 0 && hp < _hpWas) _painT = 0.35f; _hpWas = hp;

            // arma
            if (s.Weapon != _gunWas || s.HoldingGrenade != _holdWas || s.Grenade != _nadeWas) { _gunWas = s.Weapon; _holdWas = s.HoldingGrenade; _nadeWas = s.Grenade; _gun.Set(s.HoldingGrenade ? Look.GrenadeName(s.Grenade) : Look.WeaponName(s.Weapon)); }
            _ammo.Set(Num.Int(s.Ammo)); _reserve.Set(Num.Reserve(s.Reserve)); _reload.Value = s.Reload; _fBlade.Set(_weapon, "blade", blade); _fNade.Set(_weapon, "throwing", s.HoldingGrenade); _fDry.Set(_weapon, "dry", !blade && s.Ammo <= s.Capacity * 0.25f);
            PaintSlot(_slots[0], s.Primary, s.Shield, s.Shield ? s.Guarding : s.Slot == 0 && !s.HoldingGrenade && !s.Guarding); PaintSlot(_slots[1], s.Sidearm, false, s.Slot == 1 && !s.HoldingGrenade && !s.Guarding); PaintSlot(_slots[2], s.Melee, false, s.Slot == 2 && !s.HoldingGrenade && !s.Guarding);
            _slots[3].On.Set(_slots[3].El, "on", s.HoldingGrenade); _slots[3].None.Set(_slots[3].El, "none", s.Frags + s.Smokes + s.Flashes == 0); PaintNade(_nades[0], s.Frags, s.Grenade); PaintNade(_nades[1], s.Smokes, s.Grenade); PaintNade(_nades[2], s.Flashes, s.Grenade);

            // mira: abertura proporcional à dispersão de verdade
            float fov = s.Camera != null ? s.Camera.fieldOfView : 60, gap = blade ? 7 : Mathf.Max(3, Mathf.Tan(s.Spread * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * _h * 0.5f); bool scoped = s.Scope && s.Aim > 0.8f;
            _arms[0].style.translate = new Translate(-gap, 0); _arms[1].style.translate = new Translate(gap, 0); _arms[2].style.translate = new Translate(0, -gap); _arms[3].style.translate = new Translate(0, gap);
            _fAim.Set(_cross, "aiming", s.Aim > 0.6f || s.Guarding || !s.Alive); _fRun.Set(_cross, "running", s.Sprinting); if (_scopeOn != scoped) { _scopeOn = scoped; _scope.Show(scoped); } _fBlade2.Set(_cross, "blade", blade);

            // interação
            bool use = s.Prompt != PromptKind.None && s.Act == PromptKind.None && s.Alive; if (_useOn != use) { _useOn = use; _prompt.Show(use); }
            if (use) { if (_promptWas != s.Prompt || !ReferenceEquals(_promptLabel, s.PromptLabel)) { _promptWas = s.Prompt; _promptLabel = s.PromptLabel; _promptText.text = s.Prompt switch { PromptKind.Hold => Text.Get("hud.hold", s.PromptLabel), PromptKind.Plant => Text.Get("hud.plant"), PromptKind.Defuse => Text.Get("hud.defuse"), _ => s.PromptLabel ?? "" }; } _fTap.Set(_prompt, "tap", s.Prompt == PromptKind.Tap); _promptRail.Value = s.PromptProgress; }

            // objetivo da campanha
            bool goal = s.Mode == PlayMode.Campaign && !string.IsNullOrEmpty(s.Objective); if (_goalOn != goal || _goalFirst) { _goalFirst = false; _goalOn = goal; _goal.Show(goal); }
            if (goal) { _goalText.Set(s.Objective); _goalSide.Set(s.ObjectiveSeconds > 0 ? Num.Clock(Mathf.Ceil(s.ObjectiveSeconds)) : s.ObjectiveTotal > 1 ? Num.Of(s.ObjectiveDone, s.ObjectiveTotal) : ""); _clock.Set(Num.Clock(s.Time)); }

            for (int i = 0; i < _hurt.Length; i++) if (_hurt[i].On) { Vector3 d = _hurt[i].From - s.Pos; _hurt[i].El.style.rotate = new Rotate(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - s.Yaw); }
            _fDown.Set(_frame, "down", !s.Alive); World(in s); Match(in s); BuyFrame();
        }
        bool _scopeOn = true, _useOn, _goalOn, _goalFirst = true; PromptKind _promptWas; string _promptLabel; Flag _fBlade2;

        void PaintSlot(Slot q, WeaponId id, bool shield, bool on)
        {
            if (q.Id != id || q.Shield != shield) { q.Id = id; q.Shield = shield; if (q.Art.childCount > 0) q.Art.Clear(); Kit.SetPicture(q.Art, shield ? null : Look.Shape(Look.Id(id))); if (shield) q.Art.Add(new Icon("riot", "slot-riot")); }
            q.On.Set(q.El, "on", on); q.None.Set(q.El, "none", id == WeaponId.None && !shield);
        }
        void PaintNade(NadeCell c, int n, GrenadeId pick) { c.N.Set(n > 1 ? Num.Int(n) : ""); c.None.Set(c.El, "out", n == 0); c.On.Set(c.El, "pick", n > 0 && pick == c.Id); }

        /// <summary>Chamado pelo UiRoot. Some com o que tem prazo, na pausa também.</summary>
        internal void Tick(float dt)
        {
            _ui.Keys.Watch();
            if (_hitT > 0) { _hitT -= dt; if (_hitT <= 0) _hit.Show(false); }
            if (_bannerT > 0) { _bannerT -= dt; if (_bannerT <= 0) _banner.RemoveFromClassList("on"); }
            for (int i = 0; i < _hurt.Length; i++) if (_hurt[i].On) { _hurt[i].T -= dt * 0.8f; if (_hurt[i].T <= 0) { _hurt[i].On = false; _hurt[i].El.Show(false); } else _hurt[i].El.style.opacity = Mathf.Min(1, _hurt[i].T * 1.4f); }
            foreach (var k in _kills) if (k.T > 0) { k.T -= dt; if (k.T <= 0) k.El.Show(false); else if (k.T < 0.4f) k.El.style.opacity = k.T / 0.4f; }
            foreach (var n in _noteLines) if (n.T > 0) { n.T -= dt; if (n.T <= 0) n.El.Show(false); }
            if (_flash > 0 || _veil > 0)
            {
                _flashT += dt; float want = Blindness(_flashT, _flash) * (_reduce ? 0.82f : 1); _veil = _reduce ? Mathf.Min(want, _veil + dt / 0.35f) : want; if (_flashT >= BlindSeconds(_flash)) _flash = 0; _blind.style.opacity = _veil;
            }
            // Vida baixa pulsa devagar; dano novo acende a borda.
            float edge = 0; if (_painT > 0) { _painT -= dt; edge = Mathf.Max(0, _painT / 0.35f) * 0.75f; } if (_hpWas > 0 && _vitals.ClassListContains("low")) { _pulse += dt; edge = Mathf.Max(edge, _reduce ? 0.4f : 0.42f + 0.16f * Mathf.Sin(_pulse * 4)); } if (Mathf.Abs(edge - _edgeWas) > 0.004f || (edge == 0 && _edgeWas != 0)) { _edgeWas = edge; _low.style.opacity = edge; }
            if (_shockT > 0)
            {
                _shockT -= dt; float k = Mathf.Max(0, _shockT / 0.6f) * _shockK; _shock.style.opacity = k; if (!_reduce) _frame.style.translate = new Translate(Mathf.Sin(_shockT * 61) * 9 * k, Mathf.Cos(_shockT * 47) * 7 * k); if (_shockT <= 0) _frame.style.translate = new Translate(0, 0);
            }
            if (_fps) { _fpsT += dt; _fpsN++; _fpsMax = Mathf.Max(_fpsMax, dt); if (_fpsT >= 0.5f) { _fpsText.text = Num.Int(Mathf.RoundToInt(_fpsN / _fpsT)) + " FPS, " + Num.Dec(_fpsT / _fpsN * 1000, 1) + " ms"; _fpsT = _fpsMax = 0; _fpsN = 0; } }
            if (_earnT > 0) { _earnT -= dt; if (_earnT <= 0) _earned.Show(false); }
        }
        float _pulse, _edgeWas;

        // ---- acontecimentos
        /// <summary>Marcador de acerto.</summary>
        public void HitMarker(bool kill, bool head = false, bool mate = false) { _hitT = kill ? 0.32f : 0.14f; _hitMark.Set(mate ? Look.Soft : kill ? Look.Danger : Look.White, head ? Look.Lamp : default, kill); _hit.Show(true); }
        /// <summary>De onde veio o dano, no mundo. O arco gira junto com a visão.</summary>
        public void Damage(Vector3 from) { int best = 0; for (int i = 1; i < _hurt.Length; i++) if ((_hurt[i].On ? _hurt[i].T : 0) < (_hurt[best].On ? _hurt[best].T : 0)) best = i; ref var h = ref _hurt[best]; h.T = 1; h.From = from; h.On = true; h.El.style.opacity = 1; h.El.Show(true); }
        /// <summary>Clarão da granada de luz, 0 a 1. Uma mais fraca não encurta a cegueira em andamento.</summary>
        public void Flash(float strength) { if (BlindSeconds(_flash) - _flashT > BlindSeconds(strength)) return; _flash = strength; _flashT = 0; }
        /// <summary>Explosão perto, 0 a 1.</summary>
        public void Shock(float strength) { _shockK = Mathf.Clamp01(Mathf.Max(strength, _shockT > 0 ? _shockK * _shockT / 0.6f : 0)); _shockT = 0.6f; }
        public void Banner(string title, string sub = null, float seconds = 3.2f) { if (string.IsNullOrEmpty(title)) { _bannerT = 0; _banner.RemoveFromClassList("on"); return; } _bannerTitle.text = title; _bannerSub.text = sub ?? ""; _bannerSub.Show(!string.IsNullOrEmpty(sub)); _banner.AddToClassList("on"); _bannerT = seconds; }
        /// <summary>Linha curta acima da arma: item recolhido, legenda de som.</summary>
        public void Note(string text) { var n = _noteLines[_noteAt++ % _noteLines.Length]; n.Text.text = text; n.T = 2.6f; n.El.Show(true); n.El.BringToFront(); }
        public void Kill(in KillNote e)
        {
            var k = _kills[_killAt++ % _kills.Length]; bool own = e.By != null && e.ByOurs == e.VictimOurs, fell = e.By == null; string mine = _squad == SquadId.Police ? "police" : "rust", other = _squad == SquadId.Police ? "rust" : "police";
            k.By.text = e.By ?? ""; k.By.Show(!fell); k.Victim.text = e.Victim; Side(k.By, e.ByOurs); Side(k.Victim, e.VictimOurs); void Side(Label l, bool ours) { l.EnableInClassList(mine, ours); l.EnableInClassList(other, !ours); }
            var art = Look.Shape(Look.Id(e.Cause)); k.Art.Show(art != null && !fell); if (art != null) Kit.SetPicture(k.Art, art); k.Art.EnableInClassList("small", e.Cause.Grenade != GrenadeId.None); string how = own ? Text.Get("kill.friendly") : e.Cause.Bomb ? Text.Get("kill.bomb") : fell ? Text.Get("kill.fell") : null;
            k.How.text = how ?? ""; k.How.Show(how != null); k.Head.Show(e.Head); k.El.EnableInClassList("me", e.ByMe || e.VictimMe); k.El.style.opacity = 1; k.T = 6; k.El.Show(true); k.El.SendToBack();
        }

        // src/combat/grenades.ts: blindSeconds e blindness.
        static float BlindSeconds(float k) => k < 0.04f ? 0 : 0.5f + 2.9f * k;
        static float Blindness(float t, float k) { float total = BlindSeconds(k); if (t < 0 || t >= total) return 0; float hold = total * 0.35f * k, q = Mathf.Max(0, (t - hold) / (total - hold)); return Mathf.Min(1, 0.35f + k) * Mathf.Pow(1 - q, 1.6f); }
    }

    /// <summary>Quatro riscos em X; com cabeça, um losango em volta.</summary>
    sealed class HitMark : VisualElement
    {
        Color _c = Look.White, _head; bool _kill; public HitMark() { this.Cls("hit-x").Ghost(); generateVisualContent += Draw; }
        public void Set(Color c, Color head, bool kill) { if (c == _c && head == _head && kill == _kill) return; _c = c; _head = head; _kill = kill; MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext m)
        {
            var p = m.painter2D; var o = contentRect.center; float a = 9, b = _kill ? 24 : 19; 
            for (int pass = 0; pass < 2; pass++) { p.strokeColor = pass == 0 ? Look.Alpha(Look.Night, 0.7f) : _c; p.lineWidth = pass == 0 ? 6 : 3; p.BeginPath(); for (int i = 0; i < 4; i++) { var d = new Vector2(i % 2 == 0 ? 1 : -1, i < 2 ? 1 : -1) * 0.7071f; p.MoveTo(o + d * a); p.LineTo(o + d * b); } p.Stroke(); }
            if (_head.a > 0) { p.strokeColor = _head; p.lineWidth = 3; p.BeginPath(); p.MoveTo(o + new Vector2(0, -30)); p.LineTo(o + new Vector2(30, 0)); p.LineTo(o + new Vector2(0, 30)); p.LineTo(o + new Vector2(-30, 0)); p.ClosePath(); p.Stroke(); }
        }
    }
    /// <summary>Arco no alto de um círculo; quem usa gira o elemento.</summary>
    sealed class HurtArc : VisualElement
    {
        public HurtArc() { this.Cls("hurt").Ghost(); generateVisualContent += m => { var p = m.painter2D; var o = contentRect.center; float r = contentRect.width / 2 - 8; p.lineCap = LineCap.Butt; p.strokeColor = Look.Alpha(Look.Night, 0.55f); p.lineWidth = 16; p.BeginPath(); p.Arc(o, r, -113, -67); p.Stroke(); p.strokeColor = Look.Danger; p.lineWidth = 10; p.BeginPath(); p.Arc(o, r, -112, -68); p.Stroke(); }; }
    }
    /// <summary>Luneta: máscara com furo redondo e retículo.</summary>
    sealed class ScopeView : VisualElement
    {
        public ScopeView()
        {
            this.Cls("scope").Ghost(); generateVisualContent += m =>
            {
                var p = m.painter2D; var q = contentRect; var o = q.center; float r = Mathf.Min(q.width, q.height) * 0.46f; p.fillColor = new Color(0.02f, 0.03f, 0.05f, 1); p.BeginPath(); p.MoveTo(q.min); p.LineTo(new Vector2(q.xMax, q.yMin)); p.LineTo(q.max); p.LineTo(new Vector2(q.xMin, q.yMax)); p.ClosePath(); p.MoveTo(o + new Vector2(r, 0)); p.Arc(o, r, 0, 360); p.ClosePath(); p.Fill(FillRule.OddEven);
                for (int i = 0; i < 6; i++) { p.strokeColor = new Color(0.02f, 0.03f, 0.05f, 0.5f - i * 0.08f); p.lineWidth = 9; p.BeginPath(); p.Arc(o, r - 4 - i * 9, 0, 360); p.Stroke(); }
                p.strokeColor = new Color(0.02f, 0.03f, 0.05f, 0.95f); p.lineWidth = 5; p.BeginPath(); p.MoveTo(o - new Vector2(r, 0)); p.LineTo(o - new Vector2(r * 0.45f, 0)); p.MoveTo(o + new Vector2(r * 0.45f, 0)); p.LineTo(o + new Vector2(r, 0)); p.MoveTo(o + new Vector2(0, r * 0.45f)); p.LineTo(o + new Vector2(0, r)); p.Stroke();
                p.lineWidth = 1.5f; p.BeginPath(); p.MoveTo(o - new Vector2(r * 0.45f, 0)); p.LineTo(o + new Vector2(r * 0.45f, 0)); p.MoveTo(o - new Vector2(0, r)); p.LineTo(o + new Vector2(0, r * 0.45f)); for (int i = 1; i < 6; i++) { float t = r * 0.45f * i / 6, s = 7; p.MoveTo(o + new Vector2(-s, t)); p.LineTo(o + new Vector2(s, t)); p.MoveTo(o + new Vector2(t, -s)); p.LineTo(o + new Vector2(t, s)); p.MoveTo(o + new Vector2(-t, -s)); p.LineTo(o + new Vector2(-t, s)); } p.Stroke();
            };
        }
    }
}
