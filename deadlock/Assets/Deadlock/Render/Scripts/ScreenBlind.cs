using UnityEngine;

namespace Deadlock.Render
{
    /// <summary>Clarão na tela: branco que some e deixa queimada a última imagem vista. A curva vem da simulação (Blindness).</summary>
    public static class ScreenBlind
    {
        private static float amount; private static bool capture, soft;

        internal static bool Active => amount > 0.002f;

        /// <summary>Guarda a imagem do quadro. Chame quando o clarão estoura.</summary>
        public static void Flash() => capture = true;
        /// <summary>Cobertura da tela, 0 a 1, a cada quadro. Com `reduceEffects`, véu cinza no lugar do branco.</summary>
        public static void Set(float blindness, bool reduceEffects) { amount = Mathf.Clamp01(blindness); soft = reduceEffects; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() { amount = 0; capture = false; }

        internal static bool TakeCapture() { bool c = capture; capture = false; return c; }

        /// <summary>x branco, y imagem queimada, z quanto da cena sobra.</summary>
        internal static Vector4 Params => soft
            ? new Vector4(amount * 0.12f, 0, 1 - amount * 0.82f, 0)
            : new Vector4(amount * amount, amount * (1 - amount) * 0.9f, 1 - Mathf.Sqrt(amount), 0);
    }
}
