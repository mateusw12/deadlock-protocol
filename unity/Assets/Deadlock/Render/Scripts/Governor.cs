using System;

namespace Deadlock.Render
{
    /// <summary>Do que custa mais e aparece menos ao contrário.</summary>
    public enum Cut { Ao, Bloom, Shadows }
    public enum GovernorChange { None, Scale, Cuts }

    /// <summary>Ajuste automático de desempenho, portado de src/core/governor.ts: decide o que cortar e quando devolver. Só contas.</summary>
    public sealed class Governor
    {
        public static readonly Cut[] All = { Cut.Ao, Cut.Bloom, Cut.Shadows };
        public const double Floor = 0.6;
        private const double Window = 1.2, Settle = 0.3;
        // Milissegundos por quadro a 60 FPS; mudam na proporção da meta.
        private const double Heavy60 = 19.5, Light60 = 17.2, Deep60 = 28;
        private const int Strain = 2, Calm = 3;
        private const double Gain = 0.96, Retry = 180, Wait = 30, WaitMax = 240, Proof = 60;

        /// <summary>Multiplicador da resolução.</summary>
        public double Scale { get; private set; } = 1;
        public int CutCount { get; private set; }
        /// <summary>O que está cortado, na ordem em que saiu.</summary>
        public Cut CutAt(int i) => order[i];
        public bool Has(Cut c) { for (int i = 0; i < CutCount; i++) if (order[i] == c) return true; return false; }

        private readonly Cut[] order = new Cut[3];
        private readonly double[] useless = new double[3], back = new double[3], wait = new double[3];
        private Cut[] steps = All;
        private bool on;
        private int frames, strain, calm;
        private double acc, settle, clock, mean, ceiling = 1, hold, heavy = Heavy60, light = Light60, deep = Deep60;
        // Corte recém-feito, à espera da medida que diz se adiantou.
        private bool trying; private Cut trial; private double trialMs;

        /// <summary>Devolve tudo e esquece o que mediu. `offered`: os cortes que o nível oferece; `fps`: a taxa a manter.</summary>
        public void Reset(bool enabled, Cut[] offered, bool keepScale = false, double fps = 60)
        {
            on = enabled; steps = offered;
            double k = 60 / Math.Max(1, fps); heavy = Heavy60 * k; light = Light60 * k; deep = Deep60 * k;
            if (!on || !keepScale) { Scale = ceiling = 1; hold = 0; }
            CutCount = 0; trying = false;
            for (int i = 0; i < 3; i++) { useless[i] = 0; back[i] = double.NegativeInfinity; wait[i] = Wait; }
            frames = strain = calm = 0; acc = clock = 0; settle = Settle;
        }

        /// <summary>Conta um quadro e diz o que mudou, se mudou.</summary>
        public GovernorChange Update(double dt)
        {
            // Quadro de 0,25 s ou mais é pausa ou carregamento.
            if (!on || dt <= 0 || dt >= 0.25) return GovernorChange.None;
            if (settle > 0) { settle -= dt; return GovernorChange.None; }
            frames++; acc += dt;
            if (acc < Window) return GovernorChange.None;
            double ms = acc / frames * 1000;
            clock += acc; hold -= acc; frames = 0; acc = 0;
            mean = strain > 0 ? (mean + ms) / 2 : ms;
            strain = ms > heavy ? strain + 1 : 0;
            calm = ms < light ? calm + 1 : 0;
            var change = Decide(ms);
            if (change != GovernorChange.None) { settle = Settle; strain = calm = 0; }
            return change;
        }

        private GovernorChange Decide(double ms)
        {
            bool tried = trying; trying = false;
            // Não adiantou (gargalo na CPU, por exemplo): devolve na hora e segue para o próximo, que pode pesar em outro lugar.
            if (tried && ms > trialMs * Gain) { Remove(trial); useless[(int)trial] = clock + Retry; return GovernorChange.Cuts; }
            if (ms > heavy)
            {
                hold = Math.Max(hold, Wait);
                double next = Math.Max(Floor, Scale * (ms > deep ? 0.8 : 0.9));
                if (Scale - next > 0.02) { ceiling = Scale; Scale = next; return GovernorChange.Scale; }
                return strain >= Strain ? Trim() : GovernorChange.None;
            }
            if (ms >= light || hold > 0) return GovernorChange.None;
            if (CutCount > 0)
            {
                if (calm < Calm) return GovernorChange.None;
                var last = order[--CutCount]; back[(int)last] = clock;
                return GovernorChange.Cuts;
            }
            // Trocar a resolução refaz os alvos de desenho e engasga: perto do que já pesou, sobe bem devagar.
            double up = Math.Min(1, Scale * 1.1);
            if (up - Scale <= 0.02) return GovernorChange.None;
            if (up >= ceiling) hold = 60;
            Scale = up;
            return GovernorChange.Scale;
        }

        private GovernorChange Trim()
        {
            for (int i = 0; i < steps.Length; i++)
            {
                var c = steps[i]; int k = (int)c;
                if (Has(c) || useless[k] > clock) continue;
                // Voltou e pesou logo: espera o dobro antes da próxima tentativa.
                hold = wait[k] = clock - back[k] < Proof ? Math.Min(WaitMax, wait[k] * 2) : Wait;
                order[CutCount++] = c; trying = true; trial = c; trialMs = mean;
                return GovernorChange.Cuts;
            }
            return GovernorChange.None;
        }

        private void Remove(Cut c)
        {
            int n = 0; for (int i = 0; i < CutCount; i++) if (order[i] != c) order[n++] = order[i];
            CutCount = n;
        }
    }
}
