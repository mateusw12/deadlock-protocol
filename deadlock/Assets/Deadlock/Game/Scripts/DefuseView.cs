using Deadlock.Art;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>Alicate do kit em primeira pessoa: a arma desce, a mão direita corta fio por fio e a esquerda afasta os que já saíram.</summary>
    public sealed class DefuseView : MonoBehaviour
    {
        private const float Shrink = 0.3f, Fov = 54, Rise = 0.28f, Wires = 5, Gape = 13;
        /// <summary>Mãos no espaço do olho (-Z é a frente) e o pino do alicate no espaço delas, com o cabo onde fica o da faca.</summary>
        private static readonly Vector3 Rest = new Vector3(0.02f, -0.09f, -0.4f), Tilt = new Vector3(-0.3f, 0.35f, -0.6f), Left = new Vector3(0.095f, -0.03f, -0.13f);
        private static readonly Rigid Tool = new Rigid(Quaternion.Euler(45, 0, 0) * new Vector3(0, 0, -0.096f), Quaternion.Euler(45, 0, 0) * Quaternion.Euler(0, 0, 90));

        private Camera _cam; private GunView _gun; private Transform _eye, _grip, _tool, _a, _b; private HandRig _hands; private float _in, _t, _wire;

        public static DefuseView Create(Camera cam, GunView gun)
        {
            var go = new GameObject("Alicate"); go.transform.SetParent(cam.transform, false); go.transform.localRotation = Quaternion.Euler(0, 180, 0); var v = go.AddComponent<DefuseView>(); v._cam = cam; v._gun = gun; v._eye = go.transform;
            v._grip = new GameObject("Pegada").transform; v._grip.SetParent(go.transform, false); v._hands = HandRig.Create(v._grip); v._hands?.SetWeapon(WeaponId.Knife);
            var prefab = ArtLibrary.Item("attachments/pliers"); if (prefab != null) { v._tool = Instantiate(prefab, v._grip, false).transform; v._a = v._tool.Find("half_a"); v._b = v._tool.Find("half_b"); Rigid.Put(v._tool, Tool.P, Tool.Q); }
            foreach (var r in v._grip.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off; v._grip.gameObject.SetActive(false); return v;
        }

        private void OnDestroy() => _hands?.Dispose();

        /// <summary>Depois do visor, que também mexe na altura da arma.</summary>
        /// <param name="progress">Quanto do desarme já foi, de 0 a 1; negativo é não estar desarmando com o kit.</param>
        public void Tick(float dt, float progress, bool shown, bool reduce)
        {
            bool on = shown && progress >= 0; if (!shown) _in = 0; _in = Mathf.MoveTowards(_in, on ? 1 : 0, dt / Rise); bool seen = _in > 0 && _tool != null; if (_grip.gameObject.activeSelf != seen) _grip.gameObject.SetActive(seen); if (!seen) return;
            float up = Rigid.Smooth(_in, 0.25f, 1); if (_gun != null) _gun.transform.localPosition += Vector3.down * 0.24f * Rigid.Smooth(_in, 0, 0.6f);
            float wide = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad); _eye.localScale = new Vector3(Shrink * wide, Shrink * wide, Shrink);

            // Cada fio: chega aberto, fecha num estalo, recua e passa para o próximo.
            if (on) _t = progress * Wires; float k = _t % 1, wire = Mathf.Floor(_t); _wire = GunMotionRules.Damp(_wire, (wire * 2 % 5 - 2) * 0.013f, 7, dt);
            float near = Rigid.Smooth(k, 0.12f, 0.45f) * (1 - Rigid.Smooth(k, 0.72f, 0.95f)), shut = Rigid.Smooth(k, 0.55f, 0.62f) * (1 - Rigid.Smooth(k, 0.74f, 0.9f)), open = (1 - shut) * (0.35f + 0.65f * Rigid.Smooth(k, 0.05f, 0.4f) + 0.1f * shut), snap = Mathf.Sin(Mathf.Clamp01((k - 0.58f) / 0.1f) * Mathf.PI);
            float breathe = reduce ? 0 : Mathf.Sin(Time.time * 1.9f) * 0.0016f;
            var at = Rest + new Vector3(_wire, -(1 - up) * 0.3f + breathe - near * 0.012f + snap * 0.003f, -near * 0.035f + (1 - up) * 0.06f); var turn = Rigid.Turn(Tilt + new Vector3(-near * 0.06f + snap * 0.035f - (1 - up) * 0.5f, _wire * 2.5f, near * 0.08f)); Rigid.Put(_grip, at, turn);
            _a.localRotation = Quaternion.Euler(0, Gape * open, 0); _b.localRotation = Quaternion.Euler(0, -Gape * open, 0);

            // A esquerda não acompanha o corte: fica perto, e puxa o fio cortado para o lado.
            float pull = Rigid.Smooth(k, 0.66f, 0.85f) * (1 - Rigid.Smooth(k, 0.9f, 1)); var rig = new Rigid(at, turn); var body = new Rigid(Rest + Left + new Vector3(_wire * 0.5f - pull * 0.03f, -(1 - up) * 0.34f - breathe + pull * 0.012f, pull * 0.02f), Rigid.Turn(new Vector3(-0.25f, -0.3f, 0)));
            var f = new HandFrame { Dt = dt, Lever = open * 0.32f, Body = body, Rig = rig }; _hands?.Update(in f);
        }
    }
}
