using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Render
{
    /// <summary>Fachos de luz da fase (LevelDef.Shafts): janelas e claraboias. Enfraquecem junto com o sol quando o tempo fecha.</summary>
    public sealed class LightShafts : MonoBehaviour
    {
        private static readonly int TintId = Shader.PropertyToID("_Tint"), OpacityId = Shader.PropertyToID("_Opacity");
        private readonly List<(Material M, float Opacity)> _all = new List<(Material, float)>(); private readonly List<Mesh> _meshes = new List<Mesh>(); private Light _sun; private float _full, _shown = 1;

        /// <summary>`sun` nulo: a fase não tem sol e o facho não muda. `full`: intensidade do sol com céu limpo.</summary>
        public static LightShafts Create(Transform parent, IReadOnlyList<LightShaft> list, System.Func<Vec3, Vector3> map, System.Func<int, Color> rgb, Light sun, float full)
        {
            var basic = list.Count > 0 ? Resources.Load<Material>("Render/LightShaft") : null; if (basic == null) return null;
            var go = new GameObject("Fachos"); go.transform.SetParent(parent, false); var all = go.AddComponent<LightShafts>(); all._sun = sun; all._full = full;
            foreach (var s in list)
            {
                var one = new GameObject("Facho"); one.transform.SetParent(go.transform, false); one.transform.SetPositionAndRotation(map(s.P), Quaternion.FromToRotation(Vector3.up, map(s.Dir).normalized)); one.transform.localScale = new Vector3(s.W1, s.Length, s.W1);
                var mesh = Mesh(s.W0 / s.W1); all._meshes.Add(mesh); one.AddComponent<MeshFilter>().sharedMesh = mesh;
                var m = new Material(basic) { hideFlags = HideFlags.DontSave }; m.SetColor(TintId, rgb(s.Color).linear); m.SetFloat(OpacityId, s.Opacity); all._all.Add((m, s.Opacity));
                var r = one.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
            return all;
        }

        /// <summary>Tronco de pirâmide do shader: meia largura 0,5 em y = 1 e `k` vezes isso em y = 0; UV1.x leva `k`.</summary>
        private static Mesh Mesh(float k)
        {
            var v = new Vector3[8]; var uv = new Vector2[8];
            for (int i = 0; i < 8; i++) { bool far = i >= 4; float h = far ? 0.5f : 0.5f * k; v[i] = new Vector3((i & 1) != 0 ? h : -h, far ? 1 : 0, (i & 2) != 0 ? h : -h); uv[i] = new Vector2(k, 0); }
            var m = new Mesh { name = "facho", hideFlags = HideFlags.DontSave }; m.vertices = v; m.uv = uv;
            m.triangles = new[] { 0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 }; m.RecalculateBounds(); return m;
        }

        private void Update()
        {
            if (_sun == null || _full <= 0) return;
            float k = Mathf.Clamp01(_sun.intensity / _full); if (Mathf.Abs(k - _shown) < 0.01f) return;
            _shown = k; foreach (var (m, opacity) in _all) m.SetFloat(OpacityId, opacity * k);
        }

        private void OnDestroy() { foreach (var (m, _) in _all) Destroy(m); foreach (var m in _meshes) Destroy(m); }
    }
}
