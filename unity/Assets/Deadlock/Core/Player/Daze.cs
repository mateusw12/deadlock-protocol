using System;

namespace Deadlock.Core
{
    /// <summary>Atordoamento do jogador: tranco, balanço e vista turva. Só contas; quem desenha lê os campos.</summary>
    public sealed class Daze
    {
        private const float Tau = Mathx.Pi * 2;
        /// <summary>Mola do pescoço: volta em meio segundo, passando um pouco do ponto.</summary>
        private const float Spring = 62, Damp = 9.5f;
        /// <summary>Quanto sobra de cada coisa com efeitos reduzidos: o balanço é o que mais enjoa.</summary>
        private const float SoftSway = 0.12f, SoftKick = 0.2f, SoftHaze = 0.45f, SoftBlur = 0;

        /// <summary>Desvio da vista, em radianos.</summary>
        public float Pitch, Yaw, Roll;
        /// <summary>0–1 para a imagem (bordas escuras e cor lavada), o embaçado e o ouvido.</summary>
        public float Haze, Blur, Muffle;
        public bool Active { get; private set; }
        private float _t, _clock, _strength;
        /// <summary>Balanço entra em um instante, para não saltar.</summary>
        private float _sway;
        /// <summary>Tranco: X é pitch, Y é yaw, Z é roll.</summary>
        private Vec3 _kick, _rate;

        /// <summary>from é o centro da explosão, visto de eye com a cabeça em yaw.</summary>
        public void Hit(float strength, Vec3 from, Vec3 eye, float yaw)
        {
            if (ShockRules.DazeSeconds(strength) <= 0) return;
            Active = true;
            // A cabeça vai para o lado oposto: explosão na frente joga para trás; à direita, para a esquerda.
            float dx = from.X - eye.X, dz = from.Z - eye.Z, l = Math.Max(0.5f, Mathx.Hypot(dx, dz)), s = MathF.Sin(yaw), c = MathF.Cos(yaw);
            float ahead = (-s * dx - c * dz) / l, side = (c * dx - s * dz) / l;
            _rate += new Vec3(ahead * 2.4f, side * 1.5f, side * 2.6f) * strength;
            // Explosão mais fraca não encurta o atordoamento em andamento.
            if (ShockRules.DazeSeconds(_strength) - _t > ShockRules.DazeSeconds(strength)) return;
            _strength = strength; _t = 0;
        }

        public void Clear()
        {
            _t = _strength = _sway = Pitch = Yaw = Roll = Haze = Blur = Muffle = 0;
            _kick = _rate = Vec3.Zero;
            Active = false;
        }

        /// <summary>Dá o passo com o balanço somado à mira, para a bala ir aonde a tela aponta. Se o passo virar o jogador, como ao renascer, vale a mira nova.</summary>
        public void Through(PlayerInput aim, Action step)
        {
            float yaw = aim.Yaw, pitch = aim.Pitch, y = yaw + Yaw, p = pitch + Pitch;
            aim.Yaw = y; aim.Pitch = p;
            step();
            if (aim.Yaw == y) aim.Yaw = yaw;
            if (aim.Pitch == p) aim.Pitch = pitch;
        }

        public void Update(float dt, bool reduce)
        {
            if (!Active || dt <= 0) return;
            _t += dt; _clock += dt;
            float level = ShockRules.DazeLevel(_t, _strength);
            const float sub = 1f / 120;
            for (float left = dt; left > 1e-6f; left -= sub)
            {
                float h = Math.Min(left, sub);
                _rate += (_kick * -Spring - _rate * Damp) * h;
                _kick += _rate * h;
            }
            _sway += (level - _sway) * (1 - MathF.Exp(-dt * 6));
            if (level == 0 && _sway < 1e-3f && Sum(_kick) + Sum(_rate) < 2e-3f) { Clear(); return; }
            // Períodos que não casam entre si: o balanço nunca se repete igual.
            float w = _sway * (reduce ? SoftSway : 1), k = reduce ? SoftKick : 1;
            Pitch = _kick.X * k + w * 0.03f * (Wave(0.47f, 1) + 0.6f * Wave(0.81f, 4));
            Yaw = _kick.Y * k + w * 0.04f * (Wave(0.37f, 0) + 0.6f * Wave(0.67f, 2));
            Roll = _kick.Z * k + w * 0.085f * (Wave(0.29f, 3) + 0.5f * Wave(0.61f, 5));
            Haze = level * (reduce ? SoftHaze : 1);
            Blur = level * (reduce ? SoftBlur : 1);
            Muffle = Math.Min(1, level * 1.3f);
        }
        private float Wave(float hz, float phase) => MathF.Sin(Tau * hz * _clock + phase);
        private static float Sum(Vec3 v) => Math.Abs(v.X) + Math.Abs(v.Y) + Math.Abs(v.Z);
    }
}
