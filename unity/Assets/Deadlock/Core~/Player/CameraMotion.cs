using System;

namespace Deadlock.Core
{
    /// <summary>O que o balanço lê do jogador. Hand, How e HandT são de GrenadeHand. default está parado no ar: use Still.</summary>
    public struct Walker
    {
        public Vec3 Vel; public float Yaw; public bool Grounded, Sprinting; public float Aim;
        public HandPhase Hand; public ThrowKind How; public float HandT;
        /// <summary>Fim de partida: a simulação para com a última velocidade ainda guardada no jogador.</summary>
        public static readonly Walker Still = new Walker { Grounded = true };
    }

    /// <summary>Vida da câmera: passo, queda e inclinação. Só posição e rolagem, para a mira não sair do lugar.</summary>
    public sealed class CameraMotion
    {
        /// <summary>Metros por passo, iguais aos do som de passo: o ponto baixo cai na pisada.</summary>
        private const float Stride = 1.9f, StrideRun = 2.5f;
        /// <summary>Balanço na corrida (6,5 m/s), em metros para cada lado do centro; andando é proporcional.</summary>
        private const float FullSpeed = 6.5f, BobUp = 0.011f, BobSide = 0.008f;
        /// <summary>Rolagem ao andar de lado a 4,4 m/s, em radianos (0,6°), e até onde ela passa disso se empurrado.</summary>
        private const float Lean = 0.0105f, LeanSpeed = 4.4f, LeanOver = 1.3f;
        /// <summary>Afundamento por m/s de queda acima de DipFrom: o pulo comum chega a uns 5,5 m/s e tem de ser discreto.</summary>
        private const float Dip = 0.007f, DipFrom = 3, DipMax = 0.065f;
        /// <summary>Mola do pescoço, por segundo: fundo em 77 ms, de volta em uns 0,4 s.</summary>
        private const float Spring = 13;
        /// <summary>Suavização por segundo. A velocidade do jogador só muda a cada 1/60 s; direto dela, tremeria em monitor rápido.</summary>
        private const float Ease = 9, LeanEase = 7;
        /// <summary>Acerto com o som de passo: devagar o bastante para a fase nunca andar para trás.</summary>
        private const float Sync = 4;
        /// <summary>Quanto some mirando.</summary>
        private const float AimBob = 0.92f, AimLean = 0.7f, AimDip = 0.5f;
        /// <summary>Corpo no arremesso: recua e pende para o braço ao armar, avança e pende para o outro lado ao soltar. Metros e radianos.</summary>
        private const float HeavePush = 0.045f, HeaveDrop = 0.022f, HeaveRoll = 0.026f;
        /// <summary>Quanto do arremesso o corpo passa à frente, em segundos, e a parte que vale no curto.</summary>
        private const float HeaveTime = 0.2f, HeaveShort = 0.5f;
        /// <summary>O que sobra com efeitos reduzidos: quem sente enjoo depende disso.</summary>
        private const float Soft = 0.15f;
        private const float Sub = 1f / 120;

        /// <summary>Desvio do olho, em metros no mundo.</summary>
        public float X, Y, Z;
        /// <summary>Em radianos; negativo inclina para a direita.</summary>
        public float Roll;
        /// <summary>Um passo a cada meia-volta.</summary>
        private float _phase, _fix, _pace, _bob, _lean, _dip, _dipV;
        /// <summary>-1 com o peso atrás, 1 com o corpo lançado à frente; _heaveTo suaviza a chegada.</summary>
        private float _heave, _heaveTo;

        public void Clear() { X = Y = Z = Roll = _phase = _fix = _pace = _bob = _lean = _dip = _dipV = _heave = _heaveTo = 0; }

        /// <summary>Queda de speed m/s terminou no chão.</summary>
        public void Land(float speed, float aim)
        {
            float depth = Math.Min(DipMax, Math.Max(0, speed - DipFrom) * Dip) * (1 - aim * AimDip);
            // Velocidade que leva a mola exatamente até depth; a maior vale, para quedas seguidas não somarem.
            _dipV = Math.Min(_dipV, -depth * Spring * MathF.E);
        }

        /// <summary>O pé tocou o chão agora: puxa a fase para a pisada mais próxima.</summary>
        public void Step()
        {
            float over = _phase % Mathx.Pi;
            _fix = over < Mathx.Pi / 2 ? -over : Mathx.Pi - over;
        }

        public void Update(float dt, in Walker p, bool reduce)
        {
            if (dt <= 0) return;
            float s = MathF.Sin(p.Yaw), c = MathF.Cos(p.Yaw), speed = p.Grounded ? Mathx.Hypot(p.Vel.X, p.Vel.Z) : 0;
            float bob = Math.Min(1, speed / FullSpeed) * (1 - p.Aim * AimBob);
            float lean = Mathx.Clamp((c * p.Vel.X - s * p.Vel.Z) / LeanSpeed, -LeanOver, LeanOver) * (1 - p.Aim * AimLean);
            int n = Math.Max(1, (int)MathF.Ceiling(dt / Sub - 1e-3f));
            float h = dt / n, turn = Mathx.Pi / (p.Sprinting ? StrideRun : Stride);
            float ease = 1 - MathF.Exp(-Ease * h), tilt = 1 - MathF.Exp(-LeanEase * h), sync = 1 - MathF.Exp(-Sync * h);
            for (int i = 0; i < n; i++)
            {
                float was = _pace, pull = _fix * sync;
                _pace += (speed - was) * ease;
                _phase += (was + _pace) / 2 * turn * h + pull;
                _fix -= pull;
                _bob += (bob - _bob) * ease;
                _lean += (lean - _lean) * tilt;
            }
            _phase %= Mathx.Pi * 2;
            // Mola com amortecimento crítico na forma exata: dá o mesmo com qualquer passo e nunca diverge.
            float fade = MathF.Exp(-Spring * dt), drive = (_dipV + Spring * _dip) * dt;
            _dip = (_dip + drive) * fade;
            _dipV = (_dipV - Spring * drive) * fade;

            bool hurl = p.Hand == HandPhase.Throw;
            float goal = p.Hand == HandPhase.Pin || p.Hand == HandPhase.Ready ? -1 : hurl && p.HandT < HeaveTime ? 1.2f : 0, rate = hurl ? (goal != 0 ? 22 : 9) : 8;
            _heaveTo += (goal * (p.How == ThrowKind.Short ? HeaveShort : 1) - _heaveTo) * (1 - MathF.Exp(-rate * dt));
            _heave += (_heaveTo - _heave) * (1 - MathF.Exp(-rate * 1.5f * dt));

            float k = reduce ? Soft : 1, side = MathF.Sin(_phase) * BobSide * _bob * k, push = _heave * HeavePush * k;
            X = c * side - s * push;
            Z = -s * side - c * push;
            Y = (Math.Max(-DipMax, _dip) - MathF.Cos(_phase * 2) * BobUp * _bob - Math.Max(0, _heave) * HeaveDrop) * k;
            Roll = (_heave * HeaveRoll - _lean * Lean) * k;
        }
    }
}
