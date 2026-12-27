using System.Collections.Generic;
using Deadlock.Art;
using Deadlock.Audio;
using Deadlock.Core;
using Deadlock.Render;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Granadas no ar, nuvens de fumaça e a bomba.</summary>
    public sealed class LooseView : MonoBehaviour
    {
        private sealed class Flying { public Transform T; public GrenadeId Id; public Vector3 Axis; public float Turn; public bool Seen; }

        private Simulation _sim; private AudioDirector _audio; private readonly Dictionary<int, Flying> _air = new Dictionary<int, Flying>(); private readonly Dictionary<GrenadeId, Stack<Transform>> _spare = new Dictionary<GrenadeId, Stack<Transform>>(); private readonly List<int> _gone = new List<int>(); private readonly HashSet<int> _clouds = new HashSet<int>();
        private Transform _bomb; private Renderer _led; private Mesh _digits; private int _shown = -2; private Material _ledOn, _ledOff; private float _yaw, _lit, _next; private bool _boom;

        public static LooseView Create(Transform parent, Simulation sim, AudioDirector audio) { var go = new GameObject("Granadas e bomba"); go.transform.SetParent(parent, false); var v = go.AddComponent<LooseView>(); v._sim = sim; v._audio = audio; if (sim.Bomb != null && sim.Bomb.Rules.HasBomb) v.LoadBomb(); return v; }

        private void OnDestroy() { foreach (int id in _clouds) Volumetrics.RemoveSmoke(id); if (_digits != null) Destroy(_digits); }

        private void LoadBomb()
        {
            var prefab = ArtLibrary.Item("bomb"); if (prefab == null) return; _bomb = Instantiate(prefab, transform).transform; var led = _bomb.Find("led"); if (led != null) _led = led.GetComponent<Renderer>(); if (_led != null) { _ledOn = Paint.Of("glowRed", 0xffffff, false); _ledOff = Paint.Of("flat", 0x2a0d0a, false); } _bomb.gameObject.SetActive(false);
            var screen = _bomb.Find("screen"); if (screen == null) return;
            var go = new GameObject("digitos"); go.transform.SetParent(screen, false); _digits = new Mesh { name = "visor", hideFlags = HideFlags.DontSave };
            go.AddComponent<MeshFilter>().sharedMesh = _digits; var draw = go.AddComponent<MeshRenderer>(); draw.sharedMaterial = Paint.Of("glowRed", 0xffffff, false); draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Sete segmentos (a..g) de cada algarismo, em bits.
        private static readonly int[] Segments = { 0x3f, 0x06, 0x5b, 0x4f, 0x66, 0x6d, 0x7d, 0x07, 0x7f, 0x6f };
        private static readonly List<Vector3> _corners = new List<Vector3>(); private static readonly List<int> _order = new List<int>();

        /// <summary>Visor mm:ss deitado no plano XZ do nó, lido de -Z. Negativo: traços.</summary>
        private void Show(int seconds)
        {
            if (_digits == null || seconds == _shown) return;
            _shown = seconds; _corners.Clear(); _order.Clear();
            const float wide = 0.019f, tall = 0.036f, line = 0.0042f, gap = 0.008f, colon = 0.012f;
            float x = -(4 * wide + 2 * gap + colon) / 2;
            for (int i = 0; i < 4; i++)
            {
                int digit = seconds < 0 ? -1 : i == 0 ? seconds / 600 % 10 : i == 1 ? seconds / 60 % 10 : i == 2 ? seconds % 60 / 10 : seconds % 10;
                int on = digit < 0 ? 0x40 : Segments[digit];
                float half = tall / 2, w = wide - line;
                if ((on & 0x01) != 0) Bar(x + line / 2, half - line, w, line);
                if ((on & 0x02) != 0) Bar(x + w, line / 2, line, half - line);
                if ((on & 0x04) != 0) Bar(x + w, -half + line / 2, line, half - line);
                if ((on & 0x08) != 0) Bar(x + line / 2, -half, w, line);
                if ((on & 0x10) != 0) Bar(x, -half + line / 2, line, half - line);
                if ((on & 0x20) != 0) Bar(x, line / 2, line, half - line);
                if ((on & 0x40) != 0) Bar(x + line / 2, -line / 2, w, line);
                x += wide + (i == 1 ? colon : gap);
                if (i == 1) { Bar(x - colon / 2 - line, tall / 6, line, line); Bar(x - colon / 2 - line, -tall / 6 - line, line, line); }
            }
            _digits.Clear(); _digits.SetVertices(_corners); _digits.SetTriangles(_order, 0); _digits.RecalculateNormals(); _digits.RecalculateBounds();
        }

        private static void Bar(float x, float z, float w, float d)
        {
            int n = _corners.Count;
            _corners.Add(new Vector3(x, 0, z)); _corners.Add(new Vector3(x, 0, z + d)); _corners.Add(new Vector3(x + w, 0, z + d)); _corners.Add(new Vector3(x + w, 0, z));
            _order.Add(n); _order.Add(n + 1); _order.Add(n + 2); _order.Add(n); _order.Add(n + 2); _order.Add(n + 3);
        }

        public void On(SimEvent ev) { if (ev is BombExploded) _boom = true; else if (ev is BombRound) _boom = false; }

        public void Tick(float dt, float k)
        {
            foreach (var f in _air.Values) f.Seen = false;
            foreach (var g in _sim.Grenades.Live)
            {
                if (!_air.TryGetValue(g.Uid, out var f))
                {
                    Transform t = null; if (_spare.TryGetValue(g.Id, out var s) && s.Count > 0) { t = s.Pop(); t.gameObject.SetActive(true); } else { var prefab = ArtLibrary.Item("grenades/" + Names.Of(g.Id)); if (prefab != null) { t = Instantiate(prefab, transform).transform; var pin = t.Find("pin"); if (pin != null) pin.gameObject.SetActive(false); } }
                    if (t == null) continue; _air[g.Uid] = f = new Flying { T = t, Id = g.Id, Axis = Random.onUnitSphere, Turn = Random.value * 360 };
                }
                f.Seen = true; if (!g.Resting) f.Turn += dt * Mathf.Min(900, 90 * new Vector3(g.Vel.X, g.Vel.Y, g.Vel.Z).magnitude); f.T.SetPositionAndRotation(Vector3.Lerp(Map.P(g.Prev), Map.P(g.Pos), k), Quaternion.AngleAxis(f.Turn, f.Axis));
            }
            _gone.Clear(); foreach (var kv in _air) if (!kv.Value.Seen) _gone.Add(kv.Key);
            foreach (int id in _gone) { var f = _air[id]; f.T.gameObject.SetActive(false); if (!_spare.TryGetValue(f.Id, out var s)) _spare[f.Id] = s = new Stack<Transform>(); s.Push(f.T); _air.Remove(id); }

            _gone.Clear(); foreach (int id in _clouds) { bool on = false; foreach (var c in _sim.Grenades.Clouds) if (c.Uid == id && !c.Done) on = true; if (!on) _gone.Add(id); }
            foreach (int id in _gone) { Volumetrics.RemoveSmoke(id); _clouds.Remove(id); }
            foreach (var c in _sim.Grenades.Clouds) if (!c.Done) { _clouds.Add(c.Uid); Volumetrics.SetSmoke(c.Uid, Map.P(c.At), c.Radius, c.Density, c.Age, GrenadesRules.SmokeCell, c.Cells); }
            if (_bomb != null) Bomb(dt);
        }

        private void Bomb(float dt)
        {
            var play = _sim.Bomb; var rules = play.Rules; var b = rules.Bomb; var bot = b.State == BombState.Carried && play.BodyOf(b.By) is Enemy e && e.Alive ? e : null; var placing = rules.Placing;
            Vec3? at = b.State != BombState.Carried ? b.At : placing ?? bot?.Pos; bool on = at.HasValue && !_boom; if (_bomb.gameObject.activeSelf != on) _bomb.gameObject.SetActive(on); if (!on) return;
            if (bot != null && !placing.HasValue)
            {
                // Presa nas costas, de pé.
                _yaw = bot.Yaw; float up = bot.Def.Height * (bot.Crouched ? 0.38f : 0.52f); _bomb.SetPositionAndRotation(Map.P(bot.Pos.X + Mathf.Sin(bot.Yaw) * 0.2f, bot.Pos.Y + up, bot.Pos.Z + Mathf.Cos(bot.Yaw) * 0.2f), Map.Euler(Mathf.PI / 2, bot.Yaw, 0)); _bomb.localScale = Vector3.one * 0.8f;
            }
            else { if (b.State == BombState.Carried && bot == null) _yaw = _sim.Player.Yaw; _bomb.SetPositionAndRotation(Map.P(at.Value), Map.Turn(_yaw)); _bomb.localScale = Vector3.one; }
            _lit = Mathf.Max(0, _lit - dt); _next -= dt;
            // Armada, conta o que falta; desarmada ou fim de rodada, para onde estava; antes disso, o tempo cheio só enquanto armam.
            if (rules.Phase == Phase.Planted) Show(Mathf.CeilToInt(Mathf.Max(0, rules.Left)));
            else if (b.State != BombState.Planted) Show(placing.HasValue ? Mathf.CeilToInt(BombRules.FuseTime) : -1);
            if (_next <= 0 && rules.Phase == Phase.Planted) { float k = Mathf.Max(0, rules.Left) / BombRules.FuseTime; _next = 0.11f + 0.89f * k; _lit = Mathf.Min(0.12f, _next * 0.6f); _audio.BombBeep(_bomb.position, 1 - k); }
            else if (_next <= 0 && rules.Action.HasValue && rules.Action.Value.Kind == ActKind.Plant) { _next = 0.36f; _lit = 0.08f; _audio.BombKey(_bomb.position); }
            if (_led != null) { var m = _lit > 0 ? _ledOn : _ledOff; if (_led.sharedMaterial != m) _led.sharedMaterial = m; }
        }
    }
}
