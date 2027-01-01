using System;
using System.Collections.Generic;
using Deadlock.Core;
using Deadlock.Render;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>Peças que reagem: portas, vidros, veículos, luminárias, esteiras e objetos soltos. O estado mora em Fixtures; aqui só se desenha.</summary>
    public sealed class FixtureView : MonoBehaviour
    {
        private const float LampTop = 1.35f, Thick = 0.045f;

        private sealed class Leaf { public Door Door; public DoorDef Def; public Transform T; public float At = -1; public int Side; public Transform[] Slats; public float[] Rest; }
        private sealed class Hanging { public int Lamp; public Light[] Lights; public Vector3[] LightAt; public Quaternion[] LightTurn; public Transform T; public Vector3 Top, Base; public Quaternion Turn; public float X, Z, Vx, Vz, Spark, Scale; public bool Still; }
        /// <summary>Tubular que pisca antes de apagar; Cover é a peça escura por cima da acesa.</summary>
        private sealed class Fading { public Lamp Lamp; public GameObject Cover; public float Left, Next; }
        private struct Jet { public Vector3 At, Dir; public float Left; }

        private Stage _stage; private Fixtures _fix; private IPhysicsWorld _phys; private Fx _fx;
        private readonly List<Leaf> _leaves = new List<Leaf>(); private readonly List<Hanging> _lamps = new List<Hanging>(); private readonly List<Jet> _jets = new List<Jet>(); private readonly List<(Belt Belt, Transform[] Bars)> _belts = new List<(Belt, Transform[])>();
        private readonly List<Fading> _fading = new List<Fading>(); private readonly Dictionary<string, Shreds> _shreds = new Dictionary<string, Shreds>(); private readonly HashSet<int> _worn = new HashSet<int>(); private Debris _debris; private GadgetView _gadgets;
        private GameObject[] _panes; private readonly List<Mesh> _meshes = new List<Mesh>(); private readonly Dictionary<string, List<(Mesh, Material)>> _kits = new Dictionary<string, List<(Mesh, Material)>>();

        private static readonly Dictionary<DoorStyle, int[]> Skin = new Dictionary<DoorStyle, int[]>
        {
            // folha, almofada, metal, chapa de pé, faixa
            { DoorStyle.Steel, new[] { 0x4d6a78, 0x456070, 0x9aa0a2, 0x7d8486, 0xc79a22 } }, { DoorStyle.Office, new[] { 0x8f8471, 0x7f7564, 0xaeb2b2, 0x8f9494, 0x6d7274 } },
            { DoorStyle.Lab, new[] { 0xc9d2d5, 0xb9c4c8, 0x8f999d, 0x9aa5a9, 0x2f8fa8 } }, { DoorStyle.Wood, new[] { 0x6e4a2e, 0x5e3f27, 0xb09050, 0xa08850, 0x5a3a22 } },
        };

        public static FixtureView Create(Stage stage, Simulation sim, Fx fx)
        {
            var go = new GameObject("Peças"); go.transform.SetParent(stage.transform, false); var v = go.AddComponent<FixtureView>(); v._stage = stage; v._fix = sim.Fixtures; v._phys = sim.Phys; v._fx = fx; v.Build(); return v;
        }

        private void OnDestroy() { foreach (var m in _meshes) if (m != null) Destroy(m); foreach (var s in _shreds.Values) s?.Free(); }

        private void Build()
        {
            foreach (var door in _fix.Doors) foreach (var leaf in door.Leaves)
            {
                if (door.Gadget >= 0) continue; // porta de móvel: GadgetView
                var go = new GameObject("Porta"); go.transform.SetParent(transform, false); var l = new Leaf { Door = door, Def = leaf.Def, T = go.transform }; var d = leaf.Def; go.transform.position = Map.P(d.P) + Vector3.up * 0.012f;
                if (door.Kind == DoorKind.Lift) Curtain(l); else foreach (var (mesh, mat) in Swing(d)) MeshKit.Show("folha", go.transform, mesh, mat);
                var c = go.AddComponent<BoxCollider>(); c.size = new Vector3(d.W, d.H, 0.08f); c.center = door.Kind == DoorKind.Lift ? new Vector3(0, d.H / 2, 0) : new Vector3(-d.W / 2, d.H / 2, 0); _leaves.Add(l);
            }

            var box = new MeshKit().Box(1, 1, 1, 0, 0, 0).Bake("vidro"); _meshes.Add(box); _panes = new GameObject[_fix.Panes.Count]; var glass = Paint.Of("glass", 0xffffff, false);
            for (int i = 0; i < _panes.Length; i++)
            {
                var d = _fix.Panes[i].Def; var r = MeshKit.Show("vidro", transform, box, glass, false); r.transform.SetPositionAndRotation(Map.P(d.P), Map.Turn(d.Ry)); r.transform.localScale = new Vector3(d.S.X, d.S.Y, d.S.Z); _panes[i] = r.gameObject;
            }

            for (int i = 0; i < _fix.Lamps.Count; i++)
            {
                var l = _fix.Lamps[i]; if (l.Wire <= 0) continue; var o = _stage.Level.Props[l.Prop]; var t = _stage.Props[l.Prop]; if (t == null) continue; var on = l.Lights.ConvertAll(k => _stage.Lamps[k]).ToArray();
                _lamps.Add(new Hanging { Lamp = i, Lights = on, LightAt = System.Array.ConvertAll(on, x => x.transform.position), LightTurn = System.Array.ConvertAll(on, x => x.transform.rotation), T = t, Base = t.position, Turn = t.rotation, Top = t.position + Vector3.up * LampTop * o.Scale, Scale = o.Scale });
            }

            // Cortado antes da partida: no primeiro tiro daria um engasgo.
            _gadgets = GadgetView.Create(transform, _stage, _fix, _fx); _debris = Debris.Create(transform); foreach (var o in _fix.Loose) { string id = _stage.Level.Props[o.Prop].Id; var of = Breakable.Get(id); if (of != null && !_shreds.ContainsKey(id) && _stage.Props[o.Prop] != null) _shreds[id] = Shreds.Of(_stage.Props[o.Prop], of); }

            foreach (var b in _fix.Belts)
            {
                var d = b.Def; int n = Mathf.FloorToInt((d.Z1 - d.Z0 - 0.4f) / 0.6f); var bars = new Transform[Mathf.Max(0, n)]; if (n <= 0) continue; var mesh = new MeshKit().Box(0.98f, 0.008f, 0.03f, 0, 0, 0).Bake("tira"); _meshes.Add(mesh);
                for (int i = 0; i < n; i++) bars[i] = MeshKit.Show("tira", transform, mesh, Paint.Of("rubber", 0x303132), false).transform;
                _belts.Add((b, bars)); Roll(b, bars);
            }
        }

        // ---------------------------------------------------------------- portas

        private static string MatOf(DoorStyle s) => s == DoorStyle.Wood ? "wood" : s == DoorStyle.Office ? "crateFrame" : "paintedSteel";

        /// <summary>Folha com almofadas, visor, chapa de pé, ferragem dos dois lados e dobradiças. Origem no pé da dobradiça.</summary>
        private List<(Mesh, Material)> Swing(DoorDef d)
        {
            string id = $"{d.Style} {d.W:0.00} {d.H:0.00}"; if (_kits.TryGetValue(id, out var done)) return done;
            var skin = Skin[d.Style]; float w = d.W, h = d.H; bool glass = d.Style != DoorStyle.Wood; var bags = new Dictionary<(string, int), MeshKit>();
            void Part(float sx, float sy, float sz, float x, float y, float z, int color, string mat = null)
            {
                var key = (mat ?? "metalFlat", color); if (!bags.TryGetValue(key, out var kit)) bags[key] = kit = new MeshKit(); kit.Box(sx, sy, sz, x, y, z);
            }
            string body = MatOf(d.Style); int leaf = skin[0], panel = skin[1], metal = skin[2], plate = skin[3], stripe = skin[4];
            float vw = Mathf.Min(0.34f, w * 0.42f), vh = d.Style == DoorStyle.Lab ? 0.72f : 0.46f, vy = h - 0.36f - vh / 2, vx = d.Style == DoorStyle.Office ? w - 0.24f : w / 2;
            if (glass)
            {
                Part(w, vy - vh / 2, Thick, w / 2, (vy - vh / 2) / 2, 0, leaf, body); Part(w, h - vy - vh / 2, Thick, w / 2, (h + vy + vh / 2) / 2, 0, leaf, body);
                Part(vx - vw / 2, vh, Thick, (vx - vw / 2) / 2, vy, 0, leaf, body); Part(w - vx - vw / 2, vh, Thick, (w + vx + vw / 2) / 2, vy, 0, leaf, body);
                for (int k = -1; k <= 1; k += 2)
                {
                    float z = k * (Thick / 2 + 0.005f); Part(vw + 0.05f, 0.025f, 0.012f, vx, vy - vh / 2, z, metal); Part(vw + 0.05f, 0.025f, 0.012f, vx, vy + vh / 2, z, metal); Part(0.025f, vh, 0.012f, vx - vw / 2, vy, z, metal); Part(0.025f, vh, 0.012f, vx + vw / 2, vy, z, metal);
                }
            }
            else Part(w, h, Thick, w / 2, h / 2, 0, leaf, body);
            for (int k = -1; k <= 1; k += 2)
            {
                float z = k * (Thick / 2);
                void Row(float a, float b) { Part(w - 0.2f, b - a, 0.01f, w / 2, (a + b) / 2, z, panel, body); Part(w - 0.3f, b - a - 0.1f, 0.018f, w / 2, (a + b) / 2, z, leaf, body); }
                if (glass) Row(0.34f, vy - vh / 2 - 0.12f); else { Row(0.18f, h * 0.42f); Row(h * 0.42f + 0.12f, h - 0.16f); }
                Part(w - 0.08f, 0.24f, 0.008f, w / 2, 0.14f, z, plate);
                if (d.Style == DoorStyle.Steel || d.Style == DoorStyle.Lab)
                {
                    Part(w * 0.62f, 0.05f, 0.05f, w * 0.58f, 1.02f, k * (Thick / 2 + 0.04f), metal); Part(0.05f, 0.09f, 0.05f, w * 0.3f, 1.02f, k * (Thick / 2 + 0.02f), 0x33393b); Part(0.05f, 0.09f, 0.05f, w * 0.86f, 1.02f, k * (Thick / 2 + 0.02f), 0x33393b);
                    if (d.Style == DoorStyle.Steel) Part(w - 0.08f, 0.06f, 0.009f, w / 2, 1.24f, z, stripe, body);
                }
                else { Part(0.045f, 0.2f, 0.012f, w - 0.075f, 1.02f, z, metal); Part(0.025f, 0.025f, 0.055f, w - 0.075f, 1.05f, k * (Thick / 2 + 0.03f), metal); Part(0.13f, 0.022f, 0.022f, w - 0.12f, 1.05f, k * (Thick / 2 + 0.055f), metal); }
            }
            foreach (float y in new[] { 0.22f, h / 2, h - 0.22f }) Part(0.028f, 0.11f, 0.028f, 0, y, 0, metal);
            var list = new List<(Mesh, Material)>(); foreach (var kv in bags) { var m = kv.Value.Bake(id); _meshes.Add(m); list.Add((m, Paint.Of(kv.Key.Item1, kv.Key.Item2))); }
            return _kits[id] = list;
        }

        /// <summary>Portão de enrolar: uma lâmina por objeto; ao subir, a que passa da verga some.</summary>
        private void Curtain(Leaf l)
        {
            const float H = 0.115f; var d = l.Def; int n = Mathf.CeilToInt(d.H / H); float w = d.W - 0.12f; l.Slats = new Transform[n + 1]; l.Rest = new float[n + 1]; l.T.rotation = Map.Turn(d.Ry);
            string id = $"lâmina {w:0.00}"; if (!_kits.TryGetValue(id, out var slat))
            {
                var a = new MeshKit().Box(w, H * 0.72f, 0.035f, 0, 0, 0).Box(w, H * 0.28f, 0.018f, 0, H / 2, 0).Bake(id); var bar = new MeshKit().Box(w, 0.1f, 0.07f, 0, 0, 0).Box(0.4f, 0.05f, 0.03f, 0, 0.11f, 0.045f).Box(0.4f, 0.05f, 0.03f, 0, 0.11f, -0.045f).Bake(id);
                _meshes.Add(a); _meshes.Add(bar); _kits[id] = slat = new List<(Mesh, Material)> { (a, Paint.Of("paintedSteel", 0x8a9496)), (bar, Paint.Of("paintedSteel", 0xc79a22)) };
            }
            for (int i = 0; i <= n; i++) { var (mesh, mat) = i < n ? slat[0] : slat[1]; l.Rest[i] = i < n ? 0.09f + (i + 0.5f) * H : 0.05f; var t = MeshKit.Show("lâmina", l.T, mesh, mat).transform; t.localPosition = Vector3.up * l.Rest[i]; l.Slats[i] = t; }
        }

        // ---------------------------------------------------------------- eventos

        /// <summary>Evento já em coordenadas do Unity.</summary>
        public void On(SimEvent ev)
        {
            switch (ev)
            {
                case GlassBreak e: { var d = _fix.Panes[e.Pane].Def; if (_panes[e.Pane] != null) _panes[e.Pane].SetActive(false); var turn = Map.Turn(d.Ry); _fx.GlassBreak(Map.P(d.P), turn * Vector3.right * d.S.X, Vector3.up * d.S.Y, Map.E(e.Dir)); break; }
                case TyreBurst e: _jets.Add(new Jet { At = Map.E(e.P), Dir = Map.E(e.Out).normalized, Left = 2.4f }); break;
                case LampHit e:
                    foreach (var l in _lamps) if (l.Lamp == e.Lamp) { l.Vx += e.Dir.X * 3.4f; l.Vz += e.Dir.Z * 3.4f; l.Still = false; if (e.Broke) l.Spark = 1.6f; }
                    if (e.Broke) Snuff(_fix.Lamps[e.Lamp], Map.E(e.Dir));
                    break;
                case CanisterHiss e: if (!e.Cold && _fix.CanisterOf(e.Prop) is Canister can) _fx.Settle(Map.E(e.P), Map.P(can.Way), e.Left); break;
                case CanisterBurst e: _fx.Burst(Map.E(e.P), e.Cold); Shove(Map.E(e.P)); break;
                case PropCrack e: Crack(e.Prop, Map.E(e.Dir)); break;
                case GrenadeBurst e: if (e.Id != GrenadeId.Smoke && e.Id != GrenadeId.Flash) Shove(Map.E(e.P)); break;
                case GadgetHit e: _gadgets.On(e); break;
                case PropBreak e:
                {
                    _stage.Unstick(e.Prop); var t = _stage.Props[e.Prop]; bool cut = t != null && Shatter(e.Prop, t, Map.E(e.Dir)); if (t != null) t.gameObject.SetActive(false); var def = _stage.Level.Props[e.Prop]; var of = Breakable.Get(def.Id); var s = Core.Props.Get(def.Id).Size * def.Scale;
                    if (of != null) _fx.Break(Map.E(e.P), t != null ? t.rotation : Quaternion.identity, new Vector3(s.X, s.Y, s.Z), Map.E(e.Dir), of.Of, Map.Rgb(of.Tint), cut ? 0.4f : 1); break;
                }
                case PropGone e: _stage.Unstick(e.Prop); if (_stage.Props[e.Prop] != null) _stage.Props[e.Prop].gameObject.SetActive(false); break;
            }
        }

        private void Shove(Vector3 at) { _debris.Blast(at); _gadgets.Blast(at); }

        // ---------------------------------------------------------------- pedaços, marcas e luz

        private static float R(float a, float b) => UnityEngine.Random.Range(a, b);

        private bool Shatter(int prop, Transform t, Vector3 dir)
        {
            if (!_shreds.TryGetValue(_stage.Level.Props[prop].Id, out var s) || s == null) return false;
            var mid = t.TransformPoint(Vector3.up * (Core.Props.Get(_stage.Level.Props[prop].Id).Size.Y / 2)); bool worn = _worn.Contains(prop);
            foreach (var p in s.Pieces) if (!worn || !p.Lost) _debris.Emit(p, s.Mat, t, dir * R(0.6f, 2.6f) + (t.TransformPoint(p.At) - mid) * R(2, 5) + Vector3.up * R(0.5f, 1.8f));
            return true;
        }

        /// <summary>Troca o desenho pelo estragado e solta as peças que faltam nele.</summary>
        private void Crack(int prop, Vector3 dir)
        {
            var t = _stage.Props[prop]; if (t == null || !_shreds.TryGetValue(_stage.Level.Props[prop].Id, out var s) || s?.Worn == null || !_worn.Add(prop)) return;
            if (t.TryGetComponent<LODGroup>(out var lod)) lod.enabled = false; foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;
            MeshKit.Show("estragado", t, s.Worn, s.Mat); foreach (var p in s.Pieces) if (p.Lost) _debris.Emit(p, s.Mat, t, dir * R(0.5f, 1.6f) + Vector3.up * R(1, 2.2f));
        }

        /// <summary>Quem leva a marca de um tiro: o objeto solto, a folha da porta ou a lâmina do portão. Nulo se a marca sobraria no ar.</summary>
        public Transform Host(int prop) { var t = _stage.Props[prop]; return t != null && t.gameObject.activeSelf ? t : null; }
        public Transform Host(Collider door, Vector3 at)
        {
            foreach (var l in _leaves)
            {
                if (door.transform != l.T) continue; if (l.Slats == null) return l.T; Transform best = null; float d = 0.12f;
                foreach (var s in l.Slats) { float k = Mathf.Abs(s.position.y - at.y); if (s.gameObject.activeSelf && k < d) { d = k; best = s; } }
                return best;
            }
            return _gadgets.Host(door);
        }

        /// <summary>Furo no móvel que a bala atravessou ou em que parou.</summary>
        public void Pierce(Vector3 end, Vector3 dir, float far, bool player) => _gadgets.Pierce(end, dir, far, player);

        private void Snuff(Lamp l, Vector3 dir)
        {
            Vector3 at = Map.P(l.P), half = Map.P(l.Half); _fx.Spark(at); _stage.Light(l, false); GameObject cover = null; if (l.Wire > 0) return;
            _fx.GlassBreak(at, half.sqrMagnitude > 0.01f ? half * 2 : Vector3.right * 0.16f, Vector3.up * 0.1f, (dir.normalized + Vector3.down) * 0.5f);
            if (l.Glow.Count > 0)
            {
                // A peça acesa está na malha da região: uma escura, um pouco maior, cobre só ela.
                var kit = new MeshKit(); foreach (int i in l.Glow) { var s = _stage.Level.Solids[i].Clone(); s.S = new Vec3(s.S.X + 0.012f, s.S.Y + 0.012f, s.S.Z + 0.012f); s.Mat = "flat"; s.Unlit = false; kit.Add(s, i, null); }
                var mesh = kit.Bake("apagada"); _meshes.Add(mesh); cover = MeshKit.Show("apagada", transform, mesh, Paint.Of("flat", 0x2a2e30), false).gameObject;
            }
            if (half.sqrMagnitude > 0.1f) _fading.Add(new Fading { Lamp = l, Cover = cover, Left = R(0.5f, 1.1f) });
        }

        private void Fade(float dt)
        {
            for (int i = _fading.Count - 1; i >= 0; i--)
            {
                var f = _fading[i]; f.Left -= dt; bool over = f.Left <= 0; if (!over && (f.Next -= dt) > 0) continue; f.Next = R(0.03f, 0.14f);
                bool on = !over && !RenderQuality.Reduce && UnityEngine.Random.value < 0.4f; _stage.Light(f.Lamp, on); if (f.Cover != null) f.Cover.SetActive(!on); if (over) _fading.RemoveAt(i);
            }
        }

        // ---------------------------------------------------------------- quadro

        public void Tick(float dt, float time)
        {
            foreach (var l in _leaves)
            {
                if (l.At == l.Door.At && l.Side == l.Door.Side) continue; l.At = l.Door.At; l.Side = l.Door.Side;
                if (l.Slats == null) { l.T.rotation = Map.Turn(Fixtures.Angle(l.Def, l.Door)); continue; }
                float up = l.Door.At * (l.Def.H - 0.1f);
                for (int i = 0; i < l.Slats.Length; i++) { float y = l.Rest[i] + up; bool on = y < l.Def.H - 0.03f; if (l.Slats[i].gameObject.activeSelf != on) l.Slats[i].gameObject.SetActive(on); if (on) l.Slats[i].localPosition = Vector3.up * y; }
                var c = l.T.GetComponent<BoxCollider>(); float left = Mathf.Max(0.05f, l.Def.H - up); c.size = new Vector3(l.Def.W, left, 0.08f); c.center = new Vector3(0, l.Def.H - left / 2, 0);
            }

            foreach (var v in _fix.Vehicles)
            {
                if (!v.Dirty) continue; var t = _stage.Props[v.Prop]; if (t == null) continue;
                // Três junta arfagem e rolagem na ordem XYZ, depois de girar o veículo.
                t.SetPositionAndRotation(Map.P(v.P.X, v.P.Y + v.Y, v.P.Z), Map.Turn(v.Ry) * Quaternion.AngleAxis(v.Pitch * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-v.Roll * Mathf.Rad2Deg, Vector3.forward));
            }

            for (int i = _jets.Count - 1; i >= 0; i--)
            {
                var j = _jets[i]; float k = Mathf.Max(0, j.Left / 2.4f); j.Left -= dt; if (j.Left <= 0) { _jets.RemoveAt(i); continue; }
                _jets[i] = j; if (UnityEngine.Random.value < dt * 60 * (0.25f + 0.6f * k)) _fx.Blow(j.At, j.Dir, 0.5f + k * 0.9f);
            }

            foreach (var o in _fix.Loose) if (o.Moving && o.Prop != InHand) Put(o);

            for (int i = 0; i < _lamps.Count; i++)
            {
                var l = _lamps[i]; float breeze = Mathf.Sin(time * 0.7f + i * 2.1f) * 0.02f;
                l.Vx += (-(l.X - breeze) * 8.2f - l.Vx * 0.45f) * dt; l.Vz += (-l.Z * 8.2f - l.Vz * 0.45f) * dt; l.X = Mathf.Clamp(l.X + l.Vx * dt, -1, 1); l.Z = Mathf.Clamp(l.Z + l.Vz * dt, -1, 1);
                var q = Quaternion.Euler(-l.Z * Mathf.Rad2Deg, 0, l.X * Mathf.Rad2Deg); l.T.SetPositionAndRotation(l.Top + q * (l.Base - l.Top), q * l.Turn);
                for (int k = 0; k < l.Lights.Length; k++) if (l.Lights[k].enabled) l.Lights[k].transform.SetPositionAndRotation(l.Top + q * (l.LightAt[k] - l.Top), q * l.LightTurn[k]);
                if (l.Spark > 0) { l.Spark -= dt; if (UnityEngine.Random.value < dt * 9) _fx.Spark(l.Top + q * Vector3.down * 1.05f * l.Scale); }
            }

            foreach (var c in _fix.Canisters)
            {
                if (!c.Venting) continue; float left = c.Charge / c.Def.Seconds;
                // Uns 45 sopros por segundo, em qualquer taxa de quadros.
                for (float n = dt * 45; n > 0; n--) if (UnityEngine.Random.value < n) { var (at, way) = c.Prop == InHand && Nozzle != null ? Nozzle.Value : (Map.P(c.At), Map.P(c.Way)); _fx.Powder(at, way, 0.45f + 0.55f * left, c.Def.Cold); }
            }

            foreach (var (belt, bars) in _belts) if (belt.On) Roll(belt, bars);
            Fade(dt); _gadgets.Tick(dt);
        }

        /// <summary>Objeto nas mãos de quem joga: quem o desenha é CarryView. -1 é nenhum.</summary>
        public int InHand = -1;
        /// <summary>De onde sai o jato do extintor que está nas mãos de quem joga, e para onde: a boca do bico na tela.</summary>
        public (Vector3 At, Vector3 Way)? Nozzle;
        public void Put(int prop) { foreach (var o in _fix.Loose) if (o.Prop == prop) { Put(o); return; } }
        private void Put(LooseItem o)
        {
            _stage.Unstick(o.Prop); var t = _stage.Props[o.Prop]; if (t == null) return; var p = _phys.GetPose(o.Body); var q = Map.Q(p.Qx, p.Qy, p.Qz, p.Qw); var def = _stage.Level.Props[o.Prop];
            t.SetPositionAndRotation(Map.P(p.Pos) + q * new Vector3(0, -Core.Props.Get(def.Id).Size.Y * def.Scale / 2, 0), q);
        }

        private static void Roll(Belt b, Transform[] bars)
        {
            const float Step = 0.6f; float len = bars.Length * Step; for (int i = 0; i < bars.Length; i++) bars[i].position = Map.P(b.Def.X, b.Def.Y + 0.003f, b.Def.Z0 + 0.2f + Mathf.Repeat(i * Step + b.Shift, len));
        }
    }
}
