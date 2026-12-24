using System;

namespace Deadlock.Core
{
    /// <summary>
    /// Escudo na mão esquerda em primeira pessoa: levantar, abaixar e tranco do tiro. Só a pose, no espaço da câmera
    /// (direita, cima, trás; rotação YXZ em radianos). Trincas e faíscas são de quem desenha, com CrackAt e SparkAt.
    /// </summary>
    public sealed class ShieldHold
    {
        private static readonly float[] Up = { -0.02f, -0.47f, -0.36f, 0, 0, 0 };
        private static readonly float[] Down = { -0.4f, -0.62f, -0.32f, -0.12f, 0.62f, 0.1f };
        private static readonly float[] Away = { -0.55f, -1.15f, -0.2f, -0.5f, 0.9f, 0.2f };
        /// <summary>Metade da placa e altura do centro dela acima do cabo, em metros.</summary>
        private const float HalfW = 0.3f, HalfH = 0.625f, MidY = 0.04f;
        /// <summary>Metade do visor, em volta do ponto "window" do modelo.</summary>
        private const float WindowW = 0.2f, WindowH = 0.105f;

        /// <summary>Centro do visor no espaço do escudo; troque pelo do modelo, se ele tiver.</summary>
        public Vec3 Window = new Vec3(0, 0.455f, -0.062f);
        public Vec3 Pos, Euler;
        private readonly float[] _at = (float[])Away.Clone();
        private float _push, _pushV, _twist, _tilt;

        /// <summary>Tiro no ponto (u, v) da placa, de -1 a 1, com o escudo levantado.</summary>
        public void Hit(float u, float v) { _pushV += 1.5f; _twist += u * 0.07f; _tilt += v * 0.05f; }

        /// <summary>Onde a trinca aparece no espaço do escudo; falso quando o tiro não bateu no visor.</summary>
        public bool CrackAt(float u, float v, out Vec3 p)
        {
            float x = u * HalfW, y = MidY + v * HalfH;
            // A placa é curva: as bordas chegam mais perto de quem carrega.
            p = new Vec3(x, y, Window.Z + 0.53f * x * x + 0.004f);
            return Math.Abs(x - Window.X) < WindowW && Math.Abs(y - Window.Y) < WindowH;
        }
        /// <summary>As faíscas nascem na face de fora; de dentro aparecem pelo visor e pelas bordas.</summary>
        public static Vec3 SparkAt(float u, float v) => new Vec3(u * HalfW, MidY + v * HalfH, -0.085f);

        /// <summary>guard 0 a 1 vem da simulação; away esconde o escudo ao trocar ou arremessar.</summary>
        public void Update(float dt, float guard, bool away, float swayX, float swayY, float bob, float sprint)
        {
            float h = Math.Min(dt, 1f / 30), k = guard * guard * (3 - 2 * guard);
            _pushV += (-260 * _push - 22 * _pushV) * h;
            _push += _pushV * h;
            _twist = GunMotionRules.Damp(_twist, 0, 11, dt);
            _tilt = GunMotionRules.Damp(_tilt, 0, 11, dt);
            // Levantado, segue a simulação sem atraso: o que se vê é o que protege.
            float speed = guard > 0 && !away ? 40 : 14;
            for (int i = 0; i < 6; i++) _at[i] = GunMotionRules.Damp(_at[i], away ? Away[i] : Mathx.Lerp(Down[i], Up[i], k), speed, dt);
            float loose = 1 - k * 0.6f;
            Pos = new Vec3(_at[0] + swayX * 0.004f * loose - sprint * 0.05f, _at[1] + bob * loose - swayY * 0.003f * loose - sprint * 0.06f, _at[2] + _push * 0.07f);
            Euler = new Vec3(_at[3] + _tilt, _at[4] + swayX * 0.012f * loose + _twist, _at[5] + bob * 0.6f);
        }
    }
}
