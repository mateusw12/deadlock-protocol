using System;

namespace Deadlock.Core
{
    /// <summary>O que o ferimento diz sobre o sangue. Dealt é a vida perdida, já sem a parte que a proteção segurou.</summary>
    public struct Wound { public float Dealt; public bool Head, Killed, Armored; }
    /// <summary>Quantidades máximas de cada peça do efeito.</summary>
    public struct BloodCaps { public int Drops, Mist, Splats, Pools; }

    public static class BloodRules
    {
        /// <summary>Força do sangramento, de 0 (nada) a 2.</summary>
        public static float Bleed(Wound w)
        {
            if (!(w.Dealt > 0)) return 0;
            return Math.Min(2, Math.Min(1, 0.25f + w.Dealt / 70) * (w.Head ? 1.5f : 1) * (w.Killed ? 1.4f : 1) * (w.Armored ? 0.35f : 1));
        }
        /// <summary>Manchas atrás do alvo; tiro que a proteção segurou não chega a manchar.</summary>
        public static int SplatsOf(float power) => power < 0.3f ? 0 : power < 1 ? 1 : power < 1.6f ? 2 : 3;

        /// <summary>particles e decals são os tetos do nível gráfico.</summary>
        public static BloodCaps BloodLimits(int particles, int decals, bool reduce)
        {
            float k = reduce ? 0.4f : 1;
            int R(float v) => (int)MathF.Floor(v + 0.5f);
            return new BloodCaps { Drops = R(particles * 0.6f * k), Mist = R(particles * 0.15f * k), Splats = R(decals * 0.6f * k), Pools = Math.Max(3, R(decals * 0.12f * k)) };
        }
    }
}
