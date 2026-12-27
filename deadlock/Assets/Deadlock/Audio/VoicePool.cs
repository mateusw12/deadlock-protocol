using UnityEngine;
using UnityEngine.Audio;

namespace Deadlock.Audio
{
    /// <summary>Famílias com limite próprio de vozes simultâneas.</summary>
    internal enum Cat { Gun, Tail, Mech, Step, Impact, Casing, World, Grenade, Blast, Ui, Ear, Distant, Splash, Drip }

    /// <summary>Como tocar: volume, tom, lugar e alcance.</summary>
    internal struct Play
    {
        public float Volume, Pitch, Min, Max, Reverb, Spread, Blend;
        /// <summary>Corte dos agudos, em Hz; 0 é sem corte.</summary>
        public float Muffle;
        public Vector3 At;

        /// <summary>Dentro da cabeça: sem posição.</summary>
        public static Play Flat(float volume, float pitch = 1f, float reverb = 0f) => new Play { Volume = volume, Pitch = pitch, Reverb = reverb };

        public static Play World(Vector3 at, float volume, float pitch = 1f, float min = 3f, float max = 80f, float reverb = 0.5f)
            => new Play { At = at, Volume = volume, Pitch = pitch, Min = min, Max = max, Reverb = reverb, Blend = 1f };
    }

    internal sealed class Voice
    {
        public readonly AudioSource Source;
        public readonly AudioLowPassFilter Filter;
        public Cat Cat;
        public float Started, Volume, Occlusion, Target, Muffle;
        public bool Positional;

        public Voice(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Source = go.AddComponent<AudioSource>();
            Source.playOnAwake = false;
            Source.dopplerLevel = 0f;
            Filter = go.AddComponent<AudioLowPassFilter>();
            Filter.enabled = false;
        }

        public bool Busy => Source.isPlaying;

        public void Cutoff(float hz)
        {
            if (Muffle > 0f) hz = Mathf.Min(hz, Muffle);
            bool on = hz < 20000f;
            if (Filter.enabled != on) Filter.enabled = on;
            if (on) Filter.cutoffFrequency = hz;
        }
    }

    /// <summary>Conjunto fixo de AudioSources. Sem voz livre, a de menor prioridade cede.</summary>
    internal sealed class VoicePool
    {
        // Ordem de Cat: limite de vozes e prioridade (maior vence).
        private static readonly int[] Limit = { 10, 6, 4, 6, 6, 3, 6, 4, 4, 4, 2, 2, 3, 3 };
        private static readonly int[] Priority = { 8, 3, 6, 4, 5, 1, 5, 6, 10, 9, 11, 0, 2, 0 };

        public readonly Voice[] Voices;

        public VoicePool(Transform parent, int size)
        {
            Voices = new Voice[size];
            for (int i = 0; i < size; i++) Voices[i] = new Voice(parent, "Voice" + i);
        }

        public Voice Take(Cat cat)
        {
            Voice free = null, same = null, low = null;
            int count = 0;
            foreach (var v in Voices)
            {
                if (!v.Busy) { if (free == null) free = v; continue; }
                if (v.Cat == cat) { count++; if (same == null || v.Started < same.Started) same = v; }
                if (low == null || Priority[(int)v.Cat] < Priority[(int)low.Cat] || (v.Cat == low.Cat && v.Started < low.Started)) low = v;
            }
            if (count >= Limit[(int)cat]) return same;
            // Tempo (respingo e pingo) só usa voz livre: nunca corta tiro nem passo.
            if (free != null || cat == Cat.Splash || cat == Cat.Drip) return free;
            return low != null && Priority[(int)low.Cat] <= Priority[(int)cat] ? low : null;
        }

        public void Start(Voice v, AudioClip clip, Cat cat, in Play p, AudioMixerGroup group, float busVolume)
        {
            var s = v.Source;
            s.Stop();
            v.Cat = cat;
            v.Started = Time.unscaledTime;
            v.Volume = p.Volume;
            v.Muffle = p.Muffle;
            v.Positional = p.Blend > 0f;
            v.Occlusion = v.Target = 0f;
            s.clip = clip;
            s.outputAudioMixerGroup = group;
            s.pitch = p.Pitch;
            s.spatialBlend = p.Blend;
            s.spread = p.Spread;
            if (v.Positional)
            {
                s.transform.position = p.At;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = p.Min;
                s.maxDistance = p.Max;
            }
            bool ui = cat == Cat.Ui;
            s.ignoreListenerPause = ui;
            s.bypassReverbZones = ui || cat == Cat.Ear;
            s.reverbZoneMix = p.Reverb;
            s.priority = 250 - Priority[(int)cat] * 20;
            s.volume = p.Volume * busVolume;
            v.Cutoff(22000f);
        }

        public void StopAll()
        {
            foreach (var v in Voices) v.Source.Stop();
        }
    }
}
