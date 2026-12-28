using System.Collections.Generic;
using Deadlock.Core;
using Deadlock.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>Objeto nas mãos, em primeira pessoa: as mãos o seguram dos dois lados, batem de cima para baixo e o levam para trás antes do arremesso.</summary>
    public sealed class CarryView : MonoBehaviour
    {
        /// <summary>Tudo encolhe em volta do olho: na tela fica igual, e o objeto não entra na parede.</summary>
        private const float Shrink = 0.3f, Rise = 0.2f;
        private Camera _cam; private Stage _stage; private FixtureView _fixtures; private Simulation _sim; private Transform _grip; private HandRig _hands;
        private Transform _t; private int _prop = -1; private Vector3 _scale; private float _in, _wind; private CanisterHold _can; private readonly List<Renderer> _dark = new List<Renderer>();

        /// <summary>Há um objeto nas mãos: a arma some da tela.</summary>
        public bool On => _prop >= 0;

        public static CarryView Create(Camera cam, Stage stage, FixtureView fixtures, Simulation sim)
        {
            var go = new GameObject("Objeto nas mãos"); go.transform.SetParent(cam.transform, false); go.transform.localRotation = Quaternion.Euler(0, 180, 0); go.transform.localScale = Vector3.one * Shrink;
            var v = go.AddComponent<CarryView>(); v._cam = cam; v._stage = stage; v._fixtures = fixtures; v._sim = sim; v._grip = new GameObject("Pegada").transform; v._grip.SetParent(go.transform, false);
            v._hands = HandRig.Create(v._grip); if (v._hands != null) foreach (var r in v._grip.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            v._grip.gameObject.SetActive(false); return v;
        }

        private void OnDestroy() { _hands?.Dispose(); _can?.Close(); }

        /// <summary>Devolve o objeto ao mundo, no tamanho dele. Também antes de rachar ou quebrar, para os pedaços saírem certos.</summary>
        public void Free()
        {
            if (_prop < 0) return;
            foreach (var r in _dark) if (r != null) r.shadowCastingMode = ShadowCastingMode.On; _dark.Clear();
            if (_can != null) { _can.Close(); _can = null; _fixtures.Nozzle = null; if (_t != null) foreach (var r in _t.GetComponentsInChildren<Renderer>(true)) r.enabled = true; }
            if (_t != null) { _t.localScale = _scale; _fixtures.Put(_prop); }
            _fixtures.InHand = _prop = -1; _t = null; _grip.gameObject.SetActive(false);
        }

        private void Take(Carried c)
        {
            _t = _stage.Props[c.Prop]; if (_t == null) return;
            _stage.Unstick(c.Prop); _fixtures.InHand = _prop = c.Prop; _scale = _t.localScale;
            foreach (var r in _t.GetComponentsInChildren<Renderer>(true)) if (r.shadowCastingMode == ShadowCastingMode.On) { r.shadowCastingMode = ShadowCastingMode.Off; _dark.Add(r); }
            if (_hands != null && _sim.Fixtures.CanisterOf(c.Prop) is Canister can) { foreach (var r in _t.GetComponentsInChildren<Renderer>(true)) r.enabled = false; _can = new CanisterHold(can, _stage.Level.Props[c.Prop].Id, transform, _t.gameObject, _hands, _grip); _grip.gameObject.SetActive(true); return; }
            _hands?.Straddle(Mathf.Max(0.05f, c.Half.X - 0.06f));
        }

        /// <param name="shown">Vivo e em primeira pessoa.</param>
        public void Tick(float dt, bool shown, bool reduce)
        {
            var c = shown ? _sim.Humans[0].Carry : null;
            if (c == null || c.Prop != _prop) { bool other = c != null && c.Prop != _prop; Free(); if (c == null) { _in = _wind = 0; return; } if (other && _in >= 1) _in = 0; Take(c); if (_prop < 0) return; }
            _in = Mathf.Min(1, _in + dt / Rise); _wind = GunMotionRules.Damp(_wind, c.Wind, 14, dt);

            float up = 0, hit = 0, t = c.Swing;
            if (t >= 0)
            {
                const float W = Simulation.BlowWindup; up = Rigid.Smooth(t, 0, W * 0.8f) * (1 - Rigid.Smooth(t, W * 0.8f, W + 0.06f));
                hit = Rigid.Smooth(t, W * 0.8f, W + 0.06f) * (1 - Rigid.Smooth(t, W + 0.12f, Mathf.Max(W + 0.3f, c.Def.Interval)));
            }
            if (_can != null) { _can.Tick(dt, up + _wind * 0.5f, hit, 1 - Rigid.Smooth(_in, 0, 1), reduce); _fixtures.Nozzle = _can.Jet(_cam.transform); return; }
            var half = new Vector3(c.Half.X, c.Half.Y, c.Half.Z); float back = up + _wind * 0.5f, bob = reduce ? 0 : Mathf.Sin(Time.time * 1.7f) * 0.004f;
            // O topo fica abaixo da mira; peça alta vai um pouco mais longe para caber.
            var at = new Vector3(0, -0.17f - half.y * 0.8f + bob, 0.36f + half.z + half.y * 0.55f);
            at += new Vector3(0.03f, 0.16f, -0.1f) * back + new Vector3(0, 0.1f, 0.3f) * hit + Vector3.down * ((1 - Rigid.Smooth(_in, 0, 1)) * 0.5f);
            // Sacudir demais cansa: com efeitos reduzidos o objeto quase não gira.
            var turn = Quaternion.Euler((back * -30 + hit * 48) * (reduce ? 0.4f : 1), 0, back * -4);

            var eye = _cam.transform; var q = eye.rotation * turn;
            _t.localScale = _scale * Shrink; _t.SetPositionAndRotation(eye.position + eye.rotation * (at * Shrink) - q * new Vector3(0, half.y * Shrink, 0), q);
            if (_hands == null) return;
            if (!_grip.gameObject.activeSelf) _grip.gameObject.SetActive(true);
            // O nó das mãos olha para trás: X e Z trocam de sinal. Elas giram menos que o objeto, senão a ponta da manga aparece.
            float pitch = Mathf.DeltaAngle(0, turn.eulerAngles.x); _grip.localPosition = new Vector3(-at.x, at.y, -at.z) + Quaternion.Euler(-pitch, 0, 0) * new Vector3(0, half.y * 0.15f, half.z * 0.35f);
            _grip.localRotation = Quaternion.Euler(-pitch * 0.25f, 0, 0);
            var frame = new HandFrame { Dt = dt }; _hands.Update(in frame);
        }
    }
}
