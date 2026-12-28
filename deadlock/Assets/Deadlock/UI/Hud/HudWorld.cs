using Deadlock.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Deadlock.UI
{
    public sealed partial class HudView
    {
        const float MapPx = 4.1f;   // unidades de tela por metro no minimapa
        /// <summary>Dentro deste raio o ponto já está à vista e a placa dele só atrapalha.</summary>
        const float NearSite = 6;
        VisualElement _mapBox, _mapImg, _mapMe; readonly VisualElement[] _blips = new VisualElement[64], _eyes = new VisualElement[8]; readonly Flag[] _blipRival = new Flag[64]; readonly bool[] _blipOn = new bool[64], _eyeOn = new bool[8]; readonly Rail[] _eyeRails = new Rail[8];
        readonly VisualElement[] _pins = new VisualElement[3]; readonly Mate[] _mates = new Mate[32]; readonly Post[] _posts = new Post[3]; PlanVm _plan; Matrix4x4 _vp; Vector3 _eye; bool _hasCam; readonly bool[] _pinOn = { true, true, true }; readonly Flag[] _blipRust = new Flag[64], _blipPolice = new Flag[64]; readonly Flag[] _pinHot = new Flag[2];

        sealed class Mate { public VisualElement El; public Label Name; public bool On; }
        /// <summary>Placa no mundo; fora da tela, fica presa à borda com uma seta.</summary>
        sealed class Post { public VisualElement El, Arrow; public Label Far; public bool On; public Flag Hot, Edge; }

        VisualElement _call; Label _callText; bool _callOn;
        VisualElement BuildWorld()
        {
            _mapImg = Kit.Box("map-img").Ghost(); _mapImg.usageHints = UsageHints.DynamicTransform; _mapMe = new MapArrow(); _mapBox = Kit.Box("minimap", _mapImg).Ghost();
            for (int i = 0; i < _blips.Length; i++) { var b = Kit.Box("blip").Ghost(); b.usageHints = UsageHints.DynamicTransform; b.Show(false); _blips[i] = b; _mapBox.Add(b); }
            for (int i = 0; i < 3; i++) { _pins[i] = Kit.Box("pin" + (i == 2 ? " bomb" : ""), i == 2 ? new Icon("bomb", "pin-icon") : (VisualElement)Kit.Txt(i == 0 ? "A" : "B")).Ghost(); _mapBox.Add(_pins[i]); } _mapBox.Add(_mapMe);
            var marks = Kit.Box("marks").Ghost();
            for (int i = 0; i < _mates.Length; i++) { var n = Kit.Txt("", "mate-name"); var e = Kit.Box("mate", n, new Icon("down", "mate-tip")).Ghost(); e.usageHints = UsageHints.DynamicTransform; e.Show(false); _mates[i] = new Mate { El = e, Name = n }; marks.Add(e); }
            for (int i = 0; i < _eyes.Length; i++) { _eyeRails[i] = new Rail("eye-rail") { Smooth = true }; var e = Kit.Box("eye", new Icon("eye", "eye-icon"), _eyeRails[i]).Ghost(); e.usageHints = UsageHints.DynamicTransform; e.Show(false); _eyes[i] = e; marks.Add(e); }
            for (int i = 0; i < _posts.Length; i++) { var far = Kit.Txt("", "post-far"); var arrow = Kit.Box("post-arrow", new Icon("up")).Ghost(); var e = Kit.Box("post", arrow, Kit.Box("post-face", i == 2 ? new Icon("bomb") : (VisualElement)Kit.Txt(i == 0 ? "A" : "B")), far).Ghost(); e.usageHints = UsageHints.DynamicTransform; e.Show(false); _posts[i] = new Post { El = e, Far = far, Arrow = arrow }; marks.Add(e); }
            _callText = Kit.Txt("", "post-far"); _call = Kit.Box("call", new Icon("down", "call-tip"), _callText).Ghost(); _call.usageHints = UsageHints.DynamicTransform; _call.Show(false); marks.Add(_call);
            BuildSectors(marks); return marks;
        }

        /// <summary>Planta da fase em jogo. Chame ao carregar; nulo mostra o mapa só com os pontos.</summary>
        public void SetPlan(PlanVm p) { _plan = p; Kit.SetPicture(_mapImg, p?.Image); if (p != null) { _mapImg.style.width = p.Size.x * MapPx; _mapImg.style.height = p.Size.y * MapPx; } Kit.SetPicture(_warImg, p?.Image); _k = 0; FitWar(); }

        /// <summary>Mundo para tela. Verdadeiro se está na frente da câmera.</summary>
        bool Project(Vector3 p, out float x, out float y) { var c = _vp * new Vector4(p.x, p.y, p.z, 1); float w = Mathf.Max(0.0001f, Mathf.Abs(c.w)); x = c.x / w; y = c.y / w; return c.w > 0.01f; }

        void World(in HudState s)
        {
            _hasCam = s.Camera != null; if (_hasCam) { _vp = s.Camera.projectionMatrix * s.Camera.worldToCameraMatrix; _eye = s.Camera.transform.position; }
            if (_map) MapFrame(in s);

            float cx = 0, cy = 0; bool call = _hasCam && s.CallLeft > 0 && !_warOn && Project(s.CallAt, out cx, out cy) && Mathf.Abs(cx) < 1 && Mathf.Abs(cy) < 1; if (_callOn != call) { _callOn = call; _call.Show(call); }
            if (call) { _call.EnableInClassList("foe", s.CallFoe); _call.style.translate = new Translate((cx + 1) * 0.5f * _w, (1 - cy) * 0.5f * _h); _call.style.opacity = Mathf.Min(1, s.CallLeft); _callText.Set(Num.Metres(Vector3.Distance(s.CallAt, _eye))); }

            int m = 0; for (int i = 0; _hasCam && s.Allies != null && !_warOn && i < s.AllyCount && m < _mates.Length; i++)
            {
                ref var a = ref s.Allies[i]; float d = Vector3.Distance(a.Head, _eye); if (!Project(a.Head + Vector3.up * (0.22f + d * 0.006f), out float x, out float y) || Mathf.Abs(x) > 1 || Mathf.Abs(y) > 1) continue;
                var q = _mates[m++]; if (!q.On) { q.On = true; q.El.Show(true); } q.El.style.translate = new Translate((x + 1) * 0.5f * _w, (1 - y) * 0.5f * _h); q.El.style.opacity = Mathf.Max(0.45f, 1 - d / 60);
                q.Name.Set(a.Always || (x * x * _w * _w / (_h * _h) + y * y < 0.12f && d < 40) ? a.Name : "");
            }
            for (; m < _mates.Length; m++) if (_mates[m].On) { _mates[m].On = false; _mates[m].El.Show(false); }

            int n = 0; for (int i = 0; _hasCam && s.Eyes != null && i < s.EyeCount && n < _eyes.Length; i++)
            {
                ref var e = ref s.Eyes[i]; if (!Project(e.Head + Vector3.up * 0.28f, out float x, out float y) || Mathf.Abs(x) > 1 || Mathf.Abs(y) > 1) continue;
                if (!_eyeOn[n]) { _eyeOn[n] = true; _eyes[n].Show(true); } _eyes[n].style.translate = new Translate((x + 1) * 0.5f * _w, (1 - y) * 0.5f * _h); _eyeRails[n].Value = e.Awareness; n++;
            }
            for (; n < _eyes.Length; n++) if (_eyeOn[n]) { _eyeOn[n] = false; _eyes[n].Show(false); }

            bool bomb = s.Mode == PlayMode.Bomb, hide = !bomb || Buying || _scopeOn && s.Power == 0 || s.Phase == Phase.Ended || s.Phase == Phase.Over, planted = s.Bomb == BombWhere.Planted;
            Site(_posts[0], s.SiteA, Core.Site.A, in s); Site(_posts[1], s.SiteB, Core.Site.B, in s);
            void Site(Post p, Vector3 at, Site site, in HudState q)
            {
                bool here = planted && q.BombSite == site; if (here) at = q.BombPos; float flat = Mathf.Sqrt((at.x - q.Pos.x) * (at.x - q.Pos.x) + (at.z - q.Pos.z) * (at.z - q.Pos.z));
                if (hide || (planted && !here) || flat < (planted ? 2.5f : NearSite)) Put(p, false, default, false); else Put(p, true, at + Vector3.up * (planted ? 0.9f : 2.2f), here);
            }
            Put(_posts[2], !hide && s.Bomb == BombWhere.Dropped && s.Attacking, s.BombPos + Vector3.up * 0.7f, true);
        }
        void Put(Post p, bool on, Vector3 at, bool hot)
        {
            on &= _hasCam; if (p.On != on) { p.On = on; p.El.Show(on); } if (!on) return; if (!Project(at, out float x, out float y)) y = -Mathf.Abs(y) - 0.4f;
            float k = Mathf.Max(Mathf.Abs(x) / 0.94f, y > 0 ? y / 0.74f : -y / 0.66f, 1); p.El.style.translate = new Translate((x / k + 1) * 0.5f * _w, (1 - y / k) * 0.5f * _h); p.Far.Set(Num.Metres(Vector3.Distance(at, _eye))); p.Hot.Set(p.El, "hot", hot); p.Edge.Set(p.El, "edge", k > 1); if (k > 1) p.Arrow.style.rotate = new Rotate(Mathf.Atan2(x * _w, y * _h) * Mathf.Rad2Deg);
        }

        void MapFrame(in HudState s)
        {
            float half = _mapBox.contentRect.width * 0.5f; if (!(half > 1)) return; float a = s.Yaw * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a); Vector3 me = s.Pos;
            if (_plan != null)
            {
                // Gira em torno de onde a pessoa está na planta e leva esse ponto ao centro.
                float px = (me.x - _plan.Min.x) * MapPx, py = (_plan.Size.y - (me.z - _plan.Min.y)) * MapPx; _mapImg.style.transformOrigin = new TransformOrigin(px, py); _mapImg.style.rotate = new Rotate(-s.Yaw); _mapImg.style.translate = new Translate(half - px, half - py);
            }
            int n = 0; for (int i = 0; s.Blips != null && i < s.BlipCount && n < _blips.Length; i++)
            {
                At(s.Blips[i].Pos, out float x, out float y); if (Mathf.Abs(x) > half || Mathf.Abs(y) > half) continue; if (!_blipOn[n]) { _blipOn[n] = true; _blips[n].Show(true); }
                _blips[n].style.translate = new Translate(half + x, half + y); bool solo = s.Mode == PlayMode.FreeForAll; _blipRival[n].Set(_blips[n], "rival", !solo && s.Blips[i].Enemy); _blipPolice[n].Set(_blips[n], "police", solo && s.Blips[i].Squad == SquadId.Police); _blipRust[n].Set(_blips[n], "rust", solo && s.Blips[i].Squad == SquadId.Rust); n++;
            }
            for (; n < _blips.Length; n++) if (_blipOn[n]) { _blipOn[n] = false; _blips[n].Show(false); }
            bool bomb = s.Mode == PlayMode.Bomb, planted = s.Bomb == BombWhere.Planted; Pin(0, _pins[0], bomb, s.SiteA); Pin(1, _pins[1], bomb, s.SiteB); Pin(2, _pins[2], bomb && s.Bomb == BombWhere.Dropped && s.Attacking, s.BombPos);
            _pinHot[0].Set(_pins[0], "hot", planted && s.BombSite == Core.Site.A); _pinHot[1].Set(_pins[1], "hot", planted && s.BombSite == Core.Site.B);

            void At(Vector3 p, out float x, out float y) { float dx = (p.x - me.x) * MapPx, dz = (p.z - me.z) * MapPx; x = dx * cos - dz * sin; y = -(dx * sin + dz * cos); }
            void Pin(int i, VisualElement e, bool on, Vector3 p)
            {
                if (_pinOn[i] != on) { _pinOn[i] = on; e.Show(on); } if (!on) return; At(p, out float x, out float y); float r = half - 16, k = Mathf.Max(1, Mathf.Abs(x) / r, Mathf.Abs(y) / r); e.style.translate = new Translate(half + x / k, half + y / k);
            }
        }
    }

    sealed class MapArrow : VisualElement
    {
        public MapArrow() { this.Cls("map-me").Ghost(); generateVisualContent += m => { var p = m.painter2D; var o = contentRect.center; p.fillColor = Look.White; p.BeginPath(); p.MoveTo(o + new Vector2(0, -10)); p.LineTo(o + new Vector2(7, 8)); p.LineTo(o + new Vector2(0, 4)); p.LineTo(o + new Vector2(-7, 8)); p.ClosePath(); p.Fill(); }; }
    }
}
