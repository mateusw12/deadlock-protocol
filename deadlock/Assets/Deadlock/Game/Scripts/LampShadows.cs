using System.Collections.Generic;
using Deadlock.Render;
using UnityEngine;

namespace Deadlock.Game
{
    /// <summary>Sombra das lâmpadas mais perto da câmera, quantas o nível gráfico permite. A troca é gradual, para a sombra não pular.</summary>
    public sealed class LampShadows : MonoBehaviour
    {
        private const float Reach = 22, Fade = 2.5f;
        private Light[] _lamps; private float[] _far; private bool[] _want; private readonly List<int> _order = new List<int>(); private float _wait;

        public static void Create(GameObject on, Light[] lamps)
        {
            var s = on.AddComponent<LampShadows>(); s._lamps = lamps; s._far = new float[lamps.Length]; s._want = new bool[lamps.Length];
            // Perto demais da lâmpada só há a própria luminária.
            foreach (var l in lamps) { l.shadowNearPlane = 0.35f; l.shadowBias = 0.03f; l.shadowNormalBias = 0.35f; l.shadowStrength = 0; }
        }

        private void LateUpdate()
        {
            _wait -= Time.unscaledDeltaTime; if (_wait <= 0) { _wait = 0.2f; Choose(); }
            float step = Time.unscaledDeltaTime * Fade;
            for (int i = 0; i < _lamps.Length; i++)
            {
                var l = _lamps[i]; bool on = l.shadows != LightShadows.None; if (!_want[i] && !on) continue;
                float k = Mathf.MoveTowards(l.shadowStrength, _want[i] ? 1 : 0, step); l.shadowStrength = k; if (k > 0 != on) l.shadows = k > 0 ? LightShadows.Soft : LightShadows.None;
            }
        }

        private void Choose()
        {
            var cam = Camera.main; if (cam == null) return; var eye = cam.transform; int most = QualitySettings.shadowDistance > 0 ? RenderQuality.Tier.LampShadows : 0; _order.Clear();
            for (int i = 0; i < _lamps.Length; i++)
            {
                var l = _lamps[i]; _want[i] = false; if (!l.isActiveAndEnabled || l.intensity <= 0.01f) continue; var d = l.transform.position - eye.position; float far = d.magnitude; if (far > Reach + l.range) continue;
                // Atrás da câmera vale menos; quem já tem sombra fica com ela no empate.
                _far[i] = far * (far > l.range && Vector3.Dot(d, eye.forward) < 0 ? 2.5f : 1) * (l.shadows != LightShadows.None ? 0.85f : 1); _order.Add(i);
            }
            _order.Sort((a, b) => _far[a].CompareTo(_far[b])); for (int i = 0; i < _order.Count && i < most; i++) _want[_order[i]] = true;
        }
    }
}
