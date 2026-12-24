using System;
using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Deadlock.Audio
{
    /// <summary>
    /// Todo o som do jogo. A integração cria com <see cref="Create"/>, chama StartLevel, repassa cada SimEvent a On
    /// (já em coordenadas do Unity) e informa o ouvinte. Sem Audio Mixer, os volumes são aplicados nas próprias fontes.
    /// </summary>
    public sealed partial class AudioDirector : MonoBehaviour
    {
        private const int PoolSize = 32, MaxPending = 48, RaysPerFrame = 6;
        /// <summary>Volume extra do leito, igual à web.</summary>
        private const float BedGain = 0.55f;

        [Header("Parede entre a fonte e o ouvido")]
        public LayerMask OcclusionMask = 1; // só Default até a integração definir as camadas do cenário
        [Header("Audio Mixer (opcional)")]
        public AudioMixerGroup SfxGroup;
        public AudioMixerGroup AmbienceGroup, UiGroup, MusicGroup;

        /// <summary>Id do jogador local nos eventos.</summary>
        public int LocalPlayerId = Teams.PlayerId;
        public int LocalTeam = Teams.Player;
        /// <summary>Partida com times: cair não é derrota.</summary>
        public bool TeamMatch;
        /// <summary>Arma do inimigo pelo id; sem isto todos soam como carabina.</summary>
        public Func<int, WeaponId> EnemyWeapon;
        /// <summary>De que é feito o objeto da fase, pelo índice; sem isto, soa macio.</summary>
        public Func<int, SurfaceKind> BreakOf;

        private AudioLibrary _lib;
        private VoicePool _pool;
        private Transform _ear;
        private GameSettings _settings = new GameSettings();
        private AudioReverbZone _room;
        private AudioSource _bed, _rain, _spin, _gate, _music;
        private AudioLowPassFilter _bedFilter, _rainFilter;
        private SoundSet _distant, _thunder;
        private float _reverb = 1f, _indoor, _health = 1f, _muffle, _deaf, _cut = 22000f;
        private float _nextProbe, _nextDistant;
        private int _rays, _probe, _refresh;

        private struct Pending
        {
            public float Time;
            public SoundSet Set;
            public Cat Cat;
            public Play Play;
            /// <summary>Marca para cancelar em bloco; 0 não cancela.</summary>
            public int Tag;
        }

        private readonly Pending[] _pending = new Pending[MaxPending];

        public static AudioDirector Create(Transform parent = null)
        {
            var go = new GameObject("Audio");
            if (parent != null) go.transform.SetParent(parent, false);
            return go.AddComponent<AudioDirector>();
        }

        private void Awake()
        {
            _lib = Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath);
            if (_lib == null)
            {
                Debug.LogWarning("AudioLibrary ausente: rode Deadlock/Audio/Montar biblioteca no Editor.");
                _lib = ScriptableObject.CreateInstance<AudioLibrary>();
            }
            _pool = new VoicePool(transform, PoolSize);
            _bed = Loop("Bed", out _bedFilter);
            _rain = Loop("Rain", out _rainFilter);
            _spin = Loop("Spin", out _);
            _gate = Loop("Gate", out _);
            _music = Loop("Music", out _);
            _music.ignoreListenerPause = true;
            _music.bypassReverbZones = _bed.bypassReverbZones = _rain.bypassReverbZones = true;
            var room = new GameObject("Room");
            room.transform.SetParent(transform, false);
            _room = room.AddComponent<AudioReverbZone>();
            _room.minDistance = 500f;
            _room.maxDistance = 600f;
            _room.reverbPreset = AudioReverbPreset.User;
            LoadSets();
            SetRoom();
        }

        private AudioSource Loop(string name, out AudioLowPassFilter filter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.dopplerLevel = 0f;
            s.priority = 0;
            filter = go.AddComponent<AudioLowPassFilter>();
            filter.enabled = false;
            return s;
        }

        // ---------- vida do nível

        public void Apply(GameSettings settings)
        {
            _settings = settings;
            if (MusicGroup != null) _music.outputAudioMixerGroup = MusicGroup;
            _music.volume = settings.VolMaster * settings.VolMusic;
        }

        public void StartLevel(LevelEnv env)
        {
            StopAll();
            string kind = string.IsNullOrEmpty(env.Ambience) ? "warehouse" : env.Ambience;
            _lab = kind == "lab";
            _reverb = Mathf.Max(0.2f, env.Reverb);
            _distant = _lib.Get("Ambience/dist_" + kind);
            _thunder = _lib.Get("Ambience/thunder");
            StartLoop(_bed, _lib.Get("Ambience/bed_" + kind), AmbienceGroup);
            _heavyOut = _lib.Get("Ambience/rain_heavy_outdoor"); _heavyIn = _lib.Get("Ambience/rain_heavy_roof");
            _lightOut = _lib.Get("Ambience/rain_light_outdoor"); _lightIn = _lib.Get("Ambience/rain_light_roof");
            _rainNow = null; _rainAmount = 0f; _hush = 1f;
            _rain.outputAudioMixerGroup = AmbienceGroup;
            _nextDistant = Time.time + 6f;
            SetRoom();
        }

        private SoundSet _heavyOut, _heavyIn, _lightOut, _lightIn;
        private float _rainAmount, _hush = 1f;

        /// <param name="rain">0 a 1, já com a transição.</param>
        /// <param name="hush">Fração do alcance dos sons dos outros (Climate.Sound).</param>
        public void SetWeather(float rain, float hush) { _rainAmount = rain; _hush = hush; }

        /// <summary>Raio visto agora; o som chega depois de `delay` segundos. `power` de 0 a 1.</summary>
        public void Thunder(float delay, float power) =>
            Later(Mathf.Min(delay, 4f), _thunder, Cat.Distant, Play.Flat(Mathf.Lerp(0.5f, 1f, power) * Mathf.Lerp(1f, 0.6f, _indoor), UnityEngine.Random.Range(0.85f, 1.05f)));

        /// <summary>Música em laço, no volume de VolMusic. Nulo para.</summary>
        public void PlayMusic(AudioClip clip)
        {
            _music.clip = clip;
            if (clip != null) _music.Play(); else _music.Stop();
        }

        /// <summary>Pausa: congela tudo menos a interface e a música.</summary>
        public void Hold(bool on) => AudioListener.pause = on;

        public void StopAll()
        {
            if (_pool == null) return;
            _pool.StopAll();
            _bed.Stop();
            _rain.Stop();
            _spin.Stop();
            _gate.Stop();
            Array.Clear(_pending, 0, _pending.Length);
            _health = 1f;
            _muffle = _deaf = 0f;
            _spinUntil = 0f;
            _groundSurface = SurfaceKind.Concrete;
            _weapon = WeaponId.None;
            _woodCount = 0;
            _distant = _thunder = _heavyOut = _heavyIn = _lightOut = _lightIn = null;
            _rainAmount = 0f;
            AudioListener.pause = false;
        }

        private void OnDestroy() => AudioListener.pause = false;

        // ---------- ouvinte

        /// <summary>Onde está o AudioListener (em geral, a câmera).</summary>
        public void SetListener(Transform ear) => _ear = ear;

        /// <param name="healthRatio">0 a 1; vida baixa abafa.</param>
        /// <param name="muffle">0 a 1; atordoamento por explosão perto (Daze.muffle).</param>
        public void SetCondition(float healthRatio, float muffle)
        {
            _health = healthRatio;
            _muffle = muffle;
        }

        private Vector3 Ear => _ear != null ? _ear.position : transform.position;

        // ---------- tocar

        private float Bus(Cat cat)
        {
            var s = _settings;
            float v = cat == Cat.Ui ? s.VolUi : cat == Cat.Distant ? s.VolAmbience * BedGain : s.VolSfx;
            return s.VolMaster * v;
        }

        /// <summary>Surdez derruba o que vem do mundo; interface e zumbido ficam.</summary>
        private float Deafness(Cat cat) => cat == Cat.Ui || cat == Cat.Ear ? 1f : 1f - 0.75f * _deaf;

        private Voice Emit(SoundSet set, Cat cat, in Play p)
        {
            if (set == null) return null;
            if (p.Blend >= 1f && (p.At - Ear).sqrMagnitude > p.Max * p.Max) return null;
            var clip = set.Next();
            if (clip == null) return null;
            var v = _pool.Take(cat);
            if (v == null) return null;
            var group = cat == Cat.Ui ? UiGroup : cat == Cat.Distant ? AmbienceGroup : SfxGroup;
            _pool.Start(v, clip, cat, p, group, Bus(cat));
            if (v.Positional && Blocked(p.At)) v.Occlusion = v.Target = 1f;
            Mix(v);
            v.Source.Play();
            return v;
        }

        private void Later(float seconds, SoundSet set, Cat cat, in Play p, int tag = 0)
        {
            if (set == null) return;
            for (int i = 0; i < _pending.Length; i++)
            {
                if (_pending[i].Set != null) continue;
                _pending[i] = new Pending { Time = Time.time + seconds, Set = set, Cat = cat, Play = p, Tag = tag };
                return;
            }
        }

        private void Cancel(int tag)
        {
            for (int i = 0; i < _pending.Length; i++)
                if (_pending[i].Tag == tag) _pending[i].Set = null;
        }

        private bool Blocked(Vector3 at)
        {
            if (_ear == null || _rays >= RaysPerFrame) return false;
            _rays++;
            // Recua um pouco da fonte: impacto nasce colado na própria parede.
            Vector3 from = _ear.position, d = at - from;
            float len = d.magnitude - 0.35f;
            return len > 0.5f && Physics.Raycast(from, d.normalized, len, OcclusionMask, QueryTriggerInteraction.Ignore);
        }

        private void Mix(Voice v)
        {
            v.Source.volume = v.Volume * Bus(v.Cat) * Deafness(v.Cat) * (1f - 0.45f * v.Occlusion);
            if (v.Cat == Cat.Ui || v.Cat == Cat.Ear) return;
            v.Cutoff(v.Occlusion > 0.01f ? Mathf.Min(_cut, Mathf.Lerp(20000f, 1100f, Mathf.Sqrt(v.Occlusion))) : _cut);
        }

        // ---------- quadro

        private void LateUpdate()
        {
            if (AudioListener.pause) { foreach (var v in _pool.Voices) if (v.Cat == Cat.Ui && v.Busy) Mix(v); return; }
            float now = Time.time, dt = Time.deltaTime;
            _rays = 0;
            _deaf = Mathf.MoveTowards(_deaf, 0f, dt / 3.5f);
            float cut = Mathf.Min(_health < 0.25f ? 1100f : 22000f, 20000f * Mathf.Pow(0.018f, _muffle) * (_muffle > 0f ? 1f : 1.1f));
            if (_deaf > 0f) cut = Mathf.Min(cut, 22000f * Mathf.Pow(0.03f, _deaf));
            _cut = Mathf.Lerp(_cut, cut, 1f - Mathf.Exp(-dt / 0.15f));
            if (_cut > 20000f) _cut = 22000f;

            for (int i = 0; i < _pending.Length; i++)
            {
                if (_pending[i].Set == null || _pending[i].Time > now) continue;
                var p = _pending[i];
                _pending[i].Set = null;
                Emit(p.Set, p.Cat, p.Play);
            }

            // Um raio por quadro reavalia a parede de uma voz já tocando.
            for (int k = 0; k < PoolSize; k++)
            {
                _refresh = (_refresh + 1) % PoolSize;
                var r = _pool.Voices[_refresh];
                if (!r.Busy || !r.Positional) continue;
                r.Target = Blocked(r.Source.transform.position) ? 1f : 0f;
                break;
            }
            foreach (var v in _pool.Voices)
            {
                if (!v.Busy) continue;
                v.Occlusion = Mathf.MoveTowards(v.Occlusion, v.Target, dt * 6f);
                Mix(v);
            }

            Probe(now);
            Loops(dt);
            Scatter(now);
        }

        private static readonly Vector3[] ProbeDirs =
        {
            Vector3.up, new Vector3(0.7f, 0.7f, 0f), new Vector3(-0.7f, 0.7f, 0f), new Vector3(0f, 0.7f, 0.7f), new Vector3(0f, 0.7f, -0.7f),
        };
        private readonly bool[] _roof = new bool[5];

        /// <summary>Teto em volta do ouvido: um raio por vez, para saber se está dentro ou fora.</summary>
        private void Probe(float now)
        {
            if (_ear == null || now < _nextProbe) return;
            _nextProbe = now + 0.1f;
            _probe = (_probe + 1) % ProbeDirs.Length;
            _roof[_probe] = Physics.Raycast(_ear.position, ProbeDirs[_probe], 25f, OcclusionMask, QueryTriggerInteraction.Ignore);
            int n = 0;
            foreach (bool h in _roof) if (h) n++;
            float indoor = n / (float)_roof.Length;
            _room.transform.position = _ear.position;
            if (!Mathf.Approximately(indoor, _indoor)) { _indoor = indoor; SetRoom(); }
        }

        private void SetRoom()
        {
            float wet = Mathf.Lerp(0.25f, 1f, _indoor);
            _room.room = -1000;
            _room.roomHF = -600;
            _room.decayTime = Mathf.Clamp(_reverb * Mathf.Lerp(0.6f, 1f, _indoor), 0.1f, 20f);
            _room.decayHFRatio = 0.6f;
            _room.reflections = Mathf.RoundToInt(Mathf.Lerp(-3500f, -1200f, wet));
            _room.reverb = Mathf.RoundToInt(Mathf.Lerp(-2500f, -500f, wet));
        }

        private void StartLoop(AudioSource s, SoundSet set, AudioMixerGroup group)
        {
            if (set == null) return;
            s.clip = set.Next();
            s.outputAudioMixerGroup = group;
            s.volume = 0f;
            if (s.clip != null) s.Play();
        }

        private void Loops(float dt)
        {
            float amb = _settings.VolMaster * _settings.VolAmbience * BedGain * Deafness(Cat.Distant);
            _bed.volume = Mathf.MoveTowards(_bed.volume, amb, dt);
            Filter(_bedFilter, _cut);
            if (_rainAmount > 0.02f || _rain.isPlaying)
            {
                bool heavy = _rainAmount > 0.6f;
                var want = _indoor > 0.6f ? heavy ? _heavyIn : _lightIn : heavy ? _heavyOut : _lightOut;
                bool swap = want != null && want.Count > 0 && want.Id != _rainNow;
                _rain.volume = Mathf.MoveTowards(_rain.volume, swap ? 0f : amb * Mathf.Clamp01(_rainAmount * (heavy ? 1f : 2.5f)), dt);
                if (_rainAmount <= 0.02f && _rain.volume <= 0.001f) { _rain.Stop(); _rainNow = null; swap = false; }
                if (swap && _rain.volume <= 0.001f) { _rainNow = want.Id; _rain.clip = want.Next(); _rain.Play(); }
                Filter(_rainFilter, _cut);
            }
            if (_spin.isPlaying)
            {
                _spin.volume = _settings.VolMaster * _settings.VolSfx * Deafness(Cat.Gun);
                if (_spinUntil > 0f && Time.time > _spinUntil) SpinDown();
            }
            if (_gate.isPlaying) _gate.volume = _settings.VolMaster * _settings.VolSfx * Deafness(Cat.World);
        }

        private string _rainNow;

        private static void Filter(AudioLowPassFilter f, float hz)
        {
            bool on = hz < 20000f;
            if (f.enabled != on) f.enabled = on;
            if (on) f.cutoffFrequency = hz;
        }

        /// <summary>Sons soltos ao longe: metal, trem, pássaro.</summary>
        private void Scatter(float now)
        {
            if (_ear == null) return;
            if (_distant != null && now > _nextDistant)
            {
                _nextDistant = now + UnityEngine.Random.Range(9f, 25f);
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                var at = Ear + new Vector3(Mathf.Cos(a) * 25f, 3f, Mathf.Sin(a) * 25f);
                Emit(_distant, Cat.Distant, Play.World(at, 0.8f, UnityEngine.Random.Range(0.85f, 1.1f), 14f, 90f, 1f));
            }
        }
    }
}
