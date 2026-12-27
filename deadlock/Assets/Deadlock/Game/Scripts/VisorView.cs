using Deadlock.Core;
using Deadlock.Render;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Game
{
    /// <summary>Visor noturno em primeira pessoa: as mãos levam o aparelho da testa aos olhos e de volta, e a tela apaga, acende e estabiliza.</summary>
    public sealed class VisorView : MonoBehaviour
    {
        private const float Shrink = 0.3f, Fov = 54, Half = 0.082f;
        /// <summary>Onde o aparelho fica na testa (acima do quadro) e encaixado nos olhos, no espaço das mãos: -Z é a frente.</summary>
        private static readonly Vector3 Brow = new Vector3(0, 0.17f, -0.23f), Eyes = new Vector3(0, -0.022f, -0.155f);
        private Camera _cam; private GunView _gun; private Transform _eye, _device, _grip; private HandRig _hands; private readonly System.Collections.Generic.List<Mesh> _meshes = new System.Collections.Generic.List<Mesh>();
        /// <summary>Segundos desde que encaixou ligado, e desde que começou a sair; -1 é não.</summary>
        private float _seated = -1, _off = -1, _lower;

        public static VisorView Create(Camera cam, GunView gun)
        {
            var go = new GameObject("Visor noturno"); go.transform.SetParent(cam.transform, false); go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var v = go.AddComponent<VisorView>(); v._cam = cam; v._gun = gun; v._eye = go.transform; v.Build(); return v;
        }

        private void Build()
        {
            _device = new GameObject("Aparelho").transform; _device.SetParent(_eye, false); _grip = new GameObject("Pegada").transform; _grip.SetParent(_eye, false);
            _hands = HandRig.Create(_grip); _hands?.Straddle(Half);
            if (_hands != null) foreach (var r in _grip.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            var body = Paint.Of("metalFlat", 0x3a4034, false); var dark = Paint.Of("metalFlat", 0x17191a, false); var glass = Paint.Of("metalFlat", 0x12301f, false);
            // O corpo do torno cresce em +Y; deitado, +Y vira a frente.
            var lie = Quaternion.Euler(-90, 0, 0);
            void Turned(string name, Material mat, float x, float y, float z, params Vector2[] cut) { var k = new MeshKit(); k.Lathe(new Vector3(x, y, z), lie, cut, 20, 0xffffff); Part(name, k, mat); }
            foreach (float x in new[] { -0.037f, 0.037f })
            {
                // Ocular de borracha, corpo e objetiva mais larga.
                Turned("ocular", dark, x, 0, 0.045f, new Vector2(0.017f, 0), new Vector2(0.027f, 0.002f), new Vector2(0.024f, 0.016f), new Vector2(0.021f, 0.022f));
                Turned("tubo", body, x, 0, 0.023f, new Vector2(0.022f, 0), new Vector2(0.025f, 0.006f), new Vector2(0.025f, 0.055f), new Vector2(0.030f, 0.064f), new Vector2(0.031f, 0.09f), new Vector2(0.027f, 0.094f));
                Turned("anel", dark, x, 0, -0.02f, new Vector2(0.027f, 0), new Vector2(0.028f, 0.004f), new Vector2(0.027f, 0.012f));
                Turned("lente", glass, x, 0, -0.0715f, new Vector2(0.023f, 0), new Vector2(0.016f, 0.003f), new Vector2(0.001f, 0.004f));
                Turned("vidro da ocular", glass, x, 0, 0.0455f, new Vector2(0.001f, 0.0005f), new Vector2(0.016f, 0));
            }
            var mount = new MeshKit();
            // Ponte, braço articulado e a sapata que prende no capacete.
            mount.Box(0.03f, 0.016f, 0.03f, 0, 0.004f, -0.012f).Box(0.012f, 0.034f, 0.014f, 0, 0.028f, -0.014f).Box(0.05f, 0.012f, 0.02f, 0, 0.048f, -0.006f).Box(0.012f, 0.012f, 0.03f, 0, 0.048f, 0.012f);
            Part("suporte", mount, dark);
            var knobs = new MeshKit(); knobs.Lathe(new Vector3(-0.03f, 0.048f, -0.006f), Quaternion.Euler(0, 0, -90), new[] { new Vector2(0.001f, 0), new Vector2(0.009f, 0.001f), new Vector2(0.009f, 0.06f), new Vector2(0.001f, 0.061f) }, 12, 0xffffff); Part("eixo", knobs, body);
            _device.gameObject.SetActive(false); _grip.gameObject.SetActive(false);
        }

        private void Part(string name, MeshKit kit, Material mat) { var mesh = kit.Bake(name); _meshes.Add(mesh); MeshKit.Show(name, _device, mesh, mat, false); }

        private static float Smooth(float t, float a, float b) => Rigid.Smooth(t, a, b);

        /// <param name="shown">Vivo, em primeira pessoa e com a partida correndo.</param>
        public void Tick(float dt, Player p, bool shown, bool reduce)
        {
            float k = shown ? p.Visor : 0; bool on = shown && p.VisorOn;
            if (on && k >= 1) { _seated = _seated < 0 ? 0 : _seated + dt; _off = -1; }
            else
            {
                // Saiu dos olhos com a imagem acesa: ela apaga antes.
                if (_seated >= 0 && shown) _off = 0; else if (_off >= 0) _off += dt;
                _seated = -1;
            }
            if (!shown || _off > 0.6f) _off = -1;
            Picture(dt, k, on, reduce);

            bool busy = shown && p.VisorBusy;
            _lower = Mathf.MoveTowards(_lower, busy ? 1 : 0, dt / (busy ? 0.09f : 0.15f));
            if (_gun != null) _gun.transform.localPosition = new Vector3(0, -0.2f * Smooth(_lower, 0, 1), 0);

            bool device = shown && k > 0 && !(on && _seated > 0.06f);
            bool hands = shown && _hands != null && (busy || (on && _seated >= 0 && _seated < 0.18f));
            if (_device.gameObject.activeSelf != device) _device.gameObject.SetActive(device);
            if (_grip.gameObject.activeSelf != hands) _grip.gameObject.SetActive(hands);
            if (!device && !hands) return;

            float wide = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            _eye.localScale = new Vector3(Shrink * wide, Shrink * wide, Shrink);
            // As mãos sobem até a testa no primeiro quarto; o resto é o giro do braço até os olhos.
            float u = Smooth(k, 0.2f, 1), arc = Mathf.Sin(u * Mathf.PI);
            var at = Vector3.Lerp(Brow, Eyes, u) + new Vector3(0, arc * 0.012f, -arc * 0.05f);
            var turn = Quaternion.Euler(Mathf.Lerp(62, 0, Smooth(u, 0, 0.9f)), 0, arc * 3);
            Rigid.Put(_device, at, turn);
            float reach = on && _seated >= 0 ? 1 - Smooth(_seated, 0.02f, 0.18f) : Smooth(k, 0, 0.22f);
            // Na volta as mãos sobem de baixo antes de empurrar o aparelho.
            if (!on && _off >= 0) reach *= Smooth(_off, 0, 0.07f);
            Rigid.Put(_grip, at + new Vector3(0, -(1 - reach) * 0.26f, (1 - reach) * 0.05f), Quaternion.Slerp(Quaternion.identity, turn, 0.6f));
            if (hands) { var frame = new HandFrame { Dt = dt }; _hands.Update(in frame); }
        }

        private void Picture(float dt, float k, bool on, bool reduce)
        {
            float amp = 0, boost = 1, black = 0, tube = 0;
            if (_seated >= 0)
            {
                float t = _seated; tube = 1;
                if (reduce) { amp = Smooth(t, 0, 0.25f); black = 1 - amp; }
                else
                {
                    amp = 1; black = 1 - Smooth(t, 0.04f, 0.1f);
                    boost = 1 + 1.6f * Mathf.Exp(-Mathf.Max(0, t - 0.08f) / 0.1f);
                    if (t > 0.12f && t < 0.3f) boost *= 1 + 0.22f * Mathf.Sin(t * 95) * (0.3f - t) / 0.18f;
                }
            }
            else if (on) black = Smooth(k, 0.86f, 1);
            else if (_off >= 0)
            {
                // Apaga, e os olhos levam um tempo para se acostumar de novo ao escuro.
                float fade = Smooth(_off, 0, 0.06f);
                amp = tube = 1 - Smooth(_off, 0.05f, 0.08f);
                black = _off < 0.08f ? fade : Mathf.Lerp(1, 0.4f, Smooth(_off, 0.08f, 0.2f)) * (1 - Smooth(_off, 0.2f, 0.6f));
            }
            NightSight.Set(amp, boost, black, tube, dt, reduce);
        }

        private void OnDestroy() { NightSight.Clear(); _hands?.Dispose(); foreach (var m in _meshes) if (m != null) Destroy(m); }
    }
}
