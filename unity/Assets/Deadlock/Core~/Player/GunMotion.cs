using System;

namespace Deadlock.Core
{
    // Contas do movimento da arma, por quadro desenhado: dão o mesmo em qualquer taxa.

    public static class GunMotionRules
    {
        /// <summary>Aproxima de to com a mesma curva em qualquer taxa de quadros (MathUtils.damp do three.js).</summary>
        public static float Damp(float from, float to, float lambda, float dt) => from + (to - from) * (1 - MathF.Exp(-lambda * dt));
    }

    /// <summary>A arma fica para trás no giro. Recebe os ângulos do jogador, sem recuo nem tremor da câmera.</summary>
    public sealed class TurnSway
    {
        /// <summary>Limite do giro que a arma sente, em rad/s.</summary>
        private const float MaxTurn = 6;
        /// <summary>Giro medido numa janela de 1/60 s: em monitor rápido há quadro sem evento do mouse e quadro com dois.</summary>
        private const float Window = 60;

        public float X, Y;
        private float _yaw, _pitch, _rateX, _rateY;
        private bool _jump = true;

        /// <summary>O próximo ângulo é adotado sem contar como giro (renascer, trocar de arma).</summary>
        public void Rebase() { _jump = true; }

        public void Update(float dt, float yaw, float pitch)
        {
            if (dt > 0 && !_jump)
            {
                float k = Math.Min(1, dt * Window);
                _rateX += (Mathx.WrapAngle(yaw - _yaw) / dt - _rateX) * k;
                _rateY += ((pitch - _pitch) / dt - _rateY) * k;
                X = GunMotionRules.Damp(X, Mathx.Clamp(_rateX, -MaxTurn, MaxTurn), 10, dt);
                Y = GunMotionRules.Damp(Y, Mathx.Clamp(_rateY, -MaxTurn, MaxTurn), 10, dt);
            }
            _jump = false;
            _yaw = yaw; _pitch = pitch;
        }
    }

    /// <summary>Mola do recuo ajustada em passos de 1/60 s: (x, v) do passo seguinte é a matriz abaixo vezes o atual.</summary>
    public sealed class RecoilSpring
    {
        private const double H = 1.0 / 60, Stiff = 190, Drag = 19;
        private const double XX = 1 - Stiff * H * H, XV = H * (1 - Drag * H), VX = -Stiff * H, VV = 1 - Drag * H;
        private static readonly double Shrink = Math.Sqrt(XX * VV - XV * VX), Cos = (XX + VV) / 2 / Shrink, Sin = Math.Sqrt(1 - Cos * Cos), Angle = Math.Acos(Cos);

        // double: a potência fracionária perde a igualdade entre taxas em float.
        public double X, V;

        /// <summary>Potência fracionária da matriz: a 60 Hz é o passo de sempre, e as outras taxas caem na mesma curva sem divergir.</summary>
        public void Update(double dt)
        {
            double n = dt / H, r = Math.Pow(Shrink, n), b = r * Math.Sin(n * Angle) / Sin, a = r * Math.Cos(n * Angle) - b * Cos, c = b / Shrink, x = X, v = V;
            X = (a + c * XX) * x + c * XV * v;
            V = c * VX * x + (a + c * VV) * v;
        }
    }
}
