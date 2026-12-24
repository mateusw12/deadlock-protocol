using UnityEngine;

namespace Deadlock.Render
{
    /// <summary>Malhas pequenas dos efeitos, feitas uma vez por código.</summary>
    internal static class FxMeshes
    {
        public static Mesh Quad() => Make("Fx Quad", new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) }, new[] { 0, 1, 2, 0, 2, 3 },
            new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, false);

        public static Mesh Cube()
        {
            var v = new Vector3[8]; for (int i = 0; i < 8; i++) v[i] = new Vector3((i & 1) - .5f, (i >> 1 & 1) - .5f, (i >> 2) - .5f);
            return Make("Fx Box", v, new[] { 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3 }, null, false);
        }

        /// <summary>Caco de pedra: octaedro torto, facetado.</summary>
        public static Mesh Chip()
        {
            var c = new[] { new Vector3(.52f, .06f, -.1f), new Vector3(-.46f, -.05f, .12f), new Vector3(.05f, .38f, .08f), new Vector3(-.04f, -.34f, -.1f), new Vector3(.1f, -.06f, .5f), new Vector3(-.12f, .1f, -.44f) };
            int[] f = { 0, 2, 4, 4, 2, 1, 1, 2, 5, 5, 2, 0, 4, 3, 0, 1, 3, 4, 5, 3, 1, 0, 3, 5 };
            return Faceted("Fx Chip", c, f);
        }

        /// <summary>Estilhaço de vidro: lâmina fina e pontuda.</summary>
        public static Mesh Shard()
        {
            const float t = .035f;
            var c = new[] { new Vector3(-.5f, -.32f, t), new Vector3(.42f, -.18f, t), new Vector3(.08f, .5f, t), new Vector3(-.5f, -.32f, -t), new Vector3(.42f, -.18f, -t), new Vector3(.08f, .5f, -t) };
            return Faceted("Fx Shard", c, new[] { 0, 1, 2, 3, 5, 4, 0, 3, 4, 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 3, 2, 3, 0 });
        }

        /// <summary>Cápsula vazia ao longo de Z, 1 de comprimento e 0,2 de raio na base, com gargalo.</summary>
        public static Mesh Shell()
        {
            const int n = 8; float[] z = { -.5f, -.46f, -.42f, .22f, .32f, .5f }, r = { .2f, .2f, .185f, .175f, .125f, .125f };
            var v = new Vector3[z.Length * n + 1]; var t = new int[(z.Length - 1) * n * 6 + n * 3]; int k = 0;
            for (int i = 0; i < z.Length; i++) for (int j = 0; j < n; j++) { float a = j * Mathf.PI * 2 / n; v[i * n + j] = new Vector3(Mathf.Cos(a) * r[i], Mathf.Sin(a) * r[i], z[i]); }
            v[v.Length - 1] = new Vector3(0, 0, -.5f);
            for (int i = 0; i + 1 < z.Length; i++)
                for (int j = 0; j < n; j++) { int a = i * n + j, b = i * n + (j + 1) % n; t[k++] = a; t[k++] = b; t[k++] = a + n; t[k++] = b; t[k++] = b + n; t[k++] = a + n; }
            for (int j = 0; j < n; j++) { t[k++] = v.Length - 1; t[k++] = (j + 1) % n; t[k++] = j; }
            return Make("Fx Shell", v, t, null, true);
        }

        private static Mesh Faceted(string name, Vector3[] c, int[] f)
        {
            var v = new Vector3[f.Length]; var t = new int[f.Length];
            for (int i = 0; i < f.Length; i++) { v[i] = c[f[i]]; t[i] = i; }
            return Make(name, v, t, null, true);
        }

        private static Mesh Make(string name, Vector3[] v, int[] t, Vector2[] uv, bool normals)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; m.SetVertices(v); if (uv != null) m.SetUVs(0, uv); m.SetTriangles(t, 0);
            if (normals) m.RecalculateNormals(); m.UploadMeshData(true); return m;
        }
    }
}
