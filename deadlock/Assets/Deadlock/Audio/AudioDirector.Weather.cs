using System;
using UnityEngine;

namespace Deadlock.Audio
{
    /// <summary>Som do tempo: chuva a céu aberto e no telhado juntas, pingos soltos, pisada no molhado e vento na neve.</summary>
    public sealed partial class AudioDirector
    {
        /// <summary>Verdadeiro a céu aberto (Weather.Exposed, ligado pela integração). Sem ele não há pingo nem respingo.</summary>
        public Func<Vector3, bool> OpenSky;

        // Céu aberto leve e pesada, telhado leve e pesada.
        private readonly AudioSource[] _rains = new AudioSource[4];
        private readonly AudioLowPassFilter[] _rainFilters = new AudioLowPassFilter[4];
        private static readonly string[] RainIds = { "rain_light_outdoor", "rain_heavy_outdoor", "rain_light_roof", "rain_heavy_roof" };
        private AudioSource _wind;
        private AudioLowPassFilter _windFilter;
        private SoundSet _drip, _splashWalk, _splashRun;
        private float _rainAmount, _hush = 1f, _wet, _snow, _under, _nextDrip;

        /// <param name="rain">0 a 1, já com a transição.</param>
        /// <param name="hush">Fração do alcance dos sons dos outros (Climate.Sound).</param>
        /// <param name="wet">Quanto o chão está molhado, 0 a 1: continua depois que a chuva para.</param>
        /// <param name="snow">0 a 1.</param>
        public void SetWeather(float rain, float hush, float wet, float snow) { _rainAmount = rain; _hush = hush; _wet = wet; _snow = snow; }

        private void CreateWeather()
        {
            for (int i = 0; i < _rains.Length; i++) { _rains[i] = Loop(RainIds[i], out _rainFilters[i]); _rains[i].bypassReverbZones = true; }
            _wind = Loop("Wind", out _windFilter);
            _wind.bypassReverbZones = true;
        }

        private void StartWeather()
        {
            for (int i = 0; i < _rains.Length; i++) Prepare(_rains[i], _lib.Get("Ambience/" + RainIds[i]));
            Prepare(_wind, _lib.Get("Ambience/bed_wind_snow"));
            _drip = _lib.Get("Ambience/drip");
            _splashWalk = _lib.Get("Footsteps/splash_walk");
            _splashRun = _lib.Get("Footsteps/splash_run");
        }

        private void Prepare(AudioSource s, SoundSet set)
        {
            s.clip = set?.Next();
            s.outputAudioMixerGroup = AmbienceGroup;
            s.volume = 0f;
        }

        private void StopWeather()
        {
            foreach (var s in _rains) s.Stop();
            _wind.Stop();
            _rainAmount = _wet = _snow = _under = 0f;
            _hush = 1f;
        }

        private void Weather(float amb, float dt)
        {
            // Os raios do teto andam em degraus: aqui a troca entre dentro e fora é contínua.
            _under = Mathf.MoveTowards(_under, Mathf.InverseLerp(0.2f, 1f, _indoor), dt * 2f);

            _bed.volume = Mathf.MoveTowards(_bed.volume, amb * (1f - 0.25f * _snow), dt);
            float open = 1f - _under, hush = _snow * open;
            Filter(_bedFilter, hush > 0.01f ? Mathf.Min(_cut, 22000f * Mathf.Pow(0.2f, hush)) : _cut);

            // Mesmo volume de antes a céu aberto. Dentro, a de fora fica baixa e abafada: quanto mais raios escapam (porta, janela), mais dela se ouve.
            float heavy = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.75f, _rainAmount));
            float level = _rainAmount > 0.02f ? amb * Mathf.Clamp01(_rainAmount * Mathf.Lerp(2.5f, 1f, heavy)) : 0f;
            float outdoor = Mathf.Lerp(1f, 0.2f, _under), roof = Mathf.Sqrt(_under);
            float muffled = Mathf.Min(_cut, 22000f * Mathf.Pow(0.04f, _under));
            float light = Mathf.Sqrt(1f - heavy), hard = Mathf.Sqrt(heavy);
            Drive(0, level * light * outdoor, muffled, dt);
            Drive(1, level * hard * outdoor, muffled, dt);
            Drive(2, level * light * roof, _cut, dt);
            Drive(3, level * hard * roof, _cut, dt);

            Fade(_wind, amb * _snow * Mathf.Lerp(1f, 0.25f, _under), dt);
            if (_wind.isPlaying) Filter(_windFilter, Mathf.Min(_cut, 22000f * Mathf.Pow(0.05f, _under)));
        }

        private void Drive(int i, float volume, float cut, float dt)
        {
            Fade(_rains[i], volume, dt);
            if (_rains[i].isPlaying) Filter(_rainFilters[i], cut);
        }

        /// <summary>Laço que só toca enquanto se ouve.</summary>
        private static void Fade(AudioSource s, float volume, float dt)
        {
            if (s.clip == null) return;
            s.volume = Mathf.MoveTowards(s.volume, volume, dt);
            if (s.volume > 0.001f) { if (!s.isPlaying) s.Play(); }
            else if (volume <= 0f && s.isPlaying) s.Stop();
        }

        /// <summary>Pingos soltos perto de quem ouve: beirada de telhado e poça lá fora, goteira rara dentro.</summary>
        private void Drips(float now)
        {
            if (_drip == null || _ear == null || OpenSky == null || now < _nextDrip) return;
            if (_wet < 0.2f) { _nextDrip = now + 0.5f; return; }
            float soak = Mathf.InverseLerp(0.2f, 1f, _wet);
            bool inside = _indoor > 0.7f && !OpenSky(Ear);
            _nextDrip = now + (inside ? UnityEngine.Random.Range(4f, 11f) : Mathf.Lerp(2.5f, 0.35f, soak) * UnityEngine.Random.Range(0.5f, 1.5f));

            Vector3 at = default;
            bool found = false, eave = false;
            for (int i = 0; i < 4 && !eave; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = Ear + dir * UnityEngine.Random.Range(1.5f, inside ? 5f : 8f);
                bool open = OpenSky(p);
                if (inside) { if (!open) { at = p; found = true; break; } continue; }
                // Beirada: o céu muda em menos de um metro. O pingo cai do lado aberto.
                var q = p + dir * 0.7f;
                if (OpenSky(q) != open) { at = open ? p : q; found = eave = true; }
                else if (open && !found) { at = p; found = true; }
            }
            if (!found || !Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var hit, 6f, OcclusionMask, QueryTriggerInteraction.Ignore)) return;
            float volume = (eave ? 0.8f : inside ? 0.65f : 0.55f) * Mathf.Lerp(0.6f, 1f, soak);
            Emit(_drip, Cat.Drip, Play.World(hit.point, volume, UnityEngine.Random.Range(0.82f, 1.2f), 1.5f, 16f, inside ? 1f : 0.4f));
        }

        /// <summary>Camada de água por cima do passo. Não muda o que os bots ouvem: isso é regra do Core.</summary>
        private void Splash(Vector3 feet, float loud, bool mine)
        {
            if (_wet < 0.35f || OpenSky == null || !OpenSky(feet + Vector3.up * 0.2f)) return;
            float volume = Mathf.InverseLerp(0.35f, 0.9f, _wet) * (loud <= 0.4f ? 0.35f : loud < 0.8f ? 0.65f : 0.9f);
            var set = loud >= 0.8f ? _splashRun : _splashWalk;
            Emit(set, Cat.Splash, mine ? Play.Flat(volume, Vary(0.08f), 0.1f) : Play.World(feet, volume * _hush, Vary(0.08f), 3f * _hush, 24f * _hush, 0.3f));
        }
    }
}
