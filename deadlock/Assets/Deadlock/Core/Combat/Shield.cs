using System;

namespace Deadlock.Core
{
    /// <summary>Quem carrega o escudo. Guard: 0 abaixado, 1 levantado.</summary>
    public readonly struct Bearer
    {
        public readonly Vec3 Pos; public readonly float Yaw, Pitch; public readonly bool Crouched; public readonly float Guard;
        public Bearer(Vec3 pos, float yaw, float pitch, bool crouched, float guard) { Pos = pos; Yaw = yaw; Pitch = pitch; Crouched = crouched; Guard = guard; }
    }
    /// <summary>N é a face de fora; U e V, o ponto na placa, de -1 a 1: direita de quem carrega e cima.</summary>
    public readonly struct ShieldHit
    {
        public readonly Vec3 P, N; public readonly float Dist, U, V;
        public ShieldHit(Vec3 p, Vec3 n, float dist, float u, float v) { P = p; N = n; Dist = dist; U = u; V = v; }
    }
    /// <summary>Posição da placa em relação ao corpo: direita, altura do centro acima dos pés, frente e giro para a esquerda.</summary>
    public readonly struct ShieldPose
    {
        public readonly float Side, High, Ahead, Turn;
        public ShieldPose(float side, float high, float ahead, float turn) { Side = side; High = high; Ahead = ahead; Turn = turn; }
    }

    public static class ShieldRules
    {
        /// <summary>Velocidade com o escudo levantado, sobre a de abaixado.</summary>
        public const float GuardSpeed = 0.66f;
        /// <summary>Segundos para levantar ou abaixar.</summary>
        public const float GuardTime = 0.22f;
        /// <summary>A partir daqui o escudo cobre a frente e a arma não atira.</summary>
        public const float GuardUp = 0.6f;
        /// <summary>Parte do dano de explosão que ainda passa pelo escudo.</summary>
        public const float GuardBlast = 0.3f;
        /// <summary>Dano extra do tiro na cabeça sem capacete.</summary>
        public const float HeadBonus = 1.5f;
        /// <summary>Parte da inclinação da mira que a placa acompanha; o resto é do pulso.</summary>
        public const float ShieldTilt = 0.35f;
        private const float HalfW = 0.34f, HalfH = 0.625f;

        private static readonly ShieldPose Up = new ShieldPose(0, 1.18f, 0.46f, 0), UpCrouched = new ShieldPose(0, 0.66f, 0.46f, 0);
        /// <summary>Abaixado, fica pendurado ao lado do braço esquerdo e só cobre esse flanco.</summary>
        private static readonly ShieldPose Down = new ShieldPose(-0.42f, 0.78f, 0.1f, 1.25f);

        /// <summary>Onde fica a placa com o escudo guard levantado.</summary>
        public static ShieldPose ShieldPlace(float guard, bool crouched)
        {
            var up = crouched ? UpCrouched : Up;
            return new ShieldPose(Mathx.Lerp(Down.Side, up.Side, guard), Mathx.Lerp(Down.High, up.High, guard), Mathx.Lerp(Down.Ahead, up.Ahead, guard), Mathx.Lerp(Down.Turn, up.Turn, guard));
        }

        /// <summary>Onde o segmento encontra a face de fora da placa; nulo quando passa por fora ou vem de trás.</summary>
        public static ShieldHit? ShieldHit(Bearer b, Vec3 from, Vec3 dir, float max)
        {
            var at = ShieldPlace(b.Guard, b.Crouched);
            float cy = MathF.Cos(b.Yaw), sy = MathF.Sin(b.Yaw);
            var c = new Vec3(b.Pos.X + cy * at.Side - sy * at.Ahead, b.Pos.Y + at.High, b.Pos.Z - sy * at.Side - cy * at.Ahead);
            float yaw = b.Yaw + at.Turn, pitch = b.Pitch * ShieldTilt * b.Guard, cp = MathF.Cos(pitch), sp = MathF.Sin(pitch), c2 = MathF.Cos(yaw), s2 = MathF.Sin(yaw);
            var n = new Vec3(-s2 * cp, sp, -c2 * cp);
            float facing = Vec3.Dot(dir, n);
            if (facing > -0.05f) return null;
            float dist = Vec3.Dot(c - from, n) / facing;
            if (dist < 0 || dist > max) return null;
            Vec3 p = from + dir * dist, d = p - c;
            float u = (d.X * c2 - d.Z * s2) / HalfW, v = (d.X * s2 * sp + d.Y * cp + d.Z * c2 * sp) / HalfH;
            return Math.Abs(u) > 1 || Math.Abs(v) > 1 ? (ShieldHit?)null : new ShieldHit(p, n, dist, u, v);
        }

        /// <summary>Direção do ricochete, com um desvio por eixo entre -1 e 1.</summary>
        public static Vec3 Ricochet(Vec3 dir, Vec3 n, float jx, float jy, float jz)
        {
            const float s = 0.25f;
            var r = dir - n * (2 * Vec3.Dot(dir, n)) + new Vec3(jx, jy, jz) * s;
            float l = r.Length;
            return l > 0 ? r * (1 / l) : r;
        }
    }
}
