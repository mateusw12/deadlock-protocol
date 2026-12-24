using System;

namespace Deadlock.Core
{
    /// <summary>Explosão como onda de choque. Radius é o do dano; Power 1 é a granada.</summary>
    public readonly struct Blast { public readonly float Radius, Power; public Blast(float radius, float power) { Radius = radius; Power = power; } }

    public static class ShockRules
    {
        /// <summary>A bomba do ponto: mata em campo aberto até uns 11 m, e parede protege.</summary>
        public static readonly Blast BombBlast = new Blast(20, 2.2f);
        public static readonly Blast FragBlast = new Blast(Grenades.Get(GrenadeId.Frag).Radius, 1);

        /// <summary>O sopro vai mais longe que o estilhaço.</summary>
        private const float Reach = 2;
        /// <summary>Fração do raio em que a força ainda é toda.</summary>
        private const float Core = 0.2f;
        /// <summary>O que passa por trás de uma parede.</summary>
        private const float Wall = 0.2f;
        private const float DazeMin = 0.06f;
        /// <summary>Menos que isto não tira o equilíbrio de um inimigo.</summary>
        public const float StaggerMin = 0.25f;

        /// <summary>Força do choque, 0–1. shown é a parte do corpo exposta: 0 atrás de parede, 1 em campo aberto.</summary>
        public static float ShockStrength(float dist, float shown = 1) => ShockStrength(dist, shown, FragBlast);
        public static float ShockStrength(float dist, float shown, Blast b)
        {
            float far = b.Radius * Reach, core = b.Radius * Core;
            if (dist >= far) return 0;
            float k = Math.Min(1, (far - dist) / (far - core));
            return Math.Min(1, b.Power * k * k * (Wall + (1 - Wall) * shown));
        }

        /// <summary>Rumo do sopro: para fora do centro e sempre um pouco para cima.</summary>
        public static Vec3 BlastDir(Vec3 at, Vec3 p)
        {
            var d = p - at;
            float l = d.Length;
            if (l == 0) l = 1;
            float y = Math.Max(0, d.Y / l) * 0.35f + 0.4f, n = Mathx.Hypot(d.X / l, y, d.Z / l);
            return new Vec3(d.X / l / n, y / n, d.Z / l / n);
        }
        /// <summary>Velocidade com que um corpo é arremessado, em m/s.</summary>
        public static float ThrowSpeed(float dist) => ThrowSpeed(dist, FragBlast);
        public static float ThrowSpeed(float dist, Blast b) => 8 * MathF.Sqrt(b.Power * ShockStrength(dist, 1, new Blast(b.Radius, 1)));
        /// <summary>Empurrão em quem continua de pé, em m/s.</summary>
        public static float ShoveSpeed(float strength) => 6.5f * strength;
        /// <summary>Segundos que um inimigo cambaleia sem atirar.</summary>
        public static float StaggerSeconds(float strength) => strength < StaggerMin ? 0 : 0.5f + 1.2f * strength;

        /// <summary>Segundos até o jogador se recompor.</summary>
        public static float DazeSeconds(float strength) => strength < DazeMin ? 0 : 0.5f + 3.5f * strength;
        /// <summary>Atordoamento, 0–1, t segundos após o choque. Só desce.</summary>
        public static float DazeLevel(float t, float strength)
        {
            float total = DazeSeconds(strength);
            if (t < 0 || t >= total) return 0;
            float hold = total * 0.12f, k = Math.Max(0, (t - hold) / (total - hold));
            return strength * MathF.Pow(1 - k, 1.4f);
        }
    }
}
