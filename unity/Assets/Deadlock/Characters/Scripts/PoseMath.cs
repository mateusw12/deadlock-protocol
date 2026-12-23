using System;
using UnityEngine;

namespace Deadlock.Characters
{
    /// <summary>Rotações só com contas em C#, para a pose rodar também fora do Editor (tools/unity/characters/sim).</summary>
    public static class PoseMath
    {
        public const float Deg = MathF.PI / 180f;
        public static readonly Quaternion One = new Quaternion(0, 0, 0, 1);
        public static readonly Vector3 Up = new Vector3(0, 1, 0), Fwd = new Vector3(0, 0, 1), Right = new Vector3(1, 0, 0);

        public static Quaternion Axis(Vector3 unit, float deg) { float h = deg * Deg * 0.5f, s = MathF.Sin(h); return new Quaternion(unit.x * s, unit.y * s, unit.z * s, MathF.Cos(h)); }
        public static Quaternion Yaw(float deg) => Axis(Up, deg);
        /// <summary>Positivo olha para baixo, como no Unity.</summary>
        public static Quaternion Pitch(float deg) => Axis(Right, deg);
        public static Quaternion Euler(float x, float y, float z) => Yaw(y) * Pitch(x) * Axis(Fwd, z);
        public static Quaternion Inv(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static Quaternion Norm(Quaternion q) { float l = MathF.Sqrt(Dot(q, q)); if (l < 1e-9f) return One; l = 1 / l; return new Quaternion(q.x * l, q.y * l, q.z * l, q.w * l); }
        public static Quaternion Mix(Quaternion a, Quaternion b, float t)
        {
            float u = 1 - t, s = Dot(a, b) < 0 ? -t : t;
            return Norm(new Quaternion(a.x * u + b.x * s, a.y * u + b.y * s, a.z * u + b.z * s, a.w * u + b.w * s));
        }
        /// <summary>Menor giro que leva a direção a até b.</summary>
        public static Quaternion Arc(Vector3 a, Vector3 b)
        {
            float l = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude); if (l < 1e-9f) return One;
            float w = l + Vector3.Dot(a, b);
            if (w < 1e-5f * l) { var s = MathF.Abs(a.x) < 0.8f * MathF.Sqrt(a.sqrMagnitude) ? Vector3.Cross(a, Right) : Vector3.Cross(a, Up); return Norm(new Quaternion(s.x, s.y, s.z, 0)); }
            var c = Vector3.Cross(a, b); return Norm(new Quaternion(c.x, c.y, c.z, w));
        }
        /// <summary>Parte de q que gira em torno de um eixo unitário.</summary>
        public static Quaternion Twist(Quaternion q, Vector3 axis) { float d = q.x * axis.x + q.y * axis.y + q.z * axis.z; return Norm(new Quaternion(axis.x * d, axis.y * d, axis.z * d, q.w)); }
        public static Vector3 Unit(Vector3 v) { float l = MathF.Sqrt(v.sqrMagnitude); return l < 1e-8f ? Up : v * (1 / l); }
        public static float Damp(float from, float to, float rate, float dt) => to + (from - to) * MathF.Exp(-rate * dt);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Smooth(float a, float b, float x) { x = Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        /// <summary>Ângulo em graus trazido para -180 a 180.</summary>
        public static float Wrap(float deg) { deg %= 360; return deg > 180 ? deg - 360 : deg < -180 ? deg + 360 : deg; }
    }
}
