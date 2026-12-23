using System;

namespace Deadlock.Core
{
    /// <summary>Metros, no sistema da versão web: Y para cima, mão direita, frente em -Z com yaw 0. Só a camada Game converte para o Unity.</summary>
    public struct Vec3 : IEquatable<Vec3>
    {
        public float X, Y, Z;
        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static readonly Vec3 Up = new Vec3(0, 1, 0);
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator -(Vec3 a) => new Vec3(-a.X, -a.Y, -a.Z);
        public static Vec3 operator *(Vec3 a, float k) => new Vec3(a.X * k, a.Y * k, a.Z * k);
        public static Vec3 operator *(float k, Vec3 a) => a * k;
        public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public float LengthSq => X * X + Y * Y + Z * Z;
        public float Length => MathF.Sqrt(LengthSq);
        public Vec3 Normalized { get { float l = Length; return l > 1e-8f ? this * (1f / l) : Zero; } }
        public static float Distance(Vec3 a, Vec3 b) => (a - b).Length;
        /// <summary>Distância no plano do chão.</summary>
        public static float Flat(Vec3 a, Vec3 b) { float dx = a.X - b.X, dz = a.Z - b.Z; return MathF.Sqrt(dx * dx + dz * dz); }
        public static Vec3 Lerp(Vec3 a, Vec3 b, float t) => a + (b - a) * t;
        public bool Equals(Vec3 o) => X == o.X && Y == o.Y && Z == o.Z;
        public override bool Equals(object o) => o is Vec3 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);
        public override string ToString() => FormattableString.Invariant($"({X:0.###}, {Y:0.###}, {Z:0.###})");
    }

    public static class Mathx
    {
        public const float Pi = 3.14159265358979f;
        public const float Deg = Pi / 180f;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Hypot(float x, float y) => MathF.Sqrt(x * x + y * y);
        public static float Hypot(float x, float y, float z) => MathF.Sqrt(x * x + y * y + z * z);
        /// <summary>Menor diferença entre ângulos, em (-π, π].</summary>
        public static float WrapAngle(float a) => MathF.Atan2(MathF.Sin(a), MathF.Cos(a));
    }

    /// <summary>mulberry32: a mesma sequência de src/core/rng.ts para a mesma semente.</summary>
    public sealed class Rng
    {
        private uint _s;
        public Rng(int seed) { _s = unchecked((uint)seed); }
        public double Next()
        {
            unchecked
            {
                _s += 0x6d2b79f5u;
                uint t = _s;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
        public float Range(float a, float b) => (float)(a + Next() * (b - a));
        /// <summary>Inteiro entre a e b, inclusive.</summary>
        public int Int(int a, int b) => (int)Math.Floor(a + Next() * (b + 1 - a));
        public T Pick<T>(System.Collections.Generic.IReadOnlyList<T> list) => list[Int(0, list.Count - 1)];
        /// <summary>Aproximação de normal(0,1).</summary>
        public float Gauss() => (float)((Next() + Next() + Next() + Next() - 2) * 1.732);
    }
}
