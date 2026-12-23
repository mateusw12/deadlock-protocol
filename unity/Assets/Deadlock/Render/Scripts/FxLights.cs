using UnityEngine;

namespace Deadlock.Render
{
    /// <summary>Luzes curtas de tiro, explosão e fogo, lidas pelos shaders de efeito e pela fumaça. Não são Light: não iluminam o cenário.</summary>
    public static class FxLights
    {
        /// <summary>Igual a DL_MAX_FXLIGHTS em FxLight.hlsl.</summary>
        public const int Max = 8;
        private static readonly int PosId = Shader.PropertyToID("_DL_FxLightPos"), ColId = Shader.PropertyToID("_DL_FxLightCol"), CountId = Shader.PropertyToID("_DL_FxLightCount");
        private static readonly Vector4[] pos = new Vector4[Max], col = new Vector4[Max], outPos = new Vector4[Max], outCol = new Vector4[Max];
        private static readonly float[] born = new float[Max], life = new float[Max];

        public static int Count { get; private set; }

        /// <summary>Acende por `seconds`, apagando em curva. Sem vaga, troca a que está mais perto do fim.</summary>
        public static void Flash(Vector3 p, float range, Color linear, float seconds)
        {
            int slot = 0; float least = float.MaxValue, now = Time.time;
            for (int i = 0; i < Max; i++)
            {
                float left = born[i] + life[i] - now;
                if (left < least) { least = left; slot = i; }
            }
            pos[slot] = new Vector4(p.x, p.y, p.z, range); col[slot] = new Vector4(linear.r, linear.g, linear.b, 1);
            born[slot] = now; life[slot] = Mathf.Max(seconds, 1e-3f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() { System.Array.Clear(life, 0, Max); System.Array.Clear(born, 0, Max); Upload(); }

        internal static void Upload()
        {
            int n = 0; float now = Time.time;
            for (int i = 0; i < Max; i++)
            {
                float k = life[i] > 0 ? (now - born[i]) / life[i] : 1;
                if (k < 0 || k >= 1) continue;
                outPos[n] = pos[i]; outCol[n++] = col[i] * ((1 - k) * (1 - k));
            }
            Count = n;
            Shader.SetGlobalInteger(CountId, n);
            Shader.SetGlobalVectorArray(PosId, outPos); Shader.SetGlobalVectorArray(ColId, outCol);
        }
    }
}
