using UnityEngine;

namespace Deadlock.Render
{
    /// <summary>Água e neve na lente da primeira pessoa. A partida diz o tempo a cada quadro; o passe "Lens" desenha.</summary>
    public static class LensWater
    {
        private const float Fill = 2.5f, Dry = 6f;
        private static float rain, snow, time;

        internal static bool Active => RenderQuality.Lens && Mathf.Max(rain, snow) > 0.01f;
        /// <summary>x água, y neve, z relógio das gotas, w 1 sem escorrer.</summary>
        internal static Vector4 Params => new Vector4(rain, snow, time, RenderQuality.Reduce ? 1 : 0);

        /// <param name="falling">Chuva, 0 a 1.</param>
        /// <param name="flakes">Neve, 0 a 1.</param>
        /// <param name="exposed">Céu aberto em cima de quem vê.</param>
        /// <param name="up">Componente Y da direção do olhar: para cima entra mais, para baixo menos.</param>
        public static void Step(float dt, float falling, float flakes, bool exposed, float up)
        {
            if (!RenderQuality.Lens) { rain = snow = 0; return; }
            float face = exposed ? 1 + up * (up > 0 ? 0.6f : 0.65f) : 0;
            if (RenderQuality.Reduce || RenderQuality.Weather.Id == Core.QualityTier.Low) face *= 0.5f;
            rain = Toward(rain, Mathf.Clamp01(falling * face), dt);
            snow = Toward(snow, Mathf.Clamp01(flakes * face), dt);
            // Volta a zero de tempos em tempos para o relógio não perder precisão no shader.
            time = Mathf.Repeat(time + dt, 3600);
        }

        private static float Toward(float now, float want, float dt) => Mathf.MoveTowards(now, want, dt / (want > now ? Fill : Dry));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() { rain = snow = time = 0; }
    }
}
