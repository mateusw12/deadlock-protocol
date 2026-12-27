using System;
using UnityEngine;

namespace Deadlock.Audio
{
    /// <summary>Sons do visor noturno, sintetizados aqui: encaixe, zumbido ao ligar e ao desligar.</summary>
    public sealed partial class AudioDirector
    {
        private SoundSet _visorClick, _visorUp, _visorDown;

        private void VisorSound(bool on, bool done)
        {
            if (_visorClick == null) { _visorClick = Synth("visor/click", 0.11f, Click); _visorUp = Synth("visor/up", 0.7f, t => Whine(t, 0.7f, true)); _visorDown = Synth("visor/down", 0.45f, t => Whine(t, 0.45f, false)); }
            if (!done)
            {
                Emit(_cloth, Cat.Mech, Play.Flat(0.6f, Vary(0.05f)));
                if (!on) { Emit(_visorClick, Cat.Mech, Play.Flat(0.7f, 0.85f)); Emit(_visorDown, Cat.Mech, Play.Flat(0.6f)); }
            }
            else if (on) { Emit(_visorClick, Cat.Mech, Play.Flat(1f, Vary(0.03f))); Emit(_visorUp, Cat.Mech, Play.Flat(0.7f)); }
        }

        private static SoundSet Synth(string id, float seconds, Func<float, float> wave)
        {
            const int rate = 44100;
            var data = new float[(int)(seconds * rate)];
            for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)rate);
            var clip = AudioClip.Create(id, data.Length, 1, rate, false); clip.hideFlags = HideFlags.DontSave; clip.SetData(data, 0);
            return new SoundSet(id, new[] { clip });
        }

        // Dois estalos de trava, o segundo mais grave: ruído curto mais um toque de metal.
        private static float Click(float t)
        {
            float Tick(float at, float pitch) { float s = t - at; return s < 0 ? 0 : Mathf.Exp(-s * 190) * (Noise(s) * 0.55f + Mathf.Sin(s * pitch * 2 * Mathf.PI) * 0.35f); }
            return Tick(0, 2300) * 0.6f + Tick(0.045f, 1350);
        }

        // Capacitor carregando ou descarregando: um tom agudo que sobe e assenta, ou cai.
        private static float Whine(float t, float length, bool up)
        {
            float k = t / length, f = up ? 2600 + 5200 * (1 - Mathf.Exp(-k * 6)) : 7200 - 5600 * k;
            // Fase é a integral da frequência.
            float phase = up ? 2600 * t + 5200 * (t + length / 6 * (Mathf.Exp(-k * 6) - 1)) : 7200 * t - 2800 * t * t / length;
            float level = Mathf.Min(1, t * 80) * (up ? Mathf.Exp(-k * 3.2f) : 1 - k) * (1 - k);
            return level * 0.16f * (Mathf.Sin(phase * 2 * Mathf.PI) + 0.35f * Mathf.Sin(phase * Mathf.PI) + 0.1f * Mathf.Sin(f * 0.02f * t));
        }

        private static float Noise(float s) { float x = Mathf.Sin(s * 91734.13f) * 43758.55f; return 2 * (x - Mathf.Floor(x)) - 1; }
    }
}
