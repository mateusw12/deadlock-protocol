using UnityEngine;

namespace Deadlock.Render
{
    /// <summary>Visor noturno na tela: amplifica a cena antes do pós-processamento e desenha tubos, granulado e apagões por cima. Quem veste diz os valores a cada quadro.</summary>
    public static class NightSight
    {
        private static float amp, black, tubes, gain, clock;
        private static bool soft;

        internal static bool Amplifying => amp > 0.001f;
        internal static bool Covering => Mathf.Max(black, Mathf.Max(tubes, amp)) > 0.001f;
        /// <summary>x quanto da imagem é do aparelho, y ganho, z 1 sem halo forte.</summary>
        internal static Vector4 Gain => new Vector4(amp, gain, soft ? 1 : 0, 0);
        /// <summary>x apagado, y bordas dos tubos, z granulado, w relógio do granulado.</summary>
        internal static Vector4 Over => new Vector4(black, tubes, amp * (soft ? 0.05f : 0.16f), Mathf.Floor(clock * 30) % 997);

        /// <param name="picture">Imagem do aparelho, 0 a 1.</param>
        /// <param name="boost">Ganho em relação ao estável; acima de 1 é o pico ao ligar.</param>
        /// <param name="dark">Tela apagada, 0 a 1.</param>
        /// <param name="tube">Borda circular dos tubos, 0 a 1.</param>
        public static void Set(float picture, float boost, float dark, float tube, float dt, bool reduceEffects)
        {
            amp = Mathf.Clamp01(picture); black = Mathf.Clamp01(dark); tubes = Mathf.Clamp01(tube); soft = reduceEffects;
            gain = 9 * (reduceEffects ? 1 : boost); clock += dt;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() { amp = black = tubes = clock = 0; }
    }
}
