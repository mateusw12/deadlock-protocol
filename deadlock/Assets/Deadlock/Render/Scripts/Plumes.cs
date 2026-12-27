using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Render
{
    /// <summary>Colunas de fumaça do horizonte (Deadlock/Plume): uma fita de poucos quads por coluna, virada para a câmera no shader, com uma de três animações de gás simulado. Sem partícula nem código por quadro.</summary>
    public static class Plumes
    {
        private const int Rows = 14;
        /// <summary>Tom de cada animação: óleo queimado, escombro em brasa e fogo quase apagado.</summary>
        private static readonly Color[] Tones = { new Color(0.42f, 0.4f, 0.4f), new Color(0.9f, 0.88f, 0.86f), new Color(1.5f, 1.5f, 1.52f) };
        private static readonly Material[] _mats = new Material[3];

        /// <summary>`at`: pé da coluna; `high` e `wide` em metros; `lean`: quanto o vento leva, em fração da altura. A malha criada entra em `owned`.</summary>
        public static void Add(Transform parent, Vector3 at, float high, float wide, float lean, Color tint, float seed, List<Mesh> owned)
        {
            int kind = (int)(Mathf.Repeat(seed * 5.77f, 1) * 2.999f); var mat = _mats[kind];
            if (mat == null)
            {
                var any = Resources.Load<Material>("Render/Plume"); var sheet = Resources.Load<Texture2D>("Render/dl_plume_" + "abc"[kind]); if (any == null || sheet == null) return;
                _mats[kind] = mat = new Material(any) { name = "Plume " + kind, hideFlags = HideFlags.DontSave }; mat.SetTexture("_Sheet", sheet); mat.SetColor("_Tone", Tones[kind]);
            }
            var p = new Vector3[(Rows + 1) * 2]; var c = new Color[p.Length]; var uv = new Vector2[p.Length]; var k = new Vector4[p.Length]; var tri = new int[Rows * 6];
            for (int i = 0; i < p.Length; i++) { c[i] = tint; uv[i] = new Vector2(i % 2 == 0 ? -1 : 1, i / 2 / (float)Rows); k[i] = new Vector4(high, wide, seed, lean); }
            for (int i = 0; i < Rows; i++) { int a = i * 2, t = i * 6; tri[t] = a; tri[t + 1] = a + 2; tri[t + 2] = a + 1; tri[t + 3] = a + 1; tri[t + 4] = a + 2; tri[t + 5] = a + 3; }
            var m = new Mesh { name = "fumaça", hideFlags = HideFlags.DontSave }; m.vertices = p; m.colors = c; m.uv = uv; m.SetUVs(1, k); m.triangles = tri;
            // A fita só ganha tamanho no shader.
            float reach = wide + lean * high; m.bounds = new Bounds(new Vector3(0, high / 2, 0), new Vector3(reach * 2, high * 1.1f, reach * 2)); owned.Add(m);
            var go = new GameObject("Fumaça"); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        }
    }
}
